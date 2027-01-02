# Time-is-up Overlay Implementation Plan

Story: E07-F04-S01

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Communication: branch `comm/e07-f04-s01` (local channel, never pushed; found by every session in this clone or its worktrees), file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** The service can show and hide a full-screen "time is up" window in a child's session, and learns from the agent that it is visible.

**Architecture:** The service keeps one overlay order per sign-in in `IOverlayOrders` and sends it to the agent of that sign-in over the existing pipe. The agent keeps the last order in `AgentStatus`; `OverlayPresenter` opens one window per monitor while it is connected and the order is "shown". Nothing in the product sets an order yet (E06-F04-S01 does); a Debug-only developer mode does.

**Tech Stack:** .NET 11, C# 15, Avalonia 12.2, named pipes, NUnit, Shouldly, NSubstitute.

**Spec:** `docs/superpowers/specs/2027-01-02-time-is-up-overlay-design.md`. Read it first: the tasks cite its decisions (D1 to D3, P1 to P7) and criteria (A1 to A14).

## Global Constraints

- The branch `feat/e07-f04-s01-time-is-up-overlay` is checked out in the worktree `E:\Repository\game-over-worktrees\E07-F04-S01`. Work there.
- Run every `dotnet` command from `src/`.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `tests.md`, and `windows-client.md` before editing.
- The channel protocol version stays 1.
- The confirmation of the agent is a hint. Nothing may be allowed because of it.
- The agent references only `.Contracts` and `Brushka.Shared.Theming`. View models and windows are used only on the UI thread.
- The overlay never blocks a sign-out or a shutdown of Windows.
- Every new text key exists in all 7 languages (en, ru, es, fr, it, pt, zh-Hans).
- UI uses existing theme tokens only. No new dependency, no migration.
- Never log a SID.
- No em-dashes; Markdown paragraphs are not hard-wrapped.

Test commands, `<Class>` narrows to one class:

- Service: `dotnet test --project tests/unit/Brushka.Windows.UnitTests/Brushka.Windows.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Agent: `dotnet test --project tests/unit/Brushka.Windows.Agent.UnitTests/Brushka.Windows.Agent.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Windows: `dotnet test --project tests/integration/Brushka.Windows.IntegrationTests/Brushka.Windows.IntegrationTests.csproj --filter "FullyQualifiedName~<Class>"`
- Architecture: `dotnet test --project tests/fitness/Brushka.ArchitectureTests/Brushka.ArchitectureTests.csproj`

Every task follows the same order: write the listed tests, run them and see them fail for the expected reason, implement, run them again and see them pass, commit.

## Review Focus

- The service sends shown, hidden, shown so fast that the agent sees only "shown" twice: the service still ends up with a confirmed overlay (Tasks 2 and 6).
- No monitor is connected when the order arrives, for example a docked laptop with a closed lid: no crash and no confirmation; the windows open when a monitor appears (Task 6).
- The focus moves between two windows of the overlay: the agent does not fight itself (Task 6).
- The child signs out, and the same child signs in with the same session number: the old order is gone (Tasks 1 and 2).
- A timer tick arrives after the overlay was hidden: no window comes back (Task 6).

---

### Task 1: Messages and overlay orders

**Files:**
- Modify: `src/windows/Brushka.Windows.Contracts/Channel/AgentMessage.cs`, `ServiceMessage.cs`
- Create: `src/windows/Brushka.Windows.Application/Overlay/OverlayOrder.cs`, `ISessionOverlay.cs`, `SessionOverlay.cs`, `IOverlayOrders.cs`, `OverlayOrders.cs`, `ISessionOverlayFactory.cs`, `SessionOverlayFactory.cs`
- Modify: `src/windows/Brushka.Windows.Application/Bootstrap/WindowsApplicationBootstrap.cs`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Channels/MessageFormatTests.cs`, `Overlay/SessionOverlayTests.cs`, `Overlay/OverlayOrdersTests.cs` (create both)

**Interfaces:**
- Produces:

```csharp
// Contracts
public sealed record ServiceOverlay(bool IsShown) : ServiceMessage;   // "overlay"
public sealed record AgentOverlayShown : AgentMessage;                // "overlayShown"

// Application/Overlay
public sealed record OverlayOrder(bool IsShown);

// The confirmation is only a hint: the agent runs as the child, who can forge it. Never allow anything because of it.
public interface ISessionOverlay
{
    bool IsConfirmed { get; }

    void Show();
    void Hide();
    IAsyncEnumerable<OverlayOrder> Watch(CancellationToken cancellationToken);
    void Confirm();
    void WithdrawConfirmation();
}

public interface IOverlayOrders
{
    // Ask for it each time: the overlay of a sign-in that has ended is replaced.
    ISessionOverlay For(int sessionId, string userSid);
    ISessionOverlay ForDevelopment();
    void Forget(int sessionId, string userSid);
}

internal interface ISessionOverlayFactory { ISessionOverlay Create(); }
```

- [ ] **Step 1: Format tests.** Add to the existing cases: `new ServiceOverlay(true)` is `{"type":"overlay","isShown":true}`, `new AgentOverlayShown()` is `{"type":"overlayShown"}`.
- [ ] **Step 2: `SessionOverlayTests`**
  - `Watch_ReturnsNothing_WhenNothingWasOrdered`
  - `Watch_ReturnsLatestOrder_WhenSubscribedAfterShow`: `new OverlayOrder(true)`.
  - `Confirm_SetsConfirmed_WhenShown`
  - `Confirm_IsIgnored_WhenHidden`: also before any order.
  - `Hide_WithdrawsConfirmation_WhenConfirmed`
  - `Show_KeepsConfirmation_WhenAlreadyShown`: E06-F04-S01 repeats its decision every 5 seconds.
  - `Show_NeedsNewConfirmation_WhenHiddenBefore`
  - `WithdrawConfirmation_KeepsOrder_WhenShown`: `IsConfirmed` is false, and a new `Watch` still returns "shown".
- [ ] **Step 3: `OverlayOrdersTests`**
  - `For_ReturnsSameOverlay_WhenSignInIsSame`
  - `For_ReturnsOtherOverlay_WhenSessionOrUserDiffers`
  - `For_ReturnsNewOverlay_WhenSignInWasForgotten`: show, forget, ask again; the new one has no order.
  - `Forget_DoesNothing_WhenSignInIsUnknown`
- [ ] **Step 4: Implement.** `SessionOverlay` sits over `ILatestValueBroadcaster<OverlayOrder>` and a `Lock`, like `PairingState`. `SessionOverlayFactory` takes the broadcaster from DI, a new one per overlay (it is registered as transient). `OverlayOrders` is a dictionary by `SignIn` under a `Lock`; `ForDevelopment` is a fixed overlay of its own that no sign-in shares. Register in a private method `AddOverlay`.
- [ ] **Step 5: Run** Service (`MessageFormatTests`, `SessionOverlayTests`, `OverlayOrdersTests`). The `switch` over `AgentMessage` in `AgentChannel` and over `ServiceMessage` in `ServiceLink` no longer compile without the new cases: refuse `overlayShown` before the hello and ignore it after, and let `overlay` change nothing. Tasks 2 and 3 replace both.
- [ ] **Step 6: Commit** `feat: Add overlay orders and their messages`

### Task 2: The channel carries orders and confirmations

**Files:**
- Modify: `src/windows/Brushka.Windows.Application/Agents/AgentChannel.cs`, `AgentChannelFactory.cs`, `AgentSupervisor.cs`
- Modify: `src/tests/unit/Brushka.Windows.UnitTests/Agents/ChannelFixture.cs`, `SupervisorFixture.cs`, `AgentChannelFactoryTests.cs`, `src/tests/integration/Brushka.Windows.IntegrationTests/Agents/PipeConnectorTests.cs` (constructors)
- Test: `AgentChannelTests.cs`, `AgentChannelFactoryTests.cs`, `AgentSupervisorTests.cs`, `PipeConnectorTests.cs`

**Interfaces:**
- Consumes: `ISessionOverlay`, `IOverlayOrders`, `ServiceOverlay`, `AgentOverlayShown`.
- Produces: `AgentChannel` takes an `ISessionOverlay` after `IPairingState`; `AgentChannelFactory` takes `IOverlayOrders` after `IPairingState`; `AgentSupervisor` takes `IOverlayOrders` last. `ChannelFixture.Overlay` is the overlay of its channel; its constructor gets an optional second parameter for it.

- [ ] **Step 1: `AgentChannelTests`**
  - `Serve_SendsOverlayAfterWelcome_WhenShown`: `new ServiceOverlay(true)`.
  - `Serve_SendsEachOverlayChange_WhenOrderChanges`: show, receive, hide, receive.
  - `Serve_SendsOverlay_WhenAgentConnectsAgain`
  - `Serve_SendsOverlayOnlyToItsSignIn_WhenTwoChannelsRun`: two fixtures with one shared pairing state and an overlay each. After `Show` on the first and a new pairing status, the next message of the second agent is the pairing status.
  - `Serve_ConfirmsOverlay_WhenAgentReportsIt`: also after the message was sent twice.
  - `Serve_KeepsConnectionUnconfirmed_WhenOverlayIsReportedWhileHidden`: a later pairing status still arrives.
  - `Serve_ConfirmsAgain_WhenShownAfterHide`: show, confirm, hide, show, confirm; `IsConfirmed` is true.
  - `Serve_WithdrawsConfirmation_WhenConnectionIsLost`
  - `Serve_Disconnects_WhenFirstMessageIsRefused`: new case `{"type":"overlayShown"}`.
  - `Serve_KeepsOtherChannel_WhenOneSendsInvalidMessage`, cases after the hello: `{"type":"overlayShown"` (malformed) and a line longer than 16 KB. The first agent is disconnected, the second still receives its order.
  - `Serve_SendsWholeMessages_WhenPairingAndOverlayChangeOften`: modelled on `Serve_SendsWholeMessages_WhenStatusChangesOften`, both changed from two tasks at the same time; the last value of both arrives.
  - `WaitForSilence_Ends_WhenAgentSendsOnlyOverlayShown`: like the test for `startPairing`.
- [ ] **Step 2: Factory and supervisor tests**
  - `Open_UsesOverlayOfSignIn_WhenCalled`: `IOverlayOrders` received `For(1, Sid)`. `OpenForDevelopment_UsesDevelopmentOverlay_WhenCalled`.
  - `Run_ForgetsOverlay_WhenSignInEnds` and `Run_KeepsOverlay_WhenAgentRestarts` in `AgentSupervisorTests`.
- [ ] **Step 3: Integration test** in `PipeConnectorTests`, modelled on the one for the pairing status: `Connect_CarriesOverlayAndConfirmation_WhenPipeIsReal`: the order arrives over a real pipe, and `IsConfirmed` becomes true after `AgentOverlayShown`.
- [ ] **Step 4: Implement**
  - `SendStatuses` becomes two senders that take turns through one `SemaphoreSlim` per connection, as `ServiceLink.SendAll` does. Each keeps today's rules: `IOException` ends quietly, any other failure cancels the connection and surfaces. Delete the comment about the only writer.
  - `Close` also calls `WithdrawConfirmation`, after the reading has ended.
  - `overlayShown` before the hello is the new `ChannelProblem.OverlayShownBeforeHello`. After it, it calls `Confirm` and is not a sign of life.
  - `AgentSupervisor.Apply` forgets the overlay of every sign-in that is gone.
- [ ] **Step 5: Run** Service (whole project) and Windows (`PipeConnectorTests`). Expected: pass.
- [ ] **Step 6: Commit** `feat: Send overlay orders to the agent of a sign-in`

### Task 3: The agent knows the order and can confirm it

**Files:**
- Modify: `src/windows/Brushka.Windows.Agent/State/AgentStatus.cs`, `Connection/IServiceLink.cs`, `Connection/ServiceLink.cs`
- Modify: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Connection/LinkFixture.cs` (`ConfirmOverlay()`)
- Test: `Connection/ServiceLinkTests.cs`

**Interfaces:**
- Produces: `AgentStatus(bool IsConnected, int? MinutesLeft, PairingStatus? Pairing = null, bool IsOverlayShown = false)`; `void IServiceLink.ConfirmOverlay()`, which like `StartPairing` does nothing without a connection.

- [ ] **Step 1: Tests**
  - `Run_UpdatesOverlay_WhenOrderArrives`: shown, then hidden.
  - `Run_KeepsOverlay_WhenPairingArrives`, `Run_KeepsPairing_WhenOverlayArrives`
  - `Run_HidesOverlay_WhenConnectionIsLost`
  - `ConfirmOverlay_SendsMessage_WhenConnected`, `ConfirmOverlay_SendsNothing_WhenNotConnected`
- [ ] **Step 2: Implement** through the existing request channel and `ChangeOf`.
- [ ] **Step 3: Run** Agent (`ServiceLinkTests`). Expected: pass.
- [ ] **Step 4: Commit** `feat: Keep the overlay order in the agent status`

### Task 4: Lock the session

**Files:**
- Create: `src/windows/Brushka.Windows.Agent/Overlay/ISessionLock.cs`, `LockSessionResult.cs`, `WindowsSessionLock.cs`
- Modify: `src/windows/Brushka.Windows.Agent/Brushka.Windows.Agent.csproj` (`AllowUnsafeBlocks`, needed by `LibraryImport`)
- Modify: `src/tests/fitness/Brushka.ArchitectureTests/Code/CodeRules.InfrastructureCalls.cs`, `docs/architecture/decisions/0014-clean-architecture-modules.md` (Enforcement)
- Test: `src/tests/fitness/Brushka.ArchitectureTests/Code/InfrastructureCallRulesTests.cs`

**Interfaces:**
- Produces:

```csharp
internal interface ISessionLock { LockSessionResult Lock(); }
internal sealed record SessionLockStarted;
internal sealed record SessionLockFailedError(int Win32Error);
internal union LockSessionResult(SessionLockStarted, SessionLockFailedError);
```

- [ ] **Step 1: Tests of the rule:** `ReturnsNone` case for `windows/Brushka.Windows.Agent/Overlay/WindowsSessionLock.cs` with `[LibraryImport("user32.dll")]`. Turn `ReportsFile_WhenItIsNextToExemptAdapter` into cases: the existing one, and `windows/Brushka.Windows.Agent/Overlay/OverlayPresenter.cs` with the same import.
- [ ] **Step 2: Implement** the exemption by exact path, as `ElevationAdapter` is written. In ADR-0014 "Two adapters are exempt" becomes three, with the reason (owner decision of 2027-01-02).
- [ ] **Step 3: Implement** `WindowsSessionLock` with [`LockWorkStation`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-lockworkstation) (`SetLastError = true`, `private`). It has no automated test, because it would lock the developer's PC; the checklist of Task 8 covers it.
- [ ] **Step 4: Run** Architecture. Expected: pass.
- [ ] **Step 5: Commit** `feat: Add a port that locks the session`

### Task 5: The overlay window

**Files:**
- Create in `src/windows/Brushka.Windows.Agent/Overlay/`: `IOverlayViewModel.cs`, `OverlayViewModel.cs`, `MonitorArea.cs`, `IOverlayWindow.cs`, `OverlayWindow.axaml`, `OverlayWindow.axaml.cs`, `OverlayClosing.cs`, `IOverlayWindowFactory.cs`, `OverlayWindowFactory.cs`
- Modify: `src/windows/Brushka.Windows.Agent/Resources/AgentText.resx` and the 6 translations
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Overlay/OverlayViewModelTests.cs`, `OverlayClosingTests.cs` (create); `Resources/AgentTextTests.cs` runs unchanged

**Interfaces:**
- Consumes: `ISessionLock`.
- Produces:

```csharp
internal interface IOverlayViewModel { string Heading { get; } string Text { get; } string ActionText { get; } void Act(); }

// Bounds in pixels of the virtual screen, taskbar included.
internal sealed record MonitorArea(PixelRect Bounds, bool IsPrimary);

internal interface IOverlayWindow
{
    bool IsActive { get; }
    void Show();
    void BringToFront();   // topmost again, then activated
    void Release();        // the only close that the agent asks for
}

internal interface IOverlayWindowFactory
{
    IOverlayWindow CreateWithContent(MonitorArea monitor, Action deactivated);
    IOverlayWindow CreateBackground(MonitorArea monitor, Action deactivated);
}

internal static class OverlayClosing
{
    public static bool IsAllowed(WindowCloseReason reason, bool isReleased);
}
```

Texts:

| Key | English | Russian |
|---|---|---|
| `OverlayHeading` | Time is up for today | Время на сегодня закончилось |
| `OverlayText` | Your screen time for today is used up. | Экранное время на сегодня израсходовано. |
| `OverlayAction` | Switch user or shut down | Сменить пользователя или выключить ПК |

- [ ] **Step 1: `OverlayClosingTests.IsAllowed_ReturnsExpected_WhenWindowCloses`**, one case per row: every `WindowCloseReason` with `isReleased: true` is allowed; with `false` only `ApplicationShutdown` and `OSShutdown` are, and `Undefined`, `WindowClosing`, `OwnerWindowClosing` are not.
- [ ] **Step 2: `OverlayViewModelTests`**
  - `Heading_IsLocalized_WhenLanguageIsEnglish`: all three English texts of the table, `[SetUICulture("en")]`.
  - `Act_LocksSession_WhenPressed`: one call per press.
  - `Act_DoesNotThrow_WhenLockFails`: with `new SessionLockFailedError(5)`; a second press calls the lock again.
- [ ] **Step 3: Implement the window.**
  - Borderless, `Topmost`, `ShowInTaskbar="False"`, not resizable, `Title` from `OverlayHeading`. It covers `MonitorArea.Bounds` exactly, also with another scaling per monitor.
  - `CreateWithContent` sets the view model as `DataContext`; without one, as from `CreateBackground`, the window shows only the background.
  - Heading with the `Display` font tokens and `AutomationProperties.LiveSetting="Assertive"`, text with the `Body` tokens, button styled as in `PairingWindow.axaml`. A centered column whose text wraps.
  - The button gets the focus when the window opens (`Opened`) and in `BringToFront`.
  - `OnClosing` cancels when `OverlayClosing.IsAllowed` is false. `Deactivated` calls the callback of the factory.
- [ ] **Step 4: Run** Agent (`Overlay`, `AgentTextTests`). Expected: pass.
- [ ] **Step 5: Commit** `feat: Add the overlay window`

### Task 6: Show, hide, and keep in front

**Files:**
- Create in `src/windows/Brushka.Windows.Agent/Overlay/`: `IMonitors.cs`, `AvaloniaMonitors.cs`, `IOverlayPresenter.cs`, `OverlayPresenter.cs`
- Modify: `src/windows/Brushka.Windows.Agent/Bootstrap/AgentBootstrap.cs` (`AddOverlay`), `App.axaml.cs` (`Start` of the presenter, before the connection starts)
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Overlay/OverlayPresenterTests.cs` (create)

**Interfaces:**
- Consumes: `IAgentState`, `IServiceLink.ConfirmOverlay`, `IOverlayWindowFactory`, `IUiDispatcher`, `TimeProvider`.
- Produces: `interface IMonitors { IReadOnlyList<MonitorArea> Read(); }`, `interface IOverlayPresenter { void Start(); }`.

- [ ] **Step 1: Tests.** Real `AgentState`, `FakeTimeProvider`, a dispatcher that runs `Post` at once, substituted windows that record the `deactivated` callback.
  - `Start_OpensWindowPerMonitor_WhenOverlayIsShown`: two monitors, both shown, the factory received each `MonitorArea`.
  - `Start_PutsContentOnlyOnPrimary_WhenThereAreTwoMonitors`: `CreateWithContent` only for the primary one, `CreateBackground` only for the other.
  - `Start_OpensNothingNew_WhenShownIsRepeated`
  - `Start_ReleasesWindows_WhenOverlayIsHidden`, `Start_ReleasesWindows_WhenConnectionIsLost`
  - `Start_OpensAndConfirmsAgain_WhenConnectionReturns`
  - `Start_ConfirmsAfterLastWindow_WhenOverlayIsShown`: `Received.InOrder`.
  - `Start_ConfirmsAgain_WhenShownIsRepeated`
  - `Start_DoesNotConfirm_WhenOverlayIsHidden`
  - `Start_BringsPrimaryToFront_WhenFocusIsLost`: the callback runs and no window is active.
  - `Start_LeavesFocus_WhenOtherOverlayWindowIsActive`: the callback of the first, while the second is active.
  - `Start_BringsPrimaryToFront_WhenSecondPassesWithoutFocus`: one second of the fake clock.
  - `Start_FollowsMonitors_WhenTheyChange`: one added, one removed, one with new bounds; after a second exactly the changed windows were opened or released.
  - `Start_WaitsForMonitor_WhenThereIsNone`: no window and no confirmation; after a monitor appears and a second passes, both.
  - `Start_OpensNothing_WhenTickArrivesAfterHide`: a dispatcher that holds the posted tick until after the hide.
- [ ] **Step 2: Implement.** The presenter subscribes to `IAgentState.Changed` like `PairingPresenter`. Shown means `IsConnected && IsOverlayShown`. While shown, a timer of `TimeProvider` with a period of one second posts one check to the UI thread: compare the monitors with the open windows (by `MonitorArea` equality), then bring the primary window to the front when no window is active. `deactivated` posts the focus part only, because the next window is not active yet when it is called. Confirm after every status change that leaves at least one window open, and after a check that opened the first window. Hiding disposes the timer.
  - Changed after Q1 of the developer (P6): "active" in this task means the foreground window of Windows, read through the port `IForeground` (`Overlay/WindowsForeground.cs`), not Avalonia's `IsActive`. The port has two operations: is this window in the foreground, and take the foreground. The decision stays in the presenter. Add the test `Start_DoesNotTakeForeground_WhenOverlayHasIt`, the exemption by exact path with its case in `InfrastructureCallRulesTests`, and the fourth adapter in ADR-0014.
- [ ] **Step 3: Implement `AvaloniaMonitors`** over `Screens` of a window that is never shown. No test: it needs a real desktop.
- [ ] **Step 4: Run** Agent (whole project). Expected: pass.
- [ ] **Step 5: Commit** `feat: Show the overlay on every monitor`

### Task 7: Developer mode

**Files:**
- Create: `src/windows/Brushka.Windows.Service/Hosting/DevelopmentOverlay.cs` (inside `#if DEBUG`, like `DevelopmentPairing.cs`)
- Modify: `src/windows/Brushka.Windows.Service/Bootstrap/WindowsServiceBootstrap.cs`, `docs/operations/windows-service.md`
- Test: `src/tests/integration/Brushka.Windows.IntegrationTests/Hosting/DevelopmentOverlayTests.cs` (create, inside `#if DEBUG` like `DevelopmentPairingTests.cs`, because the class does not exist in Release), and the host test that checks where `DevelopmentPairing` is registered

- [ ] **Step 1: Tests**
  - `ExecuteAsync_ShowsAndHides_WhenTimePasses`: hidden for 10 seconds, shown for 30, hidden again. Read through `ForDevelopment().Watch`.
  - Registration, next to the test for `DevelopmentPairing`: present with `--console --environment Development --Development:Overlay=true`; absent without the switch, in `Production`, and without `--console`. In Release it is absent always.
- [ ] **Step 2: Implement.** Registered when the three conditions hold; the value is read from the configuration key `Development:Overlay`.
- [ ] **Step 3: Document** the switch in `windows-service.md`, next to the pairing mode: what it does, that it covers all monitors for 30 seconds, and that stopping the service removes it.
- [ ] **Step 4: Run** Windows (`DevelopmentOverlayTests`, the host tests), also with `-c Release`. Start service and agent with the switch and look at it once.
- [ ] **Step 5: Commit** `feat: Show the overlay in the developer mode`

### Task 8: Documents and the check by hand

**Files:**
- Create: `docs/operations/test-scenarios/windows-overlay.md` (format of `windows-pairing.md`)
- Modify: every document of section 9 of the spec that no earlier task changed

- [ ] **Step 1: Write the checklist** with the cases of section 8 of the spec, plus: the button leads to the lock screen with the other accounts and the power button.
- [ ] **Step 2: Run** the cases that need no game and no second person, in the developer mode. Ask the owner through the channel for the rest: the game in borderless and in exclusive full screen on a real PC, and two monitors with different scaling if the PC has only one.
- [ ] **Step 3: Write the documents.** ADR-0006 gets the result of the check with the games, whatever it is. E07-F04-S01 gets the criterion for the button and the status `Done`, only after the result is recorded. In E07-F01-S02, add the overlay to the table of replacements and the Avalonia event `Deactivated` to the allowed events, and remove E07-F04-S01 from the note "Do it before E04-F01-S03 and E07-F04-S01" (D1). Nothing outside `docs/superpowers/` may mention the spec or this plan.
- [ ] **Step 4: Definition of done** (`.agents/workflow.md`): `dotnet build Brushka.slnx`, `dotnet test --solution windows.slnf`, Architecture, `dotnet csharpier check .`, and the inspection gate `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: all pass, no warnings.
- [ ] **Step 5: Commit** `docs: Describe the overlay and its checks`
