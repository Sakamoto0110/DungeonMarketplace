"""Generate explicit current-control MCP checks. Only separate one-call Save scripts can write stock."""
import json
import uuid
from pathlib import Path
run = Path(__file__).parent / "functional01"
run.mkdir(exist_ok=True)
calls = []
readonly = {"market_snapshot", "market_inventory", "market_controls", "market_accounts", "market_history", "market_wait"}
def call(name, tool, args=None, expected=None, ok=True, code=None, correlation=None):
    args = dict(args or {})
    if tool not in readonly: args["correlation"] = correlation or str(uuid.uuid4())
    row = {"Id": name, "Tool": tool, "Arguments": args}
    if expected is not None: row["Expected"] = expected
    if not ok: row["ExpectOk"] = False
    if code is not None: row["ExpectedCode"] = code
    calls.append(row)
    return args.get("correlation")
def output(name):
    (run / name).write_text(json.dumps(calls, indent=2) + "\n", encoding="utf-8")
    calls.clear()
def note(position, value, label):
    call(label + "-open", "market_stock_action", {"kind": "Spring", "address": position, "action": "note-open"})
    call(label + "-set", "market_stock_note", {"action": "set", "value": value})
    call(label + "-use-no-dml", "market_stock_note", {"action": "use"}, {"data.Stock.ServiceSubmissions": 0})

call("home", "market_navigate", {"route": "home"})
call("operator", "market_login", {"username": "neko-op", "credentialRef": "staff-seed"})
call("all16-stock-rows", "market_navigate", {"route": "Estoque"}, {"data.Stock.SpringRows.15.Label": "S16", "data.Stock.SpringRows.0.SaveLabel": "Salvar", "data.Stock.SpringRows.0.CancelLabel": "Cancelar", "data.Stock.ServiceSubmissions": 0})
call("authoritative-inventory", "market_inventory")
call("busy-s2-plus-blocked", "market_stock_step", {"address": 1, "delta": 1}, ok=False)
call("unknown-held-s3-plus-blocked", "market_stock_step", {"address": 2, "delta": 1}, ok=False)
call("unallocated-s16-plus-blocked", "market_stock_step", {"address": 15, "delta": 1}, ok=False)
call("minus-zero-no-removal", "market_stock_step", {"address": 0, "delta": -1}, ok=False)
call("save-zero-disabled", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, ok=False)
call("only-single-step-deltas", "market_stock_step", {"address": 0, "delta": 2}, ok=False)
for value in range(1, 5): call("prepare-capacity-" + str(value), "market_stock_step", {"address": 0, "delta": 1}, {"data.Stock.SpringRows.0.Quantity": str(value), "data.Stock.ServiceSubmissions": 0})
call("plus-at-free-capacity-disabled", "market_stock_step", {"address": 0, "delta": 1}, ok=False)
call("cancel-only-s1-capacity-draft", "market_stock_action", {"kind": "Spring", "address": 0, "action": "cancel"}, {"data.Stock.SpringRows.0.Quantity": "0", "data.Stock.ServiceSubmissions": 0})
note(1, "Keep S2 draft independent", "s2-draft")
multi = "A\n" * 63 + "AZ"
assert len(multi) == 128
call("s1-note-open", "market_stock_action", {"kind": "Spring", "address": 0, "action": "note-open"}, {"data.StockNote.Maximum": 128, "data.StockNote.PositiveLabel": "Usar observação"})
call("multiline128-editor", "market_stock_note", {"action": "set", "value": multi}, {"data.StockNote.Value": multi, "data.StockNote.EditorHeight": 104})
call("note129-rejected-without-truncation", "market_stock_note", {"action": "set", "value": "x" * 129}, ok=False, code="NoteFieldUnavailable")
call("actual128-preserved-after-rejection", "market_snapshot", expected={"data.StockNote.Value": multi})
call("note-modal-blocks-row-selection", "market_select", {"target": "stock", "kind": "Locker", "address": 0}, ok=False, code="ModalOpen")
call("note-modal-blocks-stock-cancel", "market_stock_action", {"kind": "Spring", "address": 0, "action": "cancel"}, ok=False, code="ModalOpen")
call("use-note-only-prepares", "market_stock_note", {"action": "use"}, {"data.Stock.SpringRows.0.Note": multi, "data.Stock.ServiceSubmissions": 0})
call("review128-prefill", "market_stock_action", {"kind": "Spring", "address": 0, "action": "note-open"}, {"data.StockNote.Value": multi})
call("edit-before-prompt-cancel", "market_stock_note", {"action": "set", "value": "Discarded prompt edit"})
call("prompt-cancel-retains-prior-note", "market_stock_note", {"action": "cancel"}, {"data.Stock.SpringRows.0.Note": multi})
call("locker-selector-kept", "market_select", {"target": "stock", "kind": "Locker", "address": 0}, {"data.Stock.LockerFieldsVisible": True, "data.Stock.SaveLabel": "Salvar", "data.Stock.CancelLabel": "Cancelar"})
call("missing-name-feedback-no-dml", "market_stock_action", {"kind": "Locker", "address": 0, "action": "save"}, {"data.Stock.LastResultCode": 2, "data.Stock.FirstInvalidField": "name", "data.Stock.ServiceSubmissions": 0})
call("locker-pending-name", "market_set_field", {"target": "stock", "field": "name", "value": "Canceled exemplar"})
call("individual-trait-preserved-control", "market_set_field", {"target": "stock", "field": "trait", "value": "Canceled individual identity trait"})
call("locker-note-open", "market_stock_action", {"kind": "Locker", "address": 0, "action": "note-open"})
call("locker-note-edit", "market_stock_note", {"action": "set", "value": "Canceled Locker movement observation"})
call("locker-note-use-only-prepares", "market_stock_note", {"action": "use"}, {"data.Stock.ServiceSubmissions": 0})
call("locker-cancel-discards-entry-not-stock", "market_stock_action", {"kind": "Locker", "address": 0, "action": "cancel"}, {"data.Stock.Note": "", "data.Stock.DraftValues.name": "", "data.Stock.DraftValues.trait": "", "data.Stock.ServiceSubmissions": 0})
call("spring-note-survives-mode-change", "market_select", {"target": "stock", "kind": "Spring", "address": 0}, {"data.Stock.SpringRows.0.Note": multi, "data.Stock.SpringRows.1.Note": "Keep S2 draft independent"})
call("cancel-one-note-does-not-erase-other-position", "market_stock_action", {"kind": "Spring", "address": 0, "action": "cancel"}, {"data.Stock.SpringRows.0.Note": "", "data.Stock.SpringRows.1.Note": "Keep S2 draft independent", "data.Stock.ServiceSubmissions": 0})
call("real-refresh-is-query-only", "market_invoke", {"command": "stock.refresh"}, {"data.Stock.SpringRows.1.Note": "Keep S2 draft independent", "data.Stock.ServiceSubmissions": 0})
call("scroll-last-s16", "market_scroll", {"target": "page", "offset": 1000000}, {"data.State.Stock.SpringRows.15.VisibleInViewport": True})
call("scroll-back-preserves-drafts", "market_scroll", {"target": "page", "offset": 0}, {"data.State.Stock.SpringRows.1.Note": "Keep S2 draft independent"})
call("removed-catalog-bypass", "market_invoke", {"command": "stock.open-catalog"}, ok=False, code="CommandUnavailable")
call("no-hidden-quantity-setter", "market_set_field", {"target": "stock", "field": "quantity", "value": "2"}, ok=False)
call("prepare-single-s1-entry", "market_stock_step", {"address": 0, "delta": 1}, {"data.Stock.SpringRows.0.Quantity": "1"})
note(0, "Delivery16 explicit Spring entry, one unit; retained stock fixture verification.", "declared-s1-note")
call("before-save-no-service-submission", "market_snapshot", expected={"data.Stock.SpringRows.0.SaveEnabled": True, "data.Stock.SpringRows.0.CancelEnabled": True, "data.Stock.ServiceSubmissions": 0})
output("01-drafts-no-dml.calls.json")

save_correlation = call("one-explicit-s1-save", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, {"data.Stock.LastResultCode": 0, "data.Stock.ServiceSubmissions": 1, "data.Stock.SpringRows.0.Quantity": "0", "data.Stock.Slot.OnHand": 2, "data.Stock.SpringRows.1.Note": "Keep S2 draft independent"})
output("02-one-spring-save.calls.json")
call("same-save-correlation-redacted-no-second-write", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, code="AlreadyCompleted", correlation=save_correlation)
call("new-save-with-zero-draft-disabled", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, ok=False)
call("install-genuine-pre-save-view-once", "market_invoke", {"command": "stock.review-pre-save-for-test"}, {"data.Stock.StaleViewReview.Used": True, "data.Stock.Slot.OnHand": 1})
output("03-replay-and-stale-view.calls.json")
call("prepare-against-old-view", "market_stock_step", {"address": 0, "delta": 1}, {"data.Stock.SpringRows.0.Quantity": "1", "data.Stock.ServiceSubmissions": 1})
call("stale-save-rejected-before-second-dml", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, {"data.Stock.LastResultCode": 9, "data.Stock.ServiceSubmissions": 1, "data.Stock.Slot.OnHand": 2, "data.Stock.SpringRows.0.Quantity": "1"})
call("cancel-stale-pending-draft", "market_stock_action", {"kind": "Spring", "address": 0, "action": "cancel"}, {"data.Stock.SpringRows.0.Quantity": "0", "data.Stock.ServiceSubmissions": 1})
call("pre-save-view-cannot-be-replayed", "market_invoke", {"command": "stock.review-pre-save-for-test"}, ok=False)
call("locker-a1-entry-selected", "market_select", {"target": "stock", "kind": "Locker", "address": 0}, {"data.Stock.Slot.OnHand": 0})
call("explicit-new-exemplar-name", "market_set_field", {"target": "stock", "field": "name", "value": "Grik • reposição16"})
call("individual-trait-is-not-movement-note", "market_set_field", {"target": "stock", "field": "trait", "value": "Delivery16 individual exemplar identity"})
call("a1-note-open", "market_stock_action", {"kind": "Locker", "address": 0, "action": "note-open"})
call("a1-note-edit", "market_stock_note", {"action": "set", "value": "Delivery16 explicit Locker entry, one exemplar; retained stock fixture verification."})
call("a1-note-use-prepares-only", "market_stock_note", {"action": "use"}, {"data.Stock.ServiceSubmissions": 1})
output("04-stale-guard-and-locker-draft.calls.json")

locker_save = call("one-explicit-a1-save", "market_stock_action", {"kind": "Locker", "address": 0, "action": "save"}, {"data.Stock.LastResultCode": 0, "data.Stock.ServiceSubmissions": 2, "data.Stock.Slot.OnHand": 1, "data.Stock.LockerFieldsVisible": False})
output("05-one-locker-save.calls.json")
call("same-locker-save-correlation-no-second-write", "market_stock_action", {"kind": "Locker", "address": 0, "action": "save"}, code="AlreadyCompleted", correlation=locker_save)
call("occupied-locker-save-unavailable", "market_stock_action", {"kind": "Locker", "address": 0, "action": "save"}, ok=False)
call("cancel-cannot-undo-committed-locker-entry", "market_stock_action", {"kind": "Locker", "address": 0, "action": "cancel"}, ok=False)
call("real-refresh-after-commit-no-extra-movement", "market_invoke", {"command": "stock.refresh"}, {"data.Stock.Slot.OnHand": 1, "data.Stock.ServiceSubmissions": 2})
output("06-post-save-guards.calls.json")
print(json.dumps({"Run": str(run), "Scripts": 6, "DeclaredBusinessWrites": "Only02 S1+1 and05 A1one-exemplar. All other actions are drafts/reads/replay checks; pre-save view substitution must reject before a second service submission."}))
