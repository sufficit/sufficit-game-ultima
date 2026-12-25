using System.Runtime.Versioning;
using Sufficit.Graphics;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The player's dressed avatar bound to the player's rig: the skin and what poses it every frame (authored poses, arm
/// clearance, fingers, feet, lying fit, garment morphs and scarf). A frame reserves no memory (CharacterSkinBudgetChecks).
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsPlayerAvatar
{
    private static readonly double[] NoAuthoredPose = new double[5];
    private readonly double[] _posture = new double[7];
    private readonly PlayerSession _session;
    private readonly GraphicsCharacterRig _rig;
    private readonly HumanoidBody _body;
    private readonly GraphicsPlayerFeet? _feet;
    private readonly GraphicsPlayerFingers? _fingers;
    private readonly GraphicsPlayerRest? _rest;

    /// <summary>Binds everything while the skin is still in its bind pose.</summary>
    internal GraphicsPlayerAvatar(PlayerSession session, GraphicsCharacterRig rig, GraphicsCastSkin skin, HumanoidBody body)
    {
        (_session, _rig, Skin, _body) = (session, rig, skin, body);
        // The dressed avatar walks with the natural gait, as when the Babylon.js game binds it.
        session.UseNaturalGait();
        _feet = GraphicsPlayerFeet.Bind(session, rig.Root, skin.Visual, rig, body.FloorOffset);
        Poses = new GraphicsPlayerPoses(session, skin);
        _fingers = GraphicsPlayerFingers.Bind(rig.Root, skin.Visual);
        _rest = GraphicsPlayerRest.Bind(rig.Root, skin.Visual);
        Arms = new GraphicsPlayerArmBones(skin.Visual);
    }

    internal GraphicsCastSkin Skin { get; }
    internal GraphicsPlayerPoses Poses { get; }
    internal GraphicsPlayerArmBones Arms { get; }
    internal GraphicsPlayerScarf? Scarf { get; set; }

    /// <summary>
    /// Follows the rig for one frame and returns the engine's placement (PlayerSkinPlacement). support is the standing
    /// height and rootY the rendered one, foot gap included; actionProgress is 0 to 1, or -1 without an action.
    /// </summary>
    internal double[] Pose(PlayerSimulation sim, double support, double rootY, double wind, double actionProgress, double delta)
    {
        // The engine places the avatar for the posture (PlayerSkinPlacement): [elevation, crouch, prone, sit, tuck,
        // crawl, fall yaw] in, offsets, the foot-alignment flag and the lying pitch and yaw out.
        // The hips hang from the standing height, foot gap included, as in the Babylon.js game: measured from the bare
        // floor they sat 3 cm low and the knees stayed bent.
        var posture = _posture;
        for (var i = 0; i < posture.Length; i++) posture[i] = sim.Posture[i < 4 ? i + 1 : i + 2];
        var cloth = _session.AdvanceOutfit(sim.VelocityX, sim.VelocityZ, wind, sim.Yaw, _rig.Phase, delta, 0);
        // Authored poses (dance, gestures, actions) advance with the player's action, if one is playing.
        Poses.Advance(delta, actionProgress);
        var posing = Poses.Weight > 0 || Poses.LegWeight > 0;
        var placed = _session.PlaceSkin(posture, support, rootY, _body.FloorOffset, _body.Height / 1.6803, _body.Height,
            posing ? Poses.Placement() : NoAuthoredPose, cloth);
        // The skeleton is retargeted upright (last frame's lying pitch would otherwise be cancelled joint by joint),
        // at the gait's sway and the authored pelvis travel; a low posture tilts the whole body afterwards.
        Skin.Place(0, 0, 0, 0, 0);
        _rest?.Reset();
        Skin.Update(default, placed[2], (float)(_body.FloorOffset - placed[1]), (float)(_rig.SkinSway + placed[0]), posing ? Poses.Posing : null);
        // Authored poses can swing an arm through the torso; the engine corrects it.
        if (Poses.Weight > 0) GraphicsPlayerArms.Clear(Skin);
        _fingers?.Curl(_rig.FingerAngles);
        // The feet follow the rig's foot targets on the floor the player stands on, unless the posture lays the body down.
        if (placed[3] > 0) _feet?.Align(rootY, support + posture[0] - posture[1], _rig.Weight, delta, sim.Yaw);
        // A clip that poses the legs does so after the ground solve, parents first.
        if (Poses.LegWeight > 0)
            foreach (var bone in GraphicsPlayerPoses.LegBones) Skin.Turn(bone, Poses.PosingLeg);
        if (placed[4] > 0)
        {
            Skin.Place(_rig.SkinSway + placed[0], placed[6], placed[2], placed[5], placed[7]);
            // Lying on the back, the engine fits the spine, head and hands to the floor.
            _rest?.Apply(placed[8], support - PlayerSimulation.StandGap + posture[0], placed[7], sim.Yaw);
        }
        Skin.Fabric(placed);
        Scarf?.Update(support, rootY, cloth[0]);
        return placed;
    }
}
