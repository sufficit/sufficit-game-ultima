using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Layout e controles de toque: geometria do HUD em retrato, paisagem, tablet e desktop,
/// sticks e botões A/B por toque, menu móvel, diálogo com teclado virtual simulado e a
/// regressão do desktop. Substitui tests/ui-mobile.e2e.js. Roda na thread principal
/// (render=main), como o legado: no headless com SwiftShader o quadro chega a 1–2 por
/// segundo, e todas as esperas são por sondagem, nunca por quadro de animação.
/// </summary>
static partial class MobileLayout
{
    private static bool Fills(Rect rect, View view) =>
        rect.X == 0 && rect.Y == 0 && Math.Abs(rect.W - view.Width) <= 1 && Math.Abs(rect.H - view.Height) <= 1;

    private static double Distance(Position? a, Position? b) =>
        a is null || b is null ? 0 : Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static bool Turned(Camera? a, Camera? b, double minimum) =>
        a is not null && b is not null && Math.Abs(b.Alpha - a.Alpha) > minimum;

    private static Task<Layout> MeasureAsync(IPage page) => ReadAsync<Layout>(page, Measure, new { sel = Hud, touch = Touch });

    private static Task<Position?> PlayerAsync(IPage page) =>
        GuardAsync(() => ReadAsync<Position?>(page, "async () => { const p = await game.playerState(); return p ? { x: p.x, y: 0, z: p.z } : null; }"));

    private static Task<Camera?> CameraAsync(IPage page) =>
        GuardAsync(() => ReadAsync<Camera?>(page, "() => game.cameraState()"));

    private static Task<bool> GoneAsync(IPage page, string selector) =>
        GuardAsync(() => page.EvaluateAsync<bool>("sel => { const el = document.querySelector(sel); return !el || el.getBoundingClientRect().height === 0; }", selector));

    /// <summary>Sondagem com tolerância a falhas transitórias (navegação, motor ainda sem cena).</summary>
    private static async Task<T> GuardAsync<T>(Func<Task<T>> read)
    {
        try { return await read(); }
        catch (Exception) { return default!; }
    }

    private static async Task<bool> UntilAsync(Func<Task<bool>> condition, int timeoutMs, int intervalMs)
    {
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < timeoutMs)
        {
            if (await GuardAsync(condition) is true) return true;
            await Task.Delay(intervalMs);
        }
        return false;
    }

    private static Task FireAsync(IPage page, string id, string type, double x, double y) =>
        page.EvaluateAsync("""
            ({ id, type, x, y }) => document.getElementById(id).dispatchEvent(new PointerEvent(type, {
                pointerId: 9, pointerType: 'touch', isPrimary: true, bubbles: true, composed: true, clientX: x, clientY: y, buttons: 1 }))
            """, new { id, type, x, y });

    private static Task<Point> CenterAsync(IPage page, string id) => ReadAsync<Point>(
        page, "id => { const r = document.getElementById(id).getBoundingClientRect(); return { x: r.x + r.width / 2, y: r.y + r.height / 2 }; }", id);

    private static async Task<Point> StickDownAsync(IPage page, string id, double dx, double dy, int steps)
    {
        var center = await CenterAsync(page, id);
        await FireAsync(page, id, "pointerdown", center.X, center.Y);
        for (var i = 1; i <= steps; i++)
        {
            await FireAsync(page, id, "pointermove", center.X + dx * i / steps, center.Y + dy * i / steps);
            await Task.Delay(200);
        }
        return new(center.X + dx, center.Y + dy);
    }

    private static async Task StickUpAsync(IPage page, string id, Point end)
    {
        await FireAsync(page, id, "pointerup", end.X, end.Y);
        await FireAsync(page, id, "lostpointercapture", end.X, end.Y);
    }

    /// <summary>Toque em um botão que escuta pointerdown; repete até o elemento alvo sumir.</summary>
    private static async Task<bool> CloseAsync(IPage page, string button, string gone)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            if (await GuardAsync(() => CenterAsync(page, button)) is { } center)
            {
                await FireAsync(page, button, "pointerdown", center.X, center.Y);
                await FireAsync(page, button, "pointerup", center.X, center.Y);
            }
            if (await UntilAsync(() => GoneAsync(page, gone), 15_000, 500)) return true;
        }
        return false;
    }

    private static async Task PressAsync(IPage page, string id)
    {
        var center = await CenterAsync(page, id);
        await FireAsync(page, id, "pointerdown", center.X, center.Y);
        await FireAsync(page, id, "pointerup", center.X, center.Y);
    }

    private static async Task ShotAsync(IPage page, string name)
    {
        if (Screenshots is null) return;
        try
        {
            Directory.CreateDirectory(Screenshots);
            await page.ScreenshotAsync(new() { Path = Path.Combine(Screenshots, $"mobile-{name}.png"), Timeout = 30_000 });
        }
        catch (Exception error) { Log(new { capture = name, falha = error.Message }); }
    }

    private static async Task<(IPage Page, CommandConflicts Conflicts)> OpenAsync(IBrowser browser, View view, ConcurrentQueue<string> errors)
    {
        var context = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = view.Width, Height = view.Height },
            HasTouch = view.Mobile, IsMobile = view.Mobile, DeviceScaleFactor = 1
        });
        var page = await context.NewPageAsync();
        var conflicts = new CommandConflicts(page);
        page.PageError += (_, error) => errors.Enqueue(error);
        page.Console += (_, message) =>
        {
            // A localização da mensagem é uma string no Playwright para .NET (não um objeto).
            if (message.Type != "error") return;
            // No Playwright para .NET a localização vem como "url:linha:coluna"; o Chromium só põe
            // a URL do recurso ali, e o classificador compara a URL inteira — a posição sai.
            var where = SourcePosition.Replace(message.Location ?? "", "");
            // O ensaio roda com o mundo compartilhado desligado e uma API isolada que ninguém serve:
            // a conexão recusada dessas chamadas é ruído do ensaio, não do jogo.
            if (where.StartsWith(IsolatedApi + "/", StringComparison.Ordinal) &&
                message.Text.Contains("ERR_CONNECTION_REFUSED", StringComparison.Ordinal)) return;
            errors.Enqueue($"{message.Text} <<{where}>>");
        };
        var site = Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/";
        var url = new UriBuilder(new Uri(site))
        {
            Query = $"live=0&rede=0&api={Uri.EscapeDataString(IsolatedApi)}&render=main&gpu=0" + RendererQuery
        };
        await page.GotoAsync(url.Uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 45_000 });
        // Boot por sondagem, em até três rodadas com recarga: o runtime WASM pode estagnar por
        // contenção de CPU na máquina compartilhada, e o mesmo build sobe em segundos na seguinte.
        var booted = false;
        for (var round = 0; round < 3 && !booted; round++)
        {
            if (round > 0) await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 45_000 });
            booted = await UntilAsync(() => page.EvaluateAsync<bool>("() => !!(window.game && document.getElementById('game-canvas'))"), 45_000, 1000);
        }
        Check(booted, $"{view.Name}: boot do motor", errors.Take(4).ToArray());
        Check(await UntilAsync(async () => double.IsFinite((await CameraAsync(page))?.Alpha ?? double.NaN), 45_000, 1000),
            $"{view.Name}: cena ativa");
        await Task.Delay(400);
        return (page, conflicts);
    }
}
