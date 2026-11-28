# Decisions and roles

Contract: `dmp-contracts/1.0.0`. CONFIRMED = owner instruction; DERIVED = required invariant; TECHNICAL DEFAULT = adopted implementation choice, not an owner policy approval; PENDING = open capability/evidence gate.

| ID | Disposition and impact |
|---|---|
| D01 | CONFIRMED WPF net9.0-windows x64/win-x64; actual runtime/provider/Host proof belongs to T01. |
| D02 | Selected TECHNICAL BASELINE 1.4.0 from handoff/coordinator, Sidecar + direct Watchdog.Host; no separate owner version-confirmation claim. |
| D03 | CONFIRMED Access offline sales; DERIVED one local operational writer. Multi-terminal spending needs a new ownership protocol. |
| D04 | CONFIRMED public signup grants exactly 1,000 once, atomically with account/outbox; TECHNICAL DEFAULT staff seeds have no public welcome grant. |
| D05–D06 | CONFIRMED Locker opening fulfills, contents left inside do not reverse it; known opening failure has zero debit/stock deduction. Spring one accepted 2,500 ms pulse per unit; Locker one accepted 7,500 ms cycle. Unknown is retained. |
| D07 | CONFIRMED admin/superuser grant/correct/refund/set price. TECHNICAL DEFAULT integral Int64 credits, UI `créditos`, no PO/cash equivalence; fractional denomination needs contract/schema change. |
| D08 | CONFIRMED four fields: repeatable personal name, unique username, unique email, password; username/password login; email only checks @ and .com. TECHNICAL DEFAULT Trim + invariant case-insensitive canonical username/email DB keys; password unchanged. Privileged account maintenance/reset remains PENDING, no public path. |
| D09 | TECHNICAL DEFAULT transactional Access outbox / SQL receipt+projection inbox, immutable event bytes, 120-second scheduler; no hardware on replay. |
| D10 | CONFIRMED by later owner answer via coordinator: Operator, Administrator and Superuser may resolve one Unknown attempt with sufficient evidence and reason. Consume/release only original holds at frozen original unit price. No new pulse, arbitrary credit, refund or substitute physical proof. Same resolution replay returns original; conflicting second resolution rejects. |
| D11 | TECHNICAL DEFAULT reassignment and physical testing only empty/resolved/unheld/not active; positive replenish within existing allocation/capacity. Stocked test/removal exception PENDING. |
| D12 | TECHNICAL DEFAULT local credentials, no verifier/plaintext email in SQL feed, protected encryption/HMAC index keys; qualify restore/rotation/redaction. Recovery/admin-reset policy PENDING. Missing keys fail identity mutations closed. |
| D13 | CONFIRMED anonymous D&D 5e SRD 2014 GET JSON pt-BR preference, typed same-origin links; physical spell representation and artwork/attribution PENDING. No sale of unmapped representation. |
| D14 | CONFIRMED mock styling reference, written flow controls behavior. External Idle video PENDING; accessible static fallback required now. |
| D15 | TECHNICAL DEFAULT documented 1.4.0 native external probe; actual sustained hang and short stall/modal negatives remain runtime gates. |
| D16 | One code executor + independent review after canary showed no preventive deny. Complete read observation/isolation UNKNOWN. |

## Service role table

Every service validates the current persisted role; UI CanExecute/visibility is supplementary. Staff inherit customer functions. `Own` scopes all returned history/balance to the authenticated account. Anonymous can browse/login/register Common only.

| Action | Common | Operator | Administrator | Superuser |
|---|---|---|---|---|
| Buy / own session/balance/history | Own | Own | Own | Own |
| Inspect operational stock/health | Public only | Yes | Yes | Yes |
| Replenish existing allocation, within capacity | No | Yes | Yes | Yes |
| Import/approve/allocate/set price | No | No | Yes | Yes |
| View credit flow; grant/correct/refund | No | No | Yes | Yes |
| Toggle slots / empty physical test | No | No | No | Yes |
| Resolve Unknown with evidence/reason | No | Yes | Yes | Yes |
| Arbitrary business write via Pipes/Inspection | No | No | No | No |
| Public role elevation/staff reset | No | No | No | No |
| In-shell synthetic fault trigger | No | No | No | Enabled development deployment + scoped audited fixture only |

Reconciliation is not discretionary finance. `Fulfilled` consumes the original active holds and creates only the original-price unit charge/movement once. `NoEffect` releases those holds without debit/physical deduction. A Locker item still inside cannot establish that opening failed; insufficient/conflicting evidence retains Unknown. A settled charge refund requires admin/superuser, original charge reference and remaining-refundable check. A negative adjustment cannot reduce posted balance below active holds.

Signup creates Common, ignores/rejects privilege requests and reserved staff names. DB uniqueness survives concurrent/repeated registration. Seeds `neko-op`, `neko-adm`, `neko-su` use the requested demo-only initial password through salted adaptive hashing; never overwrite changed credentials/roles or log them. Do not repeat seed secrets in evidence.

## Remaining gates and stop rules

Open: media playback; exact capacities/final data/art; spell physical mapping; staff maintenance/reset; disaster recovery sign-off; optional stocked maintenance policy; actual Access/SQL/COM/Host/fault qualification. Independent work may proceed behind explicit substitutes. Stop the affected lane for ambiguous balance authority, unauthorized settlement/privileges, incompatible schema, local corruption/unwritability, forbidden source need or missing provider proof before actuation. Never stop shared SQL for outage tests or disclose credentials.
