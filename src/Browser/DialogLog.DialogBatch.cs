using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class DialogLog
{
    private sealed record DialogBatch(string Build, DialogTurn[] Turns);
}
