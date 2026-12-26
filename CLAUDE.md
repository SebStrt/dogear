# Dogear

A Windows app: pull the bottom right corner of the screen like a page and small tools are underneath. C# and WPF on .NET 10. What it does is in [README.md](README.md).

Read the notes for the area you work on before you start:

| Area | Files | Notes |
|---|---|---|
| App | `*.cs`, `Pages/`, `Services/`, `tools/`, `curl.hlsl` | [docs/app.md](docs/app.md) |
| Website | `promo/website/` | [docs/website.md](docs/website.md) |
| Videos, promotion, anything private | `promo/` | `private/promo.md`, `private/notes.md` (only on the owner's PC) |

## Decisions
- Dogear goes fully public on GitHub, with its code. The licence is MIT, the repository is https://github.com/SebStrt/dogear. The website is https://sebstrt.github.io/dogear/.
- The download is one small zip that needs Microsoft's .NET 10 Desktop Runtime; no version with .NET included (26 December 2026).
- Convert stays an optional extra: never build it in or bundle it.
- The app stays offline, except for the Notion link the user sets up.

## Rules
- Ask before anything that covers the screen, moves the mouse, or closes or replaces the running Dogear.
- Never delete or change `%LOCALAPPDATA%\Dogear`: it holds real notes. Tests use `DOGEAR_DATA` with a scratch folder.
- Start the real app only with `explorer.exe "<project folder>\app\Dogear.exe"`.
- Publishing, uploading or posting anything needs a clear yes for that step.
- Nothing private goes into git: no user names in paths, private links, recordings, or pictures of the owner's screen. Private things go in `private/`, which git ignores.
- No `.cs` files in `promo` or `docs`: they would be compiled into the app.

## Working in several chats
One chat is the orchestrator. The owner tells it what they want; it plans, hands out work and reports back.

If you are the orchestrator:
- Settle questions, small edits to the notes and quick checks yourself. Give real work to another chat.
- Follow-up on something a chat just did: continue that chat. A new, separate task: start a new one. When unsure, start a new one.
- Only one chat at a time changes the app's code, and one the website's. Different areas can run side by side.
- A brief says what to do, which files, what done looks like, and what must not be touched. Let the chat read these notes instead of retelling them.
- Before you report something as done, check it: read the diff and the test results. Say what wasn't tested.
- Archive finished chats only after the owner agrees.

If you were given a task:
- Do that task only. Report anything else you notice instead of fixing it.
- Check `git status` first. Changes you didn't make belong to someone else: leave them alone and say so.
- Finish by updating the notes if something in them changed, committing only your own files with a short message, and reporting what changed, what you tested and what you didn't.
- Never push. Pushing to `main` puts changes in `promo/website/site` online within minutes, so only the orchestrator does it, with the owner's OK.
