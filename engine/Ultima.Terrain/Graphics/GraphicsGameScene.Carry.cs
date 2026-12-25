using System.Globalization;
using System.Numerics;
using System.Text.Encodings.Web;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Lifting, carrying and putting down one garden object, the port of game-carry.js: the engine (WorldCarry, PlayerCarry)
    // decides effort, pose, place and footing, the hands of the drawn body hold the object, and the server shares where it was put.
    private Held? _held;

    /// <summary>The resource id in the player's hands, or null, for the measurement probe.</summary>
    internal string? HeldId => _held is { Attached: true } held ? held.Item.Id : null;

    // The copy left its place: it blocks nobody until it is put down.
    private bool Holds(GraphicsScatterSet set, int index) => _held is { Attached: true } held && held.Item.Set == set && held.Item.Index == index;

    private void Notice(string text) => _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(text)}\"}}");

    /// <summary>The carry key or button: lifts the object in front of the player, or puts the held one down.</summary>
    internal void ToggleCarry() => ToggleCarry(null);

    // A click outside the build tools lifts the object under the pointer.
    private void PointCarry(Ray ray)
    {
        if (_held is { Drag: not null } dragged && !_sim.Frozen)
        {
            AimDrag(dragged, ray);
            return;
        }
        if (_held is not null) return;
        var target = PickGarden(ray);
        if (target is { } hit && hit.Instance >= 0 && ScatterOf(hit.Node) is { } set && Carriable(set)) ToggleCarry(hit);
    }

    private void ToggleCarry(RayHit? pointer)
    {
        if (_sim.Frozen || _interior is not null || _action is not null || _world.BuildTool.Mode != "off" ||
            _player is null || !_rigs.TryGetValue(_player, out var rig) || !rig.CanCarry) return;
        if (_held is { Drag: not null })
        {
            ReleaseDrag();
            return;
        }
        if (!_playerSession.CanHandleCarry)
        {
            Notice("Apoie os pés no chão para manusear o objeto.");
            return;
        }
        if (_held is not null)
        {
            DropCarry();
            return;
        }
        if (SelectCarry(pointer) is not { } choice)
        {
            Notice("Aproxime-se e vire para um objeto que possa carregar.");
            return;
        }
        var (item, point) = choice;
        // A plant already out of the ground is lifted like any loose object.
        var kind = item.Set.IsMoved(item.Index) ? 1 : item.Kind;
        var grip = WorldCarry.GripRadius(item.Kind, item.Reach, Math.Min(item.HalfX, item.HalfZ));
        var effort = _playerSession.BeginCarry(kind, item.Mass, grip, 2 * Math.Max(item.HalfX, item.HalfZ), item.Height);
        var label = WorldResourceLabels.Label(item.Set.Asset);
        var weight = item.Mass.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + " kg";
        if (effort < 0)
        {
            if (kind == 1 && item.Set.Shape is not null)
            {
                if (!BrowserExports.CanReachGardenContact(_sim.X - point.X, _sim.Z + point.Z))
                {
                    Notice("Aproxime-se do ponto de apoio para mover o objeto.");
                    return;
                }
                if (BeginDrag(item, point, pointer is not null))
                {
                    Notice($"{label} · ≈ {weight}. Avance para empurrar, recue para puxar ou ande de lado para mudar o apoio. Aperte o mesmo botão para soltar.");
                    return;
                }
            }
            Notice($"{label} pesa cerca de {weight} e está pesado demais para levantar.");
            return;
        }
        _held = new(item);
        Notice($"{(kind == 2 ? "Arrancando" : "Pegando")} {label} · ≈ {weight} · esforço {Math.Round(effort * 100)}%");
    }

    // After the gait and the posture of this frame: the arms reach for the object. The palms are last frame's.
    private void PoseCarry(GraphicsCharacterRig rig, double delta)
    {
        if (_held is not { } held) return;
        if (!held.Item.Set.IsShown(held.Item.Index))
        {
            EndCarry();
            return;
        }
        if (held.Drag is { } dragged)
        {
            rig.Carry(dragged.Pose, held.Carry.Closure);
            return;
        }
        if (held.Carry.Advance(_playerSession.Carry, delta)) CloseHands(rig, held.Carry);
        rig.Carry(held.Carry.Pose, held.Carry.Closure);
        if (held.Carry.Ready) TakeCopy(held);
    }

    private void TakeCopy(Held held)
    {
        var (set, index) = (held.Item.Set, held.Item.Index);
        (held.From, held.FromRotation) = (set.Current.Translation(index), set.Current.Rotation(index));
        held.WasMoved = set.IsMoved(index);
        held.Uprooted = held.Item.Root is not null && !held.WasMoved;
        held.Carry.Take(held.From.X, held.From.Y, -held.From.Z, -2 * Math.Atan2(held.FromRotation.Y, held.FromRotation.W));
        if (held.Uprooted) Uproot(held.Item, held.From);
        _obstaclesDirty = true;
    }

    // Turn each shoulder until its palm rests on the object instead of hanging beside it.
    private void CloseHands(GraphicsCharacterRig rig, PlayerCarry carry)
    {
        Vector3 left = ShoulderOf(rig, 0), right = ShoulderOf(rig, 1);
        var shoulderHalf = double.Hypot(right.X - left.X, right.Z - left.Z) / 2;
        for (var side = 0; side < 2; side++)
        {
            var arm = PalmOf(rig, side) - (side == 0 ? left : right);
            carry.Close(side, arm.X, -arm.Z, _sim.Yaw, shoulderHalf);
        }
    }

    // The drawn body's hand when it has one, the rig's own otherwise.
    private Vector3 PalmOf(GraphicsCharacterRig rig, int side)
    {
        var suffix = side == 0 ? "_l" : "_r";
        if (_playerSkin?.Visual.Find("hand" + suffix) is { } hand && _playerSkin.Visual.Find("middle_01" + suffix) is { } knuckle)
            return (hand.WorldMatrix.Translation + knuckle.WorldMatrix.Translation) / 2;
        return rig.Palm(side);
    }

    private Vector3 ShoulderOf(GraphicsCharacterRig rig, int side) =>
        (_playerSkin?.Visual.Find(side == 0 ? "upperarm_l" : "upperarm_r") ?? rig.Shoulder(side)).WorldMatrix.Translation;

    // After the drawn body took its pose: the object sits between the palms.
    private void HoldCarry()
    {
        if (_held is not { Attached: true } held || _player is null || !_rigs.TryGetValue(_player, out var rig)) return;
        if (held.Drag is not null)
        {
            RestPalms(rig, held);
            return;
        }
        var (item, carry) = (held.Item, held.Carry);
        var palms = (PalmOf(rig, 0) + PalmOf(rig, 1)) / 2;
        carry.Hold(palms.X, palms.Y, -palms.Z, _sim.Yaw);
        item.Set.Place(item.Index, ToGraphics(carry.X, carry.Y, carry.Z), Turned(carry.Yaw), true);
        FollowRootBall(item);
    }

    private static Quaternion Turned(double yaw) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw);

    private void DropCarry()
    {
        if (_held is not { Carry: { Settled: true } carry } held) return;
        var item = held.Item;
        var site = WorldCarry.DropSite(_sim.X, _sim.Z, _sim.Yaw, item.HalfX, item.HalfZ);
        var solids = SolidBounds(site[0], site[1], site[3], site[4]);
        if (!PlayerSession.PutDown(carry, _world.Ground, site, PlayerHeightOnGround, _packet.Body.KneeHeight, solids))
        {
            Notice("Não há espaço para colocar o objeto aqui.");
            return;
        }
        var place = (Translation: ToGraphics(carry.X, carry.Y, carry.Z), Rotation: Turned(carry.Yaw));
        _relocations[item.Id] = place;
        item.Set.Place(item.Index, place.Translation, place.Rotation, true);
        FollowRootBall(item);
        EndCarry();
        CutScenery();
        ShareRelocation(item, carry.X, carry.Y, carry.Z, carry.Yaw);
        Notice("Objeto colocado no chão.");
    }

    private void ShareRelocation(CarryItem item, double x, double y, double z, double yaw)
    {
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var hollow = _hollows.TryGetValue(item.Id, out var bare)
            ? $",\"hollow\":{{\"x\":{N(bare.X)},\"y\":{N(bare.Y)},\"z\":{N(bare.Z)},\"r\":{N(bare.Radius)}}}" : "";
        var (id, asset) = (JavaScriptEncoder.Default.Encode(item.Id), JavaScriptEncoder.Default.Encode(item.Set.Asset));
        _events.Enqueue($"{{\"worldOp\":{{\"action\":\"relocate\",\"id\":\"{id}\",\"asset\":\"{asset}\"," +
            $"\"x\":{N(x)},\"y\":{N(y)},\"z\":{N(z)},\"rot\":{N(yaw)}{hollow}}}}}");
    }

    // The player is moved elsewhere: the object goes back where it was lifted, a plant into the ground again.
    private void InterruptCarry()
    {
        if (_held is not { } held) return;
        if (held.Drag is not null)
        {
            ReleaseDrag();
            return;
        }
        if (held.Attached)
        {
            if (held.Uprooted) Replant(held.Item.Id);
            held.Item.Set.Place(held.Item.Index, held.From, held.FromRotation, held.WasMoved);
            FollowRootBall(held.Item);
        }
        EndCarry();
        CutScenery();
    }

    private void EndCarry()
    {
        _held = null;
        _obstaclesDirty = true;
        _playerSession.EndCarry();
    }
}
