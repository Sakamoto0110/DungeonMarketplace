using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class StaffStockPanel
{
    private sealed record SpringRow(int Address, Border Card, TextBlock Title, TextBlock State, TextBlock Quantity, Button Minus, Button Plus, Button Save, Button Cancel, Button Note, TextBlock Notice, StockPositionDraft Draft)
    {
        internal object Evidence()
        {
            ScrollViewer? viewport = null;
            for (DependencyObject? parent = Card; parent is not null; parent = System.Windows.Media.VisualTreeHelper.GetParent(parent)) if (parent is ScrollViewer scroll) { viewport = scroll; break; }
            var top = viewport is not null && Card.IsLoaded ? Card.TranslatePoint(new Point(), viewport).Y : double.NaN;
            return new { Address, Label = "S" + (Address + 1), Title = Title.Text, State = State.Text, Quantity = Quantity.Text, Note = Draft.Note, Draft.Uncertain, MinusEnabled = Minus.IsEnabled, PlusEnabled = Plus.IsEnabled, SaveLabel = Save.Content as string, SaveEnabled = Save.IsEnabled, SaveVisible = Save.Visibility == Visibility.Visible, CancelLabel = Cancel.Content as string, CancelEnabled = Cancel.IsEnabled, CancelVisible = Cancel.Visibility == Visibility.Visible, Notice = Notice.Text, Width = Card.ActualWidth, Height = Card.ActualHeight, StepWidth = Plus.ActualWidth, StepHeight = Plus.ActualHeight, Round = true, TopInViewport = double.IsFinite(top) ? (double?)top : null, VisibleInViewport = viewport is not null && top < viewport.ActualHeight && top + Card.ActualHeight > 0 };
        }
    }
    private bool Actionable => Current && !_submitting && !_refreshing && !((MainWindow)Application.Current.MainWindow).IsChromeBlocked;
    private void RenderSpringRows()
    {
        var epoch = _selection;
        foreach (var target in EmulatorDiagnosticPanel.Targets(DispensingKind.Spring).Where(target => Slot(target.Kind, target.Address)?.ProductId is not null))
        {
            var slot = Slot(target.Kind, target.Address); var product = _products.FirstOrDefault(item => item.ProductId == slot?.ProductId);
            var content = new StackPanel(); var line = new Grid(); line.ColumnDefinitions.Add(new()); line.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            var description = new StackPanel(); description.Children.Add(TerminalDesign.Text(target.Label + " • " + (product?.Name ?? "Sem produto alocado"), 18, "#FFF1D4", true));
            description.Children.Add(TerminalDesign.Text(slot is null ? "Não configurada • estoque 0" : StateText(slot), 14, "#DCC49A"));
            var select = TerminalDesign.Button("", () => { if (epoch == _selection) Select(target.Kind, target.Address); return Task.CompletedTask; });
            select.Content = description; select.HorizontalContentAlignment = HorizontalAlignment.Left; select.Padding = new Thickness(0, 4, 10, 4); select.Background = System.Windows.Media.Brushes.Transparent; select.BorderThickness = new Thickness(0); select.HorizontalAlignment = HorizontalAlignment.Stretch; line.Children.Add(select);
            var stepper = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var minus = RoundButton("−", () => { if (epoch == _selection) Step(target.Kind, target.Address, -1); return Task.CompletedTask; });
            var quantity = TerminalDesign.Text("0", 20, "#FFF1D4", true); quantity.Width = 36; quantity.TextAlignment = TextAlignment.Center; quantity.VerticalAlignment = VerticalAlignment.Center;
            var plus = RoundButton("+", () => { if (epoch == _selection) Step(target.Kind, target.Address, 1); return Task.CompletedTask; });
            stepper.Children.Add(minus); stepper.Children.Add(quantity); stepper.Children.Add(plus); Grid.SetColumn(stepper, 1); line.Children.Add(stepper); content.Children.Add(line);
            var actions = new WrapPanel(); var note = NoteButton(target.Kind, target.Address, slot?.ProductId); actions.Children.Add(note);
            var save = CompactButton("Salvar", () => epoch == _selection ? SaveRestockAsync(target.Kind, target.Address) : Task.CompletedTask); actions.Children.Add(save);
            var cancel = CompactButton("Cancelar", () => { if (epoch == _selection) CancelDraft(target.Kind, target.Address); return Task.CompletedTask; }); actions.Children.Add(cancel); content.Children.Add(actions);
            var notice = TerminalDesign.Text("", 14, "#E7C78E"); notice.Visibility = Visibility.Collapsed; content.Children.Add(notice);
            var card = Ui.Card(content); card.Padding = new Thickness(16, 12, 16, 12); card.Margin = new Thickness(0, 4, 0, 8); if (_state.Address == target.Address) card.BorderBrush = TerminalDesign.Brush("#EDAF3C");
            _springRows[target.Address] = new(target.Address, card, (TextBlock)description.Children[0], (TextBlock)description.Children[1], quantity, minus, plus, save, cancel, note, notice, Draft(target.Kind, target.Address, slot?.ProductId)); _body.Children.Add(card); UpdateSpringRow(target.Address);
        }
        if (_springRows.Count == 0) _body.Children.Add(Ui.Text("Nenhuma Spring com produto alocado.", 17));
    }
    private static Button CompactButton(string title, Func<Task> action)
    { var button = TerminalDesign.Button(title, action); button.FontSize = 14; button.MinHeight = 44; button.Padding = new Thickness(12, 7, 12, 7); button.Margin = new Thickness(8, 2, 0, 0); return button; }
    private static Button RoundButton(string title, Func<Task> action)
    {
        var plus = title == "+";
        var button = TerminalDesign.Button(title, action); button.Width = button.Height = button.MinWidth = button.MinHeight = 44; button.Padding = new Thickness(0); button.Margin = new Thickness(2); button.FontSize = 24;
        button.HorizontalContentAlignment = HorizontalAlignment.Center; button.VerticalContentAlignment = VerticalAlignment.Center;
        button.Background = TerminalDesign.Brush(plus ? "#234234" : "#49282A"); button.BorderBrush = TerminalDesign.Brush(plus ? "#548B6B" : "#9B5757"); button.Foreground = TerminalDesign.Brush(plus ? "#E6F4DF" : "#FCE5DF");
        var surface = new FrameworkElementFactory(typeof(Border), "RoundSurface"); surface.SetValue(Border.CornerRadiusProperty, new CornerRadius(22)); surface.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        foreach (var pair in new[] { (Border.BackgroundProperty, "Background"), (Border.BorderBrushProperty, "BorderBrush") }) surface.SetBinding(pair.Item1, new Binding(pair.Item2) { RelativeSource = RelativeSource.TemplatedParent });
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter)); presenter.SetBinding(ContentPresenter.ContentProperty, new Binding("Content") { RelativeSource = RelativeSource.TemplatedParent }); presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); surface.AppendChild(presenter);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = surface };
        var hover = new Trigger { Property = IsMouseOverProperty, Value = true }; hover.Setters.Add(new Setter(Border.BackgroundProperty, TerminalDesign.Brush(plus ? "#2F5944" : "#633237"), "RoundSurface")); template.Triggers.Add(hover);
        var pressed = new Trigger { Property = Button.IsPressedProperty, Value = true }; pressed.Setters.Add(new Setter(Border.BackgroundProperty, TerminalDesign.Brush(plus ? "#3B7155" : "#7B3F44"), "RoundSurface")); template.Triggers.Add(pressed);
        var focus = new Trigger { Property = IsKeyboardFocusedProperty, Value = true }; focus.Setters.Add(new Setter(Border.BorderBrushProperty, TerminalDesign.Brush("#FFE1A5"), "RoundSurface")); focus.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(2), "RoundSurface")); template.Triggers.Add(focus);
        var disabled = new Trigger { Property = IsEnabledProperty, Value = false }; disabled.Setters.Add(new Setter(Border.BackgroundProperty, TerminalDesign.Brush("#242019"), "RoundSurface")); disabled.Setters.Add(new Setter(Border.BorderBrushProperty, TerminalDesign.Brush("#4B4339"), "RoundSurface")); disabled.Setters.Add(new Setter(Control.ForegroundProperty, TerminalDesign.Brush("#A99E8B"))); disabled.Setters.Add(new Setter(OpacityProperty, .65)); template.Triggers.Add(disabled);
        button.Template = template; System.Windows.Automation.AutomationProperties.SetName(button, title == "+" ? "Preparar mais uma unidade" : "Diminuir quantidade preparada"); return button;
    }
    internal bool Step(DispensingKind kind, int address, int delta)
    {
        if (!Actionable || _state.Kind != DispensingKind.Spring || kind != DispensingKind.Spring || delta is not (-1 or 1) || !_springRows.ContainsKey(address)) return false;
        var slot = Slot(kind, address); var draft = Draft(kind, address, slot?.ProductId);
        if (PositionUncertain(kind, address) || delta > 0 && (!Eligible(slot) || draft.Quantity >= slot!.Capacity - slot.OnHand) || delta < 0 && draft.Quantity == 0) return false;
        draft.Quantity += delta; draft.Edited(); UpdateSpringRow(address); return true;
    }
    private void UpdateSpringRow(int address)
    {
        if (!_springRows.TryGetValue(address, out var row)) return;
        var slot = Slot(DispensingKind.Spring, address); var draft = Draft(DispensingKind.Spring, address, slot?.ProductId);
        var editable = Current && !_refreshing && !_submitting && !PositionUncertain(DispensingKind.Spring, address);
        row.Quantity.Text = draft.Quantity.ToString(); row.Minus.IsEnabled = editable && draft.Quantity > 0;
        row.Plus.IsEnabled = editable && Eligible(slot) && draft.Quantity < slot!.Capacity - slot.OnHand;
        row.Save.Visibility = row.Cancel.Visibility = slot?.ProductId is not null ? Visibility.Visible : Visibility.Collapsed;
        row.Save.IsEnabled = editable && Eligible(slot) && draft.Quantity > 0 && draft.Quantity <= slot!.Capacity - slot.OnHand;
        row.Cancel.IsEnabled = editable && (draft.Quantity > 0 || draft.Note.Length > 0);
        row.Note.IsEnabled = editable && slot?.ProductId is not null;
    }
    private Button NoteButton(DispensingKind kind, int address, Guid? product)
    {
        var epoch = _selection; var button = TerminalDesign.Button("Adicionar observação", () => epoch == _selection ? EditNoteAsync(kind, address, product) : Task.CompletedTask);
        button.FontSize = 14; button.MinHeight = 44; button.Padding = new Thickness(2, 8, 8, 8); button.Background = System.Windows.Media.Brushes.Transparent; button.BorderThickness = new Thickness(0); button.HorizontalAlignment = HorizontalAlignment.Left; button.IsEnabled = product is not null; return button;
    }
    internal bool BeginNote(DispensingKind kind, int address)
    {
        var slot = Slot(kind, address);
        var button = kind == DispensingKind.Spring ? _springRows.GetValueOrDefault(address)?.Note : _lockerNote;
        if (!Actionable || _state.Kind != kind || slot?.ProductId is null || button is not { IsVisible: true, IsEnabled: true } || kind == DispensingKind.Locker && address != _state.Address) return false;
        _ = Ui.Model.Run(() => EditNoteAsync(kind, address, slot.ProductId)); return true;
    }
    internal bool CanSave(DispensingKind kind, int address) => Actionable && _state.Kind == kind && (kind == DispensingKind.Spring
        ? _springRows.GetValueOrDefault(address)?.Save is { IsVisible: true, IsEnabled: true }
        : address == _state.Address && _replenish is { IsVisible: true, IsEnabled: true });
    internal bool CanAllocate(DispensingKind kind, int address) => Actionable && IsSelected(kind, address) && _allocate is { IsVisible: true, IsEnabled: true };
    internal bool CancelDraft(DispensingKind kind, int address)
    {
        var control = kind == DispensingKind.Spring ? _springRows.GetValueOrDefault(address)?.Cancel : _lockerCancel;
        if (!Actionable || _state.Kind != kind || control is not { IsVisible: true, IsEnabled: true } || kind == DispensingKind.Locker && address != _state.Address) return false;
        var draft = Draft(kind, address, Slot(kind, address)?.ProductId); if (PositionUncertain(kind, address)) return false;
        draft.Quantity = 0; draft.Note = ""; draft.Operation = Guid.NewGuid();
        foreach (var field in draft.Fields.Keys.Where(field => field != "capacity").ToArray()) draft.Fields.Remove(field);
        _validation = []; _firstInvalidField = null;
        if (kind == DispensingKind.Locker) Render(); else UpdateSpringRow(address);
        if (kind == DispensingKind.Spring && _springRows.TryGetValue(address, out var row)) { row.Notice.Text = "Rascunho cancelado. Nenhuma entrada foi registrada."; row.Notice.Visibility = Visibility.Visible; }
        else ShowNotice("Rascunho cancelado. Nenhuma entrada foi registrada.");
        return true;
    }
    private async Task EditNoteAsync(DispensingKind kind, int address, Guid? product)
    {
        if (!Actionable || product is null || Slot(kind, address)?.ProductId != product) return;
        var draft = Draft(kind, address, product);
        bool OwnsDraft() => Current && _state.Kind == kind && Slot(kind, address)?.ProductId == product && !PositionUncertain(kind, address);
        var result = await NavigationService.ShowPromptAsync<StockNotePrompt, string>(new StockNoteContext(OwnsDraft, new EmulatorDiagnosticTarget(kind, address).Label, draft.Note));
        if (result is null || !OwnsDraft()) return;
        draft.Note = result; draft.Edited(); if (kind == DispensingKind.Spring) UpdateSpringRow(address);
        var message = "Observação preparada para " + new EmulatorDiagnosticTarget(kind, address).Label + ". Use Salvar para registrar a entrada.";
        if (kind == DispensingKind.Spring && _springRows.TryGetValue(address, out var row)) { row.Notice.Text = message; row.Notice.Visibility = Visibility.Visible; } else ShowNotice(message);
    }
}
