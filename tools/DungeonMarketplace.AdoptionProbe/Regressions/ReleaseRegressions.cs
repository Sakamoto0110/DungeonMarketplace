using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using DungeonMarketplace.Core;
using DungeonMarketplace.Desktop;
using DungeonMarketplace.Integrations;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.AdoptionProbe;

internal static class ReleaseRegressions
{
    internal static object Run(string output)
    {
        var http = HttpAsync(output).GetAwaiter().GetResult();
        var telemetry = Telemetry(output);
        return new { EffectiveHttp = http, UnitTelemetry = telemetry, Scope = "Actual new Release consumer DLLs; deterministic HTTP transport and synthetic commit observations; no database, hardware, authentication or business mutation." };
    }
    private static async Task<object> HttpAsync(string output)
    {
        using var media = new CatalogMediaCache(Path.Combine(output, "http-media"));
        var handler = new CapturingHandler(); using var source = new DndCatalogSource(media, handler);
        var outcomes = new List<object>();
        foreach (var locale in new[] { "pt-BR", "en" })
        {
            var members = await source.GetMembersAsync(new CatalogQuery("equipment"), locale);
            var detail = await source.FetchAsync(new("dnd5eapi", "2014", "equipment", "abacus"), locale);
            var spells = await source.GetMembersAsync(new CatalogQuery("spells", null, 1), locale);
            Program.Require(members.Code == ResultCode.Succeeded && detail.Code == ResultCode.Succeeded && spells.Code == ResultCode.Succeeded, "Discovery/detail and filtered spells must succeed for both locale queries.");
            outcomes.Add(new { Locale = locale, Discovery = members.Code.ToString(), Detail = detail.Code.ToString(), detail.Value!.Source, detail.Value.RequestedLanguage });
        }
        Program.Require(handler.Requests.Count == 6 && handler.Requests.All(request => request.Accept == "application/json" && request.AcceptLanguage == "pt-BR"), "Every effective discovery/detail request must carry both agreed headers.");
        Program.Require(handler.Requests.Count(request => request.Uri.Contains("lang=pt-BR")) == 3 && handler.Requests.Count(request => request.Uri.Contains("lang=en")) == 3 && handler.Requests.Count(request => request.Uri.Contains("level=1")) == 2, "Locale and spell-level queries must remain independent of agreed pt-BR header.");
        return new { Passed = true, EffectiveTransportBoundaryRequests = handler.Requests, Outcomes = outcomes };
    }
    private static object Telemetry(string output)
    {
        using var operations = new OperationsRuntime(Path.Combine(output, "telemetry"), Dispatcher.CurrentDispatcher);
        var expected = new[] { (UnitState.Fulfilled, "Succeeded"), (UnitState.FailedNoEffect, "Failed"), (UnitState.Unknown, "Unknown") };
        var identities = new List<(Guid Purchase, Guid Unit, Guid Attempt, string Expected)>();
        foreach (var (state, outcome) in expected)
        {
            var purchase = Guid.NewGuid(); var unit = Guid.NewGuid(); var attempt = Guid.NewGuid(); var operation = Guid.NewGuid();
            identities.Add((purchase, unit, attempt, outcome));
            operations.ObserveCommit(new(DateTimeOffset.UtcNow, "MarkDispatch", operation, []) { Units = [new(purchase, unit, attempt, UnitState.DispatchStarted)] });
            operations.ObserveCommit(new(DateTimeOffset.UtcNow, "Disposition", operation, []) { Units = [new(purchase, unit, attempt, state)] });
        }
        JsonElement[] snapshots = [];
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline)
        {
            snapshots = JsonSerializer.SerializeToElement(operations.Telemetry.GetRecentOperations(512), Program.Json).EnumerateArray().Where(item => item.GetProperty("Name").GetString() == "unit").ToArray();
            if (snapshots.Length == 3 && snapshots.All(item => item.GetProperty("Checkpoints").EnumerateArray().Any(point => point.GetProperty("Name").GetString() == "Disposition"))) break;
            Thread.Sleep(20);
        }
        var rows = new List<object>();
        foreach (var identity in identities)
        {
            var match = snapshots.Single(item => item.GetProperty("OperationId").GetString() == identity.Attempt.ToString("D"));
            var numeric = match.GetProperty("Outcome").GetInt32();
            var actual = ((NekoLib.Core.Telemetry.TelemetryOutcome)numeric).ToString();
            Program.Require(actual == identity.Expected && match.GetProperty("Dimensions").GetProperty("purchaseId").GetString() == identity.Purchase.ToString("D") && match.GetProperty("Dimensions").GetProperty("unitId").GetString() == identity.Unit.ToString("D"), "Terminal unit outcome and original correlation must match.");
            rows.Add(new { identity.Purchase, identity.Unit, identity.Attempt, identity.Expected, Actual = actual, Snapshot = match });
        }
        return new { Passed = true, QueueDrain = "Waited for all three matching completed unit snapshots before assertion", Rows = rows };
    }
    private sealed record EffectiveRequest(string Method, string Uri, string Accept, string AcceptLanguage);
    private sealed class CapturingHandler : HttpMessageHandler
    {
        internal List<EffectiveRequest> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new(request.Method.Method, request.RequestUri!.AbsoluteUri, string.Join(",", request.Headers.Accept), string.Join(",", request.Headers.AcceptLanguage)));
            var detail = request.RequestUri.AbsolutePath.EndsWith("/abacus", StringComparison.Ordinal);
            var json = detail ? "{\"index\":\"abacus\",\"name\":\"Abacus\",\"url\":\"/api/2014/equipment/abacus\",\"desc\":[\"Probe catalog detail\"]}" : request.RequestUri.AbsolutePath.EndsWith("/spells", StringComparison.Ordinal) ? "{\"count\":1,\"results\":[{\"index\":\"alarm\",\"name\":\"Alarm\",\"url\":\"/api/2014/spells/alarm\"}]}" : "{\"count\":1,\"results\":[{\"index\":\"abacus\",\"name\":\"Abacus\",\"url\":\"/api/2014/equipment/abacus\"}]}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
