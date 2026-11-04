# Native interaction fixes implementation plan

> **For agentic workers:** Use superpowers:executing-plans inline. Steps use checkbox syntax for tracking.

**Goal:** Fix note collection, input targets, taskbar window selection, and attachment stacking, then push the app to the requested repository.

**Architecture:** Keep native WPF rendering and event-driven Win32 attachments. Add narrow native visibility/taskbar helpers and regression tests using isolated windows and temporary workspaces.

**Tech Stack:** C#/.NET 10, WPF, Win32, console test runners.

**Spec:** docs/interaction-fixes.md

## Global constraints

- Preserve saved notes and existing appearance preferences.
- Keep groups able to select hidden notes.
- No resident browser, polling loop, or new production dependency.
- Push source to https://github.com/TallMilk/Stickynets after verification; do not overwrite remote history.

## Review focus

- A pinned source dropped over a covered normal note must not form an island.
- Transparent margins of note windows must not become invisible collection targets.
- Empty checkboxes and resize grip padding must receive input at small note sizes.
- Minimized taskbar windows remain selectable, while utility and cloaked windows do not.
- Restore, Show All, and already-topmost targets must leave attached notes above their target.

### Task 1: Input areas

Files: Theme.cs, SurfaceWindow.cs, DesktopTests/InteractionTests.cs.

- [x] Add failing visual hit-test checks for the unchecked box interior and grip padding.
- [x] Run desktop checks and observe failures.
- [x] Add transparent template backgrounds and enlarge resize thumb without enlarging its icon.
- [x] Run desktop checks and commit.

### Task 2: Visible collection

Files: Native.cs, Controller.cs, NoteCard.cs, GroupPickerWindow.cs, DesktopTests/InteractionTests.cs.

- [x] Add a covered-target regression using actual HWND stacking and isolated notes.
- [x] Observe it fail; implement frontmost-point collection and visible-only explicit island choices, rechecking before collecting.
- [x] Preserve all-notes group choices and explicit existing-island moves.
- [x] Run desktop checks and commit.

### Task 3: Taskbar targets and attachment stacking

Files: Native.cs, Dialogs.cs, Controller.cs, DesktopTests/AttachmentRestoreTests.cs, DesktopTests/InteractionTests.cs.

- [x] Add failing utility/owned-window exclusion checks and pinned Show All/z-order regressions.
- [x] Filter picker candidates using visible, noncloaked taskbar styles; retain a broader attachment resolver.
- [x] Restore selected minimized targets, synchronize current foreground correctly, and explicitly raise attached surfaces without activation.
- [x] Run complete core, desktop, and offline Mermaid suites and commit.

### Task 4: Publish

- [ ] Get an independent read-only code review and address material findings.
- [ ] Update documentation/version, publish portable executable, refresh source archive.
- [ ] Push main to the requested empty repository; verify remote commit.
- [ ] Preserve local user data when replacing the running executable.

