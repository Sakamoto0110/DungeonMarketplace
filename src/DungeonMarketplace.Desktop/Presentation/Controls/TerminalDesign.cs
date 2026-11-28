using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal static class TerminalDesign
{
    internal static SolidColorBrush Brush(string color) => (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
    internal static TextBlock Text(string value, double size = 16, string color = "#F5E6CB", bool bold = false) => new() { Text = value, FontSize = size, Foreground = Brush(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
    internal static TextBlock Heading(string value, double size = 32) { var text = Text(value, size, "#FFF2D9", true); text.FontFamily = new FontFamily("Georgia"); return text; }
    internal static Button Button(string title, Func<Task> action, bool primary = false) => new()
    {
        Content = title, FontSize = 16, MinHeight = 48, Padding = new Thickness(20, 11, 20, 11),
        Background = Brush(primary ? "#EDAF3C" : "#301D0D"), Foreground = Brush(primary ? "#261600" : "#FFF1D4"),
        BorderBrush = Brush(primary ? "#EDAF3C" : "#9B713D"), Command = new NekoLib.Mvvm.RelayCommand(() => _ = Ui.Model.Run(action))
    };
    internal static async Task<BitmapSource?> ImageAsync(ProductSnapshot product, CancellationToken token)
    {
        var image = product.CatalogVariants.Select(variant => variant.Image).FirstOrDefault(candidate => candidate.Status == CatalogImageStatus.Verified);
        if (image is null) return null;
        var path = await Ui.Model.Runtime.Media.ResolveVerifiedPathAsync(image, token); if (path is null) return null;
        var bytes = await File.ReadAllBytesAsync(path, token); if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(image.Sha256, StringComparison.OrdinalIgnoreCase)) return null;
        using var stream = new MemoryStream(bytes); var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.DecodePixelWidth = 160; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); return bitmap;
    }
}
