using System.Runtime.InteropServices;
using System.Text.Json;

namespace DungeonMarketplace.FoundationProbe;

internal static class Program
{
    [STAThread]
    private static async Task<int> Main(string[] arguments)
    {
        if (arguments.Length < 2)
        {
            Console.Error.WriteLine("Usage: FoundationProbe providers <run-directory> <fixture-directory> | wpf <exe> <run-directory>");
            return 2;
        }
        try
        {
            return arguments[0] switch
            {
                "providers" when arguments.Length == 3 => await ProviderChecks.RunAsync(arguments[1], arguments[2]),
                "wpf" when arguments.Length == 3 => await WpfSmokeRunner.RunAsync(arguments[1], arguments[2]),
                _ => 2
            };
        }
        catch (Exception exception)
        {
            // Provider exceptions may contain connection data; only structural codes leave this boundary.
            Console.Error.WriteLine(JsonSerializer.Serialize(new { Passed = false, SafeError = exception.GetType().Name,
                exception.HResult, Runtime = RuntimeInformation.FrameworkDescription }));
            return 1;
        }
    }

    internal static async Task WriteAsync(string path, object report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    }
}
