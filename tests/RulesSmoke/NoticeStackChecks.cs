using Ultima.Rules;

// A repeated message is counted on the one already on screen; the game is not covered by copies of it.
internal static class NoticeStackChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var start = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        DateTime At(double seconds) => start.AddSeconds(seconds);
        var stack = new NoticeStack();
        for (var i = 0; i < 5; i++) stack.Add("near", "info", At(i + 4), At(i));
        check("Five equal messages are one message counted five times", stack.Items.Count == 1 && stack.Items[0].Count == 5);
        stack.Expire(At(7.9));
        check("Each repetition renews the time of the message", stack.Items.Count == 1 && stack.NextExpiry == At(8));
        stack.Add("other", "info", At(11.9), At(7.9));
        stack.Add("near", "danger", At(11.9), At(7.9));
        check("Another text or another tone is another message", stack.Items.Count == 3 && stack.Items[1].Count == 1);
        stack.Expire(At(8));
        check("A message leaves when its time ends", stack.Items.Count == 2 && stack.Items[0].Message == "other");
        stack.Add("near", "info", At(13), At(9));
        check("A message that had left starts again at one", stack.Items[^1].Count == 1);

        var held = stack.Items[^1].Id;
        stack.Hold(held, true, At(10));
        stack.Expire(At(60));
        check("A held message stays while the others leave", stack.Items.Count == 1 && stack.Items[0].Id == held && stack.NextExpiry is null);
        stack.Hold(held, false, At(60));
        check("A released message has its full time again", stack.NextExpiry == At(64));
        stack.Dismiss(held);
        check("A closed message leaves at once", stack.Items.Count == 0 && stack.NextExpiry is null);

        for (var i = 0; i < 7; i++) stack.Add($"m{i}", "info", At(104), At(100));
        check("At most five different messages stay, the newest ones", stack.Items.Count == NoticeStack.Capacity && stack.Items[0].Message == "m2");
    }
}
