# Pre-freeze source review

Status: preliminary source inspection only. The implementer still owns all product edits and runtime. No app, fixture, provider, build or native input was started by this judge. This document is not a final verdict or evidence of effective runtime descriptors.

## Source observations

The current `StaffPage` constructs a heading, explanatory text, the six filtered destination buttons and help. It performs no stock, catalog, sync, uncertain-withdrawal, account or supervision data read and constructs no corresponding panel. Distinct concrete `StaffStockPage`, `StaffCatalogPage`, `StaffSyncPage`, `StaffUncertainPage`, `StaffSupervisionPage` and `StaffAccountsPage` types derive from the shared `StaffAreaPage`; Emulator and Qualification are additional separate types. Area-specific rendering and reads are selected only by the current concrete route. These observations support a real page split, subject to final registration and native evidence.

The declared route role attributes match the existing policy: Operator for the menu, stock, sync, uncertain withdrawals and supervision; Administrator for catalog/accounts; Superuser for emulator/qualification. `StaffNavigation.CanOpen` repeats the intended supplemental UI policy, including the development requirement for qualification. Existing persistence action role checks remain the authoritative service boundary. Shared workspace state is created on authentication and replaced on session clear; page currentness additionally checks session generation, workspace identity, activity, disposal and area permission. This is a useful separation from retaining page/control instances in the workspace.

Explicit PageReuse attributes preserve transient staff/account routes, StrongSingleton Home/Idle and WeakSingleton Spring/Locker. Spring and Locker declare their prior LoadBeforeShow and LoadInBackground policies. Idle declares PageMetadata Role=Idle and PageTimeout from the shared milliseconds constant divided by1000. ConfigurePages has been removed from the current shell. Actual registry descriptors and effective timeout must still be independently observed on the frozen publication.

## Review item R01: menu exit history

The inspected `Back_Click` explicitly switches an active StaffAreaPage to StaffPage, then uses ordinary history Back when the current page is the menu. The public navigation contract records the source on a successful forward switch. Therefore Home→System→Stock→Back(menu)→Back could reopen Stock and cycle rather than exit the System flow. This is an inference from the inspected consumer code and documented lifecycle, not a reproduced failure. Root and the implementer were notified. The coordinator agreed the normal complete sequence, including contextual Catalog/Stock routes, must be checked and a predictable menu exit may be implemented. Keep R01 open until the final implementation and runtime behavior are observed.

## Remaining final checks

Native role menus, disabled visitor/customer footer, each enabled route, complete Back sequence, help/footer logout, contextual exact product/position and original menu/area captures remain pending. Focused late-result/session and stock/catalog draft checks may be programmatic but must be labeled separately. No final PASS or FAIL is assigned before the frozen artifact and explicit runtime handoff.

## Intermediate review update: candidate02

The current shell now explicitly maps StaffAreaPage Back to StaffPage and StaffPage Back to HomePage. This addresses R01's inferred area/menu cycle in the consumer source. R01 still requires the final frozen/native sequence before final disposition.

The implementer's first navigation campaign remains preserved with Passed=false. It observed Current after attachment but before target enter/old-page transient cleanup, so its previous-menu disposal observation was premature. The revised qualification Press helper subscribes to the documented Navigated terminal before issuing the control action, waits for the expected concrete type with a finite15-second bound and removes the subscription in finally. The public canonical ordering places old transient cleanup before Navigated; source inspection therefore supports using this terminal instead of polling Current as proof of completed teardown. Candidate02's separate result records Passed=true. This is reviewed implementer programmatic evidence, not this judge's native execution or a final publication verdict.

The coordinator states that setup ran only once on the new implementer fixture16207c73ded64cfb and the campaign retry reopened it without setup replay. The setup source labels real ACE/SQL/public HTTP preparation separately from navigation, registers the new customer once and prepares one approved23-credit Rope without allocation or units. Final selected business state and exact publication bindings must still be checked independently. No judge fixture/provider/runtime has started.
