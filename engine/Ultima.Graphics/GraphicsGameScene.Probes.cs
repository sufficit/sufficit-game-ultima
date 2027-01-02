using System.Globalization;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private double _viewWidth, _viewHeight;

    /// <summary>The view's size in CSS pixels, for projecting world points onto it.</summary>
    internal void SetViewport(double width, double height) => (_viewWidth, _viewHeight) = (width, height);

    /// <summary>
    /// Answers the questions the page and the browser scenarios ask through window.game, with the shapes the
    /// Babylon.js game gives: playerState, cameraState, build.state, heightAt, project, debugChunk, coreId, the model, asset, sky and weather status and
    /// teleportToGuardian.
    /// Returns JSON, "null" for a question this scene does not answer.
    /// </summary>
    internal string Query(string method, string argsJson)
    {
        static string N(double value) => double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : "null";
        using var document = JsonDocument.Parse(argsJson.Length == 0 ? "[]" : argsJson);
        var args = document.RootElement;
        double Argument(int index) => args.ValueKind == JsonValueKind.Array && args.GetArrayLength() > index && args[index].ValueKind == JsonValueKind.Number
            ? args[index].GetDouble() : double.NaN;
        switch (method)
        {
            case "playerState":
                return $"{{\"x\":{N(_sim.X)},\"y\":{N(PlayerRenderedHeight)},\"z\":{N(_sim.Z)},\"ry\":{N(_sim.Yaw)}}}";
            case "remotePose":
                {
                    var id = args.GetArrayLength() > 0 ? args[0].GetString() : null;
                    if (id is null || !_remotes.TryGetValue("p2p-" + id, out var remote) || !remote.Node.Visible) return "null";
                    var node = remote.Node;
                    var yaw = -2 * Math.Atan2(node.Rotation.Y, node.Rotation.W);
                    return $"{{\"x\":{N(node.Translation.X)},\"z\":{N(-node.Translation.Z)},\"ry\":{N(yaw)},\"rigged\":{(_rigs.ContainsKey(node) ? "true" : "false")}}}";
                }
            case "cameraPosition" when _renderer is not null:
                var eye = _renderer.Camera.Position;
                return $"{{\"x\":{N(eye.X)},\"y\":{N(eye.Y)},\"z\":{N(-eye.Z)}}}";
            case "cameraFrame":
                return CameraProbe();
            case "skeleton":
                return SkeletonProbe(args);
            case "outfitPose":
                return OutfitPoseProbe();
            case "outfitLayers":
                return OutfitLayersProbe();
            case "outfitIndices":
                return OutfitIndicesProbe(args);
            case "restingGaps":
                return RestingGapsProbe();
            case "step":
                return StepProbe(Argument(0));
            case "balance.state":
                return BalanceState();
            case "balance.setProfile":
                return args.ValueKind == JsonValueKind.Array && args.GetArrayLength() > 0 && args[0].ValueKind == JsonValueKind.String &&
                    _playerSession.SetBalanceProfile(args[0].GetString()) ? "true" : "false";
            case "balance.impulse":
                return _playerSession.PushBalance(Argument(0), Argument(1)) ? "true" : "false";
            case "cameraState":
                return $"{{\"alpha\":{N(_camera.Alpha)},\"beta\":{N(_camera.Beta)},\"radius\":{N(_renderer?.Camera.Radius ?? _camera.Radius)},\"zoom\":{N(_camera.Radius)},\"view\":{View}}}";
            case "build.state":
                var state = _world.BuildTool.StateJson();
                return state[..^1] + $",\"chunks\":{ChunkCount}}}";
            case "heightAt":
                return N(Math.Round(GroundHeight(Argument(0), Argument(1)) * 100) / 100);
            case "models.status":
                return $"{{\"loaded\":[{string.Join(',', _models.Select(id => '"' + id + '"'))}],\"placeholders\":[],\"errors\":[],\"log\":[],\"queue\":0,\"timings\":[],\"skinPreview\":\"{PlayerSkinState}\",\"outfit\":{OutfitColors()},\"outfitVariant\":\"{PlayerVariant}\"}}";
            case "glb.scatter":
                return ScatterWorkshopAsset(args) ? "true" : "false";
            case "glb.status":
                return AssetStatus();
            case "glb.get":
                return args.GetArrayLength() > 0 && args[0].GetString() is { } wanted && _library.Loaded(wanted) is not null
                    ? $"{{\"id\":\"{JsonEncodedText.Encode(wanted)}\"}}" : "null";
            case "crowdStatus":
                return CrowdStatus();
            case "skyStatus":
                return "[" + string.Join(',', _light.AsSpan(WorldLighting.Sky, WorldLighting.SkySize).ToArray().Select(N)) + "]";
            case "lightingStatus":
                // The engine's lighting frame as the Babylon.js game applies it: sun and sky intensity, the sun's
                // direction, the moon's visibility and the fog density per metre.
                return $"{{\"direct\":{N(_light[WorldLighting.SunIntensity])},\"ambient\":{N(_light[WorldLighting.Hemisphere])},\"directionY\":{N(-_light[WorldLighting.Sky + 1])},\"moon\":{N(_light[WorldLighting.Moon])},\"fog\":{N(WorldWeatherAir.FogDensity(_light[WorldLighting.Fog]))}}}";
            case "weatherStatus":
                // drops is 1 while the renderer draws rain: it has no particle count to report.
                return $"{{\"mode\":\"{_weather.Mode}\",\"rain\":{N(_interior?.Cast is null ? _light[WorldLighting.Rain] : _weather.Rain)},\"drops\":{(Scene.Weather.Rain > 0 ? 1 : 0)},\"materials\":0,\"vegetation\":0}}";
            case "project":
                // A world point on the view in CSS pixels: on the ground at (x, z), or at the given height above it.
                {
                    double px = Argument(0), pz = Argument(1), ground = GroundHeight(px, pz);
                    var point = ToGraphics(px, double.IsFinite(Argument(2)) ? Argument(2) : ground, pz);
                    if (_renderer is null || _viewWidth <= 0) return "null";
                    var clip = System.Numerics.Vector4.Transform(new System.Numerics.Vector4(point, 1), _renderer.Camera.View * _renderer.Camera.Projection((float)(_viewWidth / _viewHeight)));
                    if (clip.W <= 0) return "null";
                    return $"{{\"x\":{N((clip.X / clip.W * .5 + .5) * _viewWidth)},\"y\":{N((.5 - clip.Y / clip.W * .5) * _viewHeight)},\"height\":{N(ground)},\"alt\":{N(ground)}}}";
                }
            case "debugChunk":
                {
                    int cx = (int)Math.Floor(Argument(0) / TerrainSurface.Chunk), cz = (int)Math.Floor(Argument(1) / TerrainSurface.Chunk);
                    if (!GroundChunks.Chunks.TryGetValue((cx, cz), out var node)) return "{\"chunk\":\"ausente\"}";
                    var vertices = node.Mesh?.Primitives.Sum(primitive => primitive.Positions.Length) ?? 0;
                    return $"{{\"chunk\":\"{cx},{cz}\",\"volume\":{(GroundChunks.HasTunnel((cx, cz)) ? "true" : "false")},\"totalVertices\":{vertices},\"terrainEngine\":\"csharp-wasm\",\"meshSource\":\"generated\"}}";
                }
            case "playerBody":
                // The resolved body, as the engine's player packet carries it.
                using (var packet = JsonDocument.Parse(JsonSerializer.Serialize(_packet, PlayerBodyJson.Default.PlayerBodyFrame)))
                    return packet.RootElement.GetProperty("body").GetRawText();
            case "castStrands":
                if (args.GetArrayLength() > 0 && args[0].ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    _castStrandsEnabled = args[0].GetBoolean();
                }
                return CastStrandCount.ToString(CultureInfo.InvariantCulture);
            case "castStatus":
                return CastStatus();
            case "coreId":
                return "\"graphics\"";
            case "collectPreview":
                return PreviewJson();
            case "nodeEnabled":
                // Whether a placement ("place-" plus its uid) is drawn; null when the scene has no such node.
                {
                    var name = args.GetArrayLength() > 0 ? args[0].GetString() ?? "" : "";
                    return name.StartsWith("place-", StringComparison.Ordinal) && Placements.Drawn.TryGetValue(name[6..], out var placed)
                        ? placed.Visible ? "true" : "false" : "null";
                }
            case "placement":
                return PlacementProbe(args);
            case "projectNode":
                // A placement's screen position, with the height as alt.
                {
                    var name = args.GetArrayLength() > 0 ? args[0].GetString() ?? "" : "";
                    if (_renderer is null || _viewWidth <= 0 || !name.StartsWith("place-", StringComparison.Ordinal) ||
                        !Placements.Drawn.TryGetValue(name[6..], out var placed)) return "null";
                    // The point a ray from above meets on the placement itself, so a click there lands on it.
                    var above = new Sufficit.Graphics.Geometry.Ray(placed.Translation + new System.Numerics.Vector3(0, 50, 0), -System.Numerics.Vector3.UnitY);
                    var at = Scene.Raycast(above, 100, node => PlacementUid(node) == name[6..])?.Point ?? placed.Translation;
                    var clip = System.Numerics.Vector4.Transform(new System.Numerics.Vector4(at, 1), _renderer.Camera.View * _renderer.Camera.Projection((float)(_viewWidth / _viewHeight)));
                    return clip.W <= 0 ? "null" : $"{{\"x\":{N((clip.X / clip.W * .5 + .5) * _viewWidth)},\"y\":{N((.5 - clip.Y / clip.W * .5) * _viewHeight)},\"alt\":{N(at.Y)}}}";
                }
            case "armProbe":
                // Starts (or reads with no argument) the lowest right arm pitch since the start, for the gather gesture.
                if (args.GetArrayLength() > 0) _armMin = double.PositiveInfinity;
                return double.IsFinite(_armMin) ? N(_armMin) : "null";
            case "setCameraBeta":
                _camera.Beta = Argument(0);
                return "true";
            case "setPlayerPose":
                // Scenarios place the player at a point and height (inside a tunnel, on a roof).
                (_sim.X, _sim.Feet, _sim.Z) = (Argument(0), Argument(1), Argument(2));
                ResetPlayerJump();
                _playerSession.Movement.Stop();
                PlacePlayer();
                return "true";
            case "teleportToGuardian":
                // Two metres in front of the Guardian, facing her, as the Babylon.js game places the player.
                _sim.Place(GuideX, GuideZ + 2, Math.PI);
                ResetPlayerJump();
                _playerSession.Movement.Stop();
                PlacePlayer();
                return "true";
            default:
                return "null";
        }
    }
}
