using System.Windows.Controls;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private void RenderUnknown(IReadOnlyList<PurchaseSnapshot> unknown)
    {
        var model = Ui.Model;
        var reconciliation = new StackPanel(); reconciliation.Children.Add(Ui.Heading("Retiradas incertas • D10"));
        var attempts = unknown.SelectMany(purchase => purchase.Units.Where(unit => unit.State == UnitState.Unknown && unit.AttemptId is not null).Select(unit => new AttemptChoice(purchase.PurchaseId, unit.AttemptId!.Value, unit.UnitPriceCredits))).ToArray();
        var pending = new ComboBox { ItemsSource = attempts, DisplayMemberPath = "Label", SelectedIndex = 0, FontSize = 16 }; reconciliation.Children.Add(pending);
        var eventKind = new ComboBox { ItemsSource = new[] { "OpeningObserved", "RotationObserved", "OpeningFailed", "NoRotation", "NoSend", "ContentsPresent" }, SelectedIndex = 0, FontSize = 16 }; reconciliation.Children.Add(eventKind);
        var evidenceSummary = Ui.Field(reconciliation, "Descreva a evidência observada"); var resolveReason = Ui.Field(reconciliation, "Motivo da conciliação"); var outcomes = new ComboBox { ItemsSource = new[] { "Retirada confirmada", "Sem efeito físico" }, SelectedIndex = 0, FontSize = 16 }; reconciliation.Children.Add(outcomes);
        reconciliation.Children.Add(Ui.Text("A evidência deve corresponder à tentativa. Conteúdo ainda presente no Locker não prova falha de abertura. A conciliação usa somente reserva e preço originais.", 13));
        reconciliation.Children.Add(ActionButton("Registrar evidência e resolver uma tentativa", async () =>
        {
            if (pending.SelectedItem is not AttemptChoice attempt) return;
            var witness = new WitnessRequest(attempt.AttemptId, (string)eventKind.SelectedItem, DateTimeOffset.UtcNow, evidenceSummary.Text); var context = model.Context(resolveReason.Text);
            var evidence = await model.Work(token => model.Runtime.Market.RecordWitnessAsync(context, witness, token));
            if (!Current) return; if (evidence.Value is null) { model.Status = MarketplaceViewModel.Explain(evidence.Code); return; }
            var resolution = new ResolutionRequest(attempt.AttemptId, outcomes.SelectedIndex == 0 ? ResolutionOutcome.Fulfilled : ResolutionOutcome.NoEffect, [evidence.Value]); var resolveContext = model.Context(resolveReason.Text);
            await ShowResult(model.Work(token => model.Runtime.Market.ResolveAsync(resolveContext, resolution, token)));
        })); AddSection("Retiradas incertas", reconciliation);
    }
}
