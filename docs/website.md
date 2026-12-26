# The website

A pretend Windows desktop with Dogear installed, in `promo/website/site/`. Built 26 December 2026. It is online at https://sebstrt.github.io/dogear/: `.github/workflows/website.yml` publishes it whenever a push to `main` changes that folder.

## What was decided
- The site is itself a demo: visitors pull the corner, pick colours and drag files. An earlier hand-drawn page was too cartoony.
- Text is plain and factual, in British spelling: no slogans, no cute asides.
- Handwriting only inside Dogear's own page and notes: Ink Free where it exists, Architects Daughter everywhere else. Its licence `site/fonts/OFL.txt` must stay next to the font.
- "Get Dogear" links to the latest release on GitHub.
- Sketch bigger changes first, then build after a clear go.

## How it is made
- Plain HTML, CSS and scripts, no build step. It must keep working when `index.html` is opened from disk, so no modules and no requests; pictures are data URLs in `js/pictures.js`, made by `promo/website/tools/make-pictures.js`.
- Scripts load in this order: icons, pictures, draw, desk, corner, notes, music, screen, calc, pages, readme, start.
- `js/readme.js` holds the feature list and the "Show me" demos. A new app feature needs an entry there and usually a page in `js/pages.js`.
- Lines on the paper are 26 px apart; keep heights a multiple of 26.
- Preview: the "website" entry in `.claude/launch.json`, port 8417.

## Testing
- Tests must never overwrite the real clipboard: replace `navigator.clipboard.writeText` and `write` after every page load, and don't send a real Ctrl+C.
- Look at 1440×900, 1024×768 and a phone (375×812), and run the "Show me" demos.
- To see it without Ink Free, test a copy with the name "Ink Free" replaced in `style.css` and `js/start.js`.
- Not tested yet: a real phone, Firefox, Safari, dropping in pictures from the PC, how the music sounds.

## Stand-ins
Bluetooth devices, the Notion page, screen share, muting the microphone, "Start with Windows" and Word to PDF only pretend. Copy text knows the words in advance. The volumes only change the page's own tunes. Don't claim more than that.

## Claims to avoid
- "Works on every PC": it has only run on one Windows 11 PC. Windows 10 (2004) and later should work but is untested.
- "Converts files" without saying that it needs the separate Convert app.
- "Download and run": it isn't signed, has no installer and needs the .NET 10 Desktop Runtime.
- Always credit [Veylit](https://github.com/code-savan/veylit) for the idea; Dogear is written from scratch.
