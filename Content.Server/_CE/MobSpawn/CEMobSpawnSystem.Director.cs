using System.Numerics;
using Content.Shared.CCVar;
using Content.Shared.Random.Helpers;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._CE.MobSpawn;

/// <summary>
/// The spawn director: every group of close players gets single mob packs at random moments. The bigger the pack's
/// price, the longer the pause after it. Nothing is saved up while no mob can appear.
/// </summary>
public sealed partial class CEMobSpawnSystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<CEStationMobSpawnComponent>();
        while (query.MoveNext(out var uid, out var station))
        {
            if (_timing.CurTime < station.NextUpdate)
                continue;

            station.NextUpdate = _timing.CurTime + station.UpdateInterval;
            DespawnAbandoned(station);

            if (_cfg.GetCVar(CCVars.CEMobSpawnEnabled))
                UpdateDirector((uid, station));
        }
    }

    /// <summary>
    /// Removes living spawned mobs that every player has left behind. Corpses stay.
    /// </summary>
    private void DespawnAbandoned(CEStationMobSpawnComponent station)
    {
        var players = GetPlayers();
        var query = EntityQueryEnumerator<CESpawnedMobComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var mob, out var xform))
        {
            if (_mobState.IsDead(uid) || HasComp<ActorComponent>(uid) || xform.MapUid is not { } map)
                continue;

            if (PlayerTooClose(players, map, _transform.GetWorldPosition(xform), station.DespawnDistance))
                mob.LastPlayerNearby = _timing.CurTime;
            else if (_timing.CurTime - mob.LastPlayerNearby >= station.DespawnDelay)
                QueueDel(uid);
        }
    }

    private void UpdateDirector(Entity<CEStationMobSpawnComponent> station)
    {
        var spawnRate = _cfg.GetCVar(CCVars.CEMobSpawnRate);
        if (spawnRate <= 0f)
            return;

        var waiting = GetStationPlayers(station);
        if (waiting.Count == 0)
            return;

        var mobs = GetAliveMobs();
        var serverFree = _cfg.GetCVar(CCVars.CEMobSpawnServerLimit) - mobs.Count;

        while (waiting.Count > 0)
        {
            var cluster = TakeCluster(waiting, station.Comp.ClusterRadius);
            if (IsResting(cluster))
                continue;

            var extra = cluster.Count - 1;
            var limit = station.Comp.ClusterLimit + station.Comp.LimitPerExtraPlayer * extra;
            var free = Math.Min(limit - CountMobsAround(station.Comp, cluster, mobs), serverFree);
            if (free <= 0)
                continue;

            // A group gets packs more often: both the pause and the wait after it shrink. The cvar scales the same way.
            var rate = (1f + station.Comp.ExtraPlayerRate * extra) * spawnRate;
            var chance = station.Comp.UpdateInterval / station.Comp.MeanWait * rate;
            if (_random.NextFloat() >= chance)
                continue;

            // The limit only stops a new pack: the pack itself may overshoot it.
            var spawned = SpawnRandomPack(station, cluster, out var price);
            if (spawned == 0)
                continue;

            serverFree -= spawned;
            var pause = TimeSpan.FromSeconds(Math.Max(
                station.Comp.MinPause.TotalSeconds,
                price * station.Comp.PausePerCost.TotalSeconds));
            Rest(cluster, _timing.CurTime + pause / rate);
        }
    }

    /// <summary>
    /// Whether any member still pauses after a pack. The whole cluster takes over the latest pause,
    /// so meeting and parting does not skip it.
    /// </summary>
    private bool IsResting(List<DirectorPlayer> cluster)
    {
        var until = TimeSpan.Zero;
        foreach (var player in cluster)
        {
            if (player.Cooldown.NextSpawn > until)
                until = player.Cooldown.NextSpawn;
        }

        if (until <= _timing.CurTime)
            return false;

        Rest(cluster, until);
        return true;
    }

    private static void Rest(List<DirectorPlayer> cluster, TimeSpan until)
    {
        foreach (var player in cluster)
        {
            player.Cooldown.NextSpawn = until;
        }
    }

    /// <summary>
    /// Spawns one pack of a random kind near a random member, trying other kinds while there is no place for it.
    /// Returns how many mobs appeared and what they cost together.
    /// </summary>
    private int SpawnRandomPack(Entity<CEStationMobSpawnComponent> station, List<DirectorPlayer> cluster, out float price)
    {
        var weights = new Dictionary<CEMobSpawnPrototype, float>();
        foreach (var id in station.Comp.Spawns)
        {
            var spawn = _proto.Index(id);
            weights[spawn] = spawn.Weight;
        }

        while (weights.Count > 0)
        {
            var spawn = _random.Pick(weights);
            var size = _random.Next(spawn.MinPack, spawn.MaxPack + 1);
            var center = cluster[_random.Next(cluster.Count)].Uid;
            var spawned = SpawnPack(station, spawn, Transform(center).Coordinates, size);
            if (spawned > 0)
            {
                price = spawned * spawn.Cost;
                return spawned;
            }

            weights.Remove(spawn);
        }

        price = 0f;
        return 0;
    }

    /// <summary>
    /// Living players on the station's levels, suppressed or not: suppressors only keep mobs from appearing inside.
    /// </summary>
    private List<DirectorPlayer> GetStationPlayers(Entity<CEStationMobSpawnComponent> station)
    {
        var result = new List<DirectorPlayer>();
        foreach (var (uid, map, position) in GetPlayers())
        {
            if (TryGetStation(uid, out var own) && own.Owner == station.Owner)
                result.Add(new DirectorPlayer(uid, map, position, EnsureComp<CEMobSpawnCooldownComponent>(uid)));
        }

        return result;
    }

    /// <summary>
    /// Removes and returns one group of players standing close to each other on one level, directly or through others.
    /// </summary>
    private static List<DirectorPlayer> TakeCluster(List<DirectorPlayer> players, float radius)
    {
        var cluster = new List<DirectorPlayer> { players[^1] };
        players.RemoveAt(players.Count - 1);

        for (var i = 0; i < cluster.Count; i++)
        {
            var member = cluster[i];
            for (var j = players.Count - 1; j >= 0; j--)
            {
                var other = players[j];
                if (other.Map != member.Map ||
                    Vector2.DistanceSquared(other.Position, member.Position) > radius * radius)
                    continue;

                cluster.Add(other);
                players.RemoveAt(j);
            }
        }

        return cluster;
    }

    private List<(EntityUid Map, Vector2 Position)> GetAliveMobs()
    {
        var mobs = new List<(EntityUid Map, Vector2 Position)>();
        var query = EntityQueryEnumerator<CESpawnedMobComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (_mobState.IsDead(uid) || xform.MapUid is not { } map)
                continue;

            mobs.Add((map, _transform.GetWorldPosition(xform)));
        }

        return mobs;
    }

    private int CountMobsAround(
        CEStationMobSpawnComponent station,
        List<DirectorPlayer> cluster,
        List<(EntityUid Map, Vector2 Position)> mobs)
    {
        var count = 0;
        var radiusSquared = station.CountRadius * station.CountRadius;
        foreach (var (map, position) in mobs)
        {
            foreach (var player in cluster)
            {
                if (Vector2.DistanceSquared(player.Position, position) > radiusSquared)
                    continue;

                // Other levels of the same z-network count too, or stairs would reset the limit.
                if (player.Map != map && !_zLevels.TryGetZLevelOffset(map, player.Map, out _))
                    continue;

                count++;
                break;
            }
        }

        return count;
    }

    private readonly record struct DirectorPlayer(
        EntityUid Uid,
        EntityUid Map,
        Vector2 Position,
        CEMobSpawnCooldownComponent Cooldown);
}
