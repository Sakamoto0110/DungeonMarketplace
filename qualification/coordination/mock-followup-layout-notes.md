# Remaining mock composition notes after the Locker review

These notes describe the already authorized remaining four screens. They do not release concurrent product writing. The sole owner first closes the focused Locker correction and its actual comparison. All layouts use real responsive WPF measurements, never a globally enlarged reference canvas.

## Spring: fixed selection with list-only scrolling

Use a page Grid with Auto intro, star channel-list viewport and Auto selection/quantity/total/action rows. The shell header/mode tabs and anchored footer stay outside that viewport. Place exactly the channel-card list inside the vertical touch-capable ScrollViewer; do not wrap the whole page or fixed summary in it. Render channels in one column, with actual occupied/empty/unavailable state and verified image/category fallback. Never populate extra channels just to resemble the screenshot.

Keep selection by stable SlotId/ProductId and quantity in persistent page/view-model state. A list scroll, native wheel/touch event or list refresh must not select the top/visible row or reset quantity. Changing channel is an explicit selection action. Bound values and revalidate quote/current stock/credit in services before purchase. Reserve sufficient space for summary and button at the declared minimum window size; collapse optional introductory copy before clipping controls. If the list has insufficient height, it scrolls while the selection rows remain visible.

Evidence should select the same actual S1 product and quantity (for example2) before/after list scrolling and record visible summary/action geometry and native capture. Use smaller supported height to create overflow with existing channels rather than seeding more rows. Distinguish actual touch evidence, native wheel input and programmatic offset changes. Do not claim a programmatic scroll proves physical touch.

## Home

Use the reference's compact header, left-aligned eyebrow and multi-line serif hero, two vertically stacked mode cards with restrained icons, short centered closing line and anchored bottom navigation. Retain a responsive max content width without converting the cards into a desktop two-column dashboard or enlarging all fonts/margins. Account access remains reachable.

## Login and registration

Match reference hierarchy/proportions using responsive modal bounds and practical real-DIP typography. Dim the entire underlying shell, including header/modes/footer; only the top modal is interactive. Preserve nested lifecycle/chrome leases, keyboard focus and explicit close/back. Login uses username/password for every role. Registration includes separate personal name and username, email/password, unique username/email and1,000-credit grant once. Do not add prototype operator bypass, simulated-auth copy or green arrow.

For visual evidence, use the same underlying Spring selection/quantity as the reference comparison and show clearly synthetic unsent draft fields if needed. No credential submission, registration, credit grant or other business mutation is needed to capture these modals. Do not expose a real password. Snapshot background selection and quantity across opening/closing/nesting the forms. Preserve input generation checks and cleanup on logout/idle.

## Evidence and scope

Each requested screen needs the original corresponding reference beside a real unretouched native capture of the exact build in the matching selected/modal state. Keep original native pixels and metadata/hashes; any comparison display resizing is proportional presentation only. Owner-warmed SQL/current Access remain preserved. Actual product names/prices/attributes/occupancy may differ from prototype sample values and should be identified, not rewritten to fake fidelity. Images come from verified cache when available. Broader full-demo business/recovery acceptance remains separately open.
