using Ultima.Models.Core;

namespace Ultima.Terrain;

// Everything one player carries from step to step: the body, the movement, the feet, the posture and the characters
// around it. Two players can exist side by side, each in its own session. The jump's small variation is drawn from
// random: a seeded one makes a recorded input repeat exactly, and without one every session varies on its own.
internal sealed partial class PlayerSession(Random? random = null)
{
    internal static readonly HumanoidBody DefaultBody = Humanoid.ResolveBody(null);

    internal HumanoidBody Body { get; private set; } = DefaultBody;
    internal PlayerCharacterSpace Characters { get; private set; } = new();
    internal PlayerMovement Movement { get; private set; } = new(0, 0, 0);
    internal PlayerRemoteAvatars? RemoteAvatars { get; private set; }
    internal PlayerFootContacts Feet { get; private set; } = new();
    internal PlayerPosture Posture { get; private set; } = new(random);
    internal PlayerLedgeStance Ledge { get; private set; } = new();
    internal PlayerOutfit Outfit { get; private set; } = new();
    internal PlayerSwingEase SwingEase { get; } = new();
    internal PlayerSkinHeight SkinHeight { get; } = new();
    internal PlayerArmSwing LeftArmSwing { get; } = new();
    internal PlayerArmSwing RightArmSwing { get; } = new();
    internal PlayerAuthoredLayers AuthoredLayers { get; } = new();
    internal PlayerBalance Balance { get; } = new();
    internal PlayerLimbPendulums LimbPendulums { get; } = new();
    internal PlayerStepSurfaces StepSurfaces { get; } = new();
    internal PlayerInput Input { get; } = new();
    internal PlayerGamepadButtons PadButtons { get; } = new();
    internal PlayerCamera Camera { get; } = new();
    internal PlayerCameraObstacles CameraObstacles { get; } = new();
    internal WorldCarry Carry { get; } = new();
    internal WorldDragSession Drag { get; } = new();
    internal PlayerActionRun Action { get; } = new();

    internal double AnkleOffset => Body.AnkleHeight + HumanoidBody.SoleClearance;

    // The physics state and the renderer packet share this body. The skin bind and the step surfaces stay.
    internal void Configure(HumanoidBody body, TerrainSurface surface)
    {
        Body = body;
        Characters = new();
        Movement = new(body.Height, body.KneeHeight, body.FloorOffset, Characters, body.ColliderRadius);
        RemoteAvatars = new(surface, DefaultBody.FloorOffset, DefaultBody.HipHeight, DefaultBody.FemurLength,
            DefaultBody.AnkleHeight + HumanoidBody.SoleClearance, DefaultBody.LegSpacing, DefaultBody.ShoeOffset, Characters);
        Feet = new(body.LegLength / DefaultBody.LegLength, body.Build * body.Height / DefaultBody.Height);
        ResetSkin();
    }

    internal void ResetPosture(double jumpLoadScale)
    {
        Posture = new(random) { JumpLoadScale = jumpLoadScale };
        AuthoredLayers.Reset();
        ResetOutfit();
        Ledge = new();
        Balance.ResetDynamics();
        LimbPendulums.Reset();
        Movement.SpeedScale = 1;
        Movement.ResetAirborne();
        Array.Clear(_postureFrame);
    }

    internal void ResetFootContacts()
    {
        Feet.Reset();
        SwingEase.Reset();
        ResetSkin();
        Movement.ResetRecovery();
    }

    internal void ResetOutfit() => Outfit = new();

    private void ResetSkin()
    {
        SkinHeight.Reset();
        LeftArmSwing.Reset();
        RightArmSwing.Reset();
    }
}
