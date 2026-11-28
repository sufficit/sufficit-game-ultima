using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class DialogAnalytics
{
    public sealed class Turn
    {
        public string Id = "";
        public double T;
        public string Npc = "";
        public string Player = "";
        public string Reply = "";
        public string Source = "";
        public string Model = "";
        public string? PlayerUuid;
        public double Ms;
    }
}
