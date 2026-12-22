using Robust.Client.Graphics;

namespace Content.Client._CE.ZLevels.Lighting;

/// <summary>
/// Registers <see cref="CEZLevelLightOverlay"/>, which carries light from upper z-levels down through floor openings.
/// </summary>
public sealed partial class CEZLevelLightSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay.AddOverlay(new CEZLevelLightOverlay(EntityManager));
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlay.RemoveOverlay<CEZLevelLightOverlay>();
    }
}
