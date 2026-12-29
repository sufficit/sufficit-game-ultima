using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The collision scenario on the Graphics scene: what stops the player, what lets the player through and how bodies
/// keep apart. It advances the scene at a fixed 1/60 s step and keeps the limits of <see cref="WorldCollision"/>.
/// The arm overlap, the stumble pose and the sole contact on the log stay with the Babylon.js scenario.
/// </summary>
internal sealed class GraphicsCollision(IPage page)
{
    private static readonly WorldEdit Tree = new("place", "browser-tree", "flora.pine", 0, 2, 0, 1);

    internal async Task RunAsync()
    {
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.GotoAsync(GameUrl());
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () => await ReadAsync<string?>(page,
            "async () => (await globalThis.game?.models?.status())?.skinPreview") == "ready", "The dressed avatar did not load.");
        await WaitAsync(async () => await ReadAsync<bool>(page,
            "async () => (await game.build.state())?.chunks >= 25"), "The ground did not load.");
        Check(await page.EvaluateAsync<string>("() => game.mode") == Mode, "Expected renderer mode", Mode);
        await page.Locator("#game-canvas").FocusAsync();
        try
        {
            await PropsAsync();
            await BodiesAsync();
        }
        finally { await FramesAsync(0); }
        Check(errors.IsEmpty, "Browser errors in the collision scenario.", errors);
        Log(new { build, mode = Mode, collision = true });
    }

    private async Task PropsAsync()
    {
        var blocked = await PastPropAsync(Tree, 69);
        // A low branch reaches about 1.2 m out of the trunk on this side and blocks at head height.
        Check(blocked.Z is > .6 and < 1.61, "A branch or the trunk of the pine stops the player.", blocked);

        // The stump has no branches, so only its round side guides the player.
        var round = Tree with { Uid = "browser-round", Asset = "prop.stump", Scale = 1.45 };
        await PlaceAsync(round);
        await WalkAsync(["w"], 69);
        var slide = await WalkAsync(["w", "d"], 27);
        await RemoveAsync(round.Uid);
        Check(slide.X > .45 && slide.Z > 2, "The player slides around a stump.", slide);

        await ResetAsync();
        var free = await WalkAsync(["w"], 49);
        Check(free.Z > 2.65, "Removing the tree frees the path.", free);
        var soft = await PastPropAsync(Tree with { Uid = "browser-soft", Asset = "flora.fern" });
        Check(soft.Z > 2.65, "A fern lets the player through.", soft);
        var stump = await PastPropAsync(Tree with { Uid = "browser-stump", Asset = "prop.stump", Scale = 1.45 });
        Check(stump.Z is > .7 and < 1.55, "A stump is solid.", stump);
        var rock = await PastPropAsync(Tree with { Uid = "browser-rock", Asset = "rock.boulder2" });
        Check(rock.Z is > .45 and < 1.7, "A boulder is solid.", rock);
        var highLog = await PastPropAsync(Tree with { Uid = "browser-high-log", Asset = "prop.log", Scale = .95 });
        Check(highLog.Z is > .5 and < 1.55 && highLog.Y < .19, "A log above the knee blocks.", highLog);
        Log(new { blocked, slide, free, soft, stump, rock, highLog });

        await PlaceAsync(Tree with { Uid = "browser-log", Asset = "prop.log", Scale = .56 });
        var peak = 0d;
        var end = await WithKeysAsync(["w"], false, async () =>
        {
            var at = await PositionAsync();
            for (var frame = 0; frame < 600 && at.Z <= 3.2; frame += 2)
            {
                await FramesAsync(2);
                at = await PositionAsync();
                if (at.Z is > 1.4 and < 2.6) peak = Math.Max(peak, at.Y);
            }
            return at;
        });
        await FramesAsync(18);
        var landed = await PositionAsync();
        await RemoveAsync("browser-log");
        Log(new { stepOver = new { peak, end, landed } });
        Check(end.Z > 3.2 && landed.Y < .19, "The player steps over a low log and returns to the ground.", new { peak, end, landed });
    }

    private async Task BodiesAsync()
    {
        await ResetAsync();
        await AddRemoteAsync("contact-a", 0, 3);
        await AddRemoteAsync("contact-b", 0, 3);
        await FramesAsync(60);
        var (a, b) = (await RemoteAsync("contact-a"), await RemoteAsync("contact-b"));
        Check(a is not null && b is not null && Math.Abs(a.Z - 3) <= .65 && Math.Abs(b.Z - 3) <= .65 &&
            Distance(a, b) is >= .33 and <= .69, "Two bodies at one spot move apart.", new { a, b });
        await RemoveRemoteAsync("contact-b");

        var front = await WalkAsync(["w"], 120);
        a = await RemoteAsync("contact-a");
        Log(new { a, b, front });
        Check(front.Z is >= 2 and <= 2.85 && Distance(front, a!) >= .33, "A sprint stops at the other body.", new { front, a });
        var beside = await TraverseAsync("d", 144, at => at.X > .85);
        var around = await TraverseAsync("w", 120, at => at.Z > 3.7);
        Check(beside.X > .8 && around.Z > 3.7, "The player can walk around the other body.", new { beside, around });
        await RemoveRemoteAsync("contact-a");

        await ResetAsync();
        await AddRemoteAsync("contact-side", 1.8, 0);
        await FramesAsync(2);
        var side = await TraverseAsync("d", 108, at => at.X >= 1.66);
        Check(side.X is > 1 and < 1.66, "The player reaches the lateral body without passing through.", side);
        await RemoveRemoteAsync("contact-side");

        await ResetAsync();
        await AddRemoteAsync("contact-gap-left", -.60, 2.65);
        await AddRemoteAsync("contact-gap-right", .60, 2.65);
        await FramesAsync(2);
        var gap = await TraverseAsync("w", 168, at => at.Z > 3.45);
        Check(gap.Z > 3.45 && Math.Abs(gap.X) < .15, "The player fits between two separate bodies.", gap);
        await RemoveRemoteAsync("contact-gap-left");
        await RemoveRemoteAsync("contact-gap-right");
        Log(new { beside, around, side, gap });
    }

    private async Task<Position> PastPropAsync(WorldEdit prop, int frames = 51)
    {
        await PlaceAsync(prop);
        var position = await WalkAsync(["w"], frames);
        await RemoveAsync(prop.Uid);
        return position;
    }

    // The asset may load on demand, which needs real time as well as frames.
    private async Task PlaceAsync(WorldEdit prop)
    {
        await ResetAsync();
        await ApplyAsync(prop);
        await WaitAsync(async () =>
        {
            await FramesAsync(1);
            return await ReadAsync<bool>(page, "async id => !!(await game.probe('glb.get', id))", prop.Asset);
        }, $"The asset {prop.Asset} did not load.");
        await FramesAsync(18);
    }

    private async Task<Position> WalkAsync(string[] keys, int frames)
    {
        await WithKeysAsync(keys, true, async () => { await FramesAsync(frames); return true; });
        await FramesAsync(18);
        return await PositionAsync();
    }

    private Task<Position> TraverseAsync(string key, int budget, Func<Position, bool> reached) => WithKeysAsync([key], false, async () =>
    {
        var at = await PositionAsync();
        for (var frame = 0; frame < budget && !reached(at); frame += 2)
        {
            await FramesAsync(2);
            at = await PositionAsync();
        }
        return at;
    });

    private async Task<T> WithKeysAsync<T>(string[] keys, bool sprint, Func<Task<T>> action)
    {
        string[] pressed = sprint ? ["Shift", .. keys] : keys;
        foreach (var key in pressed) await page.Keyboard.DownAsync(key);
        try { return await action(); }
        finally { foreach (var key in Enumerable.Reverse(pressed)) await page.Keyboard.UpAsync(key); }
    }

    private async Task ResetAsync()
    {
        await page.EvaluateAsync("() => game.resetPlayer()");
        await FramesAsync(18);
    }

    private Task<bool> FramesAsync(int count) => ReadAsync<bool>(page, "count => game.probe('step', count)", count);
    private Task<Position> PositionAsync() => ReadAsync<Position>(page, "() => game.probe('playerState')");
    private Task<Position?> RemoteAsync(string id) => ReadAsync<Position?>(page, "id => game.probe('remotePose', id)", id);
    private Task ApplyAsync(object edit) =>
        page.EvaluateAsync("op => game.applyWorldOp(JSON.parse(op))", JsonSerializer.Serialize(edit, Json));
    private Task RemoveAsync(string uid) => ApplyAsync(new { kind = "remove", uid });
    private Task AddRemoteAsync(string id, double x, double z) => page.EvaluateAsync(
        "p => { game.addRemote(p.id, p.id); game.updateRemote(p.id, p.x, p.z, 0); }", new { id, x, z });
    private Task RemoveRemoteAsync(string id) => page.EvaluateAsync("id => game.removeRemote(id)", id);
    private static double Distance(Position a, Position b) => double.Hypot(a.X - b.X, a.Z - b.Z);
}
