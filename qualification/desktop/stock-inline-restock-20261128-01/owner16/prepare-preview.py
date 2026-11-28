"""Prepare bounded actual SDK MCP scripts without credentials or business mutations."""
import json
import uuid
from pathlib import Path
run = Path(__file__).parent / "preview01"
run.mkdir(exist_ok=True)
calls = []
def call(name, tool, arguments=None, expected=None, ok=True):
    args = arguments or {}
    if tool not in ["market_snapshot", "market_inventory", "market_controls"]:
        args["correlation"] = str(uuid.uuid4())
    row = {"Id": name, "Tool": tool, "Arguments": args}
    if expected is not None: row["Expected"] = expected
    if not ok: row["ExpectOk"] = False
    calls.append(row)
call("home", "market_navigate", {"route": "home"})
call("operator", "market_login", {"username": "neko-op", "credentialRef": "staff-seed"})
call("stock", "market_navigate", {"route": "Estoque"}, {"data.Stock.SpringRows.15.Label": "S16", "data.Stock.SpringRows.0.Quantity": "0"})
call("authoritative-stock-before-drafts", "market_inventory")
call("busy-s2-plus-blocked", "market_stock_step", {"address": 1, "delta": 1}, ok=False)
call("unknown-held-s3-plus-blocked", "market_stock_step", {"address": 2, "delta": 1}, ok=False)
call("minus-at-zero-never-removes", "market_stock_step", {"address": 0, "delta": -1}, ok=False)
call("plus-is-draft-only", "market_stock_step", {"address": 0, "delta": 1}, {"data.Stock.SpringRows.0.Quantity": "1", "data.Stock.ServiceSubmissions": 0})
call("minus-restores-zero", "market_stock_step", {"address": 0, "delta": -1}, {"data.Stock.SpringRows.0.Quantity": "0", "data.Stock.ServiceSubmissions": 0})
call("optional-note-open", "market_stock_action", {"kind": "Spring", "address": 0, "action": "note-open"}, {"data.StockNote.Position": "S1", "data.StockNote.Value": "", "data.StockNote.Maximum": 128})
call("optional-note-edit", "market_stock_note", {"action": "set", "value": "Unsent S1 observation"}, {"data.StockNote.Value": "Unsent S1 observation"})
call("optional-note-save-is-not-movement", "market_stock_note", {"action": "save"}, {"data.Stock.Note": "Unsent S1 observation", "data.Stock.ServiceSubmissions": 0})
call("actual-refresh-preserves-note-without-write", "market_invoke", {"command": "stock.refresh"}, {"data.Stock.Note": "Unsent S1 observation", "data.Stock.ServiceSubmissions": 0})
call("review-existing-note", "market_stock_action", {"kind": "Spring", "address": 0, "action": "note-open"}, {"data.StockNote.Value": "Unsent S1 observation"})
call("edit-before-cancel", "market_stock_note", {"action": "set", "value": "Canceled edit"})
call("cancel-preserves-prior-draft", "market_stock_note", {"action": "cancel"}, {"data.Stock.Note": "Unsent S1 observation", "data.Stock.ServiceSubmissions": 0})
call("removed-stock-catalog-command", "market_invoke", {"command": "stock.open-catalog"}, ok=False)
call("snapshot-preview", "market_snapshot")
(run / "01-operator.calls.json").write_text(json.dumps(calls, indent=2) + "\n", encoding="utf-8")
print(str(run))
