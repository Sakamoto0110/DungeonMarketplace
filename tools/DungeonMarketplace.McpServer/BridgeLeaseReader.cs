using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Qualification;

namespace DungeonMarketplace.McpTools;

/// <summary>Metadata/file binding only: never loads assemblies or exposes reflection/evaluation as a tool.</summary>
internal static class BridgeLeaseReader
{
    internal static async Task<BridgeLease> ReadAndVerifyAsync(string path)
    {
        var full = Path.GetFullPath(path);
        var allowedRoots = new[] { "mcp-navigation-history-20261128-01", "stock-inline-restock-20261128-01", "catalog-allocation-20261128-01", "nekolib-2-migration-20261128-01" }.Select(name => Path.Combine("C:\\Users\\Nekovih\\dev\\DungeonMarketplace", "qualification", "desktop", name) + Path.DirectorySeparatorChar);
        if (!allowedRoots.Any(root => full.StartsWith(root, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Qualification lease path required.");
        var bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(full), null, DataProtectionScope.CurrentUser);
        BridgeLease descriptor;
        try { descriptor = JsonSerializer.Deserialize<BridgeLease>(bytes)!; } finally { CryptographicOperations.ZeroMemory(bytes); }
        using var process = Process.GetProcessById(descriptor.Pid);
        if (process.HasExited || !string.Equals(process.MainModule?.FileName, descriptor.Executable, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Bridge process identity mismatch.");
        await using (var image = File.OpenRead(descriptor.Executable))
            if (Convert.ToHexString(await SHA256.HashDataAsync(image)) != descriptor.ExecutableSha256) throw new InvalidOperationException("Bridge apphost identity mismatch.");
        var expected = new[] { "DungeonMarketplace.Desktop.dll", "DungeonMarketplace.Core.dll", "DungeonMarketplace.Persistence.dll", "DungeonMarketplace.Integrations.dll" };
        if (descriptor.ManagedAssemblies.Count != 4 || expected.Any(name => descriptor.ManagedAssemblies.Count(row => Path.GetFileName(row.Path) == name) != 1)) throw new InvalidOperationException("Four exact consumer assembly identities required.");
        foreach (var binding in descriptor.ManagedAssemblies)
        {
            if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(binding.Path)), Path.GetDirectoryName(descriptor.Executable), StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Managed file outside publication.");
            await using var file = File.OpenRead(binding.Path);
            if (Convert.ToHexString(await SHA256.HashDataAsync(file)) != binding.Sha256) throw new InvalidOperationException("Managed consumer SHA256 mismatch.");
            file.Position = 0; using var pe = new PEReader(file); var metadata = pe.GetMetadataReader();
            if (metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString("D") != binding.LoadedModuleVersionId) throw new InvalidOperationException("Disk and loaded consumer MVID mismatch.");
        }
        return descriptor;
    }
}
