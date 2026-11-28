"""Final09 read-only confirmation after bounded navigation callback; never repeat Save effects."""
import json
import uuid
from pathlib import Path
run = Path(__file__).parent / "functional03"
run.mkdir(exist_ok=True)
calls = []
readonly = {"market_snapshot", "market_inventory", "market_controls", "market_accounts", "market_history"}
def call(name, tool, args=None, expected=None, ok=True, code=None, protocol=False):
    args = dict(args or {})
    if tool not in readonly and not protocol: args["correlation"] = str(uuid.uuid4())
    row = {"Id": name, "Tool": tool, "Arguments": args}
    if expected is not None: row["Expected"] = expected
    if not ok: row["ExpectOk"] = False
    if code is not None: row["ExpectedCode"] = code
    if protocol: row["ExpectProtocolError"] = True
    calls.append(row)
def save(name):
    (run / name).write_text(json.dumps(calls, indent=2) + "\n", encoding="utf-8"); calls.clear()
call("home", "market_navigate", {"route": "home"})
call("operator", "market_login", {"username": "neko-op", "credentialRef": "staff-seed"})
call("s1-persistence-allocated-only", "market_navigate", {"route": "Estoque"}, {"data.Stock.SpringRowCount": 3, "data.Stock.Slot.OnHand": 2})
call("a1-entry-persisted-without-replay", "market_select", {"target": "stock", "kind": "Locker", "address": 0}, {"data.Stock.Slot.OnHand": 1, "data.Stock.LockerFieldsVisible": False})
call("operator-supervision", "market_navigate", {"route": "Supervisão"})
call("final-operator-dimensions", "market_snapshot")
call("operator-logout", "market_logout")
call("common-login", "market_login", {"username": "history-customer", "credentialRef": "fixture-customer"}, {"data.Menu.FooterEnabled": False})
call("common-cannot-select-catalog-product", "market_set_field", {"target": "catalog", "field": "product", "value": "9a1b84af-94dc-4248-bd24-e986ca094a81"}, ok=False)
call("common-logout", "market_logout")
call("admin-login", "market_login", {"username": "neko-adm", "credentialRef": "staff-seed"})
call("admin-stock", "market_navigate", {"route": "Estoque"})
call("actual-allocation-path", "market_invoke", {"command": "stock.allocation-open"})
call("retain-physical-s16-context", "market_select", {"target": "stock", "kind": "Spring", "address": 15}, {"data.Stock.Address": 15})
call("catalog-system-route", "market_navigate", {"route": "Catálogo"})
call("existing-real-local-catalog-combo", "market_set_field", {"target": "catalog", "field": "product", "value": "9a1b84af-94dc-4248-bd24-e986ca094a81"}, {"data.Catalog.ProductId": "9a1b84af-94dc-4248-bd24-e986ca094a81"})
call("catalog-to-stock-retains-product-and-position", "market_invoke", {"command": "catalog.use-stock"}, {"data.Page": "StaffStockPage", "data.Stock.Address": 15, "data.Stock.ProductId": "9a1b84af-94dc-4248-bd24-e986ca094a81", "data.Stock.Allocation.Open": True, "data.Stock.ServiceSubmissions": 0})
call("no-removed-reverse-shortcut", "market_invoke", {"command": "stock.open-catalog"}, ok=False)
call("capacity-draft-not-allocation", "market_set_field", {"target": "stock", "field": "capacity", "value": ""})
call("final-refresh-preserves-latest-draft", "market_invoke", {"command": "stock.refresh"}, {"data.Stock.ProductId": "9a1b84af-94dc-4248-bd24-e986ca094a81", "data.Stock.DraftValues.capacity": "", "data.Stock.ServiceSubmissions": 0})
call("admin-supervision", "market_navigate", {"route": "Supervisão"})
call("final-admin-dimensions", "market_snapshot")
save("01-final-context-persistence-profiles.calls.json")
call("admin-accounts", "market_navigate", {"route": "Contas e créditos"})
call("final-admin-existing-modal", "market_invoke", {"command": "accounts.create-open"}, {"data.AccountDialog.InitialCredits": "1000", "data.AccountDialog.Choices.2.Role": "Administrator", "data.Modal.Surfaces.0.Type": "StaffAccountDialog"})
call("cancel-final-admin-modal", "market_invoke", {"command": "accounts.create-cancel"}, {"data.Accounts.Total": 6})
call("admin-logout", "market_logout")
call("superuser-login", "market_login", {"username": "neko-su", "credentialRef": "staff-seed"})
call("superuser-supervision", "market_navigate", {"route": "Supervisão"})
call("final-superuser-dimensions", "market_snapshot")
call("superuser-accounts", "market_navigate", {"route": "Contas e créditos"})
call("final-superuser-existing-modal", "market_invoke", {"command": "accounts.create-open"}, {"data.AccountDialog.InitialCredits": "1000", "data.AccountDialog.Choices.3.Role": "Superuser", "data.AccountDialog.Choices.3.Minimum": 44})
call("cancel-final-superuser-modal-no-account", "market_invoke", {"command": "accounts.create-cancel"}, {"data.Accounts.Total": 6})
call("unknown-sdk-tool-rejection", "market_arbitrary_evaluate", protocol=True)
call("malformed-typed-step-rejection", "market_stock_step", {"address": "not-an-integer", "delta": 1, "correlation": str(uuid.uuid4())}, protocol=True)
save("02-final-modal-superuser-protocol.calls.json")
call("readonly-inventory", "market_inventory")
call("readonly-accounts", "market_accounts", {"search": "", "offset": 0, "pageSize": 50})
call("readonly-history", "market_history", {"fromUtc": "2026-01-01T00:00:00Z", "toUtc": "2027-01-01T00:00:00Z", "kind": "All", "pageSize": 50})
save("03-readonly-evaluation-snapshot.calls.json")
call("sync-page", "market_navigate", {"route": "Sincronização"})
call("normal-sync-no-stock-action", "market_invoke", {"command": "sync.now"}, {"data.Sync.PendingCount": 0, "data.Sync.ConflictCount": 0})
call("normal-close-final-f5", "market_close")
save("04-normal-close.calls.json")
print(json.dumps({"Run": str(run), "BusinessWrites": 0, "Scripts": 4}))
