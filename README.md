# Stickynets

A native Windows 10/11 notes utility with floating pastel cards, stacked islands, a dark library, and a quick toolbar. C#/.NET 10 WPF, with no resident browser or server.

## Run the app

Download the portable Windows x64 app from [Releases](https://github.com/TallMilk/Stickynets/releases/latest), extract the ZIP, and open `Stickynets.exe`. When upgrading, exit the previous version from its tray menu first. Notes and appearance preferences remain in the existing data folder.

Open `Stickynets.exe`. The portable x64 build includes its runtime; installation and administrator access are not required. Move it to a permanent folder before enabling **Start quietly with Windows** in Settings. That setting is off by default.

Notes save locally in `%LOCALAPPDATA%\Stickynets\workspace.json`. A previous-good save is retained as `workspace.json.bak`. Corrupt primary files are preserved before backup recovery. Copy this folder to back up your notes. Close the app before manually restoring a backup.

The initial workspace contains editable sample notes matching the visual reference. All sample contents are examples.

## Global shortcuts

Hold **Shift** and **Tab**, then press the letter. Release the chord before repeating it.

| Shortcut | Action |
|---|---|
| Shift + Tab + O | Open / dismiss workspace |
| Shift + Tab + V | Show every note and island |
| Shift + Tab + N | Create and immediately edit a note |
| Shift + Tab + C | Close all windows to the tray |
| Shift + Tab + B | Push notes behind other windows |
| Shift + Tab + G | Choose notes for a named group; optionally split by color |
| Shift + Tab + A | Arrange visible notes / islands in a grid |

The tray listener remains running after closing the workspace. Right-click the yellow tray icon to open notes, create a note, or **Exit Stickynets**. Double-click it to show all notes. The shortcuts operate in your desktop session; Windows secure screens are outside the app's scope.

## Notes and islands

- Double-click a note to edit. **Ctrl+E** also toggles editing. **Ctrl+Enter** or **Escape** finishes editing. Changes save as you type.
- Notes use muted colors and lighter typography. New notes start at 280 × 220 logical pixels. Text, checkboxes, padding, and controls scale with the card as it is resized; existing saved sizes and positions are retained.
- Settings → **Appearance** offers **Dark / Light** modes for the neutral grey interface, **Saturation** (0–200%) and **Brightness** (50–120%). Sliders preview live and save automatically, without ending note editing. **Reset colors** restores both sliders to 100% while retaining your chosen mode. Appearance adjustments do not change note color labels or group membership.
- Edit titles directly. Use `#` headings, `**bold**`, `*italic*`, `inline code`, bullets, numbered lists, `- [ ]` tasks, fenced code, quotes, links, and tables. **Ctrl+B / Ctrl+I** wrap selected text while editing. Enter continues list items; an empty item ends the list. Tab indents with two spaces.
- Click anywhere inside a rendered task box or its padding to check it. Drag a title to move a note; the lower-right grip has a generous 32 × 32 resize area.
- Drag a note's title onto an exposed note or island to collect it. A pinned note cannot collect another note hidden behind an application. Transparent margins are excluded from the drop area. The note's menu also has **Move to island** for deliberate moves to an existing island. The library's island plus button opens a picker of currently visible notes; show or expand at least two notes first. Group selection continues to include every saved note.
- An island presents a stack. Its lower bar switches between notes, expands into a grid, renames, duplicates, changes group color, or releases all notes. A note can detach without deleting its contents.
- When removing or moving members leaves one note, the island automatically becomes a single note. The remaining note inherits the island's position, pin, and applicable group membership. Existing single-note islands are converted on opening this version.
- Hover a note to reveal its edit, pin, and options buttons. Notes have five colors. An island has its own collection color; its members retain their colors.
- **Copy text** copies Markdown. **Copy note / Copy island** preserves structure for **Paste note / island** in the toolbar menu. Pasting creates new IDs and independent copies. **Duplicate** works without the clipboard. **Copy as image** copies the rendered card.
- **Ctrl+F** searches titles and note text. The library also finds island names and color groups. Trash items can be restored by clicking them.

## Pinning and color groups

The pin button offers **Normal window**, **Always on top**, or **Keep with a specific window**. The picker lists open taskbar application windows, including minimized windows, and excludes background utilities, tool windows, and cloaked duplicate windows. Choosing a minimized window restores it. Attached notes and islands stay above their selected window, follow its position, appear when it is active, and hide when it is minimized or another application is active. They can still be edited. A closed target leaves the note saved; Show All brings it back so you can select another target. Restarted target windows reconnect when both the process name and exact window title match.

**Show All** temporarily makes every surface visible, including attached notes. Switching to another application resumes attachment rules. **Push all to back** also suspends topmost pinning until you bring notes forward again or change pin mode. Closing all dismisses the interface and preserves the quick-open listener.

**Shift + Tab + G** opens a searchable picker containing every saved note, including hidden notes and island members. Choose a name and check only the notes to include. Selections are retained when searching. **Create a separate group for each color** optionally splits the chosen notes by their own colors. No notes are selected automatically.

Click a group to show its selected notes. Island members are shown in their existing containers with only selected cards visible; no notes are detached or merged. Right-click a group and choose **Choose notes…** to add or remove members, or use the same button in an open group. Removing a group keeps its notes. Show All restores the full workspace. Groups from the previous version remain compatible.

The options menus use a dark theme with action icons. **Data folder** creates the folder if needed and opens the physical storage path; Windows may redirect storage when the app was launched by a packaged host. Offline Mermaid previews use that physical-path resolution as well.

## Mermaid

Write diagrams inside a fenced `mermaid` block. Native note previews handle basic flowcharts (`flowchart` / `graph`), sequence diagrams, and state diagrams. Nodes, branches, labels, and messages render without a web engine.

For the full Mermaid language, including pie, Gantt, class, ER, and other diagram families, choose **Complete Mermaid preview (browser)** in the note menu. This uses the official bundled Mermaid 12.3.0 renderer in a local HTML file. It works offline and does not upload note contents. Browser memory is additional to the native app. The browser's Print command can save diagrams as PDF. Native preview clearly identifies unsupported syntax instead of silently displaying an incorrect diagram.

## Resource target and limits

The app uses one native process and no periodic background polling. Geometry and content saves are debounced; window attachment is driven by Windows events. Dismissed surfaces are released and recreated when opened. The resource target is below 200 MB for everyday work; memory depends on note count, rendered text, Windows DPI, automation providers, and diagrams. It is not a hard cap on unbounded note collections. Large grids use bounded overlapping slots when the screen is full.

This implementation targets Windows x64. No sync service, account, Linux build, or cross-device storage is included. Markdown is rendered as text, with supported formatting; arbitrary embedded HTML is not executed.

## Build and verify

Requires Windows and the .NET 10 SDK.

```powershell
dotnet run --project Stickynets.App -c Release
dotnet run --project Stickynets.Tests -c Release
dotnet run --project Stickynets.DesktopTests -c Release -- ./checks
./scripts/publish.ps1
```

For the optional complete Mermaid browser check, install Playwright (`npm install --no-save playwright`) and use an installed Microsoft Edge browser:

```powershell
node scripts/test-mermaid.cjs checks/mermaid-test.html
```

The desktop component tests use a temporary workspace and no global hotkey listener. For an isolated interactive workspace use `Stickynets.exe --data-dir C:\path\to\test-data`. `--background` starts quietly. `--inspect` exposes surfaces individually in the taskbar for test tooling; normal operation keeps individual notes out of the taskbar.

Third-party notice: the bundled Mermaid renderer is MIT-licensed; its distribution preserves the included dependency notices. See `Stickynets.App/Assets/Mermaid-LICENSE.txt` and the notices in the renderer bundle.
