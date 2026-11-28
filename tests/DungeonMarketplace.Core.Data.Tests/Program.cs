using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using DungeonMarketplace.Persistence;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "history-demo-setup") return await HistoryDemoSetup.RunAsync(args[1], args[2]);
        if (args.Length == 3 && args[0] == "history-demo-read") return await HistoryDemoRead.RunAsync(args[1], args[2]);
        if(args.Length==3 && args[0] is "lease" or "lease-hold")
        {
            try { await using var store=await AccessStore.OpenAsync(args[1],args[2]);if(args[0]=="lease-hold"){Console.WriteLine("TERMINAL_WRITER_READY");await Console.Out.FlushAsync();await Task.Delay(Timeout.Infinite);}return 0; }
            catch(IOException){Console.WriteLine("Second writer denied.");return 17;}
            catch(Exception exception){Console.WriteLine(exception.GetType().Name);return 1;}
        }
        var integrationData=args.Length==2&&args[1]=="--integration-data";
        var httpFixtures=args.Length==2&&args[1]=="--integration-http-fixtures";
        var codecs=args.Length==2&&args[1]=="--codecs";
        var pairs=args.Length==2&&args[1]=="--pairs";
        var serialSubstitutes=args.Length==2&&args[1]=="--serial-substitutes";
        var emulator=args.Length==3&&args[1]=="--emulator";
        var integrations=args.Length==3&&args[1]=="--integrations";
        var controllerConnections=args.Length==3&&args[1]=="--controller-connections";
        var freshCases=args.Length==3&&args[1]=="--fresh-cases";
        var freshDemo=args.Length==2&&args[1]=="--fresh-demo"||freshCases;
        var runName=args.Length==1||integrationData||httpFixtures||codecs||pairs||serialSubstitutes||emulator||integrations||freshDemo||controllerConnections?args[0]:"";
        if(!Regex.IsMatch(runName,"^[a-zA-Z0-9-]{1,48}$")){Console.WriteLine("Pass one fresh run identifier.");return 2;}
        var project=Path.GetFullPath(Directory.GetCurrentDirectory());
        var output=Path.Combine(project,"qualification","core-data",runName);var work=Path.Combine(project,"work","core-data",runName);
        if(Directory.Exists(output)||Directory.Exists(work)){Console.WriteLine("Run identifier already exists; evidence preserved.");return 2;}
        Directory.CreateDirectory(output);Directory.CreateDirectory(work);
        if(pairs)
        {
            var a=await SerialPairProbe.RunAsync("COM6","COM5");var b=await SerialPairProbe.RunAsync("COM3","COM4");
            var passed=a.Passed&&b.Passed;await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{RunId=runName,GeneratedUtc=DateTimeOffset.UtcNow,RunComplete=true,Passed=passed,Results=new[]{a,b},Classification="Real serial pair proof only; no provider/GUI/emulator/actuation"},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("I-PAIRS "+(passed?"PASS":"BLOCKED"));return passed?0:3;
        }
        if(codecs)
        {
            try{var evidence=CodecQualification.Run();await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{RunId=runName,GeneratedUtc=DateTimeOffset.UtcNow,RunComplete=true,ExpectedCases=1,Passed=true,Cases=new[]{new{Id="I-CODECS",Passed=true,Evidence=evidence}}},new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("I-CODECS PASS");return 0;}
            catch(Exception exception){await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{RunId=runName,RunComplete=true,Passed=false,SafeError=exception.GetType().Name,Assertion=exception is AssertionFailure?exception.Message:null}));Console.WriteLine("I-CODECS FAIL "+exception.GetType().Name);return 1;}
        }
        if(controllerConnections)
        {
            try { var evidence=await ControllerConfigurationQualification.RunAsync(work,Path.GetFullPath(args[2]));await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(evidence,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("CONTROLLER-CONNECTIONS PASS");return 0; }
            catch(Exception exception) { await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{Passed=false,Stage=ControllerConfigurationQualification.Stage,SafeError=exception.GetType().Name,Assertion=exception is AssertionFailure?exception.Message:null}));Console.WriteLine("CONTROLLER-CONNECTIONS FAIL "+ControllerConfigurationQualification.Stage+" "+exception.GetType().Name);Console.WriteLine(exception.StackTrace);return 1; }
        }
        var reports=new List<object>();var failed=0;
        try
        {
            using var sql=await SqlFixture.CreateAsync(runName,Path.Combine(work,"private"));
            if(emulator||integrations)Scenarios.EmulatorInputPath=Path.GetFullPath(args[2]);
            IReadOnlyList<Scenario> selected=integrations?[..Scenarios.All,..Scenarios.IntegrationDataCases.Where(row=>row.Id.StartsWith("I-",StringComparison.Ordinal)),..Scenarios.SerialSubstituteCases,..Scenarios.EmulatorCases]:integrationData?Scenarios.IntegrationDataCases:httpFixtures?Scenarios.IntegrationDataCases.Where(row=>row.Id=="I-HTTP-FIXTURES").ToArray():serialSubstitutes?Scenarios.SerialSubstituteCases:emulator?Scenarios.EmulatorCases:Scenarios.All;
            if(freshDemo) selected=[..Scenarios.All.Where(row=>row.Id is not ("I04-KEYS" or "T03-SCHEMA")),..Scenarios.IntegrationDataCases.Where(row=>row.Id is "I-CATALOG-ROWS" or "I-HTTP-FIXTURES" or "I-HTTP-LIVE"),..Scenarios.SerialSubstituteCases];
            if(freshCases) { var requested=args[2].Split(',').ToHashSet(StringComparer.Ordinal); if(requested.Count==0||requested.Any(id=>!selected.Any(row=>row.Id==id)))throw new ArgumentException("Requested case is outside the explicit fresh-install selector"); selected=selected.Where(row=>requested.Contains(row.Id)).ToArray(); }
            foreach(var scenario in selected)
            {
                var timer=Stopwatch.StartNew();
                try
                {
                    var evidence=await scenario.Run(work,sql);
                    reports.Add(new {scenario.Id,scenario.Name,Passed=true,ElapsedMs=timer.ElapsedMilliseconds,
                        Dependencies=new {Access=scenario.Id=="I-SERIAL-PEERS"?"Not exercised; fixture infrastructure only":"Real ACE 16 x64",Sql=scenario.Id=="SYNC-BACKLOG"?"Real SQL for seed only; backlog remote receipt sink is a substitute":scenario.Id=="I-SERIAL-PEERS"?"Provisioned only; not an adapter assertion":"Real dedicated SQL Server",Board=scenario.Id=="I-EMULATOR"?"Actual verified v1.2.1 emulator over real paired COM":scenario.Id.StartsWith("I-SERIAL-",StringComparison.Ordinal)?"Real paired COM / explicit substitute peer":"Substitute when exercised; no serial",Catalog=scenario.Id is "I-HTTP-LIVE" or "I-EMULATOR"?"Actual anonymous D&D HTTP and verified media where available / real SQL master":scenario.Id=="I-HTTP-FIXTURES"?"NekoLib.Http injected handlers and synthetic image / real SQL master":"Substitute source / real SQL master when exercised",Clock=scenario.Id=="I-EMULATOR"||scenario.Id.StartsWith("I-SERIAL-",StringComparison.Ordinal)?"Actual monotonic ACK pacing and wall clock":scenario.Id=="I-HTTP-FIXTURES"?"Substitute UTC provider cooldown; real HTTP/media deadlines":"Accelerated substitute for cycle/lease time where used; real deadlines"},Evidence=evidence});
                    Console.WriteLine(scenario.Id+" PASS");
                }
                catch(Exception exception)
                {
                    failed++;
                    reports.Add(new {scenario.Id,scenario.Name,Passed=false,ElapsedMs=timer.ElapsedMilliseconds,SafeError=exception.GetType().Name,exception.HResult,
                        Assertion=exception is AssertionFailure?exception.Message:null,Stage=exception is LocalStoreException store?store.Stage:null,
                        StoreError=exception is LocalStoreException failure?failure.ErrorType:null,SqlNumber=exception is Microsoft.Data.SqlClient.SqlException sqlFailure?sqlFailure.Number:(int?)null});
                    Console.WriteLine(scenario.Id+" FAIL "+exception.GetType().Name+(exception is AssertionFailure?" "+exception.Message:""));
                }
                finally{sql.Sink.BeforeEventApply=null;sql.Sink.AfterCommitBeforeAcknowledgement=null;}
                await File.WriteAllTextAsync(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new {RunId=runName,GeneratedUtc=DateTimeOffset.UtcNow,SqlDatabase=sql.DatabaseName,sql.LoginName,
                    RunComplete=reports.Count==selected.Count,ExpectedCases=selected.Count,Passed=failed==0&&reports.Count==selected.Count,Cases=reports},new JsonSerializerOptions{WriteIndented=true}));
            }
            return failed==0?0:1;
        }
        catch(Exception exception)
        {
            await File.WriteAllTextAsync(Path.Combine(output,"run-failure.json"),JsonSerializer.Serialize(new {Passed=false,SafeError=exception.GetType().Name,exception.HResult,
                SqlNumber=exception is Microsoft.Data.SqlClient.SqlException sqlFailure?sqlFailure.Number:(int?)null},new JsonSerializerOptions{WriteIndented=true}));
            Console.WriteLine("Run setup failed: "+exception.GetType().Name);return 1;
        }
    }
}
