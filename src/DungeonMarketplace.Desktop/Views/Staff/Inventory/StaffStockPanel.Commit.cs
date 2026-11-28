using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed partial class StaffStockPanel
{
    private sealed record PreSaveView(SlotSnapshot Slot, Guid Session, int Submissions) { internal bool Used; }
    private PreSaveView? _qualificationPreSave;
    private (DispensingKind Kind, int Address)? _qualificationCaptureTarget;
    internal void CapturePreSaveForQualification(DispensingKind kind, int address)
    {
        if (_qualificationPreSave is null && Current && CanSave(kind, address) && DemoRuntime.IsMarkedSynthetic(Ui.Model.Runtime.DirectoryPath)) _qualificationCaptureTarget = (kind, address);
    }
    internal bool ReviewPreSaveForQualification()
    {
        // Reuses only this live panel's genuine pre-save view; no caller-supplied snapshot or persistence change is accepted.
        if (!Actionable || !DemoRuntime.IsMarkedSynthetic(Ui.Model.Runtime.DirectoryPath) || _qualificationPreSave is not { Used: false } view || view.Session != _actorSession
            || !IsSelected(view.Slot.Kind, view.Slot.Address) || LastResultCode != ResultCode.Succeeded || _serviceSubmissions != view.Submissions + 1
            || Slot(view.Slot.Kind, view.Slot.Address) is not { } current || current.SlotId != view.Slot.SlotId || current.ProductId != view.Slot.ProductId || current.Revision <= view.Slot.Revision) return false;
        view.Used = true;
        ApplySnapshots(_slots.Select(slot => slot.SlotId == view.Slot.SlotId ? view.Slot : slot).ToArray(), _products);
        ShowNotice("Qualificação: visualização anterior à gravação. Salvar deve conferir a revisão atual sem repetir a reposição."); return true;
    }
    private object? StaleViewEvidence() => _qualificationPreSave is { } view ? new { Position = view.Slot.Label, OriginalRevision = view.Slot.Revision, view.Used, Scope = "Genuine same-page/session pre-save view only; no stored-row change" } : null;
    private void RenderLockerFields()
    {
        _lockerFieldsVisible = true;
        var product = _products.FirstOrDefault(item => item.ProductId == _state.ProductId);
        var attributes = product?.CatalogVariants.SelectMany(variant => variant.Attributes).GroupBy(attribute => attribute.Name).ToDictionary(group => group.Key, group => group.First().Value);
        _body.Children.Add(Ui.Text("Identidade do exemplar", 21));
        AddDraftField(_body, "name", "Nome do exemplar"); AddDraftField(_body, "category", "Categoria (opcional)", product?.Name ?? ""); AddDraftField(_body, "hp", "Pontos de vida (opcional)", attributes?.GetValueOrDefault("hit_points") ?? "");
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        foreach (var pair in new[] { ("strength", "Força"), ("dexterity", "Destreza"), ("constitution", "Constituição"), ("intelligence", "Inteligência"), ("wisdom", "Sabedoria"), ("charisma", "Carisma") })
        { var field = new StackPanel { Margin = new Thickness(4) }; AddDraftField(field, pair.Item1, pair.Item2 + " (opcional)", attributes?.GetValueOrDefault(pair.Item1) ?? ""); grid.Children.Add(field); }
        _body.Children.Add(grid); AddDraftField(_body, "trait", "Observação individual do exemplar (opcional)");
    }
    internal Task SubmitAsync(bool allocate) => CommitAsync(_state.Kind, _state.Address, allocate);
    internal Task SaveRestockAsync(DispensingKind kind, int address) => CommitAsync(kind, address, false);
    private async Task CommitAsync(DispensingKind kind, int address, bool allocate)
    {
        if (allocate) { ShowNotice("Configure produto e preço na página Alocação. Estoque registra apenas reposição."); return; }
        if (!Actionable || _state.Kind != kind || address < 0 || address >= (kind == DispensingKind.Spring ? 16 : 25) || kind == DispensingKind.Locker && address != _state.Address || allocate && address != _state.Address) return;
        PreserveDrafts(); var epoch = _selection; var shown = Slot(kind, address); var productId = allocate ? _state.ProductId : shown?.ProductId;
        var product = _products.FirstOrDefault(item => item.ProductId == productId); var draft = Draft(kind, address, productId);
        var errors = new List<string>(); _firstInvalidField = null;
        void Invalid(string field, string message) { _firstInvalidField ??= field; errors.Add(message); }
        if (allocate && Ui.Model.Session?.Role < Role.Administrator) Invalid("product", "A alocação exige Administrador ou Superuser.");
        if (product is null) Invalid("product", "Selecione um produto aprovado e com preço.");
        if (!allocate && !Eligible(shown)) Invalid("position", "Esta posição não está disponível para reposição. Confira alocação, capacidade, reservas e retiradas pendentes.");
        if (PositionUncertain(kind, address)) Invalid("position", "O resultado anterior precisa ser conferido. A reposição não será enviada novamente automaticamente.");
        if (draft.Note.Length > StockNotePrompt.MaximumNoteLength) Invalid("reason", "Reduza a observação para até 128 caracteres. Seu texto foi preservado.");
        var quantity = kind == DispensingKind.Locker ? 1 : draft.Quantity;
        var capacity = kind == DispensingKind.Locker ? 1L : _draftFields.TryGetValue("capacity", out var input) ? Ui.Number(input) : 0;
        if (allocate && capacity is < 1 or > 1000) Invalid("capacity", "Informe a capacidade da Spring como número inteiro entre 1 e 1.000.");
        if (!allocate && (quantity <= 0 || shown is not null && quantity > shown.Capacity - shown.OnHand)) Invalid("quantity", "Prepare uma quantidade entre 1 e o espaço livre da posição.");
        ExemplarSnapshot? exemplar = null;
        if (!allocate && kind == DispensingKind.Locker)
        {
            var fields = draft.Fields; var name = fields.GetValueOrDefault("name", "").Trim(); var category = fields.GetValueOrDefault("category", "").Trim();
            if (string.IsNullOrWhiteSpace(name)) Invalid("name", "Informe o nome do exemplar que será colocado no Locker.");
            int? hp = null; var hpText = fields.GetValueOrDefault("hp", ""); var values = new Dictionary<string, int>();
            if (!string.IsNullOrWhiteSpace(hpText)) { if (int.TryParse(hpText, out var value)) hp = value; else Invalid("hp", "Pontos de vida deve ser um número inteiro ou ficar vazio."); }
            foreach (var field in new[] { "strength", "dexterity", "constitution", "intelligence", "wisdom", "charisma" })
                if (fields.TryGetValue(field, out var text) && !string.IsNullOrWhiteSpace(text)) { if (int.TryParse(text, out var value)) values[field] = value; else Invalid(field, "O atributo indicado deve ser um número inteiro ou ficar vazio."); }
            if (product is not null) exemplar = new(Guid.NewGuid(), product.ProductId, name, category, hp, JsonSerializer.Serialize(values), fields.GetValueOrDefault("trait", "").Trim());
        }
        _validation = errors.ToArray();
        if (errors.Count > 0) { LastResultCode = ResultCode.Validation; ShowNotice(string.Join("\n", errors.Select(error => "• " + error))); if (_firstInvalidField is { } field && _draftFields.TryGetValue(field, out var invalid)) { invalid.BringIntoView(); invalid.Focus(); } return; }
        var admitted = false; ResultCode? acknowledged = null;
        _operationPosition = (kind, address); _submitting = true; IsEnabled = false; ShowNotice("Conferindo a posição…");
        try
        {
            var model = Ui.Model;
            // This read is an admission check, not a replacement for the transaction's atomic expected-revision guard.
            var actual = await model.Work(token => model.Runtime.Market.GetSlotsAsync(token));
            if (!Current) return;
            if (epoch != _selection) { LastResultCode = ResultCode.QuoteChanged; ShowNotice("A posição foi atualizada durante a conferência. Confira os dados e use Salvar novamente. Nenhuma reposição foi enviada."); return; }
            var latest = actual.FirstOrDefault(slot => slot.Kind == kind && slot.Address == address);
            if ((shown is null) != (latest is null) || shown is not null && (latest!.SlotId != shown.SlotId || latest.Revision != shown.Revision))
            {
                LastResultCode = ResultCode.QuoteChanged; await _refresh(); ShowNotice("Estoque atualizado. Confira os dados antes de confirmar novamente. Nenhuma reposição foi enviada."); return;
            }
            if (!allocate && !Eligible(latest)) { LastResultCode = ResultCode.Busy; await _refresh(); ShowNotice("A posição mudou e não está disponível. Nenhuma reposição foi enviada."); return; }
            var position = new EmulatorDiagnosticTarget(kind, address);
            _lastAuditReason = (allocate ? $"Allocate {position.Label}: product {product!.ProductId:D}, capacity {capacity}." : $"Replenish {position.Label}: product {product!.ProductId:D}, units {quantity}.") + (string.IsNullOrWhiteSpace(draft.Note) ? "" : " Observation: " + draft.Note);
            if (!allocate && _qualificationPreSave is null && _qualificationCaptureTarget == (kind, address)) _qualificationPreSave = new(shown!, _actorSession, _serviceSubmissions);
            _qualificationCaptureTarget = null;
            var context = new CommandContext(draft.Operation, _actorSession, _lastAuditReason); _serviceSubmissions++; admitted = true;
            var result = allocate
                ? shown is null ? await model.Work(token => model.Runtime.Market.AllocatePhysicalPositionAsync(context, position, product!.ProductId, (int)capacity, token)) : await model.Work(token => model.Runtime.Market.AllocateAsync(context, shown.SlotId, product!.ProductId, (int)capacity, shown.Revision, token))
                : await model.Work(token => model.Runtime.Market.ReplenishAsync(context, shown!.SlotId, product!.ProductId, quantity, exemplar, shown.Revision, token));
            acknowledged = result.Code;
            if (!Current) return;
            LastResultCode = result.Code;
            if (result.Code == ResultCode.Succeeded)
            {
                draft.Quantity = 0; draft.Note = ""; draft.Operation = Guid.NewGuid();
                if (!allocate && kind == DispensingKind.Locker)
                {
                    draft.Fields.Clear();
                    if (ReferenceEquals(draft, SelectedDraft)) foreach (var field in _draftFields.Values) field.Clear();
                }
                if (allocate) _state.PendingCatalogProductId = null;
                await _refresh(); ShowNotice(allocate ? "Produto alocado. A posição continua vazia." : position.Label + ": entrada registrada uma vez.");
            }
            else
            {
                if (result.Code is ResultCode.QuoteChanged or ResultCode.Busy or ResultCode.CapacityExceeded) await _refresh();
                ShowNotice(result.Code is ResultCode.QuoteChanged or ResultCode.Busy ? "Estoque atualizado. Confira os dados antes de confirmar novamente. Nenhuma reposição foi repetida." : MarketplaceViewModel.Explain(result.Code));
            }
        }
        catch (Exception)
        {
            // A lost reply never authorizes a second operation ID or an automatic retry.
            draft.Uncertain = admitted && acknowledged is null;
            ShowNotice(acknowledged == ResultCode.Succeeded ? "A operação foi registrada. Não foi possível atualizar a visualização; use Atualizar estoque. O envio não será repetido."
                : draft.Uncertain ? "Não foi possível confirmar o resultado. Confira a posição e os movimentos registrados antes de outra reposição. O envio não será repetido automaticamente."
                : acknowledged is not null ? "A operação não foi concluída. Não foi possível atualizar a visualização; confira o estoque antes de outra confirmação."
                : "Não foi possível conferir o estoque. Nenhuma reposição foi enviada. Atualize a posição antes de tentar novamente.");
        }
        finally
        {
            _submitting = false;
            if (Current) { IsEnabled = !_refreshing; foreach (var row in _springRows.Keys) UpdateSpringRow(row); UpdateSelectedActions(); }
            _operationPosition = null;
        }
    }
}
