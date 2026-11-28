using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class NpcChat
{
    sealed class Entry { public double T; public List<(char Who, string Line)> History = []; }
}
