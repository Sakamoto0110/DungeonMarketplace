using System.IO;
using System.Diagnostics;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Desktop;

public sealed class DemoRuntime : IAsyncDisposable
{
    public string DirectoryPath { get; }
    public FreshDemoConfiguration Configuration { get; }
    public Marketplace Market { get; }
    public SyncService Sync { get; }
    public DndCatalogSource Source { get; }
    public CatalogMediaCache Media { get; }
    public SerialControllerAdapter? Serial { get; }
    public ControllerConnectionSettings? ActiveControllerConnections { get; private set; }
    public IReadOnlyList<BoardStatus> BoardReadiness { get; private set; } = [];
    public string HardwareStatus => Serial is null ? "Controladores indisponíveis • compras bloqueadas" : BoardReadiness.Count == 2 && BoardReadiness.All(board => board.Ready) && Serial.Counters.All(board => !board.Quarantined) ? "Controladores prontos para retiradas" : "Erro de comunicação • compras bloqueadas • consulte a operação";
    private readonly SqlEventSink _sql;
    private readonly DemoRemote _remote;
    private readonly CancellationTokenSource _shutdown = new();
    private Task? _syncLoop;
    public string LastSyncOutcome { get; private set; } = "WaitingForCadence";
    public bool Offline { get => _remote.Offline; set => _remote.Offline = value; }
    public bool DevelopmentToolsEnabled { get; private set; }
    internal static bool IsMarkedSynthetic(string directory)
    {
        try
        {
            if (!Path.GetFileName(Path.GetFullPath(directory)).StartsWith("functional-", StringComparison.Ordinal)) return false;
            using var marker = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "functional-fixture.json")));
            return marker.RootElement.TryGetProperty("AuthorizedSyntheticDevelopment", out var allowed) && allowed.ValueKind == JsonValueKind.True && marker.RootElement.TryGetProperty("OwnerPreparedInstallation", out var prepared) && prepared.ValueKind == JsonValueKind.False;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException) { return false; }
    }
    public bool IsBoardReady(string boardId) => Serial?.Counters.Any(board => board.BoardId == boardId && !board.Quarantined) == true;
    internal async Task<Result<bool>> ArmNoSendQualificationAsync(CommandContext context, Guid slotId, CancellationToken token = default)
    {
        if(!DevelopmentToolsEnabled||Serial is null)return new(ResultCode.Forbidden,false);
        var slot=(await Market.GetSlotsAsync(token)).SingleOrDefault(row=>row.SlotId==slotId);
        if(slot is null)return new(ResultCode.SlotUnavailable,false);
        var admitted=await Market.AdmitDevelopmentFaultAsync(context,"RejectBeforeSend",token);
        if(admitted.Code!=ResultCode.Succeeded)return admitted;
        var armed=1;var expires=DateTimeOffset.UtcNow.AddSeconds(60);
        Serial.RejectBeforeSendForQualification=work=>work.BoardId==slot.BoardId&&work.Address==slot.Address&&DateTimeOffset.UtcNow<expires&&Interlocked.Exchange(ref armed,0)==1;
        return admitted;
    }
    internal async Task<Result<bool>> ArmReceiveQualificationAsync(CommandContext context,Guid slotId,bool noReply,CancellationToken token=default)
    {
        if(!DevelopmentToolsEnabled||Serial is null)return new(ResultCode.Forbidden,false);
        var slot=(await Market.GetSlotsAsync(token)).SingleOrDefault(row=>row.SlotId==slotId);if(slot is null)return new(ResultCode.SlotUnavailable,false);
        var admitted=await Market.AdmitDevelopmentFaultAsync(context,noReply?"ReceiveNoReply":"ReceiveIoFailure",token);if(admitted.Code!=ResultCode.Succeeded)return admitted;
        var armed=1;var expires=DateTimeOffset.UtcNow.AddSeconds(60);
        Serial.ReceiveFaultForQualification=work=>work.BoardId==slot.BoardId&&work.Address==slot.Address&&DateTimeOffset.UtcNow<expires&&Interlocked.Exchange(ref armed,0)==1?noReply?"NoReply":"IoFailure":null;
        return admitted;
    }
    private DemoRuntime(string directory, FreshDemoConfiguration config, Marketplace market, SyncService sync, DndCatalogSource source, CatalogMediaCache media, SqlEventSink sql, DemoRemote remote, SerialControllerAdapter? serial)
    { DirectoryPath = directory; Configuration = config; Market = market; Sync = sync; Source = source; Media = media; _sql = sql; _remote = remote; Serial = serial; }

    public static async Task<DemoRuntime> OpenAsync(string directory, int? emulatorPid, Action<StoreCommitObservation>? observer = null, Action<SerialTraffic>? transportObserver = null, Func<IBoardAdapter, IBoardAdapter>? qualificationBoard = null, Func<EventBatch, Action<ResultCode>>? syncObserver = null, bool enableDevelopmentTools = false)
    {
        directory = Path.GetFullPath(directory);
        var config = await FreshDemoProvisioner.LoadAsync(directory);
        // Normal open rejects unsupported schemas; no old-installation maintenance entry point is used.
        var store = await AccessStore.OpenCurrentFreshAsync(Path.Combine(directory, "marketplace.accdb"), config.TerminalId);
        store.CommitObserved = observer;
        CatalogMediaCache? media = null; DndCatalogSource? source = null; SqlEventSink? sql = null;
        SerialControllerAdapter? serial = null; Marketplace? market = null;
        try
        {
            if (store.CreatedNew) await PositionOfferFeature.ActivateNewAsync(store, config);
            await PositionOfferFeature.ValidateReadyAsync(store, config);
            var keys = await IdentityKeys.OpenAsync(Path.Combine(directory, "identity.dpapi"), store.CreatedNew);
            if (!keys.Available) throw new IOException("Identity storage is unavailable.");
            var clock = new SystemMarketplaceClock();
            media = new CatalogMediaCache(Path.Combine(directory, "media"));
            source = new DndCatalogSource(media);
            sql = new SqlEventSink(config.SqlConnection);
            var remote = new DemoRemote(sql, syncObserver);
            var emulatorVerification = FindEmulatorVerification(directory, emulatorPid);
            var connections = await ControllerConnectionSettings.LoadAsync(directory);
            serial = new SerialControllerAdapter(connections.Boards(directory), new ControllerConnectionSession(), emulatorVerification: emulatorVerification);
            serial.OutsideLocalTransaction = () => store.ActiveTransactions == 0;
            serial.Observe = transportObserver;
            IBoardAdapter board = (IBoardAdapter?)serial ?? new UnavailableBoard();
            var development = enableDevelopmentTools && IsMarkedSynthetic(directory);
            market = new Marketplace(store, keys, clock, qualificationBoard?.Invoke(board) ?? board, source, sql, media, developmentFaultsEnabled: development);
            await market.RecoverAsync();
            if (store.CreatedNew) await market.ProvisionDemoStaffAsync();
            var runtime = new DemoRuntime(directory, config, market, new SyncService(store, remote, clock), source, media, sql, remote, serial);
            runtime.ActiveControllerConnections = connections;
            runtime.DevelopmentToolsEnabled = development;
            await runtime.RefreshHardwareAsync();
            runtime._syncLoop = runtime.RunSyncAsync();
            return runtime;
        }
        catch
        {
            if (market is not null) await market.DisposeAsync(); else await store.DisposeAsync();
            if (serial is not null) await serial.DisposeAsync(); source?.Dispose(); media?.Dispose(); sql?.Dispose(); throw;
        }
    }
    private static IExternalSerialAnchor? FindEmulatorVerification(string directory, int? requestedPid)
    {
        // Optional proof for emulator-only diagnostics; normal hardware connectivity never depends on it.
        var executable = Path.Combine(AppContext.BaseDirectory, "Emulator", "NekoPcbEmulator.App.exe");
        try
        {
            if (requestedPid is not null)
            {
                var pathFile = Path.Combine(directory, "emulator-release-path.txt");
                if (File.Exists(pathFile)) executable = File.ReadAllText(pathFile).Trim();
                return new ProcessSerialAnchor(requestedPid.Value, executable, "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477");
            }
            foreach (var process in Process.GetProcessesByName("NekoPcbEmulator.App"))
            {
                using (process)
                {
                    if (process.HasExited || !string.Equals(process.MainModule?.FileName, executable, StringComparison.OrdinalIgnoreCase)) continue;
                    return new ProcessSerialAnchor(process.Id, executable, "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477");
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception) { }
        return null;
    }
    public async Task<IReadOnlyList<BoardStatus>> RefreshHardwareAsync(CancellationToken token = default)
    {
        var readiness = new List<BoardStatus>();
        if (Serial is not null) foreach (var board in new[] { "PCB-A", "PCB-B" }) readiness.Add(await Serial.ProbeAsync(board, token));
        BoardReadiness = readiness.ToArray(); return BoardReadiness;
    }
    private async Task RunSyncAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(120));
        try { while (await timer.WaitForNextTickAsync(_shutdown.Token)) { try { var status = await Sync.TickAsync(_shutdown.Token); LastSyncOutcome = status.ConflictCount > 0 ? "ConflictsRequireReview" : status.PendingCount > 0 ? "PendingRetry" : "Synchronized"; } catch (Exception) when (!_shutdown.IsCancellationRequested) { LastSyncOutcome = "SyncServiceUnavailable"; } } }
        catch (OperationCanceledException) { }
    }
    public async ValueTask DisposeAsync()
    {
        _shutdown.Cancel(); if (_syncLoop is not null) await _syncLoop;
        await Market.DisposeAsync(); if (Serial is not null) await Serial.DisposeAsync();
        Source.Dispose(); Media.Dispose(); _sql.Dispose(); _shutdown.Dispose();
    }
    private sealed class UnavailableBoard : IBoardAdapter
    {
        public Task<BoardStatus> ProbeAsync(string boardId, CancellationToken cancellationToken = default) => Task.FromResult(new BoardStatus(boardId, false, false, "Unavailable", 0, "NoConfiguredController"));
        public Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken cancellationToken = default) => Task.FromResult(new ActuationEvidence(HardwareOutcome.NoEffectProven, work.AttemptId, DateTimeOffset.UtcNow, [], "NoConfiguredController"));
    }
    private sealed class DemoRemote(SqlEventSink sql, Func<EventBatch, Action<ResultCode>>? observer) : IRemoteEventSink
    {
        public bool Offline;
        public async Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch, CancellationToken cancellationToken = default)
        {
            Action<ResultCode>? completed = null; try { completed = observer?.Invoke(batch); } catch { }
            try
            {
                var result = Offline ? new Result<IReadOnlyList<RemoteReceipt>>(ResultCode.RemoteUnavailable, null) : await sql.ApplyAsync(batch, cancellationToken);
                try { completed?.Invoke(result.Code); } catch { } return result;
            }
            catch { try { completed?.Invoke(ResultCode.RemoteUnavailable); } catch { } throw; }
        }
    }
}
