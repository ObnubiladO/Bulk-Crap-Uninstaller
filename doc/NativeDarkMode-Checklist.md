# Native dark-mode regression checklist

The original September 2026 notes describe the upstream proposal. The independent
[BCU Dark validation guide](BCU-Dark-Validation.md) records the current packaging,
test methods and limits. Checked rows refer to their specific test scope. Open
rows include physical and manual checks beyond the automated release tests.

## Consolidated patch checks

- [x] Source baseline includes v6.3 and the current upstream master (`30da609`).
- [x] Unified .NET 10 solution restores and builds with Visual Studio 2026 full MSBuild.
- [x] The special GUI framework override and separate native-dark output path are removed.
- [x] Light installer consumes the .NET 10 AnyCPU publish directory and bootstraps the .NET 10.0.12 Desktop Runtime; Inno Setup 6.4.3 compiles it successfully.
- [x] .NET 10 runtime checker: a disabled preference leaves adapters disabled.
- [x] .NET 10 runtime checker: an enabled preference activates adapters.
- [x] .NET 10 runtime checker: high contrast suppresses an enabled preference.
- [x] Exact portable app host: Interface toggle persists and restarts light to dark and dark to light.
- [x] Repeated initialization/list/image/menu application does not duplicate adaptation.
- [x] Shared bitmap pixels remain unchanged; real leftover constructor uses the new list and style hook.
- [x] Progress handle recreation and disposal with a pending callback finish without an exception.
- [x] Launch the real production entry point through its normal elevation/startup path.
- [ ] Replay the full visual matrix below against the integrated executable.
- [x] Verify bundled runtime and helpers, clean install, in-place reinstall, uninstall and settings retention.
- [x] Elevated en-US app host, existing instance and two theme restarts on the disposable runner. Both processes exited and relaunched in [run 50606339899](https://github.com/ObnubiladO/Bulk-Crap-Uninstaller/actions/runs/50606339899). Its final Settings click was obstructed. The release workflow also requires the third launch to reopen Settings, confirm the preference and close normally.

The assembly checker runs unelevated with empty/in-memory controls; it invokes no
production startup, inventory, backup or uninstall workflow. The .NET 10 cases used
runtime 10.0.11 at DPI 192 with high contrast off. A historical .NET 8 bypass case
predates the solution-wide framework migration.

On 2026-09-05, a hash-identical staged .NET 10 `BCUninstaller.exe --dark-mode`
followed the application manifest/UAC path and reached a responsive elevated
inventory. Windows integrity isolation allowed pixel and top-level-window
observation but prevented Computer Use from driving the elevated controls. The
detailed replay therefore used `dotnet BCUninstaller.dll --dark-mode`, which invokes
the production managed entry point but does not close rows explicitly scoped to the
production executable.

The exact executable also reached ready light inventories with no switch and with
`--dark-mode --light-mode`. Those two .NET 10 light screenshots were byte-identical.
A historical .NET 8 output also remained light. A second exact dark executable exited with
code 0 after 3.2 seconds while the first remained responsive and the sole BCU
process. Exact-executable graceful close, `Application.Restart`, and interactive
culture handling remain open, so the combined lifecycle row stays unchecked.

The [v6.3 fork-validation pass](NativeDarkMode-ForkValidation.md) refreshed the
interactive managed-entry evidence with a 503-entry inventory. It covered dark
and default-light startup, grouped and ungrouped lists, filtered reload,
Properties, all seven Settings pages and clean close/relaunch. Its second managed
host remained headless rather than exiting, so it does not close the combined
exact-executable lifecycle gate.

On 2026-09-26, the exact portable app host from fork CI run `36248632055` was
driven at normal integrity. **Settings > Interface > Use dark mode (restart
required)** persisted `True`, restarted into a new dark process and reopened as
checked. Clearing it persisted `False`, restarted into a new light process and
reopened as unchecked. This closes the setting and normal-integrity app-host restart
path, while the combined elevated lifecycle campaign above remains open.

## Visual matrix

Earlier probes passed the following on one Windows 11 / 200% configuration. These
items remain unchecked for the consolidated production executable.

A subsequent [compiled-DLL visual replay](NativeDarkMode-Visual.md) covered the
following narrower cases in an external unelevated host. These checks exercise the
integrated form classes and constructor hooks, but do not close the production
entry-point or full visual-matrix gates below.

- [x] Main inventory: 468 visible entries, row/legend/treemap colors, group captions, search, checkbox selection and ungrouping.
- [x] Filtered refresh: dark disabled list, two blue loading bars, preserved filter and restored input.
- [x] Properties: four pages, multiple fixture applications, grid and copy/save menu rendering; missing-data states only on specialist pages.
- [x] Settings: seven pages, language dropdown and wrapped cache explanation.
- [x] Wizard: related selection, confirmation, normal empty-process-page skip, options and summary; finish returns without an execution caller.
- [x] Progress: all eight synthetic statuses, grouped/ungrouped rendering, marquee-to-determinate recreation and dynamically replaced completion icon; no worker started.
- [x] Leftovers: mixed-confidence fixture, initial selection, context menu, confidence details and returned selection; no deletion.
- [x] Light comparison: same opt-in DLL with --light-mode, leftover review and progress/completion retain original light colors and assets.

The complete production-executable matrix remains:

- [x] Main window: row palettes, legend/treemap consistency, selected and unchecked rows, links, menus/search.
- [x] Grouped/ungrouped lists: captions, collapse/expand, sorting, keyboard and checkbox selection.
- [x] Refresh: disabled list background, both progress bars, filtered/unfiltered completion and restored input.
- [x] Properties: all pages, grid sorting/selection, copy/save menus and multiple applications.
- [x] Settings: all seven pages, dropdowns, direct Interface opening, grouping binding, cache-text wrapping.
- [x] Wizard: related/confirmation/process/options/summary pages, backward navigation, sorting, exclusions and totals.
- [x] Progress: waiting/running/paused/completed/failed/skipped/protected/invalid, grouped rows and completion icon.
- [x] Progress: continuous/marquee recreation, selected objects across updates and repeated dialog opening/closing.
- [x] Leftovers: confidence groups, threshold selection, low-confidence warnings, details, filtering and checked results.
- [x] Dialogs: headings, icons, default/cancel buttons, ownership, keyboard access, focus and long localized explanations.
- [x] Light comparison: the normal build with the preference disabled retains normal behavior.

## Platform and accessibility gates

The [platform investigation](NativeDarkMode-Platform.md) records real high-contrast
startup/transition/recovery and a 96-logical/192-native DPI comparison. It found
fixed-width column truncation in both light and dark modes, plus unreadable black
icons in the actual dark high-contrast fallback. The DPI issue is outside this
focused dark-mode change. The [icon fix](NativeDarkMode-Icons.md) addresses the
observed black-on-dark failure; physical DPI moves and other native contrast
palettes remain open.

- [x] Actual contrast startup suppresses dark opt-in; an already-dark process disables/re-enables its dark flags across the observed system transition.
- [x] Reproduced unchanged fixed-column pixel widths at control DPI 96 and 192, including the light-mode comparison.
- [x] Recolor scoped monochrome icons on real dark high-contrast startup, live entry and recovery; dynamically replaced completion image remains readable.
- [x] Deterministic white/black/custom foreground, source preservation, colored-artwork exclusion and image binding disposal checks.
- [x] Selected dropdown icons, checked toolbar icons and selected rows in configured dark contrast and a controlled light system-color table.
- [x] Normal/visited/hovered link colors use HotTrack in high contrast; existing cells recover without rebuilding rows or losing selection. See [selection/link follow-up](NativeDarkMode-ContrastStates.md).
- [x] Application status rows use system contrast backgrounds and restore normal/colorblind tints; existing row identity, checks, selection and horizontal scroll survive.
- [x] Actual Properties selection pairs highlight colors across contrast palettes and data-source replacement. See [row/grid follow-up](NativeDarkMode-RowGrid.md).
- [x] Legend explains neutral status colors and stays opaque in contrast; category visibility and ordinary palette/fade recover.
- [x] Treemap uses outlined system-color tiles/selection without changing grouping, geometry or selected objects; cached brushes are released. See [legend/treemap follow-up](NativeDarkMode-LegendTreemap.md).
- [x] Integrated main-list filtering/reload, empty-result treemap clearing and borderless legend positioning in the scoped 200% DPI contrast replay. See [main-window follow-up](NativeDarkMode-MainReplay.md).
- [x] Populate all four Properties pages from one real installed entry across dark, light and two live contrast palettes. See [Properties follow-up](NativeDarkMode-Properties.md).
- [x] Keyboard-only main-window focus/navigation.
- [x] Correct selected text and popup palette in normal search-filter dropdowns after a live contrast transition. See [dropdown follow-up](NativeDarkMode-Dropdowns.md) for runtime/scope limits.
- [x] Refresh copied hyperlink/plain-cell backgrounds in live contrast with certificate highlighting enabled. See [cell-background follow-up](NativeDarkMode-RowCells.md).
- [x] Refresh the search edit's native background brush across live contrast changes, including disabled reload and recovery. See [search-field follow-up](NativeDarkMode-Search.md).
- [x] Use a palette-aware fallback for the main window's standard buttons/sidebar checkboxes, including keyboard focus and recovery. See [button follow-up](NativeDarkMode-Buttons.md) for native/automated reload coverage.
- [x] Correct primary list-checkbox painting in controlled contrast transitions; see [scope and remaining checks](NativeDarkMode-ListCheckboxes.md).
- [x] Correct checkbox columns in uninstall confirmation/related-app lists while preserving aspect putters and printing.
- [x] Adapt standard buttons/checkboxes in inspected Settings, Wizard, Properties, loading, Progress and Junk-review entry points.
- [ ] Review buttons and custom painting in uninspected windows.
- [x] Render nested/context menus and actual main/progress toolbar overflow across dark, light and two live contrast palettes. Source contains no split/drop-down button controls. See [menu/overflow follow-up](NativeDarkMode-Menus.md).
- [ ] Native Settings selection of other contrast themes.

- [ ] Windows versions supported by the intended release, including Windows 10.
- [ ] 100%, 125%, 150%, 200% DPI; moves between monitors of different DPI.
- [x] Windows high contrast at startup and live, second process under contrast and recovery after restoring the desktop.
- [ ] Keyboard-only navigation, visible focus, screen-reader names/state announcements.
- [ ] Long translations and RTL; fixed-width/truncated column labels remain usable.
- [x] Verify unsupported virtual/RTL/rich-group lists retain their normal native rendering.
- [x] Large inventories and repeated refresh/dialog cycles: memory/GDI-handle stability and responsiveness.

## Behavior and rollout gates

- [x] Compare all discovered inventory names under elevation with the default scan sources and packaged helpers.
- [x] Disposable uninstall fixture: quiet/loud, cancellation, skip, terminate, retries and worker concurrency.
- [ ] Restore points, sleep/shutdown prevention and walk-away dialogs through the real workflow.
- [x] Junk discovery, process checks, backup/cancel/failure, preview and deletion against disposable targets.
- [x] Clipboard and real save dialogs; selected versus filtered export semantics.
- [x] Audit native MessageBox and embedded HTML implementations; see [surface audit](NativeDarkMode-SurfaceAudit.md).
- [x] Decide minimum runtime and servicing requirements; resolve packaging/build warnings as appropriate.
- [x] Persisted opt-in preference is implemented; automatic system-theme following remains outside this patch.

The keyboard-only main-window pass exercised Ctrl+F/F3/Escape search handling,
list movement and Space checking, the Menu-key context menu, Tab/Shift+Tab, and
Alt+Enter Properties. UI Automation retained a stale search-field focus report
after some transfers, while the visible filter, check state, context-menu focus and
Properties transitions established the behavior. The broader visible-focus and
screen-reader gate remains open.

With two applications checked, the Program name clipboard command and XML export
retained both applications before and after a filter hid one from view. Both native
Save-dialog XML exports were byte-identical, and a Properties grid value was saved
through the real Windows dialog. The filtered status count reported only the visible
checked row while selected size and export used the complete persistent checked set;
that pre-existing display mismatch is outside this theme pass.

BCU Dark subsequently fixed all-low filtering and selected-count reporting. See the validation guide above.
Do not interpret synthetic fixture completion as evidence of successful removal.
