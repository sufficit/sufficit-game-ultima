using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Ultima.Pages;

internal sealed record LocalPreferences(bool DevHud, bool WindowContrast, bool WorkshopOpen,
    double BrushRadius, double UploadScale, string? PaintMaterial, string? BuildAsset,
    bool StartChatOpen = false, bool ChatPreviews = false);
