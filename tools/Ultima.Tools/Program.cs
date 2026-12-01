using System.Globalization;
using Ultima.Tools;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length == 0 || args[0] is "help" or "--help")
{
    Console.WriteLine("""
        Ultima repository tools (.NET 10)
          agent [--api URL] [--name NAME] [--seconds N]
          voice-agent --site URL --api URL [--room NAME] [--name NAME] [--seconds N] [--say TEXT] [--environment ID] [--x X] [--z Z]
          cpu-matrix --cache DIR --output DIR [--manifest FILE] [--site DIR] [--server DLL] [--driver DLL]
                     [--mode main|worker] [--chromium-args FLAGS] [model ...]
          serve DIR [--port N]
          garments SOURCE.glb OUTPUT.glb [--clearance METRES]
          fit-garments SOURCE.glb OUTPUT.glb
          avatar-body AVATAR.glb BODY.glb OUTPUT.glb
          avatar-face SOURCE.glb OUTPUT.glb --skin IMAGE --eyes EYES.obj --eye-texture IMAGE [--lift METRES] [--forward METRES]
          avatar-fabric SOURCE.glb OUTPUT.glb
          avatar-part SOURCE.glb OUTPUT.glb --name NAME --mesh PART.obj --texture IMAGE.png [--fitting PART.mhclo --base BASE.obj]
                      [--alpha blend|mask] [--cutoff N] [--roughness N] [--clearance METRES]
          inspect-rig SOURCE.glb
          export-poses SOURCE.glb --sha256 HASH --clips A,B --output DIR [--rate HZ]
        """);
    return 0;
}

using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; shutdown.Cancel(); };
try
{
    var options = new Options(args.Skip(1));
    return args[0] switch
    {
        "agent" => await ApiAgent.RunAsync(options, shutdown.Token),
        "voice-agent" => await VoiceAgent.RunAsync(options, shutdown.Token),
        "cpu-matrix" => await CpuMatrix.RunAsync(options, shutdown.Token),
        "serve" => await LocalSite.RunAsync(options, shutdown.Token),
        "garments" => GarmentBake.Run(options),
        "fit-garments" => GarmentFit.Run(options),
        "avatar-body" => AvatarBody.Run(options),
        "avatar-face" => AvatarFace.Run(options),
        "avatar-part" => AvatarFace.Part(options),
        "avatar-fabric" => AvatarFabric.Run(options),
        "inspect-rig" => Glb.InspectRig(options),
        "export-poses" => PoseExport.Run(options),
        _ => throw new ArgumentException($"Unknown command: {args[0]}")
    };
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested) { return 130; }
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}
