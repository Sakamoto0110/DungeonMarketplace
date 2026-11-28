# Navigation public-contract notes

Prepared from the staged NekoLib 1.4.0 public references and NuGet XML. This is API/lifecycle advice, not consumer implementation acceptance or runtime evidence. No product source, library source, internal tests, build, application, provider or native UI action was used for this advisory task. Previous-installation maintenance is outside scope.

## Exact page-side contracts

Namespace: `NekoLib.Navigation.Contracts.Pages`.

```csharp
public interface IPageStateful
{
    object? CaptureState();
    void RestoreState(object? state);
}

public interface IBackgroundLoadable
{
    Task LoadInBackgroundAsync(object? args);
    Task ApplyBackgroundResultAsync();
}
```

The WPF base is `NekoLib.Navigation.Wpf.Hosting.PageView`. Its lifecycle hooks are `Task OnNavigatedToAsync(NavigationArgs args)` and `Task OnNavigatedFromAsync()`, with `NavigationArgs` in `NekoLib.Navigation.Metadata`. The runtime owns lifecycle invocation; manually calling hooks does not prove actual navigation.

`CaptureState()` runs when leaving. The blob is retained in the framework-owned history entry. `RestoreState(blob)` runs only during `NavigationService.GoBackAsync()`, before `OnNavigatedToAsync`. The same blob is also `NavigationArgs.Payload`, with `IsBackNavigation == true`. Forward `SwitchPage<SpringPage>()` is not a state-restore test. Back-stack mutation commits after successful destination navigation; denial, redirect and pre-show failure preserve the stacks.

For Spring → Locker → Back, capture Spring's own stable slot ID, current visible quantity and detail/list state before Locker can replace a shared global selection. Prefer an immutable record of small scalar values. Restore selection by stable ID against fresh rows; preserve the restored selection if a later background apply refreshes the page. Revalidate current price, stock, availability and credit before buying. Do not retain quotes, credentials, sessions, account snapshots or personal history in state blobs.

## Reuse and load policies

The registry descriptor is authoritative. Manual `ConfigurePages` rules override attributes and defaults. The public DSL is `pages.Page<T>().StrongSingleton()`, `.WeakSingleton()`, `.Transient()` and `.LoadMode(NavigationLoadMode.X)`.

| Policy | Documented lifecycle | Meaningful evidence |
|---|---|---|
| `StrongSingleton` | One strong cached instance until reset/shutdown. | Reenter the same page and retain its instance identity; verify disposal on reset. |
| `WeakSingleton` | Reuse while alive/undisposed; recreate after collection. | Show reuse while alive; state restoration must also be correct on a recreated page. Do not require the instance to survive GC. |
| `Transient` | New instance per navigation; dispose on leave after a successful destination entry. | Record distinct instance IDs and disposal, with sensitive state absent on reentry. |

| `NavigationLoadMode` | Documented ordering |
|---|---|
| `ShowImmediately` | Attach/show the target, then await load/apply before completing synchronous navigation. |
| `LoadBeforeShow` | Complete load before hiding/detaching the old page and showing the target. |
| `LoadInBackground` | Attach/show first; load asynchronously; apply only while the destination remains current and undisposed. |

`LoadInBackgroundAsync` runs off the UI thread and must not touch UI elements. `ApplyBackgroundResultAsync` runs on the UI thread. Back-state restoration follows the applicable load-start phase and precedes the enter hook, so neither the enter hook nor a late background apply should blindly reset restored values.

`IBackgroundLoadable` has no cancellation token. Page replacement, rollback, reset and shutdown discard the runtime's interest and observe late faults; they cannot stop arbitrary page-owned I/O. The consumer owns cancellation, bounded work and session/page-generation checks for successful results, errors, status text and authentication completion. Logout of an orphan late-authenticated Core session remains a consumer responsibility.

Retain effective load/reuse policy, instance identity and lifecycle order from actual Navigation diagnostics plus bounded consumer traces. Descriptor declarations alone do not prove the policies ran. Include a late load after navigation/logout, a failing load with cleared mask, and successful subsequent navigation.

## Full-shell InputOnly and the 120-second timeout

```csharp
PageNavBootstrap.Use<WpfPlatformAdapter>(pageHost)
    .UseInteractionObserver(() => new WpfInteractionObserver(
        shellRoot, InteractionObservationMode.InputOnly))
    .UseIdleTimeout(120_000);
```

`WpfInteractionObserver` is in `NekoLib.Navigation.Wpf.Adapters`; `InteractionObservationMode` is in `NekoLib.Navigation.Contracts.Runtime`. `PageNavBootstrap` is in `NekoLib.Navigation.Bootstrap`.

The root must contain header, footer, page host and hosted surfaces. WPF input routes from descendants to the observed ancestor; a separate native popup outside that tree cannot be assumed covered. Bootstrap creates the observer on the UI thread and owns disposal on failed startup/shutdown.

`InputOnly` observes mouse/key/text input, excluding control-value changes and control `Click` events. The legacy policy also includes programmatic control changes. A genuine mouse click supplies input events; UIAutomation `Invoke` alone or programmatic text assignment does not establish InputOnly activity. The public contract does not separately promise direct touch subscriptions: qualify actual touch/promoted input if claiming it.

Global `UseIdleTimeout` uses milliseconds. Idle-page `.IdleTimeout(seconds)` overrides its timeout attribute, which overrides the global setting; ensure no shorter idle-page override contaminates the real 120-second test. Only one idle page is permitted. Timeout automatically signs out the Navigation session and navigates idle. Background sync, refresh and property changes must not renew it.

Evidence should retain monotonic input/idle times with actual native input in header/footer/modals, then a full unattended 120-second interval while background updates continue. Cover open login/signup, staff edit, pending/unknown purchase and late load. Programmatic activity is a negative, not proof of native input coverage.

## Logout, idle and sensitive reset limits

`NavigationService.Session.SignOut()` clears framework authentication hints. It does not own Core authentication, drafts or business authorization. `GoIdleAsync()` navigates; it is not documented to clear history or cached pages. The consumer must clear both sessions, invalidate generations, cancel page-owned work, close sensitive surfaces and remove personal data.

`await NavigationService.ResetAsync()` disposes current/cached pages and overlays, resolves surface awaiters and clears both history stacks. Context, session and adapter remain alive. Explicit session signout is still necessary. Do not await a reentrant reset/navigation from a page lifecycle while the current navigation holds its gate; coordinate a guarded cleanup outside that active lifecycle. Durable admitted commands must retain their independent recovery/worker lifetime.

`await NavigationService.Shutdown()` first stops idle callbacks, tears down pages/surfaces, unregisters observers/providers and clears static subscribers. Await it before destroying the dispatcher. A later bootstrap requires completed shutdown.

Nested dialogs/prompts block background input and earlier modals; only the top modal remains interactive. Use one-way VM-to-view `IsEnabled` and verify the current bound value after final close. Popover dismissal follows focus leaving its subtree/window deactivation, not inert-area hit testing. Provide explicit close actions; toast child buttons can consume its dismissal event.

## Exact consulted sources

- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NekoLib\1.4.0\docs\docs\modules\Navigation\REFERENCE.md`: canonical switch order; page contracts; registration; reuse/load modes; history/state; idle; surfaces; cancellation; reset/shutdown and sensitive-state limits.
- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NuGet\metadata\NekoLib.Navigation\lib\net9.0\NekoLib.Navigation.xml`: `Contracts.Pages.IPageStateful`, `IBackgroundLoadable`; `Bootstrap.PageRuleBuilder<T>` methods; `PageNavBootstrap.UseInteractionObserver/UseIdleTimeout`; metadata enums/args; `NavigationService.GoBackAsync/GoIdleAsync/ResetAsync`; `Runtime.Session.NavigationSession.SignOut`; `Contracts.Runtime.InteractionObservationMode`.
- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NuGet\metadata\NekoLib.Navigation.Wpf\lib\net9.0-windows7.0\NekoLib.Navigation.Wpf.xml`: `Wpf.Adapters.WpfInteractionObserver` constructors, routed-input scope and disposal.
