# DungeonMarketplace — UI adjustments, delivery18

The existing prepared installation is reopened by [Start Demo.cmd](<C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/ui-tweaks-18/Start Demo.cmd>). Use this new launcher for delivery18. Delivery17 remains archived and unchanged. Normal startup does not enable MCP, development tools or database initialization.

Executable: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-18\DungeonMarketplace.Desktop.exe`.

## Changes

- The dark product dropdown uses a bounded pixel-scrolling viewport, retaining every compatible product and hidden scrollbars.
- A page's smooth wheel handler now gives a nested scrollable list the input first, chaining to the page at the list boundary. API discovery results retain their own scrollable viewport.
- API rows show a thumbnail on the right when that product already has a verified catalog image. Discovery does not request the detail/image of every unimported member.
- The former local-server update action is now “Receber catálogo compartilhado”, with an explanation that it receives shared catalog items and does not search the external API. Its existing service action and authorization are preserved.
- System highlights the actual current destination and focuses it when opening. API maps to Allocation; supervision child pages map to Supervision. Other pages do not invent a previous selection.
- Help buttons and the System help entry were removed, pending the requested contextual-help redesign.

## Focused verification

Publishing succeeded. Fifteen targeted checks passed through the existing disposable SDK MCP (46 calls including inspection and normal close), using only the existing isolated b86e fixture. There was no new import, allocation Save, replenishment, credit action, sale or actuation. The Core, Persistence and Integrations binaries are byte-identical to delivery17. Normal prepared data was not opened during this UI round.

The product dropdown's four existing choices were tested with a temporary88px viewport to create overflow without seeding data; wheel offset advanced0→48 and the last item was reachable at92. Default360px was restored. Live equipment discovery returned237 items; all237 rendered, wheel input moved the list, and the settled final scroll offset matched its12350px range. These use actual routed WPF wheel events and semantic scrolling, rather than physical touch/native-wheel injection.

A first monsters discovery returned remote unavailability and was retained without business effects; equipment discovery was used for the UI check. An initial direct-scroll assertion overlapped the150ms wheel animation. The original failure was preserved, and a short read-only rerun after animation completion reached the exact end. This was a focused UI round, without a new independent judge or a backend requalification campaign, as requested.

The two original native captures are1080×1872 at physical origin(2560,-348), on the monitor containing(2700,-200). Computer Use only observed/captured the window; no Computer Use input was sent. The test app, Host and owned emulator exited normally.

## Native captures

Current destination highlighted; help entry removed:

![Current System destination](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/ui-tweaks-18/native/system-menu.jpg)

API row with a verified existing thumbnail on the right and clearer shared-catalog action:

![API cached image and wording](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/ui-tweaks-18/native/api-cached-image.jpg)