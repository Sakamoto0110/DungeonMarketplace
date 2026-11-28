using System.Windows;
using System.Windows.Controls;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed partial class StaffStockPanel
{
    private ComboBox? _allocationPositions;
    private sealed record AllocationPosition(EmulatorDiagnosticTarget Target, string Label);
    private static bool AllocationEligible(SlotSnapshot? slot) => slot is null or { OnHand: 0, Held: 0, Busy: false, HasUnknown: false };
    private void SelectMode(DispensingKind kind)
    {
        var address = kind == DispensingKind.Spring ? _slots.Where(slot => slot.Kind == kind && slot.ProductId is not null).Select(slot => slot.Address).DefaultIfEmpty(0).Min() : 0;
        Select(kind, address);
    }
    private void AddAllocationToggle(Panel modes)
    {
        if (_state.Kind != DispensingKind.Spring || Ui.Model.Session?.Role < Role.Administrator) return;
        var button = CompactButton(_state.AllocationOpen ? "Fechar alocação" : "Alocar Spring", () => { SetAllocationOpen(!_state.AllocationOpen); return Task.CompletedTask; }); modes.Children.Add(button);
    }
    internal bool SetAllocationOpen(bool open)
    {
        _state.AllocationOpen = false;
        return false; // Allocation is an actual separate page; Stock has no hidden allocation form.
    }
    private void RenderAllocationSelector()
    {
        if (Ui.Model.Session?.Role < Role.Administrator) { _state.AllocationOpen = false; return; }
        var epoch = _selection;
        var positions = EmulatorDiagnosticPanel.Targets(DispensingKind.Spring).Where(target => AllocationEligible(Slot(target.Kind, target.Address)))
            .Select(target => new AllocationPosition(target, target.Label + " • " + (Slot(target.Kind, target.Address)?.ProductId is null ? "sem produto alocado" : "vazia • realocar produto"))).ToArray();
        _body.Children.Add(Ui.Text("Alocar Spring • escolha uma posição elegível", 18));
        if (positions.Length == 0) { _body.Children.Add(Ui.Text("Nenhuma posição está disponível para alocação.", 16)); return; }
        var combo = new ComboBox { ItemsSource = positions, DisplayMemberPath = "Label", FontSize = 17, MinHeight = 44, Margin = new Thickness(0, 0, 0, 12) }; _allocationPositions = combo;
        combo.SelectedItem = positions.FirstOrDefault(position => position.Target.Address == _state.Address);
        combo.SelectionChanged += (_, _) => { if (Current && epoch == _selection && ReferenceEquals(combo, _allocationPositions) && combo.SelectedItem is AllocationPosition position) Select(position.Target.Kind, position.Target.Address); };
        _body.Children.Add(combo);
    }
    internal bool SelectFromVisibleControl(DispensingKind kind, int address)
    {
        if (!Actionable) return false;
        if (kind == DispensingKind.Spring && Slot(kind, address)?.ProductId is null)
        {
            if (Ui.Model.Session?.Role < Role.Administrator || !_state.AllocationOpen || _allocationPositions is not { IsVisible: true, IsEnabled: true } combo
                || combo.Items.OfType<AllocationPosition>().FirstOrDefault(position => position.Target.Address == address) is not { } position) return false;
            combo.SelectedItem = position; return _state.Address == address;
        }
        Select(kind, address); return _state.Kind == kind && _state.Address == address;
    }
    internal bool SetComboOpen(string target, bool open)
    {
        if (!Actionable || Ui.Model.Session?.Role < Role.Administrator) return false;
        var combo = target switch { "allocation-position" => _allocationPositions, "allocation-product" => _productChoices, _ => null };
        if (combo is not { IsVisible: true, IsEnabled: true }) return false;
        if (open) { combo.BringIntoView(); combo.Focus(); }
        combo.IsDropDownOpen = open; return true;
    }
    internal void CloseComboPopups()
    { if (_allocationPositions is not null) _allocationPositions.IsDropDownOpen = false; if (_productChoices is not null) _productChoices.IsDropDownOpen = false; }
    private object AllocationEvidence() => new
    {
        Open = _state.Kind == DispensingKind.Spring && _state.AllocationOpen && Ui.Model.Session?.Role >= Role.Administrator, Limit = 16,
        Positions = _allocationPositions?.Items.OfType<AllocationPosition>().Select(position => new { position.Target.Address, position.Target.Label }).ToArray(),
        PositionCombo = ComboEvidence(_allocationPositions), ProductCombo = ComboEvidence(_productChoices)
    };
    private static object? ComboEvidence(ComboBox? combo)
    {
        if (combo is null) return null;
        var popup = combo.Template?.FindName("PART_Popup", combo) as System.Windows.Controls.Primitives.Popup;
        return new { combo.IsVisible, combo.IsEnabled, combo.IsDropDownOpen, Width = combo.ActualWidth, Height = combo.ActualHeight, Background = combo.Background?.ToString(), Foreground = combo.Foreground?.ToString(), Selected = (combo.SelectedItem as ProductSnapshot)?.Name ?? (combo.SelectedItem as AllocationPosition)?.Label,
            PopupBackground = (popup?.Child as Border)?.Background?.ToString(), ItemCount = combo.Items.Count,
            Items = combo.Items.Cast<object>().Take(20).Select(item => { var container = combo.ItemContainerGenerator.ContainerFromItem(item) as ComboBoxItem; return new { Label = (item as ProductSnapshot)?.Name ?? (item as AllocationPosition)?.Label, Background = container?.Background?.ToString(), Foreground = container?.Foreground?.ToString(), container?.IsSelected, container?.IsHighlighted, Height = container?.ActualHeight }; }).ToArray() };
    }
}
