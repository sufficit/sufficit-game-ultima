using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const string CastPrefix = "cast:";
    private const int MaxCastMembers = 48;
    private readonly Dictionary<int, CastMember> _castMembers = [];

    private void SetCast(string json)
    {
        if (_interior?.Cast is not { } layout) return;
        using var document = JsonDocument.Parse(json);
        var snapshot = document.RootElement;
        var roster = new List<JsonElement>();
        var indices = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in CastArray(snapshot, "characters"))
        {
            if (roster.Count == MaxCastMembers) break;
            if (entry.ValueKind != JsonValueKind.Object || Text(entry, "id") is not { Length: > 0 and <= 128 } id ||
                !indices.TryAdd(id, roster.Count)) continue;
            roster.Add(entry);
        }
        foreach (var key in _remotes.Keys.Where(key => key.StartsWith(CastPrefix, StringComparison.Ordinal) &&
                     !indices.ContainsKey(key[CastPrefix.Length..])).ToArray())
        {
            if (_castMembers.Remove(_remotes[key].Serial, out var gone)) RemoveCastTask(gone);
            RemoveRemote(key);
        }

        var host = layout.Reception is null ? -1 : roster.FindIndex(entry => Text(entry, "station") == "reception");
        var lounge = 0;
        var allAssigned = true;
        var serials = new int[roster.Count];
        var homes = new double[roster.Count * 3];
        for (var i = 0; i < roster.Count; i++)
        {
            var entry = roster[i];
            var key = CastPrefix + Text(entry, "id");
            var name = CastText(entry, "name", 28);
            AddRemote(key, null);
            var (serial, node) = _remotes[key];
            serials[i] = serial;
            if (!_castMembers.TryGetValue(serial, out var member)) _castMembers.Add(serial, member = new CastMember());
            var spot = CastIndex(entry, "spot");
            allAssigned &= spot >= 0;
            var seat = CastHome(layout, entry, i, host, spot, ref lounge);
            member.Seat = seat.Slide == 0 ? null : seat;
            // Whoever receives, visits or meets is with someone; the state shows in the body only in its own place.
            var alone = i != host && Text(entry, "station") is not ("reception" or "visitor" or "meeting");
            member.NextStance = GraphicsCastStance.For(alone ? Text(entry, "state") : null);
            if (member.NextStance.FacesOut && seat.Slide == 0) seat = seat with { Yaw = seat.Yaw + Math.PI };
            (member.StanceX, member.StanceZ, member.StanceYaw) = (seat.X, seat.Z, seat.Yaw);
            (homes[i * 3], homes[i * 3 + 1], homes[i * 3 + 2]) = (seat.X, seat.Z, seat.Yaw);
            member.Style = GraphicsCastStyle.Read(entry, RemoteName(key));
            UpdateCastLabel(node, member, name, entry);
            member.Desk = CastDesk(layout, entry, i, host, member.Task) is { } desk
                ? ToGraphics(desk.X, GroundHeight(desk.X, desk.Z) + StandGap, desk.Z) : null;
        }

        if (roster.Count > 0) _castSkinAsset ??= LoadCastSkinAsync();
        var pairs = new List<int>();
        var links = new Dictionary<(int From, int To), string>();
        foreach (var exchange in CastArray(snapshot, "exchanges").Take(256))
        {
            if (exchange.ValueKind != JsonValueKind.Object || Text(exchange, "from") is not { } from ||
                Text(exchange, "to") is not { } to || !indices.TryGetValue(from, out var a) || !indices.TryGetValue(to, out var b) || a == b) continue;
            links[(serials[a], serials[b])] = CastText(exchange, "title", 40);
            if (!allAssigned)
            {
                pairs.Add(a);
                pairs.Add(b);
            }
        }
        SyncCastLinks(links);
        var meetings = (layout.Meetings ?? []).SelectMany(place =>
            new[] { place.A.X, place.A.Z, place.A.Yaw, place.B.X, place.B.Z, place.B.Yaw }).ToArray();
        _world.Cast.Configure(homes, meetings);
        _world.Cast.Plan(serials, pairs.ToArray(), host);
    }

    private static SceneSeat CastHome(SceneCastSettings layout, JsonElement entry, int index, int host, int spot, ref int lounge)
    {
        var station = Text(entry, "station");
        var state = Text(entry, "state");
        if (index == host && layout.Reception is { } reception) return reception with { Slide = 0 };
        if (spot >= 0 && station == "visitor" && layout.Reception is { } counter)
            return new(counter.X + (spot % 3 - 1) * .8, counter.Z + 1.65 + spot / 3 * .8, Math.PI);
        if (spot >= 0 && station == "meeting" && spot / 2 < layout.Meetings?.Length)
        {
            var meeting = layout.Meetings[spot / 2];
            return (spot % 2 == 0 ? meeting.A : meeting.B) with { Slide = 0 };
        }
        if (spot >= 0 && station == "lounge" && spot < layout.Lounge?.Length) return layout.Lounge[spot];
        if (spot < 0 && state is "idle" or "paused" && lounge < layout.Lounge?.Length) return layout.Lounge[lounge++];
        var desk = CastIndex(entry, "desk");
        if (desk < 0) desk = index;
        if (desk < layout.Seats.Length)
        {
            var seat = layout.Seats[desk];
            return state == "working" ? seat : seat with { Slide = 0 };
        }
        var last = layout.Seats[^1];
        var offset = (desk - layout.Seats.Length + 1) * .9;
        return new(last.X + Math.Cos(last.Yaw) * offset, last.Z - Math.Sin(last.Yaw) * offset, last.Yaw);
    }

    private static int CastIndex(JsonElement entry, string key) =>
        entry.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var index) && index is >= 0 and < 256 ? index : -1;

    private static IEnumerable<JsonElement> CastArray(JsonElement entry, string key) =>
        entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(key, out var values) && values.ValueKind == JsonValueKind.Array
            ? values.EnumerateArray() : [];

    private static string CastText(JsonElement entry, string key, int length)
    {
        var value = Text(entry, key)?.Trim() ?? "";
        return value.Length <= length ? value : value[..(char.IsHighSurrogate(value[length - 1]) ? length - 1 : length)];
    }

    private void UpdateCastLabel(Node node, CastMember member, string name, JsonElement entry)
    {
        var state = CastText(entry, "state", 16);
        if (state.Length == 0) state = "idle";
        var task = entry.TryGetProperty("task", out var details) && details.ValueKind == JsonValueKind.Object
            ? CastText(details, "title", 40) : "";
        member.Since = GraphicsCastAge.Since(details);
        var caption = state + "|" + task;
        var badge = entry.TryGetProperty("profile", out var profile) && profile.ValueKind == JsonValueKind.Object
            ? Text(profile, "badge") : null;
        if (badge?.Length > 65_536) badge = null;
        if (member.Name == name && member.Caption == caption && member.Badge == badge) return;

        (member.Name, member.Caption, member.Badge) = (name, caption, badge);
        SetLabel(node, name.Length == 0 ? "NPC" : name);
        var label = _labels[node];
        // The task is a line of its own, drawn with the next frame: it belongs to the desk, the name to the body.
        (member.Task, member.State) = (task, state);
        RemoveCastTask(member);
        var portrait = CastPortrait(badge);
        member.Portrait = portrait is not null;
        if (portrait is not null)
        {
            portrait.Translation = new(-.14f - label.Mesh!.Primitives[0].Positions[1].X, 0, 0);
            label.AddChild(portrait);
        }
    }

    private static uint CastTone(string state) => state switch
    {
        "working" => 0x3fb37f, "waiting" => 0xe0a73a, "queued" => 0x6f9fd8, "failed" => 0xe0605a,
        "paused" or "away" => 0x6b7580, _ => 0x9aa5b1,
    };

    private static Node? CastPortrait(string? data)
    {
        const string prefix = "data:image/jpeg;base64,";
        if (data is null || !data.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var bytes = new byte[(data.Length - prefix.Length) / 4 * 3];
        if (!Convert.TryFromBase64Chars(data.AsSpan(prefix.Length), bytes, out var length)) return null;
        var image = bytes.AsSpan(0, length);
        if (image.Length < 12 || image[0] != 0xff || image[1] != 0xd8 || image[^2] != 0xff || image[^1] != 0xd9) return null;
        // Limit decoded dimensions as well as the data URL. Read the size from a JPEG frame header.
        for (var offset = 2; offset + 9 <= image.Length && image[offset] == 0xff;)
        {
            var marker = image[offset + 1];
            if (marker == 0xff) { offset++; continue; }
            if (marker == 0xda) break;
            var segment = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 2)..]);
            if (segment < 2 || offset + 2 + segment > image.Length) break;
            if (marker is 0xc0 or 0xc1 or 0xc2 && segment >= 8)
            {
                var height = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 5)..]);
                var width = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 7)..]);
                if (width is 0 or > 512 || height is 0 or > 512) return null;
                return LabelPlane(new Image { Name = "cast-portrait", MimeType = "image/jpeg", Data = image.ToArray() }, .22f, .22f);
            }
            offset += 2 + segment;
        }
        return null;
    }

    private void PoseCast(int serial, GraphicsCharacterRig rig, double x, double z, double yaw, double delta)
    {
        if (!_castMembers.TryGetValue(serial, out var member)) return;
        var seat = member.Seat;
        var slide = seat is not null && double.Hypot(x - seat.X, z - seat.Z) < .12 && Math.Cos(yaw - seat.Yaw) > .98
            ? seat.Slide : 0;
        var drop = slide == 0 ? 0 : slide < 0 ? .12f : .23f;
        if (drop != 0 || member.Drop != 0) rig.SeatCast(slide, drop);
        member.Drop = drop;
        // A new stance starts from the idle pose, after the previous one has eased out.
        if (member.StanceWeight == 0) member.Stance = member.NextStance;
        var settled = member.Stance == member.NextStance && double.Hypot(x - member.StanceX, z - member.StanceZ) < .12 && Math.Cos(yaw - member.StanceYaw) > .98;
        var weight = slide != 0 ? 0 : GraphicsCastStance.Ease(member.StanceWeight, settled, delta);
        if (slide == 0 && (weight != 0 || member.StanceWeight != 0)) rig.StandCast(member.Stance, weight);
        member.StanceWeight = weight;
        PoseCastSkin(member, rig, slide, drop);
        if (member.Skin is { } skin)
        {
            member.Sheltered = _interior?.Boxes.Any(box => box.Y - box.Height / 2 > rig.Root.Translation.Y + 1.78 &&
                box.Width > 1 && box.Depth > 1 && Math.Abs(box.X - x) < box.Width / 2 && Math.Abs(box.Z - z) < box.Depth / 2) == true;
            skin.UpdateHairWeather(member.Sheltered ? 0 : _castRain, delta);
        }
    }

    private float CastLabelDrop(Node body) => body.Name is { } name && name.StartsWith("remote-" + CastPrefix, StringComparison.Ordinal) &&
        _remotes.TryGetValue(name[7..], out var remote) && _castMembers.TryGetValue(remote.Serial, out var member) ? member.Drop : 0;

    private string CastStatus()
    {
        var json = new StringBuilder("[");
        foreach (var (key, (serial, node)) in _remotes)
        {
            if (!_castMembers.TryGetValue(serial, out var member)) continue;
            if (json.Length > 1) json.Append(',');
            var p = node.Translation;
            json.Append(FormattableString.Invariant($"{{\"id\":\"{JsonEncodedText.Encode(key[CastPrefix.Length..])}\",\"x\":{p.X},\"z\":{-p.Z},\"yaw\":{-2 * Math.Atan2(node.Rotation.Y, node.Rotation.W)}"));
            json.Append(",\"caption\":\"").Append(JsonEncodedText.Encode(member.Caption ?? "")).Append('"')
                .Append(",\"age\":\"").Append(GraphicsCastAge.Text(member.Age)).Append('"')
                .Append(",\"atDesk\":").Append(member.Desk is not null ? "true" : "false")
                .Append(",\"rigged\":").Append(_rigs.ContainsKey(node) ? "true" : "false")
                .Append(",\"seated\":").Append(member.Drop > 0 ? "true" : "false")
                .Append(",\"stance\":\"").Append(member.StanceWeight >= 1 ? member.Stance.Name : "").Append('"')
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
