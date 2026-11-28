using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DialogLogLive
{
    /// <summary>
    /// Respostas HTTP a partir de 400 e mensagens de erro do console. O jogo trata algumas respostas
    /// (reentrada de sessão, limite de comandos, falta de IA) e o Chromium registra o recurso no console
    /// de qualquer jeito: cada mensagem de recurso precisa corresponder a uma resposta observada, e
    /// cada resposta precisa ter um motivo conhecido. Os conflitos da rota de comandos ficam com o
    /// CommandConflicts. O resto falha.
    /// </summary>
    private sealed class Traffic(IPage page, string apiBase, string strip)
    {
        private static readonly Regex ResourceError = new(@"^Failed to load resource: the server responded with a status of (\d+)", RegexOptions.CultureInvariant);
        private static readonly Regex SourcePosition = new(@":\d+:\d+$", RegexOptions.CultureInvariant);
        private static readonly Regex Noise = new("favicon|wllama|React DevTools|WebGPU|webkitExitFullscreen", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex Conflict = CommandConflicts.Notice;
        private readonly ConcurrentQueue<string> _errors = new();
        private readonly ConcurrentQueue<Task<BadResponse>> _bad = new();
        private long _leftAt;

        internal Traffic Start()
        {
            page.PageError += (_, error) => _errors.Enqueue(error);
            page.Console += (_, message) =>
            {
                // No Playwright para .NET a localização vem como "url:linha:coluna"; no erro de recurso é a URL.
                if (message.Type == "error")
                    _errors.Enqueue($"{message.Text} <<{SourcePosition.Replace(message.Location ?? "", "")}>>");
            };
            page.Response += (_, response) =>
            {
                if (response.Status >= 400) _bad.Enqueue(Note(response));
            };
            return this;
        }

        /// <summary>Descarta o que uma rodada que estagnou deixou: depois da recarga só conta o novo.</summary>
        internal void Reset()
        {
            _errors.Clear();
            _bad.Clear();
        }

        /// <summary>Momento em que o ensaio derruba a sessão: o que vier depois é efeito da saída.</summary>
        internal void Leave() => _leftAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        internal string[] Errors() => [.. _errors];

        private async Task<BadResponse> Note(IResponse response)
        {
            string? error = null;
            try { error = (await response.JsonAsync())?.GetProperty("error").GetString(); }
            catch (Exception) { /* corpo ilegível conta como falha */ }
            return new(response.Status, response.Request.Method,
                response.Url.StartsWith(apiBase, StringComparison.Ordinal) ? response.Url[apiBase.Length..] : new Uri(response.Url).PathAndQuery,
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), error);
        }

        internal async Task<bool> SeenAsync(int status, string path)
        {
            var seen = await Task.WhenAll(_bad);
            return seen.Any(response => response.Status == status && Route(response.Path) == path);
        }

        /// <summary>Mensagens de conflito na rota de comandos, para o observador decidir com a resposta.</summary>
        internal Task<string[]> ConflictNoticesAsync() => Task.FromResult(_errors.Where(error => Conflict.IsMatch(error)).ToArray());

        private static bool IsConflict(BadResponse response) =>
            response.Status == 409 && Route(response.Path) == "/v1/game/command";

        private string? Reason(BadResponse response)
        {
            var path = Route(response.Path);
            if (response.Status == 401 && path is "/v1/game/events" or "/v1/game/state") return "reentrada de sessão";
            if (response.Status == 401 && path == "/v1/game/command" && _leftAt > 0 && response.At >= _leftAt) return "saída da sessão";
            if (response.Status == 429 && path == "/v1/game/command") return "limite de comandos";
            if (response.Status == 503 && path == "/v1/game/garden/dialog" && response.Error == "ai_unavailable") return "servidor sem IA";
            return null;
        }

        internal async Task<(string[] Failures, string[] Tolerated)> VerdictAsync()
        {
            var bad = await Task.WhenAll(_bad);
            var failures = new List<string>();
            var tolerated = new List<string>();
            foreach (var response in bad)
            {
                if (IsConflict(response)) continue;
                if (Reason(response) is { } reason) tolerated.Add($"{response.Status} {response.Method} {Route(response.Path)}: {reason}");
                else failures.Add($"{response.Status} {response.Method} {response.Path} {response.Error}");
            }
            foreach (var error in _errors)
            {
                if (Noise.IsMatch(error) || Conflict.IsMatch(error)) continue;
                var match = ResourceError.Match(error);
                if (match.Success)
                {
                    var status = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                    if (bad.Any(response => response.Status == status && Route(response.Path) == Route(Normalize(error)))) continue;
                }
                failures.Add(error);
            }
            return ([.. failures], [.. tolerated]);
        }

        /// <summary>Caminho da mensagem de console, na mesma base dos caminhos das respostas.</summary>
        private string Normalize(string message)
        {
            var location = message[(message.LastIndexOf("<<", StringComparison.Ordinal) + 2)..];
            location = location.EndsWith(">>", StringComparison.Ordinal) ? location[..^2] : location;
            var path = Uri.TryCreate(location, UriKind.Absolute, out var uri) ? uri.PathAndQuery : location;
            return path.StartsWith(strip, StringComparison.Ordinal) ? path[strip.Length..] : path;
        }

        private static string Route(string url) => url.Split('?')[0];
    }
}
