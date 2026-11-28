# Interim source review during the combined five-screen implementation

Date: 25 November 2026. Scope: permitted consumer-source reads only while the sole owner was still editing. These are interim observations, not findings against a frozen candidate. No application, build, UI, provider or media operation was executed. Product and prepared data were not modified.

## Concrete issues sent to the coordinator

1. **Locker selection can receive stale identity/image fields.** In the inspected `LockerPage.SelectAsync`, awaited exemplar/image results are assigned directly to shared fields before the selected-slot/generation check. A late request A can overwrite a newer selection B's exemplar, fail its own guard and return; B can subsequently render with A's identity/HP/abilities or image. Load all request data into locals and publish exemplar/image/metadata atomically only when the captured generation, slot and selection request token are still current. This is relevant to the owner's request for stronger actual exemplar identity.
2. **Invalid Spring quantity drafts leave stale valid action state.** In the inspected `SpringPage.RenderSummary`, `TextChanged` invokes `UpdateAmounts` only when parsing succeeds in range 1..1000. Clearing the field or entering zero/letters therefore leaves the old total and potentially enabled Buy button. `PurchaseAsync` reads the last valid model quantity, then rebuilding the summary replaces the invalid draft with that old value. Validate on every text change and reject/capture the current draft before entering the purchase state; do not silently convert it to a prior quantity.

Both were sent promptly for the sole owner to resolve. Their status must be checked against the final frozen source/evidence; do not assume the live file still contains them.

## Other inspected scope

The earlier Spring refresh/request and mutable purchase-intent races, repeated chrome layout work and modal scrim placement concerns were already with the coordinator/owner and were not duplicated as new findings here. No additional concrete Home or authentication-form blocker was established by this source-only read; actual nested modal z-order, focus restoration, dimension fit and close/dispose behavior remain native evidence requirements.

The inspected Locker identity refinement uses a larger real portrait, distinct category/name/exemplar-and-slot identity, contextual HP/availability and six labeled bordered ability cells, with the persisted trait shown as an observation. These are structurally consistent with the user's requested refinement; final native appearance/readability is still pending actual candidate captures. No numeric mock whitespace matching or global scaling is required or accepted.
