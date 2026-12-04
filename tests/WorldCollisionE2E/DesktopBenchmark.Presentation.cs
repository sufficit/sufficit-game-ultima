using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DesktopBenchmark
{
    private static async Task<TaskCompletionSource<JsonElement>> StartTraceAsync(ICDPSession session)
    {
        var completed = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        var notification = session.Event("Tracing.tracingComplete");
        EventHandler<JsonElement?>? listener = null;
        listener = (_, data) =>
        {
            notification.OnEvent -= listener;
            completed.TrySetResult(data!.Value);
        };
        notification.OnEvent += listener;
        await session.SendAsync("Tracing.start", new()
        {
            ["transferMode"] = "ReturnAsStream",
            ["traceConfig"] = new
            {
                includedCategories = new[] { "blink", "blink.user_timing", "viz", "benchmark",
                    "disabled-by-default-display.framedisplayed" }
            }
        });
        return completed;
    }

    private static async Task<(object Startup, object Steady, int Matched, int Dispatches)> ReadTraceAsync(
        ICDPSession session, TaskCompletionSource<JsonElement> completed)
    {
        await session.SendAsync("Tracing.end");
        var trace = await completed.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Check(!trace.TryGetProperty("dataLossOccurred", out var lost) || !lost.GetBoolean(), "Chromium retained the trace");
        var handle = trace.GetProperty("stream").GetString()!;
        using var data = new MemoryStream();
        try
        {
            while (true)
            {
                var chunk = (await session.SendAsync("IO.read", new() { ["handle"] = handle, ["size"] = 1024 * 1024 }))!.Value;
                var content = chunk.GetProperty("data").GetString()!;
                var encoded = chunk.TryGetProperty("base64Encoded", out var flag) && flag.GetBoolean();
                data.Write(encoded ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content));
                if (chunk.GetProperty("eof").GetBoolean()) break;
            }
        }
        finally { await session.SendAsync("IO.close", new() { ["handle"] = handle }); }
        data.Position = 0;
        using var document = await JsonDocument.ParseAsync(data);
        return Presentation(document.RootElement.GetProperty("traceEvents").EnumerateArray().ToArray());
    }

    private static (object Startup, object Steady, int Matched, int Dispatches) Presentation(JsonElement[] events)
    {
        var postLoad = Marker("steady.begin");
        var end = Marker("steady.end");
        var dispatches = Named("CanvasResourceDispatcher::DispatchFrame").Select(Time).ToArray();
        var pipeline = Named("Graphics.Pipeline")
            .Select(e => (Event: e, Info: Field(e.GetProperty("args"), "chrome_graphics_pipeline")))
            .Where(e => e.Info.ValueKind == JsonValueKind.Object).ToArray();
        var receives = pipeline.Where(e => Text(e.Info, "step") == "STEP_RECEIVE_COMPOSITOR_FRAME")
            .Where(e => e.Info.TryGetProperty("frame_sink_id", out _) && e.Info.TryGetProperty("surface_frame_trace_id", out _))
            .Select(e => (e.Info, Dispatch: LastAtOrBefore(dispatches, Time(e.Event)), Received: Time(e.Event)))
            .Where(e => e.Dispatch > 0 && e.Received - e.Dispatch < 10_000).ToArray();

        // The offscreen canvas and the page have separate compositor surfaces. Identify the
        // canvas from the dominant surface receiving a frame just after each worker dispatch.
        var steadyDispatches = dispatches.Count(time => time >= postLoad && time < end);
        var sinks = receives.Where(e => e.Dispatch >= postLoad && e.Dispatch < end)
            .GroupBy(e => Sink(e.Info))
            .Select(group => (group.Key, Count: group.Select(e => e.Dispatch).Distinct().Count()))
            .OrderByDescending(e => e.Count).ToArray();
        Check(steadyDispatches > 0 && sinks.Length > 0 && sinks[0].Count >= steadyDispatches * .88
            && (sinks.Length == 1 || sinks[1].Count < steadyDispatches * .5),
            "Chromium trace identifies the worker canvas surface", new { steadyDispatches, sinks });
        var surfaceFrames = receives.Where(e => Sink(e.Info) == sinks[0].Key)
            .Select(e => e.Info.GetProperty("surface_frame_trace_id").GetRawText()).ToHashSet();

        var displayed = Named("Display::FrameDisplayed")
            .Select(e => (Time(e), Thread(e))).ToHashSet();
        var draws = pipeline.Where(e => Text(e.Info, "step") == "STEP_DRAW_AND_SWAP")
            .ToLookup(e => Thread(e.Event));
        var pending = new Dictionary<(string Thread, string Id), Queue<string>>();
        var presentedIds = new Dictionary<string, long>();
        foreach (var swap in Named("Graphics.Pipeline.DrawAndSwap"))
        {
            var thread = Thread(swap);
            var key = (thread, Text(Field(swap, "id2"), "local"));
            if (!pending.TryGetValue(key, out var queue)) pending[key] = queue = new Queue<string>();
            var time = Time(swap);
            if (Text(swap, "ph") == "b")
            {
                var draw = draws[thread].LastOrDefault(e => Time(e.Event) <= time);
                queue.Enqueue(draw.Info.ValueKind == JsonValueKind.Undefined || time - Time(draw.Event) >= 10_000
                    ? "" : draw.Info.GetProperty("display_trace_id").GetRawText());
            }
            else if (Text(swap, "ph") == "e" && queue.TryDequeue(out var id) && id.Length > 0
                && displayed.Contains((time, thread)))
            {
                presentedIds.TryAdd(id, time);
            }
        }

        var presentation = pipeline.Where(e => Text(e.Info, "step") == "STEP_SURFACE_AGGREGATION")
            .Where(e => Field(e.Info, "aggregated_surface_frame_trace_ids").ValueKind == JsonValueKind.Array
                && e.Info.GetProperty("aggregated_surface_frame_trace_ids").EnumerateArray().Any(id => surfaceFrames.Contains(id.GetRawText())))
            .Select(e => presentedIds.GetValueOrDefault(e.Info.GetProperty("display_trace_id").GetRawText()))
            .Where(t => t > 0).Distinct().Order().ToArray();
        Check(presentation.Any(time => time >= postLoad && time < end), "trace contains actual presentation of the worker canvas");
        return (Measure(Marker("startup.begin"), Marker("startup.ready")), Measure(postLoad, end),
            sinks[0].Count, steadyDispatches);

        JsonElement[] Named(string name) => events.Where(e => Text(e, "name") == name).OrderBy(Time).ToArray();
        long Marker(string name) => Time(Named($"ultima.bench.{name}")
            .First(e => Text(e, "cat") == "blink.user_timing"));
        object Measure(long start, long stop) => Series(presentation.Where(t => t >= start && t < stop)
            .Select(t => (t - start) / 1000d).ToArray(), (stop - start) / 1000d);
    }

    private static JsonElement Field(JsonElement data, string key) =>
        data.ValueKind == JsonValueKind.Object && data.TryGetProperty(key, out var value) ? value : default;
    private static string Text(JsonElement data, string key) =>
        Field(data, key) is { ValueKind: JsonValueKind.String } value ? value.GetString()! : "";
    private static long Time(JsonElement e) => e.GetProperty("ts").GetInt64();
    private static string Thread(JsonElement e) => $"{e.GetProperty("pid")}:{e.GetProperty("tid")}";
    private static string Sink(JsonElement info) => string.Join(":", info.GetProperty("frame_sink_id").EnumerateObject()
        .OrderBy(p => p.Name).Select(p => p.Value.GetRawText()));

    private static long LastAtOrBefore(long[] values, long time)
    {
        var index = Array.BinarySearch(values, time);
        if (index < 0) index = ~index - 1;
        return index < 0 ? 0 : values[index];
    }
}
