# Shell of the panel (web)

What every page of the panel has around its content: language, navigation, the source link, and the pages for an unavailable service and an unknown address ([ADR-0032](../../../../architecture/decisions/0032-web-panel-structure.md)). Source story: [E09-F01-S01](../../../../backlog/epics/E09-web-panel.md). Format: [catalog README](../README.md). Setup and parents as in [sign-in](sign-in.md).

### WEB-SHL-01 The language follows the browser

Status: Automated: WEB_SHL_01_OpenPanel_UsesBrowserLanguage_WhenSignedOut
Source: E09-F01-S01

Preconditions:
- The browser has no session at the panel.

Steps:
- Given the browser's first language is `ru-RU`
- When it opens `/`
- Then the welcome page is in Russian, and `<html lang>` is `ru`
- Given the browser's first language is `en-US`, then `fr-FR`
- When it opens `/`
- Then the welcome page is in English, and `<html lang>` is `en`

Observation: the page.

### WEB-SHL-02 Navigation on a phone and on a computer

Status: Automated: WEB_SHL_02_OpenStart_ShowsBottomNavigation_WhenWindowIsPhone, WEB_SHL_02_OpenSection_MarksOnlyItsLink_WhenNavigating, WEB_SHL_02_OpenSection_ShowsSideNavigation_WhenWindowIsWide
Source: E09-F01-S01

Preconditions:
- The parent is signed in.

Steps:
- Given a window of 360 x 800
- When the browser opens `/`
- Then it is at `/family`, and the navigation is at the bottom with Family, Devices, and Rules
- When the parent opens Devices, then Rules
- Then the address is `/devices`, then `/rules`, the page shows the section, and only its link has `aria-current="page"`
- And no page scrolls sideways
- Given a window of 1440 x 900
- When the browser opens `/devices`
- Then the navigation is at the side

Observation: the page and its address.

### WEB-SHL-03 Source code link

Status: Automated: WEB_SHL_03_OpenPanel_LinksToBuiltCommit_WhenSignedOut, WEB_SHL_03_OpenSection_LinksToBuiltCommit_WhenSignedIn
Source: E09-F01-S01

Preconditions:
- The panel host image was built with `SOURCE_COMMIT`.

Steps:
- When the browser opens `/` without a session
- Then the footer has the link "Source code" to `https://github.com/CoffeeNova/brushka/tree/<that commit>`
- When the parent signs in
- Then every section has the same link

Observation: the address of the link.

### WEB-SHL-04 Service not available

Status: Automated: WEB_SHL_04_OpenSection_ShowsUnavailablePage_WhenApiIsStopped, WEB_SHL_04_TryAgain_ShowsSection_WhenApiRunsAgain
Source: E09-F01-S01

Preconditions:
- The parent is signed in.

Steps:
- Given the API is stopped
- When the browser opens `/devices`
- Then the panel shows "Service not available" and says that the devices keep following the rules
- And the address is still `/devices`, and the browser did not go to the provider
- Given the API runs again
- When the parent presses "Try again"
- Then the page shows the Devices section without a new sign-in

Observation: the page and its address.

### WEB-SHL-05 Unknown address

Status: Automated: WEB_SHL_05_OpenUnknownAddress_ShowsNotFoundPage_WhenSignedIn, WEB_SHL_05_FollowStartLink_OpensFamily_WhenAddressIsUnknown
Source: E09-F01-S01

Preconditions:
- The parent is signed in.

Steps:
- When the browser opens `/no-such-page`
- Then the panel shows "Page not found"
- When the parent follows the link to the start page
- Then the browser is at `/family`

Observation: the page and its address.
