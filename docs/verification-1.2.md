# Stickynets 1.2 verification

Checked on Windows x64 on November 3, 2026 (Hawaii time).

- Release build: 0 warnings, 0 errors.
- Core behavior: 24 checks passed.
- Native WPF integration: 34 checks passed.
- Complete offline Mermaid: 1 browser check passed (pie and flowchart SVG, escaped input).
- Independent read-only review completed. Its viewport-clipping and no-activate/taskbar-style findings were each reproduced with a failing check and fixed.

The new regressions exercise empty checkbox interiors and padding, resize padding and drag changes, pinned-source collection over a covered HWND, visible-only island choices, fully clipped cards behind an expanded island footer, actual taskbar style combinations in a separate process, pinning to a minimized target, Show All above a topmost target, and external no-activate z-order changes. The latter passed through real WinEvents without manually synchronizing after the external reorder; the existing location event hook handled the change, so an additional reorder hook was unnecessary.

Minimize/restore and pin fixtures control the foreground snapshot to avoid Windows activation locks and unrelated user focus. They still operate real external HWNDs and receive actual WinEvents. Physical global key input and a real second monitor are not fully covered. Geometry conversions use each target window's own DPI.

Fresh packaged sample (nine notes, two islands, library and toolbar): tray working set 75.0 MiB; open working set 181.3 MiB; observed peak 181.3 MiB; open private bytes 98.5 MiB. This is a sample of that workload, not a guarantee for every note count or interaction. Complete Mermaid browser memory is additional. The package contains the runtime and uses no resident browser.

All tests used temporary sample workspaces. The existing user's workspace was not modified by this update process. The prior running version may remain open; exit it from the tray menu and open the new executable to load this version.

Rulings: deliberate moves to an existing island remain available; new island formation requires displayed notes. Groups continue to offer all saved notes. Native taskbar styles and cloaking are used rather than enumerating running processes. Source, documentation, third-party Mermaid license, and portable build are published; saved note data and test profiles are excluded.
