"""Read-only/profile/modal/invalid-form checks after the two declared entries; no further stock writes."""
import json
import uuid
from pathlib import Path
run = Path(__file__).parent / "functional01"
calls = []
def call(name, tool, args=None, expected=None, ok=True, code=None):
    args = dict(args or {})
    if tool not in ["market_snapshot", "market_controls", "market_inventory", "market_accounts", "market_history"]: args["correlation"] = str(uuid.uuid4())
    row = {"Id": name, "Tool": tool, "Arguments": args}
    if expected is not None: row["Expected"] = expected
    if not ok: row["ExpectOk"] = False
    if code is not None: row["ExpectedCode"] = code
    calls.append(row)
call("operator-supervision", "market_navigate", {"route": "Supervisão"})
call("operator-uniform-button-bindings", "market_snapshot")
call("operator-cannot-enter-accounts", "market_route_guard", {"route": "accounts"}, {"data.Allowed": False})
call("operator-cannot-open-account-modal", "market_invoke", {"command": "accounts.create-open"}, ok=False)
call("operator-logout", "market_logout")
call("visitor-footer-system-disabled", "market_snapshot", expected={"data.Menu.FooterEnabled": False})
call("visitor-stock-step-unavailable", "market_stock_step", {"address": 0, "delta": 1}, ok=False)
call("common-normal-login", "market_login", {"username": "history-customer", "credentialRef": "fixture-customer"}, {"data.Menu.FooterEnabled": False})
call("common-stock-route-guard", "market_route_guard", {"route": "stock"}, {"data.Allowed": False})
call("common-stock-save-unavailable", "market_stock_action", {"kind": "Spring", "address": 0, "action": "save"}, ok=False)
call("common-account-modal-unavailable", "market_invoke", {"command": "accounts.create-open"}, ok=False)
call("common-logout", "market_logout")
call("admin-normal-login", "market_login", {"username": "neko-adm", "credentialRef": "staff-seed"})
call("accounts-complete-browse-unchanged", "market_navigate", {"route": "Contas e créditos"}, {"data.Accounts.Total": 6})
call("existing-modal-default1000-and-ceiling", "market_invoke", {"command": "accounts.create-open"}, {"data.AccountDialog.InitialCredits": "1000", "data.AccountDialog.SelectedRole": "Common", "data.AccountDialog.Choices.2.Role": "Administrator", "data.AccountDialog.Choices.2.Minimum": 44, "data.Modal.Depth": 1, "data.Modal.Surfaces.0.Type": "StaffAccountDialog"})
call("account-modal-blocks-page-navigation", "market_navigate", {"route": "Estoque"}, ok=False, code="ModalOpen")
call("account-modal-blocks-stock-step", "market_stock_step", {"address": 0, "delta": 1}, ok=False, code="ModalOpen")
call("cancel-account-no-registration", "market_invoke", {"command": "accounts.create-cancel"}, {"data.AccountDialog": None, "data.Modal.Depth": 0, "data.Accounts.Total": 6})
call("admin-supervision", "market_navigate", {"route": "Supervisão"})
call("admin-uniform-button-bindings", "market_snapshot")
call("admin-local-stock", "market_navigate", {"route": "Estoque"})
call("unallocated-s16-accessible", "market_select", {"target": "stock", "kind": "Spring", "address": 15}, {"data.Stock.Slot.ProductId": None})
call("missing-allocation-product-is-explicit", "market_stock_action", {"kind": "Spring", "address": 15, "action": "allocate"}, {"data.Stock.LastResultCode": 2, "data.Stock.FirstInvalidField": "product", "data.Stock.ServiceSubmissions": 0})
call("choose-real-eligible-local-product", "market_set_field", {"target": "stock", "field": "product", "value": "9a1b84af-94dc-4248-bd24-e986ca094a81"}, {"data.Stock.ProductId": "9a1b84af-94dc-4248-bd24-e986ca094a81"})
call("empty-capacity-draft", "market_set_field", {"target": "stock", "field": "capacity", "value": ""})
call("missing-capacity-feedback-no-allocation", "market_stock_action", {"kind": "Spring", "address": 15, "action": "allocate"}, {"data.Stock.LastResultCode": 2, "data.Stock.FirstInvalidField": "capacity", "data.Stock.ServiceSubmissions": 0})
call("refresh-preserves-current-product-and-capacity-draft", "market_invoke", {"command": "stock.refresh"}, {"data.Stock.ProductId": "9a1b84af-94dc-4248-bd24-e986ca094a81", "data.Stock.DraftValues.capacity": "", "data.Stock.ServiceSubmissions": 0})
(run / "08-profiles-modal-invalid-allocation.calls.json").write_text(json.dumps(calls, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"Calls": len(calls), "BusinessWrites": 0}))
