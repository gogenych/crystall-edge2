using Robust.Shared.GameStates;

namespace Content.Shared._CE.CinematicCamera;

/// <summary>
/// Marks an entity as a cinematic camera. While the local player controls it, the client hides the base HUD
/// and keeps only the in-world interface (speech bubbles, popups).
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CECinematicCameraComponent : Component;
