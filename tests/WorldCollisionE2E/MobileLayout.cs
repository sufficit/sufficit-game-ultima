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
internal static partial class MobileLayout
{
    private const string IsolatedApi = "http://127.0.0.1:19999";
    private static readonly Regex SourcePosition = new(@":\d+:\d+$", RegexOptions.CultureInvariant);
    private static readonly string? Screenshots = Environment.GetEnvironmentVariable("ULTIMA_SCREENSHOTS");

    private static readonly string[] Hud =
    [
        ".ultima-status", ".ultima-panel-toggle", ".ultima-panel", ".ultima-chat-log", "form.ultima-chat-compose",
        ".ultima-dialog", ".ultima-menu", "#ultima-menu-fab", ".ultima-menu-backdrop",
    ];
    private static readonly string[] Touch =
        ["#move-stick", "#move-thumb", "#look-stick", "#look-thumb", "#touch-action", "#touch-cancel"];

    private static readonly View[] Views =
    [
        new("retrato", 390, 844, true), new("paisagem", 844, 390, true),
        new("desktop", 1280, 720, false), new("tablet", 768, 1024, true),
    ];

    // Medição na página: retângulos visíveis do HUD e dos controles de toque, canvas,
    // rolagem do documento, alvos menores que 48 px e sobreposições entre elementos.
    private const string Measure = """
        arg => {
            const visible = (el) => {
                if (!el) return false;
                const r = el.getBoundingClientRect();
                if (r.width < 1 || r.height < 1) return false;
                const s = getComputedStyle(el);
                return s.display !== 'none' && s.visibility !== 'hidden';
            };
            const rect = (q) => {
                const el = document.querySelector(q);
                if (!el || !visible(el)) return null;
                const r = el.getBoundingClientRect();
                return { x: r.x, y: r.y, w: r.width, h: r.height };
            };
            const out = { viewport: [innerWidth, innerHeight], rects: {}, touch: {}, smallTouchTargets: [], overlaps: [] };
            for (const s of arg.sel) { const r = rect(s); if (r) out.rects[s] = r; }
            for (const s of arg.touch) { const r = rect(s); if (r) out.touch[s] = r; }
            const canvas = document.getElementById('game-canvas');
            const cr = canvas && canvas.getBoundingClientRect();
            out.canvas = cr ? { x: cr.x, y: cr.y, w: cr.width, h: cr.height } : null;
            const se = document.scrollingElement;
            out.page = { scrollW: se.scrollWidth, clientW: se.clientWidth, scrollH: se.scrollHeight, clientH: se.clientHeight };
            const small = [];
            for (const el of document.querySelectorAll('button, input, select, textarea, a[href], summary, [role="button"]')) {
                if (!visible(el) || el.closest('.ultima-chat-log')) continue;
                const r = el.getBoundingClientRect();
                if (r.width < 48 || r.height < 48) {
                    const name = el.id ? '#' + el.id : el.tagName.toLowerCase()
                        + (typeof el.className === 'string' && el.className ? '.' + el.className.split(' ')[0] : '');
                    small.push(name + ' ' + r.width.toFixed(0) + 'x' + r.height.toFixed(0));
                }
            }
            out.smallTouchTargets = small.slice(0, 12);
            const rects = [...arg.sel, ...arg.touch].map((n) => ({ n, r: rect(n) })).filter((o) => o.r);
            for (let i = 0; i < rects.length; i++) for (let j = i + 1; j < rects.length; j++) {
                // o polegar vive dentro do próprio stick: pares pai→filho não são sobreposição
                const a = document.querySelector(rects[i].n), b = document.querySelector(rects[j].n);
                if (a && b && (a.contains(b) || b.contains(a))) continue;
                const p = rects[i].r, q = rects[j].r;
                const ix = Math.min(p.x + p.w, q.x + q.w) - Math.max(p.x, q.x);
                const iy = Math.min(p.y + p.h, q.y + q.h) - Math.max(p.y, q.y);
                if (ix > 2 && iy > 2) out.overlaps.push(rects[i].n + ' ∩ ' + rects[j].n + ' ' + ix.toFixed(0) + 'x' + iy.toFixed(0));
            }
            return out;
        }
        """;

    internal static async Task RunAsync(IBrowser browser)
    {
        CommandConflicts.SelfCheck();
        string? build = null;
        foreach (var view in Views)
        {
            var errors = new ConcurrentQueue<string>();
            var (page, conflicts) = await OpenAsync(browser, view, errors);
            build ??= await CheckBuildAsync(page);
            var layout = await MeasureAsync(page);
            Log(new { view = view.Name, layout.Canvas, layout.Page, hud = layout.Rects.Keys, touch = layout.Touch,
                layout.SmallTouchTargets, layout.Overlaps });
            await ShotAsync(page, view.Name);

            var noScroll = layout.Page.ScrollW <= layout.Page.ClientW && layout.Page.ScrollH <= layout.Page.ClientH;
            if (view.Mobile && view.Name != "tablet")
            {
                Check(layout.Canvas is { } canvas && Fills(canvas, view), $"{view.Name}: canvas == viewport", layout.Canvas);
                Check(noScroll, $"{view.Name}: sem rolagem", layout.Page);
            }
            Check(layout.Overlaps.Length == 0, $"{view.Name}: sem sobreposição de HUD", layout.Overlaps);
            switch (view.Name)
            {
                case "retrato": await PortraitAsync(page, layout, conflicts, errors); break;
                case "desktop": await DesktopAsync(page, layout, conflicts, errors); break;
            }
            await page.Context.CloseAsync();
        }
        Log(new { build, mode = "main", views = Views.Select(view => $"{view.Name} {view.Width}x{view.Height}").ToArray(), touch = true });
    }

    // ---------- retrato: rotação, sticks, A/B, diálogo, teclado virtual e menu ----------

    private static async Task PortraitAsync(IPage page, Layout first, CommandConflicts conflicts, ConcurrentQueue<string> errors)
    {
        var hidden = !first.Rects.ContainsKey(".ultima-status") && !first.Rects.ContainsKey(".ultima-panel") &&
                     !first.Rects.ContainsKey(".ultima-chat-log");
        Check(hidden && first.Rects.ContainsKey("#ultima-menu-fab"), "retrato: menus ocultos por padrão (só fab e controles)", first.Rects.Keys);
        Check(first.Touch.GetValueOrDefault("#move-stick") is { W: >= 112, H: >= 112 } &&
              first.Touch.GetValueOrDefault("#look-stick") is { W: >= 112, H: >= 112 } &&
              first.Touch.GetValueOrDefault("#touch-action") is { W: >= 68 } &&
              first.Touch.GetValueOrDefault("#touch-cancel") is { W: >= 56 }, "retrato: sticks ≥112 e A ≥68/B ≥56", first.Touch);

        // rotação no meio da sessão
        await page.SetViewportSizeAsync(844, 390);
        await Task.Delay(1200);
        var rotated = await MeasureAsync(page);
        Check(rotated.Canvas is { } c && Math.Abs(c.W - 844) <= 1 && Math.Abs(c.H - 390) <= 1, "retrato→paisagem: canvas acompanha", rotated.Canvas);
        Check(rotated.Overlaps.Length == 0, "retrato→paisagem: sem sobreposição", rotated.Overlaps);
        await ShotAsync(page, "retrato-para-paisagem");
        await page.SetViewportSizeAsync(390, 844);
        await Task.Delay(1500);

        // O arrasto fica segurado por vários quadros: o motor amostra o stick a cada quadro e,
        // no headless, a simulação avança no máximo 50 ms por quadro.
        var start = await PlayerAsync(page);
        var end = await StickDownAsync(page, "move-stick", 0, -72, 6);
        Position? moved = null;
        await UntilAsync(async () => Distance(start, moved = await PlayerAsync(page)) > 1.5, 25_000, 1000);
        await StickUpAsync(page, "move-stick", end);
        Check(Distance(start, moved) > 1, "retrato: arrastar o stick de andar move o jogador (>1 m)", new { start, moved });

        var yaw0 = await CameraAsync(page);
        end = await StickDownAsync(page, "look-stick", 70, 0, 5);
        Camera? yaw1 = null;
        await UntilAsync(async () => Turned(yaw0, yaw1 = await CameraAsync(page), 0.15), 20_000, 1000);
        await StickUpAsync(page, "look-stick", end);
        Check(Turned(yaw0, yaw1, 0.02), "retrato: arrastar o stick de câmera muda o yaw", new { yaw0, yaw1 });

        // Perto da Guardiã: A abre o diálogo; sticks somem; B fecha.
        await WaitAsync(() => GuardAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()")), "chega à Guardiã", 30_000, 1000);
        await page.Locator(".ultima-hint").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        // A e B respondem a pointerdown: um click sintético nunca os dispara.
        await PressAsync(page, "touch-action");
        await page.Locator(".ultima-dialog").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });

        var dialog = await MeasureAsync(page);
        Check(!dialog.Touch.ContainsKey("#move-stick") && !dialog.Touch.ContainsKey("#look-stick"), "diálogo: sticks ocultos enquanto aberto", dialog.Touch.Keys);
        Check(dialog.Touch.GetValueOrDefault("#touch-action") is { W: >= 68 } && dialog.Touch.GetValueOrDefault("#touch-cancel") is { W: >= 56 },
            "diálogo: A/B continuam ≥68/56", dialog.Touch);
        var line = await page.EvaluateAsync<string>("() => { const el = document.querySelector('.ultima-dialog__line, .ultima-dialog'); return el ? el.textContent.trim().slice(0, 80) : ''; }");
        Check(line.Trim().Length > 3, "diálogo: texto visível/legível", line);
        var fontSize = await page.EvaluateAsync<double>("() => { const el = document.getElementById('dialog-input'); return el ? parseFloat(getComputedStyle(el).fontSize) : 0; }");
        Check(fontSize >= 16, "diálogo: campo ≥16px (sem auto-zoom iOS)", fontSize);
        await ShotAsync(page, "retrato-dialogo");

        // teclado virtual simulado: a altura encolhe para 500
        await page.SetViewportSizeAsync(390, 500);
        await Task.Delay(700);
        var keyboard = await MeasureAsync(page);
        Check(keyboard.Rects.GetValueOrDefault(".ultima-dialog") is { } sheet && sheet.Y + sheet.H <= 501,
            "diálogo com teclado (390x500): continua na tela", keyboard.Rects.GetValueOrDefault(".ultima-dialog"));
        await page.SetViewportSizeAsync(390, 844);
        await Task.Delay(2500);   // render=main: o redimensionamento do motor trava a thread principal por alguns segundos

        Check(await CloseAsync(page, "touch-cancel", ".ultima-dialog"), "retrato: B fecha o diálogo");
        await ShotAsync(page, "retrato-dialogo-fechado");

        // menu abre pelo fab; a folha cabe e rola; os alvos têm ≥48 px; fecha por toque
        await page.EvaluateAsync("() => document.getElementById('ultima-menu-fab').click()");
        await page.Locator(".game-shell.ultima-menu-open .ultima-menu").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 20_000 });
        await Task.Delay(400);
        var menu = await MeasureAsync(page);
        Check(menu.Rects.GetValueOrDefault(".ultima-menu") is { } folha && folha.H <= 844 && folha.W <= 390 && folha.X >= -1 && folha.Y >= -1,
            "menu: cabe no viewport", menu.Rects.GetValueOrDefault(".ultima-menu"));
        Check(menu.SmallTouchTargets.Length == 0, "menu: alvos ≥48px dentro", menu.SmallTouchTargets);
        Log(new
        {
            menuScrollsInternally = await page.EvaluateAsync<bool>(
                "() => { const el = document.querySelector('.ultima-menu'); return !!el && (el.scrollHeight > el.clientHeight + 8 || getComputedStyle(el).overflowY === 'auto'); }"),
        });
        await ShotAsync(page, "retrato-menu");
        var shut = false;
        for (var attempt = 0; attempt < 4 && !shut; attempt++)
        {
            await page.EvaluateAsync("() => { const el = document.querySelector('.ultima-menu__close, .ultima-menu-backdrop'); if (el) el.click(); }");
            shut = await UntilAsync(() => GoneAsync(page, ".game-shell.ultima-menu-open"), 15_000, 500);
        }
        Check(shut, "menu: fecha por toque e volta à tela limpa");
        await JournalFromMenuAsync(page);   // journal opened from the sheet: MobileLayout.Journal.cs
        var verdict = await conflicts.ClassifyAsync(errors);
        Check(verdict.Failures.Length == 0, "retrato: console sem erros", verdict);
    }
    // ---------- desktop: sem controles de toque, WASD, mouse, E/Esc e painel ----------

    private static async Task DesktopAsync(IPage page, Layout layout, CommandConflicts conflicts, ConcurrentQueue<string> errors)
    {
        Check(!layout.Touch.ContainsKey("#move-stick") && !layout.Touch.ContainsKey("#touch-action"), "desktop: sticks ocultos", layout.Touch.Keys);
        CheckDesktopBaseline(layout);
        foreach (var name in new[] { ".ultima-status", ".ultima-panel-toggle" })
            Check(layout.Rects.GetValueOrDefault(name) is { } r && r.X >= -1 && r.Y >= -1 && r.X + r.W <= 1281 && r.Y + r.H <= 721,
                $"desktop: {name} dentro da tela", layout.Rects.GetValueOrDefault(name));

        var start = await PlayerAsync(page);
        await page.Keyboard.DownAsync("w");
        Position? moved = null;
        await UntilAsync(async () => Distance(start, moved = await PlayerAsync(page)) > 1.5, 25_000, 1000);
        await page.Keyboard.UpAsync("w");
        Check(Distance(start, moved) > 1, "desktop: WASD anda", new { start, moved });

        var yaw0 = await CameraAsync(page);
        await page.Mouse.MoveAsync(640, 300);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(760, 300, new() { Steps = 8 });
        await page.Mouse.UpAsync();
        await Task.Delay(600);
        var yaw1 = await CameraAsync(page);
        Check(Turned(yaw0, yaw1, 0.01), "desktop: câmera com mouse", new { yaw0, yaw1 });

        await WaitAsync(() => GuardAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()")), "chega à Guardiã", 30_000, 1000);
        await page.Locator(".ultima-hint").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.PressAsync("e");
        await page.Locator(".ultima-dialog").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        var closed = false;
        for (var attempt = 0; attempt < 4 && !closed; attempt++)
        {
            await page.Keyboard.PressAsync("Escape");
            closed = await UntilAsync(() => GoneAsync(page, ".ultima-dialog"), 15_000, 500);
        }
        Check(closed, "desktop: Esc fecha o diálogo");

        await page.GetByRole(AriaRole.Button, new() { Name = "Abrir painel do jogo", Exact = true }).ClickAsync();
        await page.Locator(".ultima-panel").WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 20_000 });
        await ShotAsync(page, "desktop-painel");
        var verdict = await conflicts.ClassifyAsync(errors);
        Check(verdict.Failures.Length == 0, "desktop: console sem erros", verdict);
    }

    // A linha de base de 22/11 (decisions/ui-mobile-baseline.json) é de antes do layout mobile: o
    // desktop não pode ter se deslocado por causa dele. A altura do cartão de status varia com o
    // texto dinâmico; o restante precisa coincidir até 1 px.
    private static void CheckDesktopBaseline(Layout layout)
    {
        var file = Path.Combine(AppContext.BaseDirectory, "ui-mobile-baseline.json");
        using var baseline = JsonDocument.Parse(File.ReadAllText(file));
        var rects = baseline.RootElement.GetProperty("views").GetProperty("desktop").GetProperty("rects");
        foreach (var name in new[] { ".ultima-status", ".ultima-panel-toggle" })
        {
            var expected = rects.GetProperty(name);
            var actual = layout.Rects[name];
            double Baseline(string key) => expected.GetProperty(key).GetDouble();
            var same = Math.Abs(Baseline("x") - actual.X) <= 1 && Math.Abs(Baseline("y") - actual.Y) <= 1 &&
                      Math.Abs(Baseline("w") - actual.W) <= 1 &&
                      Math.Abs(Baseline("h") - actual.H) <= (name == ".ultima-status" ? 60 : 1);
            Check(same, $"desktop: retângulo igual à linha de base {name}", new { baseline = expected.GetRawText(), actual });
        }
    }
}
