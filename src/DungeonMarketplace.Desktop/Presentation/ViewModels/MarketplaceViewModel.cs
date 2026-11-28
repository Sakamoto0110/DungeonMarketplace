using DungeonMarketplace.Core;
using NekoLib.Mvvm;
using NekoLib.Navigation;
using NekoLib.Navigation.Contracts.Runtime;
using NekoLib.Navigation.Runtime.Core;

namespace DungeonMarketplace.Desktop;

public sealed class MarketplaceViewModel : ViewModelBase
{
    public DemoRuntime Runtime { get; }
    public NavigationContext? Navigation { get; set; }
    public SessionSnapshot? Session { get; private set; }
    public ResultCode? LastAuthenticationResult { get; private set; }
    internal Func<SessionSnapshot?, Task>? QualificationAuthenticationCompletionGate { get; set; }
    public Guid? SelectedSlot { get; set; }
    public int Quantity { get; set; } = 1;
    public long Generation { get; private set; }
    internal StaffWorkspace StaffWorkspace { get; private set; } = new();
    public event Action? Updated;
    private CancellationTokenSource _sessionLifetime = new();
    private bool _idleReset;
    private Task _idleCleanup = Task.CompletedTask;
    private bool _closing;
    private string _status = "Bem-vindo. Explore o catálogo e escolha sua aventura.";
    public DiagnosticSeverity FeedbackSeverity { get; private set; }
    public string Status { get => _status; set { FeedbackSeverity=DiagnosticSeverity.Waiting; SetProperty(ref _status, value); Updated?.Invoke(); } }
    public void ReportPurchaseResult(Result<PurchaseSnapshot> result)
    {
        var issue=result.Value?.Units.LastOrDefault(unit=>unit.State is UnitState.Unknown or UnitState.FailedNoEffect);
        var text=result.Value is { } purchase?Ui.PurchaseStateText(purchase.State):Explain(result.Code);
        FeedbackSeverity=issue is null?result.Value?.State==PurchaseState.Fulfilled?DiagnosticSeverity.Working:DiagnosticSeverity.Waiting:HardwareDiagnostics.Classify(issue.HardwareReasonCode);
        if(issue is not null)text=Ui.HardwareMessage(issue);
        SetProperty(ref _status,text,nameof(Status));Updated?.Invoke();
    }
    public MarketplaceViewModel(DemoRuntime runtime) { Runtime = runtime; }
    public CommandContext Context(string reason) => new(Guid.NewGuid(), Session?.SessionId ?? Guid.Empty, reason);
    public Task<T> Work<T>(Func<CancellationToken, Task<T>> action) { var token = _sessionLifetime.Token; return Task.Run(() => action(token)); }
    public async Task Run(Func<Task> action)
    {
        var generation = Generation;
        try { await action(); }
        catch (OperationCanceledException) { if (generation == Generation) Status = "Sessão encerrada. Operação cancelada."; }
        catch (Exception) { if (generation == Generation) Status = "Serviço indisponível. Tente novamente ou consulte a operação."; }
    }
    public async Task<bool> AuthenticateAsync(bool register, string name, string username, string email, string password, Guid operation, CancellationToken formLifetime = default)
    {
        var generation = Generation;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(_sessionLifetime.Token, formLifetime);
        var result = await Task.Run(() => register ? Runtime.Market.RegisterAsync(operation, name, username, email, password, lifetime.Token) : Runtime.Market.LoginAsync(username, password, lifetime.Token));
        if (Runtime.DevelopmentToolsEnabled && QualificationAuthenticationCompletionGate is { } completionGate) await completionGate(result.Value);
        if (generation != Generation || formLifetime.IsCancellationRequested)
        { if (result.Value is { } orphan) Runtime.Market.Logout(orphan.SessionId); return false; }
        LastAuthenticationResult = result.Code;
        if (result.Code != ResultCode.Succeeded || result.Value is null) { Status = Explain(result.Code); return false; }
        if (Session is { } previous) Runtime.Market.Logout(previous.SessionId);
        Session = result.Value;
        StaffWorkspace = new();
        NavigationService.Session.SignIn(Enum.GetValues<Role>().Where(role => role <= Session.Role).Select(role => role.ToString()).ToArray());
        Status = register ? "Conta criada. Você recebeu 1.000 créditos." : "Bem-vindo, " + Session.PersonalName + ".";
        Updated?.Invoke(); return true;
    }
    public void ClearSession()
    {
        Generation++; _sessionLifetime.Cancel(); _sessionLifetime.Dispose(); _sessionLifetime = new();
        if (Session is { } previous) Runtime.Market.Logout(previous.SessionId);
        Session = null; SelectedSlot = null; Quantity = 1; StaffWorkspace = new();
        NavigationService.Session.SignOut();
        Navigation?.Services.Get<IDialogService>().CloseAll();
        Navigation?.Services.Get<IPromptService>().CloseAll();
        Navigation?.Services.Get<IPopoverService>().CloseAll();
        NavigationService.DismissCurrentToast();
        Status = "Sessão encerrada. Toque para começar."; Updated?.Invoke();
    }
    public async Task SignOutAsync()
    {
        await _idleCleanup;
        _idleReset = true;
        try { ClearSession(); await NavigationService.ResetAsync(); await NavigationService.GoIdleAsync(); }
        finally { _idleReset = false; }
    }
    public async Task NavigateAsync<T>() where T : class, NekoLib.Navigation.Contracts.Pages.IPageView
    { await _idleCleanup; if (!_closing) await NavigationService.SwitchPage<T>(); }
    public async Task WaitForIdleCleanupAsync() => await _idleCleanup;
    public void EnterIdle()
    {
        ClearSession();
        if (_idleReset || _closing) return;
        _idleReset = true;
        var generation = Generation;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _idleCleanup = completion.Task;
        // Run after the current navigation releases its gate; resetting here clears all
        // sensitive cached pages and Back history, including inactivity-triggered idle.
        System.Windows.Application.Current.Dispatcher.BeginInvoke(async () =>
        {
            try
            {
                if (_closing || generation != Generation || NavigationService.Current is not IdlePage) return;
                await NavigationService.ResetAsync();
                if (!_closing) await NavigationService.GoIdleAsync();
            }
            catch (Exception) { if (!_closing && generation == Generation) Status = "Não foi possível restaurar a tela inicial. Encerre e reabra o terminal."; }
            finally { _idleReset = false; completion.TrySetResult(); }
        });
    }
    public void BeginShutdown() { _closing = true; ClearSession(); }
    public async Task<bool> EnsureLoginAsync()
    { await _idleCleanup; if (Session is not null) return true; return await NavigationService.ShowDialogAsync<LoginDialog>() && Session is not null; }
    public static string Explain(ResultCode code) => code switch
    {
        ResultCode.Succeeded => "Operação concluída.", ResultCode.Pending => "Compra em andamento. Acompanhe sua retirada na sua conta.",
        ResultCode.Validation => "Confira os campos e os valores informados.", ResultCode.DuplicateUsername => "Este nome de usuário já está em uso.",
        ResultCode.DuplicateEmail => "Este e-mail já está em uso.", ResultCode.InvalidCredentials => "Usuário ou senha inválidos.",
        ResultCode.Unauthenticated => "Entre em sua conta para continuar.", ResultCode.Forbidden => "Sua conta não tem autorização para esta ação.",
        ResultCode.InsufficientCredit => "Créditos insuficientes.", ResultCode.InsufficientStock => "Estoque insuficiente para a quantidade escolhida.",
        ResultCode.QuoteChanged => "Preço ou estoque mudou. Confira a seleção novamente.", ResultCode.Busy => "Retirada em andamento. Aguarde.",
        ResultCode.UnknownPhysicalOutcome => "Retirada incerta. Sua reserva está preservada; procure a operação.",
        ResultCode.SlotUnavailable => "Compartimento indisponível. Consulte a operação.", ResultCode.CapacityExceeded => "Quantidade acima da capacidade.",
        ResultCode.RemoteUnavailable => "Serviço remoto indisponível. O catálogo local continua disponível.",
        ResultCode.LocalStoreUnavailable => "Banco local indisponível. Vendas bloqueadas.", ResultCode.InsufficientEvidence => "Evidência insuficiente para resolver a retirada.",
        ResultCode.AlreadyResolved => "Esta tentativa já foi resolvida.", ResultCode.OperationConflict => "Esta operação já possui outro conteúdo.",
        ResultCode.UnsupportedConfiguration => "Configuração física indisponível.", ResultCode.CancelledBeforeAdmission => "Operação cancelada antes da confirmação.",
        _ => "A operação precisa de atenção da equipe."
    };
}
