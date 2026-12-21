using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Systems.Chat;
using Content.Shared._CE.CinematicCamera;
using Robust.Client.UserInterface;
using Robust.Shared.Player;

namespace Content.Client._CE.CinematicCamera;

/// <summary>
/// While the local player controls a <see cref="CECinematicCameraComponent"/> entity, hides the base HUD
/// (everything on the active screen except the game viewport and the speech bubble layer).
/// Windows live in a separate root and stay untouched.
/// </summary>
public sealed partial class CECinematicCameraSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _ui = default!;

    private bool _active;
    private UIScreen? _hiddenScreen;
    private readonly List<(Control Control, bool Visible)> _hidden = new();

    [SubscribeLocalEvent]
    private void OnPlayerAttached(Entity<CECinematicCameraComponent> ent, ref LocalPlayerAttachedEvent args)
    {
        _active = true;
    }

    [SubscribeLocalEvent]
    private void OnPlayerDetached(Entity<CECinematicCameraComponent> ent, ref LocalPlayerDetachedEvent args)
    {
        _active = false;
        Restore();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (!_active)
            return;

        var screen = _ui.ActiveScreen;

        // The screen can be loaded after we attached, or swapped while attached: collect again for the new one.
        if (screen != _hiddenScreen)
        {
            Restore();
            if (screen != null)
                Collect(screen);
        }

        // Some widgets toggle their own visibility, keep them hidden.
        foreach (var (control, _) in _hidden)
        {
            control.Visible = false;
        }
    }

    public override void Shutdown()
    {
        base.Shutdown();

        Restore();
    }

    private void Collect(UIScreen screen)
    {
        _hiddenScreen = screen;

        var viewport = screen.GetWidget<MainViewport>();
        if (viewport == null)
            return;

        var bubbleRoot = _ui.GetUIController<ChatUIController>().SpeechBubbleRoot;

        // Walk from the viewport up to the screen and hide every sibling that is not on the path.
        Control node = viewport;
        while (node != screen && node.Parent != null)
        {
            foreach (var sibling in node.Parent.Children)
            {
                if (sibling == node || sibling == bubbleRoot)
                    continue;

                _hidden.Add((sibling, sibling.Visible));
            }

            node = node.Parent;
        }
    }

    private void Restore()
    {
        foreach (var (control, visible) in _hidden)
        {
            control.Visible = visible;
        }

        _hidden.Clear();
        _hiddenScreen = null;
    }
}
