using System.Text.Json;
using DungeonMarketplace.Persistence;

if (args.Length != 3 || args[0] is not ("create-current-fresh" or "prepare-position-offers"))
{
    Console.Error.WriteLine("Usage: FreshFeatureTool <create-current-fresh|prepare-position-offers> <data-directory> <new-report.json>"); return 2;
}
var directory = Path.GetFullPath(args[1]); var report = Path.GetFullPath(args[2]);
if (File.Exists(report)) { Console.Error.WriteLine("Preserve the existing report; choose a new output path."); return 2; }
Directory.CreateDirectory(Path.GetDirectoryName(report)!);
try
{
    object result;
    if (args[0] == "create-current-fresh")
    {
        var configuration = await FreshDemoProvisioner.CreateAsync(directory);
        result = new { Passed = true, Action = args[0], Directory = directory, configuration.TerminalId, configuration.DatabaseName, configuration.FixtureLabel,
            Scope = "New empty current fresh database/config only. First normal17 open creates Access, activates the feature against the prepared SQL marker, and provisions the existing zero-credit demo staff. No catalog, stock or customer setup." };
    }
    else result = new { Passed = true, Action = args[0], Preparation = await PositionOfferFeature.PrepareAsync(directory),
        Scope = "Explicit bounded current fresh feature preparation; preserves keys, existing business values and admitted terms. No automatic restore or old-schema upgrade." };
    await File.WriteAllTextAsync(report, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("CURRENT_FRESH_PREPARATION_RECORDED"); return 0;
}
catch (Exception exception)
{
    var reason = exception is InvalidDataException ? exception.Message switch
    {
        "Unsupported feature integer storage." => "AccessIntegerLayout", "Unsupported feature numeric storage." => "AccessNumericLayout", "Unsupported feature text storage." => "AccessTextLayout",
        "Unsupported feature columns." => "AccessColumnLayout", "Nullable feature column." => "AccessNullability", "Unsupported feature primary key." => "AccessPrimaryKey",
        "Base-hash feature tables must be empty before activation." => "NonemptyBaseFeatureTables", "Unsupported current fresh activation state." => "LocalActivationState",
        "Unsupported SQL feature column storage." => "SqlColumnLayout", "Unsupported SQL feature primary key." => "SqlPrimaryKey", "Remote position-price feature is not prepared." => "RemoteFeatureNotReady",
        _ => "OtherFeatureValidation"
    } : "OtherPreparationFailure";
    await File.WriteAllTextAsync(report, JsonSerializer.Serialize(new { Passed = false, Action = args[0], Directory = directory, SafeError = exception.GetType().Name, SafeStage = PositionOfferFeature.PreparationStage.ToString(), SafeReasonCode = reason, Scope = "Bounded stage/whitelisted reason only; no raw connection, credential, request or exception text. Preserve data/backups before continuation." }, new JsonSerializerOptions { WriteIndented = true }));
    Console.Error.WriteLine("Current fresh preparation failed; see the redacted report."); return 1;
}
