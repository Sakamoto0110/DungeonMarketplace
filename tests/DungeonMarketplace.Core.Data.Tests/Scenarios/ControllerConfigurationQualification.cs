using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal static class ControllerConfigurationQualification
{
    internal static string Stage { get; private set; } = "Starting";
    internal static async Task<object> RunAsync(string work, string emulator)
    {
        var expectedHash = "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477";
        Check.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(emulator))), "Pinned emulator release identity");
        var defaults = await ControllerConnectionSettings.LoadAsync(work);
        Check.Equal("COM6", defaults.Spring.Endpoint, "Default Spring COM");
        Check.Equal("COM3", defaults.Locker.Endpoint, "Default Locker COM");
        var results = new List<object>();
        foreach (var kind in new[] { ControllerConnectionKind.Tcp, ControllerConnectionKind.NamedPipe })
        {
            Stage = kind + ": settings";
            var folder = Path.Combine(work, kind.ToString()); Directory.CreateDirectory(folder);
            var listeners = new[] { new TcpListener(IPAddress.Loopback, 0), new TcpListener(IPAddress.Loopback, 0) };
            foreach (var listener in listeners) listener.Start();
            var ports = listeners.Select(listener => ((IPEndPoint)listener.LocalEndpoint).Port).ToArray();
            foreach (var listener in listeners) listener.Stop();
            var tcp = kind == ControllerConnectionKind.Tcp;
            var settings = new ControllerConnectionSettings(1,
                new("PCB-A", kind, tcp ? "127.0.0.1" : "pcb-a", tcp ? ports[0] : 0),
                new("PCB-B", kind, tcp ? "127.0.0.1" : "pcb-b", tcp ? ports[1] : 0));
            await settings.SaveAsync(folder);
            Check.Equal(settings, await ControllerConnectionSettings.LoadAsync(folder), "Saved controller settings reopen without reset");
            var saved = await File.ReadAllBytesAsync(Path.Combine(folder, ControllerConnectionSettings.FileName));
            var invalid = settings with { Spring = settings.Spring with { Address = "" } };
            try { await invalid.SaveAsync(folder); throw new AssertionFailure("Incomplete configuration was accepted"); }
            catch (ArgumentException) { }
            Check.True(saved.SequenceEqual(await File.ReadAllBytesAsync(Path.Combine(folder, ControllerConnectionSettings.FileName))), "Invalid save preserves the previous configuration");
            var start = new ProcessStartInfo(emulator) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden };
            start.Environment.Remove("NEKOLIB_SQLSERVER_PASSWORD"); start.Environment.Remove("SQLCMDPASSWORD");
            foreach (var argument in tcp ? new[] { "--port-a", ports[0].ToString(), "--port-b", ports[1].ToString() } : new[] { "--pipe" }) start.ArgumentList.Add(argument);
            foreach (var argument in new[] { "--power", "all", "--no-main" }) start.ArgumentList.Add(argument);
            using var process = Process.Start(start) ?? throw new IOException("Could not start the isolated release emulator.");
            try
            {
                Stage = kind + ": process identity";
                var startup = Stopwatch.StartNew();
                var imageReady = false;
                while (!imageReady && startup.Elapsed < TimeSpan.FromSeconds(5))
                {
                    process.Refresh();
                    if (process.HasExited) throw new AssertionFailure("Isolated emulator startup exit " + process.ExitCode);
                    try { imageReady = string.Equals(process.MainModule?.FileName, emulator, StringComparison.OrdinalIgnoreCase); }
                    catch (System.ComponentModel.Win32Exception) { }
                    if (!imageReady) await Task.Delay(50);
                }
                Check.True(imageReady, "Emulator process image is available before creating its verified anchor");
                var anchor = new ProcessSerialAnchor(process.Id, emulator, expectedHash);
                await using var adapter = new SerialControllerAdapter(settings.Boards(folder), anchor);
                Stage = kind + ": controller identity";
                var statuses = new List<Core.BoardStatus>();
                foreach (var board in new[] { "PCB-A", "PCB-B" })
                {
                    Core.BoardStatus? status = null;
                    var deadline = Stopwatch.StartNew();
                    do
                    {
                        if (process.HasExited) throw new IOException("Isolated emulator exited before identification.");
                        status = await adapter.ProbeAsync(board);
                        if (!status.Ready) await Task.Delay(150);
                    } while (!status.Ready && deadline.Elapsed < TimeSpan.FromSeconds(8));
                    Check.True(status.Ready, kind + " real release identity " + board);
                    Check.Equal(board == "PCB-A" ? 16 : 25, status.AddressCount, "Advertised physical address count");
                    statuses.Add(status);
                }
                Check.True(adapter.Counters.All(row => row.ActuationCommands == 0 && row.StatusCommands == 0 && row.DiagnosticCommands == 0), "Identification sends no LED/motor/lock command");
                results.Add(new { Kind = kind.ToString(), Passed = true, SettingsPersisted = true, IncompleteRejected = true, Identity = statuses, Actuations = 0 });
            }
            finally
            {
                // Only this test-owned isolated process is ended. No user's emulator or shared server is touched.
                if (!process.HasExited) { process.Kill(); await process.WaitForExitAsync(); }
            }
        }
        return new { Passed = true, Results = results, Scope = "Real release-emulator TCP/named-pipe identity and configuration persistence; no ACE, SQL, serial driver, withdrawal or credit mutation" };
    }
}
