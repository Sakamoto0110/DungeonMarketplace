using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if(args.Length==3 && args[0] is "lease" or "lease-hold")
        {
            try { await using var store=await AccessStore.OpenAsync(args[1],args[2]);if(args[0]=="lease-hold"){Console.WriteLine("TERMINAL_WRITER_READY");await Console.Out.FlushAsync();await Task.Delay(Timeout.Infinite);}return 0; }
            catch(IOException){Console.WriteLine("Second writer denied.");return 17;}
            catch(Exception exception){Console.WriteLine(exception.GetType().Name);return 1;}
        }
        var runName=args.Length==1?args[0]:"";
        if(!Regex.IsMatch(runName,"^[a-zA-Z0-9-]{1,48}$")){Console.WriteLine("Pass one fresh run identifier.");return 2;}
        var project=Path.GetFullPath(Directory.GetCurrentDirectory());
        var output=Path.Combine(project,"qualification","core-data",runName);var work=Path.Combine(project,"work","core-data",runName);
        if(Directory.Exists(output)||Directory.Exists(work)){Console.WriteLine("Run identifier already exists; evidence preserved.");return 2;}
        Directory.CreateDirectory(output);Directory.CreateDirectory(work);
        var reports=new List<object>();var failed=0;
        try
        {
            using var sql=await SqlFixture.CreateAsync(runName,Path.Combine(work,"private"));
            foreach(var scenario in Scenarios.All)
            {
                var timer=Stopwatch.StartNew();
                try
                {
                    var evidence=await scenario.Run(work,sql);
                    reports.Add(new {scenario.Id,scenario.Name,Passed=true,ElapsedMs=timer.ElapsedMilliseconds,
                        Dependencies=new {Access="Real ACE 16 x64",Sql=scenario.Id=="SYNC-BACKLOG"?"Real SQL for seed only; backlog remote receipt sink is a substitute":"Real dedicated SQL Server",Board="Substitute when exercised; no serial",Catalog="Substitute source / real SQL master when exercised",Clock="Accelerated substitute for cycle/lease time"},Evidence=evidence});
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
                    RunComplete=reports.Count==Scenarios.All.Count,ExpectedCases=Scenarios.All.Count,Passed=failed==0&&reports.Count==Scenarios.All.Count,Cases=reports},new JsonSerializerOptions{WriteIndented=true}));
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
