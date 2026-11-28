# Desktop and HTTP public-contract integration notes

Prepared from the permitted NekoLib 1.4.0 public references and modern NuGet XML. These are later-wave review pointers, not implementation acceptance.

- WPF bootstrap uses PageNavBootstrap.Use<WpfPlatformAdapter>(Panel), application pages derived from WPF PageView, ConfigurePages and a single idle page. The InputOnly policy is explicit: UseInteractionObserver(() => new WpfInteractionObserver(root, InteractionObservationMode.InputOnly)); bootstrap owns/disposes the observer. The default mode also observes programmatic control changes, so it is not the required user-inactivity policy.
- Use the global 120000 ms timeout. Session.SignOut precedes idle navigation, but Core identity/session and sensitive drafts/history/overlays must also be cleared by consumer lifecycle logic. NavigationSession role strings are guard hints, not business authorization. History/state is in-process memory, not protected storage.
- Dialog and prompt surfaces use reference-counted blocking and stack. Only the top surface stays interactive. WPF IsEnabled should be a one-way view-model output; test its current source value after the last modal closes. Popovers dismiss on focus leaving their subtree or window deactivation; inert-area clicks need not dismiss. Offer a reachable explicit close action. Toast child buttons can consume mouse events, so also offer explicit close.
- Exercise StrongSingleton, WeakSingleton and Transient; ShowImmediately, LoadBeforeShow and LoadInBackground; background apply is marshaled but must reject stale user/page generations. Await NavigationService shutdown before destroying the dispatcher. Public Navigation diagnostics are read-only observations; do not fabricate package evidence.
- NekoLib.Http owns neither HttpClient nor retries/timeouts and does not throw merely for non-success status. Register and send the same endpoint instance. BaseAddress must end in slash; relative URI segments are escaped individually. Use typed source links rebuilt from validated same-origin collection/index segments, preserving the 2014 prefix exactly once.
- HttpApiClient bounds JSON bytes (default 1 MiB); response headers merge content and response metadata. Record actual Content-Language, requested locale, upstream key/revision/hash and status. Implement GET retry/backoff/Retry-After policy in consumer, retain the last complete catalog on failure. Download verified image bytes separately with application-owned bounded HTTP, safe content type/size/dimensions and atomic hash cache. Missing/invalid artwork uses a local placeholder.

No other-project implementation or internal test body was read. Full native UI/API/cache behavior remains for the later implementation and judge.

## Visual reference inspection

Coordinator inspected all five supplied PNGs. Preserve the brown/amber palette, serif headings, bordered touch cards, persistent title/terminal/DEMONSTRAÇÃO header, mode tabs and footer. Green arrow in Screenshot_39 is an annotation, not UI artwork.

Later owner decisions override prototype copy: login is username/password for all roles (no operator bypass); registration has four fields including separate personal name and unique username; demo email requires @ and .com even though prototype uses .test examples. Spring must expose selected quantity and total, not fixed one-unit copy. Display integral créditos; PO/cash equivalence was not approved. Add real persisted detail/read surfaces rather than the pictured fixed catalog/prices/stats. Do not copy simulated-authentication disclaimers into a real login flow. Missing Idle video uses an accessible static tap-to-wake fallback.

## Later native qualification reminders

Observe input on the full shell root (header/footer and hosted surfaces included), not only the page content host. Background VM/sync changes must not renew idle. Test the real 120-second inactivity path in open login/registration, admin edits, pending/unknown purchase and late loads. Programmatic UI Automation Invoke/value changes are not proof of raw keyboard/touch activity under InputOnly; retain actual native input/focus evidence and avoid contaminating the idle interval with test clicks.

Module proofs require real composition: optional observer absence must leave business effects identical; Logging/Telemetry/Inspection need linked operation/purchase/unit/event IDs and reservation/dispatch/settlement/sync checkpoints, not only package references or a decorative status text. Attach only safe, passive observers and test late completion after session/page generation changes. Synchronous guard/session checks must not block on database awaits.

## Real catalog persistence extension gate

Current Core/Data ProductSnapshot/ProductRow only carry name/description/key/language/price/revisions. Before closing actual C01-C03/F07, extend the same data owner's versioned packet for resource-specific imported attributes and provenance (source URL/content hash/revision, locale variant, verified image reference/hash and attribution status). Do not lose goblin base HP/attributes or present manually typed exemplar data as proof of imported source fields. The admin assigns local retail price and distinct exemplar overrides; import/approval still creates zero stock. The real import must persist SQL master, activate Access cache and survive offline display through the actual WPF path. A substitute source or raw coordinator GET cannot close that row.

## Single-window startup ordering

Acquire the terminal authority lease before showing/creating the primary native Marketplace window. A losing second instance (including a copied data path with the same TerminalId) must exit without a second shell or MessageBox. This must work across published outputs, not only per-executable Host identity. Watchdog replacements acquire after the old target exits and must run durable recovery before admitting work. Do not turn a rejected second writer into a second visible degraded Marketplace window.
