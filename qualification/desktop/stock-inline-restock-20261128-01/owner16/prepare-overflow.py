"""Readonly retained e313 overflow checks on exact final16 bytes; no setup or replenishment."""
import json
import uuid
from pathlib import Path
run = Path(__file__).parent / "e313-readonly01"
run.mkdir(exist_ok=True)
def action(name, tool, args=None, expected=None):
    args = dict(args or {})
    if tool not in ["market_snapshot", "market_inventory"]: args["correlation"] = str(uuid.uuid4())
    value = {"Id": name, "Tool": tool, "Arguments": args}
    if expected is not None: value["Expected"] = expected
    return value
first = [
    action("home", "market_navigate", {"route": "home"}),
    action("operator", "market_login", {"username": "neko-op", "credentialRef": "staff-seed"}),
    action("retained16-allocated-springs", "market_navigate", {"route": "Estoque"}, {"data.Stock.SpringRowCount": 16, "data.Stock.SpringRows.15.Label": "S16", "data.Stock.Slot.OnHand": 3}),
    action("select-actual-s16-row", "market_select", {"target": "stock", "kind": "Spring", "address": 15}, {"data.Stock.Address": 15}),
    action("s16-local-step-only", "market_stock_step", {"address": 15, "delta": 1}, {"data.Stock.SpringRows.15.Quantity": "1", "data.Stock.ServiceSubmissions": 0}),
    action("scroll-actual-last-row", "market_scroll", {"target": "page", "offset": 1000000}, {"data.State.Stock.SpringRows.15.VisibleInViewport": True, "data.State.Stock.SpringRows.15.SaveLabel": "Salvar", "data.State.Stock.SpringRows.15.CancelLabel": "Cancelar"}),
    action("last-row-draft-preserved", "market_snapshot", expected={"data.Stock.SpringRows.15.Quantity": "1", "data.Stock.ServiceSubmissions": 0})
]
last = [
    action("cancel-s16-no-write", "market_stock_action", {"kind": "Spring", "address": 15, "action": "cancel"}, {"data.Stock.SpringRows.15.Quantity": "0", "data.Stock.Slot.OnHand": 3, "data.Stock.ServiceSubmissions": 0}),
    action("readonly-retained-inventory", "market_inventory"),
    action("sync-page", "market_navigate", {"route": "Sincronização"}),
    action("normal-sync-only", "market_invoke", {"command": "sync.now"}, {"data.Sync.PendingCount": 0, "data.Sync.ConflictCount": 0}),
    action("normal-close", "market_close")
]
(run / "01-last-spring.calls.json").write_text(json.dumps(first, indent=2) + "\n", encoding="utf-8")
(run / "02-cancel-close.calls.json").write_text(json.dumps(last, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"Run": str(run), "BusinessWrites": 0, "Calls": len(first) + len(last)}))
