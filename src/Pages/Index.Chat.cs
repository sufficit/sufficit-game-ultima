using Microsoft.JSInterop;

namespace Ultima.Pages;

public partial class Index
{
    private bool _chatOpen, _startChatOpen, _chatPreviews;
    private string _chatDraft = string.Empty;
    private readonly List<ChatMessage> _chat = [], _recentChat = [];

    private Task SetChatStartupAsync(bool value)
    {
        _startChatOpen = value;
        return SaveLocalPreferencesAsync();
    }

    private Task SetChatPreviewsAsync(bool value)
    {
        _chatPreviews = value;
        if (!value) _recentChat.Clear();
        return SaveLocalPreferencesAsync();
    }

    private async Task SendChatAsync()
    {
        var text = _chatDraft.Trim();
        if (text.Length == 0) return;
        _chatDraft = string.Empty;
        AddChat("Você", text);
        await JS.InvokeVoidAsync("game.net.sendChat", text);
    }

    private void AddChat(string from, string text)
    {
        var message = new ChatMessage(from.Length > 40 ? from[..40] : from, text.Length > 300 ? text[..300] : text);
        _chat.Add(message);
        if (_chat.Count > 30) _chat.RemoveAt(0);
        if (!_chatPreviews) return;
        if (_recentChat.Count == 3) _recentChat.RemoveAt(0);
        _recentChat.Add(message);
        _ = ExpireChatPreviewAsync(message, _browserLifetime.Token);
    }

    private async Task ExpireChatPreviewAsync(ChatMessage message, CancellationToken token)
    {
        try { await Task.Delay(TimeSpan.FromSeconds(6), token); }
        catch (OperationCanceledException) { return; }
        await InvokeAsync(() =>
        {
            if (_recentChat.RemoveAll(item => ReferenceEquals(item, message)) > 0)
                StateHasChanged();
        });
    }
}
