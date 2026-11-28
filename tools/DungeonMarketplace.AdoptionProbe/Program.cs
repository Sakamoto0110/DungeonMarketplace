global using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace DungeonMarketplace.AdoptionProbe;

internal static class Program
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = true };
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 4 || File.Exists(args[3])) return 2;
        var publication = Path.GetFullPath(args[1]); var destination = Path.GetFullPath(args[3]);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var bindings = new List<object>();
        try
        {
            foreach (var assembly in new[] { typeof(Core.ProductSnapshot).Assembly, typeof(Persistence.FreshDemoProvisioner).Assembly, typeof(Integrations.DndCatalogSource).Assembly, typeof(Desktop.OperationsRuntime).Assembly })
            {
                var delivered = Path.Combine(publication, Path.GetFileName(assembly.Location));
                var loadedHash = Hash(assembly.Location); var deliveredHash = Hash(delivered);
                bindings.Add(new { assembly.FullName, LoadedPath = assembly.Location, LoadedSha256 = loadedHash, DeliveredPath = delivered, DeliveredSha256 = deliveredHash });
                if (loadedHash != deliveredHash) throw new InvalidOperationException("Loaded Release bytes differ from the requested publication.");
            }
            object result = args[0] switch
            {
                "regressions" => ReleaseRegressions.Run(Path.GetDirectoryName(destination)!),
                "query" => QueryExperiment.Run(args[2]).GetAwaiter().GetResult(),
                "identity" => IdentityExperiment.Run(args[2]).GetAwaiter().GetResult(),
                "resources" => ConsumerResources(publication, Path.GetFullPath(args[2])),
                _ => throw new ArgumentException("Unknown bounded probe mode.")
            };
            File.WriteAllText(destination, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = true, Mode = args[0], Pid = Environment.ProcessId, Bindings = bindings, Result = result }, Json));
            Console.WriteLine("ADOPTION_PROBE_PASS " + args[0]); return 0;
        }
        catch (Exception exception)
        {
            File.WriteAllText(destination, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = false, Mode = args[0], Bindings = bindings, ErrorType = exception.GetType().FullName, SafeError = exception is ProbeAssertion ? exception.Message : "Probe failed; no secret-bearing exception message persisted." }, Json));
            Console.WriteLine("ADOPTION_PROBE_FAIL " + args[0] + " " + exception.GetType().Name); return 1;
        }
    }
    internal static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    private static object ConsumerResources(string publication, string previous)
    {
        var rows = new List<object>();
        foreach (var name in new[] { "DungeonMarketplace.Core.dll", "DungeonMarketplace.Persistence.dll", "DungeonMarketplace.Integrations.dll", "DungeonMarketplace.Desktop.dll" })
        {
            string[] Read(string file) { using var stream = File.OpenRead(file); using var pe = new System.Reflection.PortableExecutable.PEReader(stream); var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe); return metadata.ManifestResources.Select(handle => metadata.GetString(metadata.GetManifestResource(handle).Name)).Order().ToArray(); }
            var current = Read(Path.Combine(publication, name)); var old = Read(Path.Combine(previous, name));
            Require(current.SequenceEqual(old), "Consumer manifest resource names must remain stable.");
            rows.Add(new { Name = name, Current = current, Previous = old, Equal = true });
        }
        return new { Passed = true, Rows = rows };
    }
    internal static void Require(bool condition, string explanation) { if (!condition) throw new ProbeAssertion(explanation); }
}
internal sealed class ProbeAssertion(string message) : Exception(message);
