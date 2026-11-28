using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol;
using DungeonMarketplace.McpTools;

Environment.SetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD", null);
Environment.SetEnvironmentVariable("SQLCMDPASSWORD", null);
if (args.Length is < 3 or > 4) { Console.Error.WriteLine("Usage: McpClient server-exe lease-path script-json [output-json]. Structured scripts must never contain plaintext credentials."); return 2; }
if (args.Length == 4 && File.Exists(args[3])) return 3;
try { _ = await BridgeLeaseReader.ReadAndVerifyAsync(args[1]); }
catch (Exception exception) { Console.Error.WriteLine("Qualification attachment rejected: " + exception.GetType().Name); return 2; }
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
await using var client = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions { Name = "DungeonMarketplace disposable WPF qualification", Command = Path.GetFullPath(args[0]), Arguments = [Path.GetFullPath(args[1])] }), cancellationToken: timeout.Token);
var tools = await client.ListToolsAsync(cancellationToken: timeout.Token);
var calls = JsonSerializer.Deserialize<List<ScriptCall>>(await File.ReadAllTextAsync(args[2]))!;
var results = new List<object>(); var passed = true;
async Task Save(bool complete)
{
    var output = JsonSerializer.Serialize(new { Passed = passed, Complete = complete, Server = client.ServerInfo, Tools = tools.Select(tool => tool.ProtocolTool), Calls = results,
        Scope = "Actual official SDK stdio tools/list and tools/call. Per-call checkpoint; explicit expected positive/negative assertions. No UIA/ComputerUse/native input." }, new JsonSerializerOptions { WriteIndented = true });
    if (args.Length == 4) { var temporary = args[3] + ".tmp"; await File.WriteAllTextAsync(temporary, output); File.Move(temporary, args[3], true); }
    else if (complete) Console.WriteLine(output);
}
await Save(false);
foreach (var call in calls)
{
    try
    {
        var result = await client.CallToolAsync(call.Tool, call.Arguments.ToDictionary(pair => pair.Key, pair => (object?)pair.Value), cancellationToken: timeout.Token);
        var checks = new Dictionary<string, bool> { ["ExpectedProtocolOutcome"] = (result.IsError == true) == call.ExpectProtocolError };
        if (call.ExpectProtocolError)
        {
            var rejectionPassed = checks.Values.All(value => value); passed &= rejectionPassed;
            results.Add(new { call.Id, call.Tool, Passed = rejectionPassed, Checks = checks, Result = result }); await Save(false); if (!rejectionPassed) return 1; continue;
        }
        var body = JsonSerializer.SerializeToElement(result).GetProperty("structuredContent");
        checks["ExpectedOutcome"] = body.GetProperty("ok").GetBoolean() == call.ExpectOk;
        if (call.ExpectedCode is not null) checks["ExpectedCode"] = body.GetProperty("code").GetString() == call.ExpectedCode;
        if (call.Expected is not null) foreach (var expected in call.Expected)
        {
            var value = body; var found = true;
            foreach (var part in expected.Key.Split('.'))
            {
                if (value.ValueKind == JsonValueKind.Array && int.TryParse(part, out var index) && index >= 0 && index < value.GetArrayLength()) value = value[index];
                else if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(part, out value)) { found = false; break; }
            }
            checks[expected.Key] = found && JsonElement.DeepEquals(value, expected.Value);
        }
        var callPassed = checks.Values.All(value => value); passed &= callPassed;
        results.Add(new { call.Id, call.Tool, Arguments = call.Arguments, Passed = callPassed, Checks = checks, Result = result });
        await Save(false);
        if (!callPassed) return 1; // Do not run dependent mutations after an unexpected outcome; completed evidence remains checkpointed.
    }
    catch (McpException exception) when (call.ExpectProtocolError)
    {
        results.Add(new { call.Id, call.Tool, Passed = true, ExpectedProtocolRejection = true, SafeError = exception.GetType().Name }); await Save(false);
    }
    catch (Exception exception)
    {
        passed = false; results.Add(new { call.Id, call.Tool, Passed = false, SafeError = exception.GetType().Name, Advice = "Completed calls are checkpointed. Never replay admitted actions with a new correlation." });
        await Save(false); return 1;
    }
}
await Save(true); return passed ? 0 : 1;
internal sealed record ScriptCall(string Id, string Tool, Dictionary<string, JsonElement> Arguments, bool ExpectOk = true, string? ExpectedCode = null, Dictionary<string, JsonElement>? Expected = null, bool ExpectProtocolError = false);
