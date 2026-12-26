# Dogear

Peel the bottom right corner of your rightmost monitor. Inspired by [Veylit](https://github.com/code-savan/veylit) for macOS; written from scratch for Windows.

**[Try it in your browser](https://sebstrt.github.io/dogear/)**, on a pretend desktop.

## Download
Get `Dogear-1.0.0.zip` from the [latest release](https://github.com/SebStrt/dogear/releases/latest), unpack it into a folder where it can stay and open `Dogear.exe`.

- It needs Microsoft's [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64). If that is missing, Windows shows a message with a link.
- Dogear isn't signed, so Windows will probably warn you the first time. If you trust this page, choose **More info**, then **Run anyway**.
- So far it has only run on one Windows 11 PC. Windows 10 (version 2004 and later) is untested.

## What it does
| Do this | Get this |
|---|---|
| Pull the corner and let go | The page folds down into a square with your tools |
| Keep pulling until it gives way | A sticky note tears off |
| Drag a file into the corner | It goes on the shelf |
| Drag a note into the corner | It is filed under Notes |
| Press the arrows next to a file on the shelf | It is turned into another format. Optional: needs the Convert app, see [below](#converting-files-optional) |
| Pull a note's left edge inwards | It folds into a paper plane; let go while moving to throw it across the screens |
| Pull a note's bottom left corner inwards | It crumples into a ball that drops, rolls and can be thrown |
| Pull a note's top edge down | It folds into a paper boat that sails behind the edge of your taskbar, turns round at the end and drops anchor after a few minutes |
| Let a plane, ball or boat come down on an open window | It lands on the window's top edge (a boat sails along it), rides along when you move the window and falls when you close it |
| Double-click a plane, ball or boat | It unfolds into the note again. Right-click clears it away |
| Click the pencil on a note | Draw on it: four colours, or the rainbow ring for a colour wheel and the colours you picked lately; eraser (or right mouse button), `Ctrl+Z` takes back, Shift draws straight, Esc ends |
| Click the colour button on a note | Next paper colour; one of them is white. “White paper for new notes” is in the settings |
| Drop a note on another one | They are clipped together. Flick through with the mouse wheel or the arrows; pull the clip off to separate them |
| Drag the red tack next to a picture (clipboard or shelf) onto the desktop | The picture is pinned there, always on top. Drag it to move it, turn the wheel to resize it, click the tack to drop it (Undo brings it back) |
| Pin a piece of the screen (`Ctrl+Alt+P`) | Drag a box; that part stays on the screen under a tack |
| Open the calculator tab | Everything the standard Windows calculator does, plus “more keys” for roots, powers, sine and so on. The keyboard works, `Ctrl+C` and `Ctrl+V` too |
| Copy text from the screen (`Ctrl+Alt+T`) | Drag a box around text in a picture, video or locked PDF; it is read on this PC and copied |
| Pick a colour (`Ctrl+Alt+C`) | A magnifier follows the pointer; click copies the colour, arrow keys move one pixel, Esc cancels |
| Push the folded tip back, press Esc, or click elsewhere | It closes (the paperclip keeps it open) |
| Just click the corner | The click goes to the taskbar as usual |

Planes, balls and boats can be switched off in the settings.

Shortcuts: `Ctrl+Alt+Space` open (or `Ctrl+Alt+D` if another app already uses that), `Ctrl+Alt+V` clipboard, `Ctrl+Alt+Z` undo, `Ctrl+Alt+N` new note, `Ctrl+Alt+C` pick a colour, `Ctrl+Alt+T` copy text from the screen, `Ctrl+Alt+P` pin a piece of the screen.

Your data stays in `%LOCALAPPDATA%\Dogear`. Clipboard history, notes, pinned pictures and sums are encrypted for your Windows user. Nothing is sent anywhere, unless you link Notion: then the text, colour and pictures of your sticky notes (nothing else, not even drawings) go to one page there.

## Converting files (optional)
Dogear doesn't convert files itself. For that it needs [Convert](https://github.com/newtonstudios/convert), a separate app: [download the latest version](https://github.com/newtonstudios/convert/releases/latest) and install it. The arrows then appear next to the files on the shelf the next time you open it. Without Convert everything else works as usual.

- For audio and video, Convert itself needs [ffmpeg](https://ffmpeg.org).
- Word, ODT and RTF files become PDFs with your own Microsoft Word, if you have it. Convert has to be installed for this too.

## Sticky notes in Notion
All notes appear as coloured cards in a four-column grid on one Notion page, and changes travel both ways (here to Notion after about 3 seconds, back within about 30).

1. In Dogear's settings press **get one**. In Notion choose **New connection**, name it Dogear, pick **API token**.
2. On its **Content access** tab, allow only the page called **Sticky notes**.
3. Copy the token from the **Configuration** tab, paste it into Dogear's settings, press **link**.

| In Notion | In Dogear |
|---|---|
| Edit a card or change its colour | The note changes |
| Add a callout to a column | A new note, filed under Notes |
| Delete a card | Nothing: the note stays, and returns to the page when you edit it |
| Same note edited on both sides | Both versions are kept |

Build: `dotnet publish -c Release -o app`.

## Licence
[MIT](LICENSE). The download also holds two files by Microsoft with their own terms, see [THIRD-PARTY.txt](THIRD-PARTY.txt). The website uses the font Architects Daughter under the [SIL Open Font License](promo/website/site/fonts/OFL.txt).
