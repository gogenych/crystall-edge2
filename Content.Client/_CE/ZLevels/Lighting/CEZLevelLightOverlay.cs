using System.Numerics;
using Content.Client.Light;
using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared._CE.ZLevels.Core.EntitySystems;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._CE.ZLevels.Lighting;

/// <summary>
/// Pours the light of the z-level above down through its floor openings.
/// </summary>
public sealed partial class CEZLevelLightOverlay : Overlay
{
    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private ITileDefinitionManager _tileDef = default!;

    private readonly CESharedZLevelsSystem _zLevels;
    private readonly SharedMapSystem _map;
    private readonly SharedTransformSystem _xform;
    private readonly EntityQuery<CEZMapComponent> _zMapQuery;
    private readonly EntityQuery<MapComponent> _mapQuery;

    private static readonly ProtoId<ShaderPrototype> AdditiveShader = "CEZLightAdditive";
    private static readonly ProtoId<ShaderPrototype> CopyShader = "CEZLightCopy";

    /// <summary>
    /// Render target sizes are rounded up to this many pixels, so walking around does not recreate them.
    /// </summary>
    private const int SizeStep = 64;

    private const int MaxProbeSize = 2048;

    /// <summary>
    /// Above 1 boosts the light below past the source, for tuning only.
    /// </summary>
    private const float MaxTransmission = 4f;

    /// <summary>
    /// Upper bound on opening tiles drawn per level; anything past it is skipped.
    /// </summary>
    private const int MaxOpeningTiles = 4096;

    /// <summary>
    /// Extra metres around the view searched for openings: covers the light target skirting and the per-level eye offset.
    /// </summary>
    private const float ViewMargin = 2f;

    /// <summary>
    /// A copy older than this is from a level that was not drawn recently and is not used.
    /// </summary>
    private static readonly TimeSpan CaptureMaxAge = TimeSpan.FromSeconds(0.25);

    /// <summary>
    /// Copies unused for this long are freed.
    /// </summary>
    private static readonly TimeSpan CaptureDisposeAge = TimeSpan.FromSeconds(10);

    private readonly ShaderInstance _additive;
    private readonly ShaderInstance _copy;
    private readonly CEZLevelOpeningCache _openings = new();
    private readonly List<Probe> _probes = new();
    private readonly List<List<Box2>> _openingPool = new();
    private readonly Dictionary<(long Viewport, EntityUid Map), Capture> _captures = new();
    private readonly List<(long Viewport, EntityUid Map)> _staleCaptures = new();

    /// <summary>
    /// Light of each upper map for the levels about to be drawn, keyed by the upper map.
    /// </summary>
    private readonly Dictionary<EntityUid, LightSource> _active = new();

    /// <summary>
    /// Levels whose light target gets copied while they are drawn this frame.
    /// </summary>
    private readonly HashSet<(long Viewport, EntityUid Map)> _wanted = new();

    private List<Entity<MapGridComponent>> _grids = new();
    private readonly CEZLevelLightProbeEye _captureEye = new() { Zoom = Vector2.One };

    public override OverlaySpace Space => OverlaySpace.BeforeLighting | OverlaySpace.WorldSpaceBelowWorld;

    public CEZLevelLightOverlay(IEntityManager entity)
    {
        IoCManager.InjectDependencies(this);

        _zLevels = entity.System<CESharedZLevelsSystem>();
        _map = entity.System<SharedMapSystem>();
        _xform = entity.System<SharedTransformSystem>();
        _zMapQuery = entity.GetEntityQuery<CEZMapComponent>();
        _mapQuery = entity.GetEntityQuery<MapComponent>();

        _additive = _proto.Index(AdditiveShader).InstanceUnique();
        _copy = _proto.Index(CopyShader).Instance();

        // After AfterLightTargetOverlay has cleared and filled the light target, before the engine adds point lights.
        ZIndex = AfterLightTargetOverlay.ContentZIndex + 1;
    }

    /// <summary>
    /// Collects the light sources for one frame of a z-level viewport, rendering probes where no copy can exist.
    /// </summary>
    /// <param name="mainViewport">The viewport the levels are about to be rendered into.</param>
    /// <param name="mainEye">The eye of the player's own level.</param>
    /// <param name="playerMap">The map at depth 0.</param>
    /// <param name="lowestDepth">Lowest depth that will be rendered.</param>
    /// <param name="highestDepth">Highest depth that will be rendered.</param>
    public void PrepareProbes(IClydeViewport mainViewport, IEye mainEye, EntityUid playerMap, int lowestDepth, int highestDepth)
    {
        _active.Clear();
        _wanted.Clear();
        PruneCaptures();

        if (!mainEye.DrawLight || !_cfg.GetCVar(CCVars.CEZLevelsLightEnabled))
            return;

        var maxLevels = Math.Max(0, _cfg.GetCVar(CCVars.CEZLevelsLightMaxLevels));
        var resolution = Math.Max(1, _cfg.GetCVar(CCVars.CEZLevelsLightProbeResolution));
        var levelSpan = highestDepth - lowestDepth + 1;
        var region = GetViewAabb(mainViewport, mainEye)
            .Enlarged(ViewMargin + CESharedZLevelsSystem.ZLevelOffset * levelSpan);

        var probesUsed = 0;
        var openingsUsed = 0;

        // TEMP profiling: remove before merge.
        var report = _debugTimer.Elapsed.TotalSeconds > 2;
        var reportText = report ? $"[zlight] levels {lowestDepth}..{highestDepth}, region {region.Size}" : null;

        // Top-down: a probe picks up the light of the probe above it through this same overlay.
        for (var depth = highestDepth + maxLevels; depth > lowestDepth; depth--)
        {
            if (!TryGetMapAtDepth(playerMap, depth, out var mapUid, out var mapId))
                continue;

            var start = _debugTimer.Elapsed.TotalMilliseconds;

            if (depth > highestDepth)
            {
                // Not drawn this frame, so there is nothing to copy: render it.
                var rendered = TryRenderProbe(probesUsed, mapUid, mapId, region, resolution);
                var probe = _probes[probesUsed];

                if (report)
                {
                    var ms = _debugTimer.Elapsed.TotalMilliseconds - start;
                    reportText += rendered
                        ? $" | depth {depth}: probe {probe.Viewport!.Size} px, {probe.Openings.Count} openings, {ms:F2} ms"
                        : $" | depth {depth}: no openings ({ms:F2} ms)";
                }

                if (rendered)
                    probesUsed++;

                continue;
            }

            // Drawn this frame: use the copy from the previous frame, and copy it again while it is drawn.
            var openings = GetOpeningList(openingsUsed);
            if (!TryFindOpenings(mapId, region, openings, out _))
            {
                if (report)
                    reportText += $" | depth {depth}: no openings";

                continue;
            }

            openingsUsed++;

            var key = (mainViewport.Id, mapUid);
            _wanted.Add(key);

            var fresh = _captures.TryGetValue(key, out var capture) && capture.Target != null &&
                        _timing.RealTime - capture.Time <= CaptureMaxAge;

            if (fresh)
                _active[mapUid] = new LightSource(capture!.Target!.Texture, capture.Bounds, openings);

            if (report)
                reportText += $" | depth {depth}: copy {(fresh ? capture!.Target!.Size.ToString() : "pending")}, {openings.Count} openings";
        }

        if (report)
        {
            Logger.GetSawmill("ce.zlight").Info(reportText!);
            _debugTimer.Restart();
        }
    }

    private readonly System.Diagnostics.Stopwatch _debugTimer = System.Diagnostics.Stopwatch.StartNew();

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (args.MapId == MapId.Nullspace || args.Viewport.Eye is not { DrawLight: true })
            return false;

        return args.Space switch
        {
            OverlaySpace.BeforeLighting => _active.Count > 0 && _zMapQuery.HasComp(args.MapUid),
            OverlaySpace.WorldSpaceBelowWorld => _wanted.Contains((args.Viewport.Id, args.MapUid)) &&
                                                 args.Viewport.Eye is not CEZLevelLightProbeEye,
            _ => false,
        };
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        switch (args.Space)
        {
            case OverlaySpace.BeforeLighting:
                PourFromAbove(args);
                break;
            case OverlaySpace.WorldSpaceBelowWorld:
                CaptureLight(args);
                break;
        }
    }

    /// <summary>
    /// Adds the light of the level above into this level's light target, on the tiles open in the floor above.
    /// </summary>
    private void PourFromAbove(in OverlayDrawArgs args)
    {
        if (args.Viewport.Eye is not { } eye)
            return;

        if (!_zLevels.TryMapOffset(args.MapUid, 1, out var above) || !_active.TryGetValue(above.Owner, out var source))
            return;

        var viewport = args.Viewport;
        var texture = source.Texture;
        var textureSize = (Vector2) texture.Size;
        var bounds = source.Bounds;
        var view = args.WorldAABB;
        var transmission = Math.Clamp(_cfg.GetCVar(CCVars.CEZLevelsLightTransmission), 0f, MaxTransmission);

        // Same light-target scaling as AfterLightTargetOverlay.
        var lightScale = viewport.LightRenderTarget.Size / (Vector2) viewport.Size;
        var scale = viewport.RenderScale / (Vector2.One / lightScale);
        var worldHandle = args.WorldHandle;

        worldHandle.RenderInRenderTarget(viewport.LightRenderTarget,
            () =>
            {
                worldHandle.SetTransform(viewport.LightRenderTarget.GetWorldToLocalMatrix(eye, scale));
                _additive.SetParameter("transmission", transmission);
                worldHandle.UseShader(_additive);

                foreach (var opening in source.Openings)
                {
                    if (!opening.Intersects(view))
                        continue;

                    var quad = opening.Intersect(bounds);
                    if (!HasArea(quad))
                        continue;

                    // Render target texels: origin top-left, world Y up.
                    var region = new UIBox2(
                        (quad.Left - bounds.Left) / bounds.Width * textureSize.X,
                        (bounds.Top - quad.Top) / bounds.Height * textureSize.Y,
                        (quad.Right - bounds.Left) / bounds.Width * textureSize.X,
                        (bounds.Top - quad.Bottom) / bounds.Height * textureSize.Y);

                    worldHandle.DrawTextureRectRegion(texture, quad, subRegion: region);
                }

                worldHandle.UseShader(null);
            },
            null);

        worldHandle.SetTransform(Matrix3x2.Identity);
    }

    /// <summary>
    /// Copies the finished light target of this level into a world-aligned texture for the level below.
    /// </summary>
    private void CaptureLight(in OverlayDrawArgs args)
    {
        var viewport = args.Viewport;
        var light = viewport.LightRenderTarget;
        var worldBounds = args.WorldBounds;

        // The light target spans the unrotated view box; keep its texel density.
        var pixelsPerMeter = light.Size.X / worldBounds.Box.Width;
        var aabb = args.WorldAABB;
        var size = new Vector2i(
            RoundUp((int) MathF.Ceiling(aabb.Width * pixelsPerMeter)),
            RoundUp((int) MathF.Ceiling(aabb.Height * pixelsPerMeter)));

        var key = (viewport.Id, args.MapUid);
        if (!_captures.TryGetValue(key, out var capture))
        {
            capture = new Capture();
            _captures[key] = capture;
        }

        if (capture.Target is not { } target || target.Size != size)
        {
            capture.Target?.Dispose();
            target = _clyde.CreateRenderTarget(size,
                new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb),
                new TextureSampleParameters { Filter = true },
                name: "ce-zlevel-light-copy");
            capture.Target = target;
        }

        capture.Bounds = Box2.CenteredAround(aabb.Center, (Vector2) size / pixelsPerMeter);
        capture.Time = _timing.RealTime;

        _captureEye.Position = new MapCoordinates(aabb.Center, args.MapId);
        var scale = new Vector2(pixelsPerMeter / EyeManager.PixelsPerMeter);
        var worldHandle = args.WorldHandle;

        worldHandle.RenderInRenderTarget(target,
            () =>
            {
                worldHandle.SetTransform(target.GetWorldToLocalMatrix(_captureEye, scale));
                worldHandle.UseShader(_copy);
                worldHandle.DrawTextureRectRegion(light.Texture, worldBounds);
                worldHandle.UseShader(null);
            },
            Color.Black);

        worldHandle.SetTransform(Matrix3x2.Identity);
    }

    private bool TryFindOpenings(MapId mapId, Box2 region, List<Box2> openings, out Box2 combined)
    {
        openings.Clear();

        return _openings.TryFindOpeningBounds(
            mapId,
            region,
            openings,
            out combined,
            MaxOpeningTiles,
            exactOpeningBounds: true,
            _grids,
            _map,
            _xform,
            _tileDef);
    }

    private bool TryRenderProbe(int index, EntityUid mapUid, MapId mapId, Box2 region, int resolution)
    {
        var probe = GetProbe(index);

        if (!TryFindOpenings(mapId, region, probe.Openings, out var combined))
            return false;

        var area = combined.Intersect(region);
        if (!HasArea(area))
            return false;

        // Shrink the resolution rather than the area when a huge opening is in view.
        var pixelsPerMeter = MathF.Min(resolution, MaxProbeSize / MathF.Max(area.Width, area.Height));
        var size = new Vector2i(
            RoundUp((int) MathF.Ceiling(area.Width * pixelsPerMeter)),
            RoundUp((int) MathF.Ceiling(area.Height * pixelsPerMeter)));

        var viewport = EnsureViewport(probe, size);

        probe.Eye.Position = new MapCoordinates(area.Center, mapId);
        probe.Eye.Zoom = new Vector2(EyeManager.PixelsPerMeter / pixelsPerMeter);
        viewport.Eye = probe.Eye;

        // The viewport may be larger than requested, so take its real size.
        var bounds = Box2.CenteredAround(area.Center, (Vector2) viewport.Size / pixelsPerMeter);

        viewport.Render();

        _active[mapUid] = new LightSource(viewport.LightRenderTarget.Texture, bounds, probe.Openings);
        return true;
    }

    private IClydeViewport EnsureViewport(Probe probe, Vector2i size)
    {
        if (probe.Viewport is { } existing)
        {
            var current = existing.Size;
            var fits = current.X >= size.X && current.Y >= size.Y;
            var wasteful = current.X * current.Y > size.X * size.Y * 4;

            if (fits && !wasteful)
                return existing;

            existing.Dispose();
        }

        probe.Viewport = _clyde.CreateViewport(size,
            new TextureSampleParameters { Filter = true },
            name: "ce-zlevel-light-probe");

        return probe.Viewport;
    }

    private Probe GetProbe(int index)
    {
        while (_probes.Count <= index)
        {
            _probes.Add(new Probe());
        }

        return _probes[index];
    }

    private List<Box2> GetOpeningList(int index)
    {
        while (_openingPool.Count <= index)
        {
            _openingPool.Add(new List<Box2>());
        }

        return _openingPool[index];
    }

    private void PruneCaptures()
    {
        var now = _timing.RealTime;
        _staleCaptures.Clear();

        foreach (var (key, capture) in _captures)
        {
            if (now - capture.Time > CaptureDisposeAge)
                _staleCaptures.Add(key);
        }

        foreach (var key in _staleCaptures)
        {
            _captures[key].Target?.Dispose();
            _captures.Remove(key);
        }
    }

    private bool TryGetMapAtDepth(EntityUid playerMap, int depth, out EntityUid mapUid, out MapId mapId)
    {
        mapUid = default;
        mapId = MapId.Nullspace;

        if (depth == 0)
        {
            if (!_mapQuery.TryComp(playerMap, out var playerMapComp))
                return false;

            mapUid = playerMap;
            mapId = playerMapComp.MapId;
            return true;
        }

        if (!_zLevels.TryMapOffset(playerMap, depth, out var map, out var mapComp))
            return false;

        mapUid = map.Owner;
        mapId = mapComp.MapId;
        return true;
    }

    private static Box2 GetViewAabb(IClydeViewport viewport, IEye eye)
    {
        var center = eye.Position.Position + eye.Offset;
        var size = (Vector2) viewport.Size / viewport.RenderScale / EyeManager.PixelsPerMeter * eye.Zoom;
        return new Box2Rotated(Box2.CenteredAround(center, size), -eye.Rotation, center).CalcBoundingBox();
    }

    private static bool HasArea(Box2 box)
    {
        return box.Width > 0.001f && box.Height > 0.001f;
    }

    private static int RoundUp(int value)
    {
        var rounded = (value + SizeStep - 1) / SizeStep * SizeStep;
        return Math.Clamp(rounded, SizeStep, MaxProbeSize);
    }

    protected override void DisposeBehavior()
    {
        foreach (var probe in _probes)
        {
            probe.Viewport?.Dispose();
        }

        foreach (var capture in _captures.Values)
        {
            capture.Target?.Dispose();
        }

        _probes.Clear();
        _captures.Clear();
        _active.Clear();
        _wanted.Clear();

        base.DisposeBehavior();
    }

    private readonly record struct LightSource(Texture Texture, Box2 Bounds, List<Box2> Openings);

    private sealed class Probe
    {
        public IClydeViewport? Viewport;
        public readonly CEZLevelLightProbeEye Eye = new() { DrawFov = false, DrawLight = true };
        public readonly List<Box2> Openings = new();
    }

    private sealed class Capture
    {
        public IRenderTexture? Target;
        public Box2 Bounds;
        public TimeSpan Time;
    }
}

/// <summary>
/// Eye of a light probe viewport. Overlays that only decorate the picture can skip it.
/// </summary>
public sealed class CEZLevelLightProbeEye : Robust.Shared.Graphics.Eye;
