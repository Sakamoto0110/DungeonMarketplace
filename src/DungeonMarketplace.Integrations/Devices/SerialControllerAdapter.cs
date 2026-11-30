using System.Diagnostics;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Devices.Core.Transport;

namespace DungeonMarketplace.Integrations;

public sealed class SystemMarketplaceClock:IClock
{
    public DateTimeOffset UtcNow=>DateTimeOffset.UtcNow;
    public long Timestamp=>Stopwatch.GetTimestamp();
    public TimeSpan GetElapsed(long startTimestamp)=>Stopwatch.GetElapsedTime(startTimestamp);
    public Task DelayAsync(TimeSpan duration,CancellationToken cancellationToken=default)=>Task.Delay(duration,cancellationToken);
}
public interface IExternalSerialAnchor
{
    string EvidenceId{get;}
    DateTimeOffset EstablishedUtc{get;}
    bool IsValid();
}
/// <summary>Explicit consumer session for configured hardware; it cannot clear an uncertain prior operation.</summary>
public sealed class ControllerConnectionSession:IExternalSerialAnchor
{
    public string EvidenceId{get;}="controller-session:"+Guid.NewGuid().ToString("N");
    public DateTimeOffset EstablishedUtc=>DateTimeOffset.MinValue;
    public bool IsValid()=>true;
}
public sealed class ProcessSerialAnchor:IExternalSerialAnchor
{
    private readonly int _pid;private readonly long _startTicks;private readonly string _path;
    public string EvidenceId{get;}
    public DateTimeOffset EstablishedUtc{get;}
    public ProcessSerialAnchor(int ownedProcessId,string verifiedExecutable,string expectedExecutableSha256)
    {
        _pid=ownedProcessId;_path=Path.GetFullPath(verifiedExecutable);
        using var process=Process.GetProcessById(_pid);_startTicks=process.StartTime.ToUniversalTime().Ticks;
        if(!string.Equals(process.MainModule?.FileName,_path,StringComparison.OrdinalIgnoreCase)||process.HasExited)throw new InvalidOperationException("External session process does not match the owned release.");
        using var file=File.OpenRead(_path);var hash=Convert.ToHexString(SHA256.HashData(file));
        if(!hash.Equals(expectedExecutableSha256,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("External release identity mismatch.");
        EstablishedUtc=new DateTimeOffset(_startTicks,TimeSpan.Zero);EvidenceId="owned-emulator:"+_pid+":"+_startTicks+":"+hash.ToLowerInvariant();
    }
    public bool IsValid()
    {try{using var process=Process.GetProcessById(_pid);return !process.HasExited&&process.StartTime.ToUniversalTime().Ticks==_startTicks&&string.Equals(process.MainModule?.FileName,_path,StringComparison.OrdinalIgnoreCase);}catch(Exception exception)when(exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){return false;}}
}
public sealed record SerialBoardConfiguration(string BoardId,string Port,string JournalPath,int ResponseTimeoutMs=1200);
public sealed record SerialTraffic(DateTimeOffset Utc,long MonotonicTimestamp,string BoardId,string Port,string Direction,string Purpose,Guid? AttemptId,string Hex){public Guid? SignalId{get;init;}}
public sealed record SerialBoardCounters(string BoardId,int ActuationCommands,int ReadOnlyProbes,long ActuationTxBytes,long ProbeTxBytes,long ResynchronizationTxBytes,long RxBytes,bool Quarantined)
{ public int StatusCommands{get;init;} public long StatusTxBytes{get;init;} public int DiagnosticCommands{get;init;} public long DiagnosticTxBytes{get;init;} public int TotalLedCommands=>ActuationCommands+StatusCommands+DiagnosticCommands; }
public sealed record SerialIndicatorState(int Address,bool On,uint Rgba,int RemainingMs,DateTimeOffset ObservedUtc);
internal sealed class SerialJournal
{
    public int Version{get;set;}
    public string BoardId{get;set;}="";
    public string Port{get;set;}="";
    public bool Dirty{get;set;}public string Kind{get;set;}="";public string Anchor{get;set;}="";public string Attempt{get;set;}="";public DateTimeOffset DirtyUtc{get;set;}
    public int LastAcceptedAddress{get;set;}
    public int LastAcceptedDurationMs{get;set;}
    public DateTimeOffset DiagnosticUntilUtc{get;set;}
    public Guid DiagnosticOwner{get;set;}
}
public sealed class SerialControllerAdapter:IBoardAdapter,IIndicatorSignalAdapter,IEmulatorDiagnosticAdapter,IAsyncDisposable
{
    private sealed class Link(SerialBoardConfiguration configuration,ICommTransport transport)
    {
        internal readonly SerialBoardConfiguration Configuration=configuration;internal ICommTransport Transport=transport;internal readonly SemaphoreSlim Gate=new(1,1);
        internal SerialJournal Journal=new();internal bool Ready;internal byte Sequence;internal int Commands,Probes,StatusCommands,DiagnosticCommands;internal long CommandBytes,ProbeBytes,RxBytes,StatusBytes,DiagnosticBytes;
        internal readonly Dictionary<int,long> NextUse=[];
    }
    private readonly Dictionary<string,Link> _links=new(StringComparer.Ordinal);
    private readonly IExternalSerialAnchor? _anchor;private readonly IExternalSerialAnchor? _emulatorVerification;private readonly Func<string,ICommTransport> _transportFactory;private bool _disposed;
    public Action<SerialTraffic>? Observe{get;set;}
    public Func<bool>? OutsideLocalTransaction{get;set;}
    public Func<DispatchWorkItem,bool>? RejectBeforeSendForQualification{get;set;}
    public Func<DispatchWorkItem,string?>? ReceiveFaultForQualification{get;set;}
    public SerialControllerAdapter(IEnumerable<SerialBoardConfiguration> configurations,IExternalSerialAnchor? anchor,Func<string,ICommTransport>? transportFactory=null,IExternalSerialAnchor? emulatorVerification=null)
    {
        _anchor=anchor;_emulatorVerification=emulatorVerification??anchor as ProcessSerialAnchor;_transportFactory=transportFactory??ControllerConnectionSettings.CreateTransport;
        var items=configurations.Select(config=>config with{JournalPath=Path.GetFullPath(config.JournalPath)}).ToArray();
        if(items.Length is <1 or >2||items.Select(item=>item.BoardId).Distinct(StringComparer.Ordinal).Count()!=items.Length||items.Select(item=>item.Port).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=items.Length||items.Select(item=>item.JournalPath).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=items.Length)throw new ArgumentException("Boards must have distinct identities, ports and journal paths.");
        foreach(var config in items)
        {
            if(config.BoardId is not ("PCB-A" or "PCB-B")||config.ResponseTimeoutMs is <50 or >10000||!ControllerConnectionSettings.IsEndpoint(config.Port))throw new ArgumentException("Invalid controller configuration.");
            var transport=_transportFactory(config.Port);transport.Configure(SerialPairProbe.Configuration(config.Port));var link=new Link(config,transport);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(config.JournalPath))!);
            if(File.Exists(config.JournalPath))
            {
                try
                {
                    link.Journal=JsonSerializer.Deserialize<SerialJournal>(File.ReadAllText(config.JournalPath))??throw new JsonException();
                    if(link.Journal.Version!=1||link.Journal.BoardId!=config.BoardId||link.Journal.Port!=config.Port||string.IsNullOrEmpty(link.Journal.Anchor)||link.Journal.DirtyUtc==default||link.Journal.Kind is not ("Readiness" or "Actuation" or "StatusSignal" or "EmulatorDiagnostic" or "CleanOrderedBoundary")||link.Journal.LastAcceptedDurationMs is <0 or >7500||link.Journal.LastAcceptedAddress is <0 or >24)throw new JsonException();
                }
                catch(Exception exception)when(exception is IOException or JsonException){link.Journal=new(){Version=1,BoardId=config.BoardId,Port=config.Port,Dirty=true,Kind="UnreadableJournal",DirtyUtc=DateTimeOffset.MaxValue};}
            }
            else link.Journal=new(){Version=1,BoardId=config.BoardId,Port=config.Port,Anchor=anchor?.EvidenceId??"",Dirty=anchor is null,Kind="Unanchored",DirtyUtc=DateTimeOffset.UtcNow};
            if(link.Journal.LastAcceptedDurationMs is >0 and <=7500&&link.Journal.LastAcceptedAddress is >=0 and <=24)
                link.NextUse[link.Journal.LastAcceptedAddress]=Stopwatch.GetTimestamp()+(long)(link.Journal.LastAcceptedDurationMs/1000d*Stopwatch.Frequency);
            _links.Add(config.BoardId,link);
        }
    }
    public IReadOnlyList<SerialBoardCounters> Counters=>_links.Values.Select(link=>new SerialBoardCounters(link.Configuration.BoardId,link.Commands,link.Probes,link.CommandBytes,link.ProbeBytes,0,link.RxBytes,!link.Ready){StatusCommands=link.StatusCommands,StatusTxBytes=link.StatusBytes,DiagnosticCommands=link.DiagnosticCommands,DiagnosticTxBytes=link.DiagnosticBytes}).ToArray();
    public bool IsVerifiedEmulator=>_emulatorVerification is ProcessSerialAnchor&&_emulatorVerification.IsValid();
    public bool CanSignal(string boardId)=>!_disposed&&_links.TryGetValue(boardId,out var link)&&link.Ready&&!link.Journal.Dirty&&CanAnchor(link)&&link.Journal.DiagnosticUntilUtc<=DateTimeOffset.UtcNow;
    public bool CanDiagnose(string boardId)=>IsVerifiedEmulator&&CanSignal(boardId);
    public async Task<EmulatorDiagnosticPulse> DiagnoseOnceAsync(EmulatorDiagnosticWork work,CancellationToken stopBeforeSend=default,CancellationToken acknowledgementLifetime=default)
    {
        var target=work.Target;
        EmulatorDiagnosticPulse Result(IndicatorDelivery delivery,string reason)=>new(work.PulseId,target,delivery,DateTimeOffset.UtcNow,reason);
        if(!Enum.IsDefined(target.Kind)||target.Address<0||target.Address>=(target.Kind==DispensingKind.Spring?16:25)||work.PulseId==Guid.Empty||work.DiagnosticId==Guid.Empty||!_links.TryGetValue(target.BoardId,out var link))return Result(IndicatorDelivery.RefusedBeforeSend,"UnsupportedDiagnostic");
        using var admissionBudget=CancellationTokenSource.CreateLinkedTokenSource(stopBeforeSend,acknowledgementLifetime);
        try { await link.Gate.WaitAsync(admissionBudget.Token); }
        catch(OperationCanceledException){return Result(IndicatorDelivery.RefusedBeforeSend,stopBeforeSend.IsCancellationRequested?"DiagnosticCancelledBeforeSend":"DiagnosticGateDeadline");}
        var mayHaveSent=false;
        try
        {
            if(DateTimeOffset.UtcNow>=work.NotAfterUtc)return Result(IndicatorDelivery.RefusedBeforeSend,"DiagnosticExpired");
            if(_disposed||!IsVerifiedEmulator||!link.Ready||link.Journal.Dirty||!CanAnchor(link)||OutsideLocalTransaction?.Invoke()==false||!link.Transport.IsOpen)return Result(IndicatorDelivery.RefusedBeforeSend,"DiagnosticLinkUnavailable");
            if(link.Journal.DiagnosticUntilUtc>DateTimeOffset.UtcNow&&link.Journal.DiagnosticOwner!=work.DiagnosticId)return Result(IndicatorDelivery.RefusedBeforeSend,"DiagnosticBoardBusy");
            if(link.NextUse.TryGetValue(target.Address,out var due)&&Stopwatch.GetTimestamp()<due)return Result(IndicatorDelivery.RefusedBeforeSend,"DiagnosticCycleBusy");
            stopBeforeSend.ThrowIfCancellationRequested();acknowledgementLifetime.ThrowIfCancellationRequested();var sequence=link.Sequence++;
            var request=target.Kind==DispensingKind.Locker?PcbBProtocol.Light(sequence,target.Address,0x00ff00ffu,target.DurationMs):PcbAProtocol.Light(target.Address,0x00ff00ffu,target.DurationMs);
            var previousDiagnosticUntil=link.Journal.DiagnosticUntilUtc;var previousDiagnosticOwner=link.Journal.DiagnosticOwner;
            link.Journal.DiagnosticOwner=work.DiagnosticId;link.Journal.DiagnosticUntilUtc=DateTimeOffset.UtcNow.AddMilliseconds(target.DurationMs+link.Configuration.ResponseTimeoutMs);
            Dirty(link,"EmulatorDiagnostic",work.PulseId);link.Ready=false;
            if(stopBeforeSend.IsCancellationRequested){link.Journal.DiagnosticUntilUtc=previousDiagnosticUntil;link.Journal.DiagnosticOwner=previousDiagnosticOwner;Clean(link);link.Ready=true;return Result(IndicatorDelivery.RefusedBeforeSend,"DiagnosticCancelledBeforeSend");}
            link.DiagnosticCommands++;link.DiagnosticBytes+=request.Length;mayHaveSent=true;
            await link.Transport.Write(request,0,request.Length,acknowledgementLifetime);Report(link,"TX","EmulatorDiagnostic",null,request,work.PulseId);
            var reply=await ReadReplyAsync(link,acknowledgementLifetime,null,"EmulatorDiagnostic",work.PulseId);bool accepted;
            if(target.Kind==DispensingKind.Locker){var decoder=new PcbBReplyDecoder();var frames=decoder.Feed(reply);accepted=frames.Count==1&&frames[0].IsAck(sequence,1)&&decoder.InvalidCrc==0&&decoder.InvalidLength==0&&decoder.NoiseBytes==0&&decoder.BufferedBytes==0;}
            else{var decoder=new PcbAReplyDecoder();var frames=decoder.Feed(reply);accepted=frames.Count==1&&frames[0].IsAccepted&&!decoder.HasPartial;}
            if(!accepted)return Result(IndicatorDelivery.Uncertain,"DiagnosticReplyUncorrelated");
            link.NextUse[target.Address]=Stopwatch.GetTimestamp()+(long)(target.DurationMs/1000d*Stopwatch.Frequency);link.Journal.LastAcceptedAddress=target.Address;link.Journal.LastAcceptedDurationMs=target.DurationMs;
            link.Journal.DiagnosticUntilUtc=DateTimeOffset.UtcNow.AddMilliseconds(target.DurationMs);Clean(link);link.Ready=true;return Result(IndicatorDelivery.Accepted,"DiagnosticContractAck");
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or OperationCanceledException or TimeoutException)
        {if(mayHaveSent)link.Ready=false;return Result(mayHaveSent?IndicatorDelivery.Uncertain:IndicatorDelivery.RefusedBeforeSend,exception is TimeoutException or OperationCanceledException?"DiagnosticNoReply":"DiagnosticTransportFailure");}
        finally{link.Gate.Release();}
    }
    private bool CanAnchor(Link link)=>_anchor?.IsValid()==true && (link.Journal.Anchor==_anchor.EvidenceId&&!link.Journal.Dirty||_anchor.EstablishedUtc>link.Journal.DirtyUtc);
    private static bool IsStream(Link link)=>link.Configuration.Port.StartsWith("tcp://",StringComparison.OrdinalIgnoreCase)||link.Configuration.Port.StartsWith(@"\\.\pipe\",StringComparison.Ordinal);
    private bool CanProbe(Link link)
    {
        if(_anchor?.IsValid()!=true)return false;
        if(!link.Journal.Dirty)return true;
        var proof=_emulatorVerification??_anchor;
        return proof.IsValid()&&proof.EstablishedUtc>link.Journal.DirtyUtc
            ||IsStream(link)&&link.Journal.Kind=="Readiness";
    }
    public async Task<BoardStatus> ProbeAsync(string boardId,CancellationToken cancellationToken=default)
    {
        if(!_links.TryGetValue(boardId,out var link))return new(boardId,false,false,"Unsupported",0,"NoConfiguredBoard");
        await link.Gate.WaitAsync(cancellationToken);
        try
        {
            if(_disposed||OutsideLocalTransaction?.Invoke()==false||!CanProbe(link))return Status(link,false,"ExternalReadinessRequired");
            if(link.Journal.Dirty&&IsStream(link))
            {
                // A failed read-only identity request may be retried only on a new stream.
                // Actuation/diagnostic uncertainty is rejected by CanProbe and its journal is retained.
                await link.Transport.Close();
                if(link.Transport is IAsyncDisposable previous)await previous.DisposeAsync();else if(link.Transport is IDisposable disposable)disposable.Dispose();
                link.Transport=_transportFactory(link.Configuration.Port);link.Transport.Configure(SerialPairProbe.Configuration(link.Configuration.Port));
            }
            if(!link.Transport.IsOpen)await link.Transport.Open(cancellationToken);
            Dirty(link,"Readiness",null);link.Ready=false;var sequence=link.Sequence++;
            var request=boardId=="PCB-A"?PcbAProtocol.IdentityRequest():PcbBProtocol.IdentityRequest(sequence);link.Probes++;link.ProbeBytes+=request.Length;
            Report(link,"TX","Probe",null,request);await link.Transport.Write(request,0,request.Length,cancellationToken);
            var received=await ReadReplyAsync(link,cancellationToken);
            bool ready;
            if(boardId=="PCB-A"){var decoder=new PcbAReplyDecoder();var replies=decoder.Feed(received);ready=replies.Count==1&&replies[0].IsIdentity&&!decoder.HasPartial;}
            else{var decoder=new PcbBReplyDecoder();var replies=decoder.Feed(received);ready=replies.Count==1&&replies[0].IsIdentity(sequence)&&decoder.InvalidCrc==0&&decoder.InvalidLength==0&&decoder.NoiseBytes==0&&decoder.BufferedBytes==0;}
            if(!ready)return Status(link,false,"TypedIdentityNotEstablished");
            Clean(link);link.Ready=true;return Status(link,true,null);
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or OperationCanceledException or TimeoutException or System.Net.Sockets.SocketException)
        {link.Ready=false;return Status(link,false,exception.GetType().Name);}
        finally{link.Gate.Release();}
    }
    public async Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work,CancellationToken cancellationToken=default)
    {
        if(!_links.TryGetValue(work.BoardId,out var link))return Evidence(work,HardwareOutcome.NoEffectProven,"NoConfiguredChannel",[]);
        await link.Gate.WaitAsync(cancellationToken);var mayHaveSent=false;byte[] observedReply=[];
        try
        {
            var binary=work.BoardId=="PCB-B";var expectedDuration=binary?DispensingTiming.LockerMs:DispensingTiming.SpringMs;
            if(link.Journal.DiagnosticUntilUtc>DateTimeOffset.UtcNow)return Evidence(work,HardwareOutcome.NoEffectProven,"DiagnosticBoardBusy",[]);
            if(_disposed||!link.Ready||_anchor?.IsValid()!=true||OutsideLocalTransaction?.Invoke()==false||!link.Transport.IsOpen
                ||work.AttemptId==Guid.Empty||work.UnitId==Guid.Empty||work.DurationMs!=expectedDuration||work.Address<0||work.Address>=(binary?25:16))return Evidence(work,HardwareOutcome.NoEffectProven,"RejectedBeforeTransport",[]);
            if(work.ProfileVersion!=(binary?"PCB-B/1":"PCB-A/ASCII-1.1"))return Evidence(work,HardwareOutcome.NoEffectProven,"UnsupportedProfileBeforeSend",[]);
            if(RejectBeforeSendForQualification?.Invoke(work)==true)return Evidence(work,HardwareOutcome.NoEffectProven,"RejectedBeforeSend",[]);
            if(link.NextUse.TryGetValue(work.Address,out var deadline))
            {var remaining=TimeSpan.FromSeconds((deadline-Stopwatch.GetTimestamp())/(double)Stopwatch.Frequency);if(remaining>TimeSpan.Zero)await Task.Delay(remaining,cancellationToken);}
            cancellationToken.ThrowIfCancellationRequested();var sequence=link.Sequence++;
            const uint workingGreenRgba=0x00ff00ff;
            var request=binary?PcbBProtocol.Light(sequence,work.Address,workingGreenRgba,work.DurationMs):PcbAProtocol.Light(work.Address,workingGreenRgba,work.DurationMs);
            Dirty(link,"Actuation",work.AttemptId);link.Ready=false;mayHaveSent=true;link.Commands++;link.CommandBytes+=request.Length;
            Report(link,"TX","Actuation",work.AttemptId,request);await link.Transport.Write(request,0,request.Length,cancellationToken);
            var reply=await ReadReplyAsync(link,cancellationToken,work.AttemptId);observedReply=reply;var accepted=false;var noEffect=false;
            var receiveFault=ReceiveFaultForQualification?.Invoke(work);
            if(receiveFault=="NoReply"){await Task.Delay(link.Configuration.ResponseTimeoutMs,cancellationToken);return Evidence(work,HardwareOutcome.Unknown,"NoReplyTimeout",reply);}
            if(receiveFault=="IoFailure")throw new IOException("Synthetic receive-boundary qualification fault");
            if(binary)
            {
                var decoder=new PcbBReplyDecoder();var frames=decoder.Feed(reply);
                if(decoder.InvalidCrc!=0||decoder.InvalidLength!=0||decoder.NoiseBytes!=0||decoder.BufferedBytes!=0||frames.Count!=1)return Evidence(work,HardwareOutcome.Unknown,"UncorrelatedBinaryBatch",reply);
                accepted=frames[0].IsAck(sequence,1);noEffect=frames[0].IsNoEffectNak(sequence,1);
            }
            else
            {
                var decoder=new PcbAReplyDecoder();var replies=decoder.Feed(reply);
                if(replies.Count!=1||decoder.HasPartial)return Evidence(work,HardwareOutcome.Unknown,"UncorrelatedAsciiBatch",reply);
                accepted=replies[0].IsAccepted;noEffect=replies[0].ErrorCode is "SYNTAX" or "UNKNOWN_CMD" or "BAD_ARGS" or "RANGE";
            }
            if(!accepted&&!noEffect)return Evidence(work,HardwareOutcome.Unknown,"ReplyDoesNotEstablishEffect",reply);
            if(accepted){link.NextUse[work.Address]=Stopwatch.GetTimestamp()+(long)(work.DurationMs/1000d*Stopwatch.Frequency);link.Journal.LastAcceptedAddress=work.Address;link.Journal.LastAcceptedDurationMs=work.DurationMs;}
            Clean(link);link.Ready=true;return Evidence(work,accepted?HardwareOutcome.Accepted:HardwareOutcome.NoEffectProven,accepted?"ContractAck":"CorrelatedContractRejection",reply);
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or OperationCanceledException or TimeoutException)
        {link.Ready=false;var reason=exception is TimeoutException or OperationCanceledException?mayHaveSent?"NoReplyTimeout":"ResponseDeadlineElapsed":exception is FormatException?"ProtocolFormatFailure":exception is IOException?"TransportIoFailure":exception is UnauthorizedAccessException?"TransportAccessFailure":"TransportOperationFailure";return Evidence(work,mayHaveSent?HardwareOutcome.Unknown:HardwareOutcome.NoEffectProven,reason,observedReply);}
        finally{link.Gate.Release();}
    }
    /// <summary>Documented PCB-B GET_STATE only. It never changes an LED or its deadline.
    /// PCB-A intentionally has no LED state query in ASCII/1.1.</summary>
    public async Task<SerialIndicatorState?> ReadLockerIndicatorAsync(int address,CancellationToken token=default)
    {
        if(address is <0 or >24||!_links.TryGetValue("PCB-B",out var link))return null;
        await link.Gate.WaitAsync(token);
        try
        {
            if(_disposed||!link.Ready||!CanAnchor(link)||OutsideLocalTransaction?.Invoke()==false||!link.Transport.IsOpen)return null;
            var sequence=link.Sequence++;var request=PcbBProtocol.StateRequest(sequence);
            Dirty(link,"Readiness",null);link.Ready=false;link.Probes++;link.ProbeBytes+=request.Length;Report(link,"TX","StateProbe",null,request);
            await link.Transport.Write(request,0,request.Length,token);var bytes=await ReadReplyAsync(link,token,readPurpose:"StateProbe");
            var decoder=new PcbBReplyDecoder();var replies=decoder.Feed(bytes);
            if(replies.Count!=1||!replies[0].IsState(sequence)||decoder.InvalidCrc!=0||decoder.InvalidLength!=0||decoder.NoiseBytes!=0||decoder.BufferedBytes!=0)return null;
            var data=replies[0].Data;var offset=address*7;
            if(data[offset]>1)return null;
            var state=new SerialIndicatorState(address,data[offset]==1,BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset+1,4)),BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset+5,2)),DateTimeOffset.UtcNow);
            Clean(link);link.Ready=true;return state;
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or OperationCanceledException or TimeoutException or FormatException){return null;}
        finally{link.Gate.Release();}
    }
    /// <summary>Separate, counted emulator indication phase using the existing LED protocol.
    /// It is not a dispensing attempt or a new receiver opcode. It replaces the LED timer.</summary>
    public async Task<IndicatorSignalEvidence> SignalOnceAsync(IndicatorSignalWork work,CancellationToken cancellationToken=default)
    {
        IndicatorSignalEvidence Result(IndicatorDelivery delivery,string reason)=>new(work.SignalId,delivery,DateTimeOffset.UtcNow,reason);
        if(!_links.TryGetValue(work.BoardId,out var link)||work.SignalId==Guid.Empty||work.DurationMs!=DispensingTiming.ErrorSignalMs||!Enum.IsDefined(work.Kind)||work.Address<0||work.Address>=(work.BoardId=="PCB-B"?25:16))return Result(IndicatorDelivery.RefusedBeforeSend,"UnsupportedSignal");
        await link.Gate.WaitAsync(cancellationToken);var mayHaveSent=false;
        try
        {
            if(DateTimeOffset.UtcNow>=work.NotAfterUtc||work.NotAfterUtc<=work.RequestedUtc||work.NotAfterUtc-work.RequestedUtc>TimeSpan.FromMilliseconds(DispensingTiming.ErrorSignalMs))return Result(IndicatorDelivery.RefusedBeforeSend,"SignalExpired");
            if(!CanSignal(work.BoardId)||OutsideLocalTransaction?.Invoke()==false||!link.Transport.IsOpen)return Result(IndicatorDelivery.RefusedBeforeSend,"SignalLinkUnavailable");
            cancellationToken.ThrowIfCancellationRequested();var sequence=link.Sequence++;var color=work.Kind==IndicatorSignalKind.ConfirmedError?0xff0000ffu:0xffb84dffu;
            var request=work.BoardId=="PCB-B"?PcbBProtocol.Light(sequence,work.Address,color,work.DurationMs):PcbAProtocol.Light(work.Address,color,work.DurationMs);
            Dirty(link,"StatusSignal",work.SignalId);link.Ready=false;link.StatusCommands++;link.StatusBytes+=request.Length;mayHaveSent=true;
            Report(link,"TX","StatusSignal",work.OriginalAttemptId,request,work.SignalId);await link.Transport.Write(request,0,request.Length,cancellationToken);
            var reply=await ReadReplyAsync(link,cancellationToken,work.OriginalAttemptId,"StatusSignal",work.SignalId);var accepted=false;
            if(work.BoardId=="PCB-B") {var decoder=new PcbBReplyDecoder();var frames=decoder.Feed(reply);accepted=frames.Count==1&&frames[0].IsAck(sequence,1)&&decoder.InvalidCrc==0&&decoder.InvalidLength==0&&decoder.NoiseBytes==0&&decoder.BufferedBytes==0;}
            else {var decoder=new PcbAReplyDecoder();var frames=decoder.Feed(reply);accepted=frames.Count==1&&frames[0].IsAccepted&&!decoder.HasPartial;}
            if(!accepted)return Result(IndicatorDelivery.Uncertain,"SignalReplyUncorrelated");
            link.NextUse[work.Address]=Stopwatch.GetTimestamp()+(long)(work.DurationMs/1000d*Stopwatch.Frequency);link.Journal.LastAcceptedAddress=work.Address;link.Journal.LastAcceptedDurationMs=work.DurationMs;
            Clean(link);link.Ready=true;return Result(IndicatorDelivery.Accepted,"SignalContractAck");
        }
        catch(Exception exception)when(exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or FormatException or OperationCanceledException or TimeoutException)
        {if(mayHaveSent)link.Ready=false;return Result(mayHaveSent?IndicatorDelivery.Uncertain:IndicatorDelivery.RefusedBeforeSend,exception is TimeoutException or OperationCanceledException?"SignalNoReply":"SignalTransportFailure");}
        finally{link.Gate.Release();}
    }
    private async Task<byte[]> ReadReplyAsync(Link link,CancellationToken token,Guid? attempt=null,string? readPurpose=null,Guid? signalId=null)
    {
        using var budget=CancellationTokenSource.CreateLinkedTokenSource(token);budget.CancelAfter(link.Configuration.ResponseTimeoutMs);var timer=Stopwatch.StartNew();using var bytes=new MemoryStream();
        var ascii=new PcbAReplyDecoder();var binary=new PcbBReplyDecoder();
        while(timer.ElapsedMilliseconds<link.Configuration.ResponseTimeoutMs)
        {
            var remaining=Math.Max(1,link.Configuration.ResponseTimeoutMs-(int)timer.ElapsedMilliseconds);
            var chunk=await link.Transport.ReadAll(Math.Min(remaining,100),5,budget.Token);
            if(chunk is null)continue;if(bytes.Length+chunk.Length>1024)throw new FormatException("Reply byte budget exceeded.");await bytes.WriteAsync(chunk,budget.Token);link.RxBytes+=chunk.Length;Report(link,"RX",readPurpose??(attempt is null?"Probe":"Actuation"),attempt,chunk,signalId);
            var complete=link.Configuration.BoardId=="PCB-A"?ascii.Feed(chunk).Count>0:binary.Feed(chunk).Count>0;
            if(complete)return bytes.ToArray();
        }
        throw new TimeoutException("Response deadline expired.");
    }
    private static BoardStatus Status(Link link,bool ready,string? error)=>new(link.Configuration.BoardId,link.Transport.IsOpen,ready,link.Configuration.BoardId=="PCB-A"?"ASCII/1.1":"PCB-B/1",link.Configuration.BoardId=="PCB-A"?16:25,error);
    private static void Persist(Link link)
    {
        var path=Path.GetFullPath(link.Configuration.JournalPath);var temp=path+"."+Guid.NewGuid().ToString("N")+".partial";
        try{using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){JsonSerializer.Serialize(file,link.Journal);file.Flush(true);}File.Move(temp,path,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    private void Dirty(Link link,string kind,Guid? attempt)
    {link.Journal.Dirty=true;link.Journal.Kind=kind;link.Journal.Anchor=_anchor?.EvidenceId??"";link.Journal.Attempt=attempt?.ToString("D")??"";link.Journal.DirtyUtc=DateTimeOffset.UtcNow;Persist(link);}
    private static void Clean(Link link){link.Journal.Dirty=false;link.Journal.Kind="CleanOrderedBoundary";Persist(link);}
    private static ActuationEvidence Evidence(DispatchWorkItem work,HardwareOutcome outcome,string reason,byte[] reply)
    {
        var hash=Convert.ToHexString(SHA256.HashData(reply.Length==0?System.Text.Encoding.UTF8.GetBytes(work.AttemptId+"|"+reason):reply)).ToLowerInvariant();
        var kind=outcome==HardwareOutcome.Accepted?"AcceptedResponse":outcome==HardwareOutcome.NoEffectProven?reason=="CorrelatedContractRejection"?"RejectedNoEffect":"NoSendProof":"UnknownTransportEvidence";
        return new(outcome,work.AttemptId,DateTimeOffset.UtcNow,[new EvidenceReference(kind,"serial:"+work.BoardId+":"+work.AttemptId.ToString("D"),hash,reason)],reason);
    }
    private void Report(Link link,string direction,string purpose,Guid? attempt,byte[] bytes,Guid? signalId=null)
    {try{Observe?.Invoke(new(DateTimeOffset.UtcNow,Stopwatch.GetTimestamp(),link.Configuration.BoardId,link.Configuration.Port,direction,purpose,attempt,Convert.ToHexString(bytes)){SignalId=signalId});}catch{/* Passive evidence cannot change physical disposition. */}}
    public async ValueTask DisposeAsync()
    {
        if(_disposed)return;_disposed=true;
        foreach(var link in _links.Values)
        {
            var remaining=link.Journal.DiagnosticUntilUtc-DateTimeOffset.UtcNow;if(remaining>TimeSpan.Zero&&remaining<TimeSpan.FromSeconds(10))await Task.Delay(remaining);
            await link.Gate.WaitAsync();try{link.Ready=false;await link.Transport.Close();if(link.Transport is IAsyncDisposable asyncDisposable)await asyncDisposable.DisposeAsync();else if(link.Transport is IDisposable disposable)disposable.Dispose();}finally{link.Gate.Release();link.Gate.Dispose();}
        }
    }
}
