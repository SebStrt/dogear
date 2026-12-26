# The app

How Dogear is built, tested and released. General rules are in [CLAUDE.md](../CLAUDE.md).

Written 25 December 2026, updated on the 26th. The user is happy with it. Latest additions: sticky notes in Notion, file conversion on the shelf, colour picker, copying text from the screen, folding notes into planes, balls and boats, drawing on notes, stacks held by a paper clip, pictures and screen pieces pinned with a tack, calculator.

**Project folder:** the folder this repository is in. The running app lives in its `app` subfolder, which is not in git.

Files in `promo` must not end in `.cs`, or they are compiled into the app.

## What it is
A Windows take on the macOS notch app [Veylit](https://github.com/code-savan/veylit), written from scratch. You peel the bottom right corner of the rightmost monitor and tools appear underneath. See [README.md](../README.md) for the gestures and shortcuts.

## What the user decided
- The corner **stays open** after letting go. It closes on an outside click, Esc or pushing it back; the paperclip keeps it open.
- After the diagonal peel, the fold **creases into a square** (flap + hole = two right triangles).
- **Dark lined paper, hand-drawn icons**, handwriting font.
- It stays **active over fullscreen apps**; games never run on that monitor.
- Tearing strength is **"just right"** as it is: pull 820 px (430 free + 390 resisting) for at least 0.28 s, or 290 px past the tip when already open. Don't change `_resist`, `_tearPull` or the 0.28 in `CornerWindow.cs` without being asked.
- Notion: **no page per note**, but one page with a grid of all notes.
- All extra ideas were wanted and are in: file drop, sticking notes back, focus curl, hints, now playing, privacy, quick switches.

## The PC
- Windows 11, .NET SDK 10, no NuGet source configured. The project targets `net10.0-windows10.0.19041.0` because that SDK package is already cached. Raising the target breaks the build.
- Main monitor 2560×1440 at 125%, Dogear's monitor 1920×1080 at 100%, on the right, with a taskbar in that corner. Always think about both scalings.
- Another app owns `Ctrl+Alt+Space`, so Dogear falls back to `Ctrl+Alt+D`.

## Where things are
| File | What |
|---|---|
| `CornerWindow.cs`, `curl.hlsl`, `CurlEffect.cs` | The peel: gestures, springs, crease, healing, pixel shader |
| `MouseHook.cs` | Global mouse hook on its own thread; must stay fast |
| `Notes.cs` | Sticky notes: tearing, unfolding, swinging, filing |
| `Folding.cs` | Notes folded into planes or crumpled into balls: drawing (`Origami`), movement (`Body`, no windows), the thrown thing (`Toy`), the pulling (`NoteWindow`) |
| `Sheets.cs` | Drawing on notes (`Doodle`) and stacks (`NotesService.Clip`, `Flip`, `Apart`…) |
| `Services/Tacks.cs` | Pictures and screen pieces pinned to the desktop, and the tack in the lists (`TackHandle`) |
| `Pages/Calculator.cs` | Calculator: numbers (`Num`), logic without drawing (`Calc`), page |
| `Wheel.cs` | Colour wheel, the pop-up with recent colours, the rainbow pencil |
| `Sketch.cs` | Paper texture, icons, hand-drawn buttons, sliders, rows |
| `Pages/Pages.cs` | All tool pages |
| `Services/` | Clipboard, shelf, undo, audio, media, Bluetooth, focus |
| `Services/Notion.cs` | Two-way link between the notes and callouts in columns on one Notion page |
| `Services/Converter.cs` | Converts shelf files with the separately installed Convert app; `Look()` checks whether it is there |
| `Services/Word.cs` | Word, ODT and RTF to PDF with the installed Word |
| `Services/Reader.cs` | Copies text from the screen: dimmed sheets, box, Windows text recognition |
| `Services/Dropper.cs` | Colour picker: sheets, magnifier, recent colours, paint blots |
| `App.cs`, `Store.cs`, `Native.cs` | Start-up, tray, shortcuts; encrypted storage; Win32 calls |
| `Demo.cs`, `DemoMore.cs`, `tools/` | Self-tests; `release.ps1` makes the download |

User data and `log.txt` are in `%LOCALAPPDATA%\Dogear`. The `.dat` files are encrypted (DPAPI). Don't delete them: they hold the user's real notes.

## Build, test, release
```bash
tools/test.sh <empty scratch folder>      # Git Bash; builds and runs all self-tests, about 90 s
app/Dogear.exe --quit                     # closes the running Dogear properly (it saves first)
dotnet publish -c Release -o app          # only after it has quit, or its files are locked
```
Start the real app only like this:
```powershell
explorer.exe "<project folder>\app\Dogear.exe"
```
- **Never use `Start-Process` from a terminal tab:** Dogear dies when that tab closes. This happened once.
- `tools/real-mouse-test.ps1 <scratch folder> <Dogear.exe>` moves the real cursor for about 10 s. Warn the user first.
- The self-test covers the right monitor for about 25 s. Tell the user before running it.
- Dogear hides from screenshots by default. For test pictures, set `DOGEAR_VISIBLE=1` and point `DOGEAR_DATA` at a scratch folder.
- `Dogear.exe --demo <folder> notion` tests the Notion link against a pretend Notion (`tools/FakeNotion.cs`). Nothing leaves the PC and nothing shows on screen.
- `--demo <folder> shelf` tests the Shelf page without Convert, with it, and while it comes and goes. It works on a copy of Convert in the scratch folder and shows nothing on screen. To run Dogear itself without Convert, set `DOGEAR_CONVERT` to a path that doesn't exist; never move the real one.
- `--demo <folder> convert`, `word`, `colours` and `text` test those features. Never run `colours` or `text` at the same time as `screen`, which covers what they look at.
- `--demo <folder> drag` drags a text box with the real mouse on each monitor. Warn the user first, and run it alone. It is not part of `tools/test.sh`. Move with `Demo.Glide`, never `SetCursorPos`: after a jump the next click gets swallowed on this PC (probably by LittleBigMouse).
- More self-test parts: `Dogear.exe --demo <folder> bt` (Bluetooth timing) and `dpi` (a note dragged to the main monitor).

### Making the download
```powershell
powershell -ExecutionPolicy Bypass -File tools\release.ps1
```
- Makes `dist\Dogear-<version>.zip` (6.3 MB) and a `.sha256` file next to it, in a few seconds. `dist` is not in git. Nothing is uploaded, and `app` and a running Dogear are left alone.
- It builds the last **commit** in a temporary folder and warns if there are uncommitted changes. The same commit gives the same zip again. Raise `<Version>` in `Dogear.csproj` first, or the old zip is overwritten.
- It stops without making anything if the Windows user name, the project path, or git's email is in a packed file (plain text or UTF-16), or if the build holds other files than the list at the top of the script. `PathMap` in `Dogear.csproj` keeps the path out of every Release build.
- The `README.txt` in the zip comes from `tools/release-README.txt`; `{version}` is filled in. Keep it in step with the app. `LICENSE` and `THIRD-PARTY.txt` (the two Microsoft files, which may be shipped unmodified) go in as well.
- The zip needs Microsoft's .NET 10 Desktop Runtime. That is the only version offered (the user's decision, 26 December 2026). One with .NET included would be about 71 MB (estimated) and can't be built here yet: it needs `Microsoft.NETCore.App.Runtime.win-x64` and `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.15 from nuget.org, 40 and 39 MB. Build it with `-p:DisableTransitiveFrameworkReferenceDownloads=true`, or it wants the ASP.NET one too (13 MB).
- **Trying the zip next to the running Dogear:** a second normal start only opens the corner of the first and ends, whatever `DOGEAR_DATA` says. `--quit` also reaches whichever Dogear is running. So a real start needs the user's Dogear closed (ask first). If "Start with Windows" is on, a copy started normally also points that entry at itself; starting the real app again puts it right. Claude's tools may then still see the wrong path in their own copy of the registry; `StdRegProv` (WMI) reads the real one.
- `--demo` runs do work side by side; `calc`, `shelf`, `notion` and `convert` show nothing on screen. `DOGEAR_EXE=<path>` makes `tools/test.sh` test another copy.
- To see what happens without .NET: set `DOTNET_ROOT` and `DOTNET_ROOT_X64` to an empty folder and `DOTNET_DISABLE_GUI_ERRORS=1`, and start `Dogear.exe --icon <file>`, which never gets as far as a second Dogear.

## Tested
- **By the user:** opening, clipboard and new note shortcuts; song display and buttons; switching sound output; connecting and disconnecting Bluetooth headphones.
- **By self-test:** all gestures, undo of files and apps, encryption, volumes, mute.
- **With real mouse input:** peel, close, click-through to the taskbar, file drop, tear, filing a note.
- **The download (26 December 2026):** unzipped into a folder with a space in its path and started normally with empty data: it runs, opens the corner, closes and starts again, and writes nothing next to its exe. The first-start hint ("Pull this corner") was checked in a renamed copy. Without .NET, Windows' message says to install the .NET Desktop Runtime and offers the download.

## Not tested
- The download on another PC, on Windows 10, or with the Windows warning about unsigned apps
- Turning Bluetooth on and off (this disconnects Bluetooth mice and keyboards)
- Pairing a new device
- Really muting the microphone (only "accepts the command" was checked)
- Pressing `Ctrl+Alt+Z` (undo itself works)
- "Start with Windows" across a restart. Let the user tick it in Dogear: registry changes made from Claude's own tools may not reach the real registry.

- Real clicks and keys in the colour picker (its sheets, reading and picking are self-tested on both monitors)
- Cards on the real Notion page: the link works and the grid was made there on 25 December 2026, but no note had been sent yet

## Good to know
- Stacks: every note keeps `Stack`, `Nr` and `Under`. Only the one that isn't `Under` has a window. `Tidy()` repairs odd combinations at start-up. A note that is thrown away leaves its stack; filing takes the whole stack along. Never open a note window while a frame is being drawn (`Unclip` waits with `BeginInvoke`).
- A boat in calm water runs on a 30 Hz timer instead of every frame (1–2 % of one core) and lies still after 150 s.
- The boat is slotted in right below the taskbar in the window order (`Toy.Under`, checked twice a second), so the taskbar hides its hull.
- White paper is note colour 6 (`NoteWindow.White`). Notion only knows 0 to 5 and shows it as grey. Ink on it goes through `Ink.On`; the four ready pencils change with the paper, own colours (`Doodle.Custom`) don't.
- Comments in the middle of these dense lines swallow the rest of the line. Use `/* */` there.
- Pinned pictures have their own encrypted copy in `tacks\`. Copies without a tack are removed at the next start.
- The calculator uses `decimal` as long as it can, so 0.1 + 0.2 is 0.3. Unlike Windows' standard mode, times and divide go before plus and minus.
- WPF's `GetFlattenedPathGeometry` skips figures that aren't marked as filled, so anything given to `Ink.Rough` must be.
- `--demo <folder> calc`, `tack`, `stack`, `boat` and `white` test the newer features; `hand` uses them with the real mouse for about 50 s (warn the user, run it alone, it skips itself while the PC is in use).
- Folding: a note counts as thrown away the moment it is fully folded (Undo has it), and the plane or ball is only a toy that is gone when Dogear quits. The physical mouse button decides when the hand lets go, not mouse capture, which Windows sometimes drops between windows. Anything in flight is caught by the mouse hook (`Toy.Grab`): a normal click is too late for a window that moves 1500 px/s and lands in the app behind it. Resting toys get normal clicks. The corner is a ramp, so nothing comes to rest under Dogear's own fold.
- `--demo <folder> paper` tests folding and thousands of simulated throws; `--demo <folder> throw` does it with the real mouse (warn the user, run it alone, it skips itself while the PC is in use).
- For where a click happened use `N.ClickPos()`. `GetCursorPos` is already further on in a quick drag, which cut off the first letter.
- Text recognition is `Windows.Media.Ocr`, offline. Only the English one is installed here; it read a German test sentence correctly. It reads a lone "OK" as "0K" at every size tried. If another of the user's languages is added in Windows, Dogear prefers it over English.
- Convert is installed in `%LOCALAPPDATA%\Programs\Convert` (github.com/newtonstudios/convert; the copy on this PC was installed by hand). Dogear uses `--cli --targets FILE` and `--cli FORMAT FILE`, which use default settings; "more…" opens Convert's window. LibreOffice isn't installed, so Word, ODT and RTF files go through the installed Microsoft Word instead, to PDF only (the user's choice). If LibreOffice appears, Convert takes over by itself.
- **Convert stays an optional extra** (the user's decision, 26 December 2026, because Dogear is going public): never build it in or bundle it. Without it there is no convert button on any file, Word files included, and the Shelf page shows one dim line (`ShelfPage.Offer`) that opens Convert's download page. `Converter.Look()` runs at start-up and each time the shelf opens. It compares the date and size of Convert.exe (0.04 ms) and only starts Convert, in the background, when those changed; if Convert doesn't answer properly it is tried three times. An open shelf doesn't notice a change until it is opened again.
- Text on empty pages (`Page.Empty`) starts exactly five ruled lines down. Keep its heights adding up to a multiple of 26.
- `Word.cs` starts a hidden Word of its own. Never quit it while `Documents.Count > 0`: Windows may have handed it a document the user opened. Both that and a Word that was already open were tested on 25 December 2026. `--demo <folder> word` covers the rest; close Word first.
- The colour picker's windows are excluded from screen capture, so it can read the pixels below them. It switches the mouse hook off meanwhile (`CornerWindow.Resting`) and gives up after two minutes.
- Notion: the token and the card list are in `notion.dat` (encrypted). `Linked.Mine`/`Theirs` hold what both sides looked like when they last agreed; a change is whatever differs from that. Rule: nothing that happens in Notion deletes a note on the PC.
- The page is “Sticky notes”, private: (link in `private/notes.md`). Dogear makes the four columns itself. Full width can't be set through Notion's API.
- Switching sound output and connecting Bluetooth audio use undocumented Windows features. Look there first if a Windows update breaks something.
- List paired Bluetooth devices only with Windows' own selectors (`PairedList` in `Blue.cs`). A hand-written query scans the room and hangs.
- `Snap()` briefly hides Dogear from screen capture, so it never photographs itself.
- Undo watches Desktop, Documents, Downloads and the Recycle Bin. It never overwrites a file.
- Battery levels only show for connected devices that report one.
