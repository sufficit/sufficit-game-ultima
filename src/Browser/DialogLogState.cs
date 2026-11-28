using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed record DialogLogState(bool Enabled, string Api, int Queued, bool Sending, int IntervalMs, long RetryInMs,
    int SentTotal, long LastSentAt, string LastError);
