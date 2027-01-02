using System.Numerics;
using System.Text;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const string CastPrefix = WorldCastMembers.Prefix;

    // The engine keeps the characters and applies each roster (WorldCastMembers); the scene keeps what it drew of them.
    private WorldCastMembers? _castMemberRules;
    private WorldCastMembers CastMembers => _castMemberRules ??= new(JoinCast, LeaveCast, UpdateCastLabel,
        (serial, task, desk) => CastTasks.Set(serial, task, desk is { } at ? ToGraphics(at.X, at.Y, at.Z) : null));
    private readonly Dictionary<int, CastMember> _castMembers = [];

    private void SetCast(string json)
    {
        if (_interior?.Cast is not { } layout) return;
        using var document = JsonDocument.Parse(json);
        var roster = WorldCastRoster.Read(document.RootElement);
        var places = CastPlaces(layout);
        var (serials, seats, host) = CastMembers.Arrange(roster, places, _world.Ground);
        if (serials.Length > 0) _castSkinAsset ??= LoadCastSkinAsync();
        var links = new Dictionary<(int From, int To), string>();
        foreach (var (a, b, title) in roster.Exchanges) links[(serials[a], serials[b])] = title;
        CastLinks.Sync(links);
        _world.Cast.Configure(seats, places.Meetings);
        _world.Cast.Plan(serials, roster.Pairs(), host);
    }

    private static WorldCastPlaces CastPlaces(SceneCastSettings layout) => new(
        Array.ConvertAll(layout.Seats, CastSeat),
        (layout.Meetings ?? []).SelectMany(place => new[] { CastSeat(place.A), CastSeat(place.B) }).ToArray(),
        Array.ConvertAll(layout.Lounge ?? [], CastSeat), layout.Reception is { } reception ? CastSeat(reception) : null);

    private static WorldCastSeat CastSeat(SceneSeat seat) => new(seat.X, seat.Z, seat.Yaw, seat.Slide);

    private int JoinCast(string key)
    {
        AddRemote(key, null);
        return _remotes[key].Serial;
    }

    private void LeaveCast(int serial, string key)
    {
        _castMembers.Remove(serial);
        RemoveRemote(key);
    }

    private void UpdateCastLabel(int serial, WorldCastMember actor)
    {
        if (!_castMembers.TryGetValue(serial, out var member)) _castMembers.Add(serial, member = new CastMember(actor));
        var shown = actor.Label!.Value;
        NameLabels.Set(serial, shown.Title);
        var label = NameLabels.Drawn[serial];
        var portrait = CastPortrait(shown.Badge);
        member.Portrait = portrait is not null;
        if (portrait is not null)
        {
            portrait.Translation = new(-.14f - label.Mesh!.Primitives[0].Positions[1].X, 0, 0);
            label.AddChild(portrait);
        }
    }

    private static Node? CastPortrait(string? data) => WorldCastPortrait.Read(data) is { } jpeg
        ? LabelPlane(new Image { Name = "cast-portrait", MimeType = "image/jpeg", Data = jpeg }, .22f, .22f) : null;

    private void PoseCast(int serial, GraphicsCharacterRig rig, double x, double z, double yaw, double delta)
    {
        if (!_castMembers.TryGetValue(serial, out var member)) return;
        var pose = member.Actor.Pose;
        var (seat, stance) = pose.Advance(x, z, yaw, delta);
        if (seat) rig.SeatCast(pose);
        if (stance) rig.StandCast(WorldCastStance.For(pose.State), pose.Weight);
        PoseCastSkin(member, rig, pose.Slide, pose.Drop);
        if (member.Skin is { } skin)
        {
            member.Sheltered = _room.Shelter.Covers(x, rig.Root.Translation.Y, z);
            skin.UpdateHairWeather(_weather.RainOn(member.Sheltered), delta);
        }
    }

    private string CastStatus()
    {
        var json = new StringBuilder("[");
        foreach (var (key, (serial, node)) in _remotes)
        {
            if (!_castMembers.TryGetValue(serial, out var member)) continue;
            if (json.Length > 1) json.Append(',');
            var p = node.Translation;
            json.Append(FormattableString.Invariant($"{{\"id\":\"{JsonEncodedText.Encode(key[CastPrefix.Length..])}\",\"x\":{p.X},\"z\":{-p.Z},\"yaw\":{-2 * Math.Atan2(node.Rotation.Y, node.Rotation.W)}"));
            json.Append(",\"caption\":\"").Append(JsonEncodedText.Encode(member.Actor.Label?.Caption ?? "")).Append('"')
                .Append(",\"age\":\"").Append(WorldCastAge.Text(CastTasks.Age(serial))).Append('"')
                .Append(",\"atDesk\":").Append(CastTasks.AtDesk(serial) ? "true" : "false")
                .Append(",\"rigged\":").Append(_rigs.ContainsKey(node) ? "true" : "false")
                .Append(",\"seated\":").Append(member.Actor.Pose.Drop > 0 ? "true" : "false")
                .Append(",\"stance\":\"").Append(member.Actor.Pose.Weight >= 1 ? WorldCastStance.For(member.Actor.Pose.State).Name : "").Append('"')
                .Append(",\"portrait\":").Append(member.Portrait ? "true" : "false")
                .Append(",\"skinned\":").Append(member.Skin is not null ? "true" : "false")
                .Append(",\"glasses\":").Append(member.Skin?.Glasses == true ? "true" : "false")
                .Append(",\"styledHair\":").Append(member.Skin?.Haircut is not null ? "true" : "false")
                .Append(",\"hairStyle\":\"").Append(member.Skin?.Haircut).Append('"');
            if (member.Skin?.Appearance is { } appearance)
                json.Append(FormattableString.Invariant($",\"hairPattern\":\"{appearance.HairPattern ?? "straight"}\",\"hairOil\":{appearance.HairOil},\"hairDryness\":{appearance.HairDryness},\"hairWetness\":{member.Skin.HairWetness}"))
                    .Append(FormattableString.Invariant($",\"face\":{{\"jawWidth\":{appearance.Jaw},\"noseWidth\":{appearance.NoseWidth},\"noseProjection\":{appearance.Nose},\"lipFullness\":{appearance.Lips}"))
                    .Append(FormattableString.Invariant($",\"eyeDepth\":{appearance.Eyes},\"browLift\":{appearance.Brows},\"lashLength\":{appearance.Lashes}}}"));
            json.Append(FormattableString.Invariant($",\"hairStrands\":{member.Skin?.StrandCount ?? 0},\"hairMotion\":{member.Skin?.StrandMotion ?? 0}"));
            json.Append('}');
        }
        return json.Append(']').ToString();
    }
}
