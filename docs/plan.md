# Stickynets Implementation Plan

> **For agentic workers:** Execute inline with the executing-plans workflow. Track verified steps here.

**Goal:** Deliver a usable native Windows notes app matching the reference and requested desktop interactions.

**Architecture:** A dependency-free core holds state, persistence, organization, Markdown editing operations, diagram parsing, and grid math. WPF renders independent note/island windows and the library. Win32 hooks implement chords and application attachment.

**Tech Stack:** .NET 10, WPF, Win32, System.Text.Json; no resident web engine.

**Spec:** design.md

## Global Constraints

- Windows desktop; aim for under 200 MB RAM, measure working set and private bytes.
- Chords Shift+Tab+O/V/N must work outside the app.
- Grouping references entities and must never merge islands.
- Save user content atomically; preserve Markdown and Mermaid source.
- Produce self-contained executable, complete source, and concise user guide in outputs.

## Review Focus

- Corrupt primary data must recover from the backup without silently replacing user content.
- Duplication must assign new IDs and preserve island membership independently.
- Tab key rollover must not fire a shortcut more than once or disrupt normal Tab behavior.
- Application attachment must recover from closed/minimized windows and not steal focus.
- Grid layout must stay on usable screen space under DPI scaling and large collections.

### Task 1: Core model and organization

Files: Stickynets.Core/{Models,Workspace,Store,MarkdownEditing,Diagram,Layout}.cs and Stickynets.Tests/Program.cs.
Interfaces: Workspace manages AppState; Store.Load/Save; Diagram.Parse; Layout.Grid; MarkdownEditing.ContinueLine/ToggleTask.

- [x] Write and run failing behavior tests for independent copy, grouping, save/recovery, diagram branches and sequence messages, task editing, and clamped layout.
- [x] Implement core and run tests to green.

### Task 2: Native desktop UI

Files: Stickynets.App/{App,Theme,NoteCard,SurfaceWindow,LibraryWindow,ToolbarWindow,Dialogs,MarkdownView,DiagramView}.cs.
Interfaces: Controller consumes Workspace and coordinates all windows; NoteCard writes model changes via Controller.Changed().

- [x] Build reference styling and note editor with shortcuts, checklist interactions, color and copy menus.
- [x] Implement layered islands, expanded grids, drag collection, library search, group navigation and trash.
- [x] Verify build and inspect actual running UI. Desktop inspection succeeded for library and note styling; subsequent input checks were stopped by the computer-use provider's browser-URL enforcement. Native component tests cover the interactions without desktop input.

### Task 3: Desktop lifecycle and delivery

Files: Stickynets.App/{Native,Hotkeys,Controller}.cs, README.md, scripts/publish.ps1.
Interfaces: Hotkeys dispatches Command; Native supplies window inventory and foreground/position events.

- [x] Implement tray lifetime, exact global chords, pin modes, window attachment, atomic debounced saving and single instance.
- [x] Test shortcut state machine, persistence recovery, native pinning lifecycle, bounded layout, color groups, single-instance wake, and resident memory. Physical keyboard and multi-monitor checks remain manual verification limits.
- [x] Publish self-contained app; package source and guide; record verification evidence.
