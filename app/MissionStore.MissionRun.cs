using System.Text.Json;
using Ultima.Missions;

namespace Ultima.Server;

internal sealed partial class MissionStore
{
    private sealed record MissionRun(string Environment, MissionDefinition Definition, MissionEvent[] Events);
}
