# Escape Reality

Escape Reality runs on Windows with .NET 10 Desktop Runtime, WebView2 and Ollama. The model must support tools. Desktop observation also needs vision. The model and its weights are separate from the app.

## Getting started

Extract the Release archive into a writable folder. Start Ollama, then open EscapeReality.Cs.exe. Choose a model and use Settings to set the workspace directory and step limit. For a small first test, set three steps and ask “List the workspace once and tell me how many entries you found.” Open a tool card to see arguments and output.

Place a UTF-8 goal.txt next to EscapeReality.Cs.exe to start its contents in Ask mode on every launch. ER_GOAL takes priority. Without either, the app opens with an empty composer. ER_MAX_STEPS sets the session ceiling between 1 and 200. ER_OLLAMA overrides the default http://127.0.0.1:11434 endpoint. Use a trusted local endpoint since it receives prompts, results and any requested screen images.

## Permissions and behavior

- Ask requires review of every PowerShell command, write and edit. Check the workspace and entire command before approving. Approved PowerShell runs with the Windows user's permissions and can access paths outside the workspace.
- Full Auto requires approval for writes, edits and PowerShell, including the self-check. Reads remain automatic. Its shell allowlist includes the PowerShell version query, Get-Location, Get-Date, Get-ChildItem with optional -Name, Get-Process, simple Write-Output text, dotnet --info, dotnet --version, git --version, node --version and python --version. Other commands stop the run. Use Ask for broader commands. The mode returns to Ask on restart.
- All tools asks for one run-specific grant. If accepted, it enables workspace reads and writes, desktop control, and unrestricted PowerShell, including destructive commands, without per-action prompts. The grant is bounded by the configured action, time, failure and replan limits and can be stopped with Ctrl+Alt+Esc. If declined, actions require individual review.
- Both modes permit file reads, name searches, and directory listings without per-action confirmation. Each desktop action requires approval, including in Full Auto. Desktop input can affect other apps and is not sandboxed. Supervise it. Press Stop or Ctrl + Alt + Esc to cancel. Cancellation does not undo completed actions.
- Desktop work starts with observe. Switch to the target window on the selected display within 60 seconds. Keep focus there for at least one second. Stop cancels the wait. A different foreground window, changed screenshot, expired frame or invalid coordinates blocks input. Full-screen changes such as an animated background or clock can trigger a stop. For the best results maximize the target on that display. If an action leaves the frame unchanged, repeating it on that frame is blocked.
- Tool calls count toward the step budget, including observe and done. An ordinary assistant answer also ends a run. PowerShell times out after 30 seconds by default, with a maximum of 120. Each output stream retains up to 8,000 characters. UTF-8 file reads return up to 16,000 characters. Writes replace the entire file. Use edit_file for unique exact replacements.
- Settings save when starting a task. The default workspace is %LOCALAPPDATA%\EscapeReality\workspace. The same parent folder holds config.json, threads and artifacts. These are local plaintext files and can contain commands, file contents, prompts and screenshots. The archive excludes this runtime data.
- New run clears the composer. Enter sends a goal and Shift+Enter inserts a line break. Follow-up goals continue the current conversation. The sidebar loads read-only runs from %LOCALAPPDATA%\EscapeReality\runs.jsonl. Older thread files remain on disk. Select Edit on a goal to branch from it. Retry creates another branch. Earlier runs remain available and editing does not roll back changes to files or apps.
- Hover over a card for model output. Select a thumbnail to inspect its capture, then select the image to zoom. Nearby screenshots with similar perceptual hashes are grouped. Previous and Selected switch between frames. This visual comparison is separate from the exact hash used for input safety.
- Local desktop actions capture the selected display and share the resulting frames with Ollama. File and shell cards do not capture the screen. Hide sensitive information before a run. Records and captures persist until removed.

## Build

With .NET 10 SDK installed, run dotnet build -c Release from the project directory. Output goes to bin\ConsoleRelease. Close a running instance before rebuilding. Launch only one instance.

The tool loop uses Ollama /api/chat with structured functions. See [Ollama tool calling](https://docs.ollama.com/capabilities/tool-calling).

## PowerShell command recovery

Enter “fix powershell to make it fix itself” to run the built-in check. Ask mode shows the commands first. Full Auto also requests approval. It verifies PowerShell startup, working directory and output, then deliberately tests an invalid Get-ChildItem parameter. The app retries a recognized name-listing typo once using Get-ChildItem -Name. An unrecovered shell error stops the run. No profile, installation, or execution policy is changed.

## Outcome checks and rollback

Expand the evidence row on a tool card to see what changed. Desktop actions record the foreground title, cursor position and a SHA-256 fingerprint of the selected display capture before and after input. A changed frame alone cannot establish that a goal succeeded. Repeating the same action against an unchanged frame is blocked. The image comparison in the viewer uses a separate perceptual hash.

File tools check existence and content. Direct writes and edits save a manifest and, when replacing an existing file, its original bytes under %LOCALAPPDATA%\EscapeReality\work\patches. Each operation gets its own folder. Review manifest.json before restoring. For a replaced file, copy original back to the path in the manifest. A newly created file has no original. These backups do not cover PowerShell or desktop side effects. Screenshots, backups, audit rows and model history can contain private data.

## Run Agent with Codex

Type a goal and click **Run Agent**. Enter and the arrow continue to use local Ollama. There is no automatic cloud fallback. Run Agent starts a separate Codex planning session after you approve the cloud prompt. Each new run requires consent. The current goal, tool descriptions and tool results may be sent to OpenAI. Use a workspace without secrets. Account limits and charges may apply.

Install and sign in to the Windows Codex CLI and make codex.exe available on PATH. The app starts codex app-server over standard input and output. It uses a disposable working directory and a read-only ephemeral thread. Plans and revisions come from Codex. The local host executes up to six tool steps, or fewer if the configured cap is lower. You can stop during planning or execution. Browser tools are deferred.

- PowerShellTool asks for approval and runs restricted queries. A successful query is repeated once in a clean shell. The verifier checks exit status and output. A PATH correction applies only to this run's child PowerShell processes. It does not change the Windows user or machine environment.
- FileSystemTool lists, searches, reads and applies reviewed exact-text edits to existing files. Multi-file edits save every original under the patch folder before the first write. To revert, inspect manifest.json, then copy the required originals from the files subfolder to their corresponding workspace paths. A failed edit can leave earlier writes in place.
- GitTool supports local status, diff statistics and recent commits at a Git repository root. Git for Windows must be installed under Program Files.
- Agent evidence is saved in %LOCALAPPDATA%\EscapeReality\agent.db using SQLite. The app keeps local records per run. It does not silently send prior conversations to Codex. The sidebar also reads runs.jsonl. No credentials are bundled.

## DesktopTool in Run Agent

Each lookup, screenshot, click, text entry and shortcut asks for Allow once. Decline ends the run. Start with an exact window title and provide a known AutomationId for a control. The lookup returns the window handle, process ID and rectangle. Lookups by ID are scoped to the selected window. Avoid sensitive windows. Metadata and local paths may go to Codex. Screenshot bytes stay local.

FlaUI UIA3 invokes controls. Text entry accepts up to 256 printable characters in a writable, non-password edit field. Shortcuts are limited to Ctrl+A, Ctrl+C, Left, Right, Home and End. A dispatched action needs independent confirmation of its effect. If focus changes, check the target before starting again.

For windows with an empty UI Automation tree only, take a client screenshot then request a click at known client-relative pixel coordinates within 60 seconds. The app checks bounds, focus, the visible target at the point and frame equality. Some applications return blank images from PrintWindow. Decline any click if the image is unclear.
