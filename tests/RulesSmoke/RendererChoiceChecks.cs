using Ultima.Browser;

/// <summary>The address rule that picks the renderer on the game page and on the environment page.</summary>
internal static class RendererChoiceChecks
{
    internal static void Run(Action<string, bool> Check)
    {
        const string graphics = "graphics", babylon = "babylon";
        static bool IsGraphics(string query, string deploymentDefault) =>
            RendererChoice.IsGraphics(new Uri("https://game.invalid/" + query), deploymentDefault);

        Check("renderer follows the deployment default when the address does not choose",
            IsGraphics("?live=0&rede=0", graphics) && !IsGraphics("", babylon));
        Check("renderer parameter chooses over the default and over the Babylon.js switches",
            !IsGraphics("?renderer=babylon", graphics) && IsGraphics("?renderer=graphics&gpu=0&render=main", babylon));
        Check("addresses written for Babylon.js keep it under a Sufficit.Graphics default",
            !IsGraphics("?render=main", graphics) && !IsGraphics("?gpu=0", graphics) &&
            !IsGraphics("?live=0&rede=0&render=main&gpu=0", graphics));
    }
}
