using System.Globalization;
using System.Text;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// Statistics for the measurement probe as JSON: adapter, frame rate, draws, C# and encode milliseconds, terrain chunks,
    /// the player position and,
    /// with GPU timing, the GPU milliseconds of the last read frame and of each pass. Written by hand for trimming and AOT.
    /// </summary>
    internal string StatsJson(WebGpuStats stats)
    {
        static string Number(double? value) => value is { } v && double.IsFinite(v) ? v.ToString("0.###", CultureInfo.InvariantCulture) : "null";
        var json = new StringBuilder("{");
        json.Append("\"adapter\":\"").Append(stats.Adapter.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
        json.Append(",\"fps\":").Append(Number(stats.Fps));
        json.Append(",\"frameP95Ms\":").Append(Number(_framePace.P95())).Append(",\"frameCount\":").Append(_framePace.Count);
        json.Append(",\"frameTotal\":").Append(_framePace.Total);
        json.Append(",\"sampleCount\":").Append(_renderer?.Quality.SampleCount ?? 0);
        json.Append(",\"draws\":").Append(stats.Draws);
        json.Append(",\"csharpMs\":").Append(Number(stats.CSharpMs));
        json.Append(",\"advanceMs\":").Append(Number(_frameParts.Total)).Append(",\"advance\":{");
        for (var part = 0; part < _frameParts.Names.Count; part++)
            json.Append(part == 0 ? "\"" : ",\"").Append(_frameParts.Names[part]).Append("\":").Append(Number(_frameParts[part]));
        json.Append('}');
        AppendPeaks("advancePeak", _frameParts);
        AppendPeaks("terrainPeak", _terrainParts);
        AppendPeaks("chunkPeak", _chunkParts);
        AppendPeaks("coverPeak", _coverParts);
        json.Append(",\"skyMs\":").Append(Number(stats.SkyFrameMs));
        var build = stats.Build;
        json.Append(",\"build\":{\"scene\":").Append(Number(build.Scene)).Append(",\"world\":").Append(Number(build.World)).Append(",\"collect\":").Append(Number(build.Collect));
        json.Append(",\"objects\":").Append(Number(build.Objects)).Append(",\"culling\":").Append(Number(build.Culling));
        json.Append(",\"shadows\":").Append(Number(build.Shadows)).Append(",\"lights\":").Append(Number(build.Lights));
        json.Append(",\"packet\":").Append(Number(build.Packet)).Append('}');
        json.Append(",\"frameMs\":").Append(Number(stats.FrameMs));
        json.Append(",\"asyncFrames\":").Append(Number(stats.AsyncFrames));
        json.Append(",\"asyncWaitMs\":").Append(Number(stats.AsyncWaitMs));
        var wait = stats.Wait;
        json.Append(",\"wait\":{\"start\":").Append(Number(wait.Start)).Append(",\"callback\":").Append(Number(wait.Callback));
        json.Append(",\"environment\":").Append(Number(wait.Environment)).Append(",\"reload\":").Append(Number(wait.Reload));
        json.Append(",\"textures\":").Append(Number(wait.Textures)).Append(",\"materials\":").Append(Number(wait.Materials));
        json.Append(",\"meshes\":").Append(Number(wait.Meshes)).Append(",\"pipelines\":").Append(Number(wait.Pipelines));
        json.Append(",\"other\":").Append(Number(wait.Other)).Append('}');
        json.Append(",\"rebuilds\":").Append(Number(stats.Rebuilds)).Append(",\"rebuildMs\":").Append(Number(stats.RebuildMs));
        var rebuild = stats.Rebuild;
        json.Append(",\"rebuild\":{\"resources\":").Append(Number(rebuild.Resources)).Append(",\"release\":").Append(Number(rebuild.Release));
        json.Append(",\"sets\":").Append(Number(rebuild.Sets)).Append(",\"parts\":").Append(Number(rebuild.Parts)).Append('}');
        json.Append(",\"scanMs\":").Append(Number(stats.ScanMs));
        json.Append(",\"encodeMs\":").Append(Number(stats.EncodeMs));
        json.Append(",\"gpuMs\":").Append(Number(stats.GpuMs));
        json.Append(",\"pixelRatio\":").Append(Number(stats.PixelRatio));
        json.Append(",\"features\":").Append((int)Features);
        json.Append(",\"chunks\":").Append(ChunkCount);
        json.Append(",\"edits\":").Append(EditRevision);
        json.Append(",\"placements\":").Append(PlacementCount);
        json.Append(",\"litLanterns\":").Append(LitLanterns);
        json.Append(",\"remotes\":").Append(RemoteCount);
        json.Append(",\"characters\":").Append(CharacterCount);
        json.Append(",\"sceneryCut\":").Append(SceneryCut);
        json.Append(",\"tinted\":").Append(TintedCount);
        json.Append(",\"sun\":").Append(SkyDiscs.Sun ? "true" : "false").Append(",\"moon\":").Append(SkyDiscs.Moon ? "true" : "false");
        json.Append(",\"grass\":").Append(GrassCount);
        json.Append(",\"grassEmpty\":").Append(GrassEmptyCount).Append(",\"grassPending\":").Append(GrassPending ? "true" : "false");
        json.Append(",\"farGrass\":").Append(FarGrassCount);
        json.Append(",\"lawn\":").Append(LawnCount);
        json.Append(",\"grassRange\":").Append(Number(GrassQuality[0]));
        json.Append(",\"grassDivisions\":").Append(GrassQuality[2]);
        json.Append(",\"shadowPassEnabled\":").Append(_renderer?.Lighting.Shadows == true ? "true" : "false");
        json.Append(",\"sceneSun\":").Append(Number(_sun?.Light?.Intensity ?? 0));
        json.Append(",\"environmentIntensity\":").Append(Number(_renderer?.Lighting.EnvironmentIntensity));
        json.Append(",\"hemisphereIntensity\":").Append(Number(_renderer?.Lighting.HemisphereIntensity));
        json.Append(",\"ambientOcclusion\":").Append(Number(_renderer?.Lighting.AmbientOcclusion));
        json.Append(",\"sharpness\":").Append(Number(_renderer?.Lighting.Sharpness));
        json.Append(",\"bloom\":").Append(Number(_renderer?.Lighting.Bloom));
        json.Append(",\"depthOfField\":").Append(Number(_renderer?.Lighting.DepthOfField));
        json.Append(",\"frozen\":").Append(_sim.Frozen ? "true" : "false").Append(",\"partner\":\"").Append(_talk.Partner).Append('"');
        json.Append(",\"clock\":").Append(double.IsFinite(_epochAnchor) ? "true" : "false");
        json.Append(",\"labels\":").Append(LabelCount);
        json.Append(",\"hairStrands\":").Append(CastStrandCount);
        json.Append(",\"castLinks\":").Append(CastLinks.Drawn.Count);
        json.Append(",\"castLinkTitles\":").Append(CastLinks.Drawn.Values.Count(link => link.Title?.Visible == true));
        json.Append(",\"interiorBoxes\":").Append(_interior?.Boxes.Length ?? 0);
        json.Append(",\"station\":\"").Append(_room.Surfaces.Station).Append('"');
        json.Append(",\"buildMode\":\"").Append(BuildMode).Append('"');
        json.Append(",\"tunnelGuide\":").Append(TunnelGuide.Count);
        json.Append(",\"view\":").Append(View);
        json.Append(",\"markers\":").Append(MarkerCount);
        json.Append(",\"collected\":").Append(_garden.Scatters.Collected.Count);
        json.Append(",\"anatomy\":").Append(_player is not null && _rigs.TryGetValue(_player, out var playerRig) && playerRig.HasAnatomy ? "true" : "false");
        json.Append(",\"placementsHidden\":").Append(Placements.Drawn.Values.Count(node => !node.Visible));
        json.Append(",\"lastClick\":\"").Append(LastClick).Append('"');
        json.Append(",\"outfit\":\"").Append(PlayerVariant).Append("\",\"scarf\":").Append(PlayerScarf ? "true" : "false");
        json.Append(",\"poseWeight\":").Append(Number(_playerAvatar?.Poses.Weight ?? 0));
        json.Append(",\"posture\":[").Append(Number(_sim.Posture[2])).Append(',').Append(Number(_sim.Posture[3])).Append(',').Append(Number(_sim.Posture[4])).Append(']');
        json.Append(",\"obstacles\":").Append(ObstacleCount).Append(",\"prints\":").Append(PrintCount);
        var (fallingFlowers, groundFlowers) = FlowerCounts;
        json.Append(",\"fallingFlowers\":").Append(fallingFlowers).Append(",\"groundFlowers\":").Append(groundFlowers);
        json.Append(",\"water\":").Append(WaterCount).Append(",\"carveRoofs\":").Append(CarveRoofCount);
        json.Append(",\"mapTiles\":").Append(MapMarkCount.Tiles).Append(",\"mapJobs\":").Append(MapMarkCount.Jobs);
        json.Append(",\"weather\":").Append(WeatherJson());
        json.Append(",\"gait\":").Append(Number(PlayerGait));
        json.Append(",\"wanderer\":[").Append(Number(WandererPosition.X)).Append(',').Append(Number(WandererPosition.Z)).Append(']');
        json.Append(",\"scenery\":").Append(SceneryCount);
        json.Append(",\"scatter\":").Append(_garden.Scatters.FirstJson());
        json.Append(",\"placementBounds\":").Append(PlacementBoundsJson());
        json.Append(",\"player\":[").Append(Number(_sim.X)).Append(',').Append(Number(_sim.Z)).Append(']');
        json.Append(",\"passes\":{");
        var first = true;
        foreach (var pass in stats.Passes ?? [])
        {
            if (!first) json.Append(',');
            first = false;
            json.Append('"').Append(PassTiming.Label(pass.Kind)).Append("\":").Append(Number(pass.Ms));
        }
        return json.Append("}}").ToString();

        void AppendPeaks(string name, WorldFrameParts parts)
        {
            json.Append(",\"").Append(name).Append("\":{");
            for (var part = 0; part < parts.Names.Count; part++)
                json.Append(part == 0 ? "\"" : ",\"").Append(parts.Names[part]).Append("\":").Append(Number(parts.Peak(part)));
            json.Append("},\"").Append(name).Append("Collections\":{");
            for (var part = 0; part < parts.Names.Count; part++)
                json.Append(part == 0 ? "\"" : ",\"").Append(parts.Names[part]).Append("\":").Append(parts.PeakCollections(part));
            json.Append('}');
        }
    }
}
