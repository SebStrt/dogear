Dogear {version}

Pull the bottom right corner of the screen like a page. Underneath are small
tools: clipboard history, sticky notes, a shelf for files, undo, sound,
a calculator and more.


What it needs
- Windows 11, 64-bit (x64). It has not been tested on Windows 10.
- Microsoft's .NET 10 Desktop Runtime (x64), free from
  https://dotnet.microsoft.com/download/dotnet/10.0
  (choose "Desktop Runtime", not just "Runtime"). If it is missing, Windows
  shows a message with a download link instead of starting Dogear.


Starting it
1. Unpack the whole zip into a folder where it can stay.
2. Open Dogear.exe.
3. Pull the bottom right corner of the screen. With several monitors it is the
   one furthest to the right. The Dogear icon next to the clock opens it too.

To start it together with Windows, tick "Start with Windows" in the settings
(right-click the icon next to the clock, then Settings).

Windows will probably warn you the first time ("Windows protected your PC"),
because Dogear is not signed with a certificate. If you trust the place you got
it from, choose "More info", then "Run anyway".


Your data
Everything is kept on this PC, in %LOCALAPPDATA%\Dogear (paste that into the
address bar of File Explorer). Clipboard history, notes, pinned pictures and
sums are encrypted for your Windows user. Text and pictures you drop on the
shelf are saved there as ordinary files.
Nothing is sent anywhere, unless you link Notion yourself in the settings. Then
the text, colour and pictures of your sticky notes go to one page there.


Converting files (optional)
Dogear does not convert files itself. If you install the separate app Convert,
buttons for it appear on the shelf. Everything else works without it.
https://github.com/newtonstudios/convert


Updating
Quit Dogear (right-click the icon next to the clock, then Quit Dogear) and
replace its files with the new ones. Your data stays.


Removing it completely
1. In Dogear's settings, untick "Start with Windows".
2. Quit Dogear (right-click the icon next to the clock, then Quit Dogear).
3. Delete the folder with Dogear.exe.
4. Delete the folder %LOCALAPPDATA%\Dogear. This deletes your notes for good.
5. If nothing else needs it, uninstall the .NET Desktop Runtime in Windows'
   settings under Apps.
If you linked Notion, the page and the connection stay there until you delete
them in Notion.
If you skipped step 1, this command removes the leftover start-up entry:
reg delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Dogear /f


Licence
Dogear is free and open source under the MIT licence (LICENSE.txt). The two
Microsoft files in this folder have their own terms (THIRD-PARTY.txt).
Code, new versions and problems: https://github.com/SebStrt/dogear


Credit
The idea comes from Veylit for macOS: https://github.com/code-savan/veylit
Dogear was written from scratch for Windows and is not connected to it.
