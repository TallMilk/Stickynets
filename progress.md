# Stickynets implementation ledger

Plan: docs/plan.md. Spec: docs/design.md.

The workspace has no pre-existing repository or project; work is isolated in work/Stickynets.
Implementation is authorized by the user's detailed build request; routine technology choices are stated in chat and design.
The native renderer supports a documented subset of Mermaid in exchange for avoiding a resident browser process. Full Mermaid is available through an on-demand offline browser preview using the official bundled renderer. Browser memory is additional.

Task 1: complete. Core suite 16/16. RED-to-GREEN runs covered independent copies, non-merging groups, atomic save/recovery, schema corruption, diagram parsing, chord rollover and ordinary Shift+Tab, tasks, and screen bounds.
Task 2: complete. Native WPF component suite 12/12. Actual native library and note screenshots were inspected. The computer-use provider stopped subsequent desktop input due to browser URL verification; no further desktop input was issued.
Task 3: complete. Self-contained Windows x64 executable published. Single-instance background wake verified. Final packaged sample: 71.0 MiB tray working set / 17.7 MiB private bytes; 165.5 MiB open working set / 82.2 MiB private bytes / 64.2 MiB private working set; 177.6 MiB observed peak working set.

Independent review completed by a fresh reviewer. Six material findings were fixed: malformed schema recovery, recursive close, pre-handle monitor selection, stale groups after collection, narrow-display grid overflow, and offscreen library recovery. Initial attachment synchronization and push-back behavior were also corrected. Native target-follow/minimize/restore/close and topmost pin/push-back tests pass. Real secondary-monitor hardware was unavailable for automated validation.

Packaging change: disabled single-file compression after measuring excessive resident memory. Uncompressed memory mapping and lazy library/toolbar creation substantially reduce RAM. New-note from a dismissed workspace opens only the new note, verified in component tests.

Final verification: solution build 0 warnings / 0 errors; 16 core + 12 native component + 1 offline-browser Mermaid checks pass. The offline renderer test exercises actual pie and flowchart SVG generation and checks unsafe source escaping.
No deferred code-review findings. Remaining test limits: physical global key presses and a real multi-monitor configuration.

## Revision 1.1

User requested six fixes: less saturated/lighter notes with responsive text sizing; pin minimize/restore; singleton island collapse; explicit group note selection; options menu icons/dark gutter; Data folder errors.

Core regression suite expanded to 22 checks. Group selections retain individual note IDs across collection changes, including hidden and nested notes. Legacy entity groups remain compatible. Single-member island normalization preserves the remaining note's position, pin, visibility, and legacy group reference. Island creation now requires two selected notes.

Native component suite expanded to 23 checks. A separate process exercises real Windows minimize/restore events, and a stale asynchronous foreground event reproduced the pin failure before the fix. Synchronization now snapshots actual foreground state, uses a non-starving event timer and finite restore retries. Actual focus runs passed but were intermittent under Windows focus restrictions. The fixture now controls only the foreground snapshot dependency while still receiving real external-process minimize/restore events, avoiding focus theft or dependence on the user's active application. Production uses the native foreground API.

The review found two group transition defects: moving into a previously excluded container and leaving a filtered group through search. Both were reproduced, fixed, and covered. Explicitly hidden group notes also remain hidden until reopened or Show All.

The Data folder screenshot had an additional confirmed cause: MSIX AppData redirection. A native file-handle probe reproduced the logical/physical path mismatch. Shell launches now resolve the actual storage path for both the data directory and Mermaid HTML.

Visual QA inspected actual rendered small/large cards, the full options menu, and the group picker. Note typography and controls scale with card dimensions; existing user geometry is not forcibly resized.

Additional user steering: global saturation / brightness sliders and neutral grey Dark / Light main interface. AppearanceSettings persist in the existing JSON schema with backward-compatible defaults. Linear sRGB adjustment preserves luminance relationships, with saturation 0–200% and brightness 50–120%. Shared live palette brushes update open windows without rerendering cards or interrupting editing. Main chrome, input fields, sliders, menus, group picker and island footers use neutral semantic colors. Reset colors retains selected mode. Appearance review found selected note text could become white on a pale selection; this was reproduced, fixed with an explicit note selection text brush, and verified across both modes and brightness endpoints.

Latest checks: 24 core + 25 native component + 1 offline browser Mermaid = 50 passing checks. Native appearance checks verify live slider effects, persisted settings, neutral light-mode panels, editor/caret preservation, and selected-text contrast. Real Windows minimize/restore events use a controlled foreground provider in the fixture for reliable isolation from OS focus locks.

Final 1.1 packaged sample: 74.9 MiB tray working set / 17.8 MiB private bytes; 156.8 MiB workspace working set / 74.1 MiB private bytes / 55.9 MiB private working set; observed peak 178.0 MiB. Static Segoe UI and shared live brushes avoid extra font and brush allocations. Release build 0 warnings / 0 errors.
# Version 1.2 interaction fixes

Completed visible-only collection, generous checkbox/resize input areas, taskbar-window filtering, minimized target selection, and pinned-window stacking. All new user-reported regressions were reproduced before implementation. Independent review found two further issues (viewport clipping and explicit APPWINDOW/no-activate style), both reproduced and fixed. The external z-order fixture passed through the existing real location-change hook, so no new reorder hook was added. Full verification: 24 core + 34 desktop + 1 browser checks passed; Release build clean. Packaged sample: 75.0 MiB tray, 181.3 MiB open/observed peak. See docs/verification-1.2.md. Publishing is explicitly authorized by the user's request to push to TallMilk/Stickynets.

