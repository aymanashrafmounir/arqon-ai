# CadAI

A Windows desktop assistant for drafting 2D geometry. Describe a drawing in Arabic or English with your ChatGPT account through Codex, or enter exact coordinates offline. Review a preview, then export DXF or try the experimental Windows AutoCAD connector.

**[Download CadAI.exe for Windows x64](https://github.com/aymanashrafmounir/CadAI/releases/download/v0.1.0/CadAI.exe)** · [Arabic quick start](PRD/QUICKSTART-AR.md) · [Verification](TDR/VERIFICATION.md) · [MIT license](LICENSE)

![CadAI desktop with a rectangle, a circle and a room label](docs/studio.png)

## Start in a minute

1. Run the portable EXE on Windows 10 or 11 x64 with .NET Framework 4.8. It is unsigned. Verify the release SHA-256 or build from source.
2. **Offline** works without an account. Select Offline, press **Example**, then **Generate preview**. **ChatGPT** uses an installed [Codex client](https://developers.openai.com/codex/cli/) with codex.exe available through the desktop package or PATH. If already signed in with ChatGPT, click **Generate preview**. Otherwise click **Sign in with ChatGPT**, finish in the browser, then generate.
3. Review the measurements. **Export DXF** writes a new ASCII R12 file in drawing units. Open it in a compatible CAD application and zoom to extents. Check units before inserting into an existing drawing.

No Codex installed? In ChatGPT mode **Copy prompt** opens chatgpt.com. Paste the copied text, send it yourself, copy only the JSON reply, and choose **Paste JSON**. This path transfers text only. No API key, browser scraping, CadAI server or payment account is required. [ChatGPT plan limits](https://help.openai.com/en/articles/11369540-using-codex-with-your-chatgpt-plan) apply to Codex. Usage may draw from existing credits. Choose Offline for zero model usage. AutoCAD licensing is separate.

## Drafting controls

- Each project keeps its current request, notes and last valid geometry. Select **Include previous plan** to send it for a revision. The result is a complete drawing preview. Applying twice will duplicate entities.
- Choose **+ Image / PDF** to include one PNG, JPEG or PDF page in a Codex request. Provide known dimensions. The page is rendered locally. Remove the attachment before sending another request if you no longer need it.
- **Read aloud** uses an installed system voice. For dictation, focus the request and use Windows voice typing with Win+H where available. OS voice services have separate privacy settings.
- For direct writes, open an editable test copy on the Model tab in full Windows AutoCAD, exit active commands, click **Refresh AutoCAD** and choose the registered version. Select **Add to AutoCAD** and confirm the displayed file. Check the geometry before saving. A COM error can leave partial edits. Inspect and undo before retrying. No automatic save.
- The version list shows registry entries. **No live AutoCAD version has been qualified yet.** Multiple sessions can resolve to the first running instance. See the [host test matrix](TDR/COMPATIBILITY.md). Text appearance and Unicode escape handling vary by reader and font.

### Offline syntax

One operation per line. Coordinates are absolute in world XY. Rectangles use opposite corners. An optional final layer name is supported on lines, rectangles and circles. Text uses layer 0. Arabic command names خط, مستطيل, دائرة and نص work with the same numeric syntax and decimal point.

```text
rect 0 0 5000 4000 WALLS
line 0 0 5000 4000 GUIDE
circle 2500 2000 300 FITTINGS
text 200 200 120 Studio
```

## Privacy and limitations

Projects are plain JSON under `%LOCALAPPDATA%\CadAI\Projects`. Close the app before deleting or backing up project files. The automatic online path sends your request, notes, any selected reference and the previous plan if checked to Codex. The CLI handles authentication. CadAI does not read your DWG contents or store account tokens. Temporary request files are deleted on a best-effort basis. The manual path writes text to the system clipboard. Keep confidential content out of online requests unless permitted.

This preview creates new lines, rectangles, circles and single-line text on named layers. It does not edit selected objects or produce native dimensions, blocks or hatches. The preview estimates text size. Validate units, geometry and intent before using any output. CadAI is independent of Autodesk, OpenAI and Anyxa.

## Build and test

In Windows PowerShell or PowerShell 7 on Windows with .NET Framework 4.8 and Windows metadata installed, run

```powershell
.\build.ps1 -Test
.\build\CadAI.exe
```

The tests briefly show a disposable window. Use `-Live` instead of `-Test` to include one synthetic Arabic request using your Codex allowance. No test writes to AutoCAD. See [product requirements](PRD/README.md), [roadmap](PRD/ROADMAP.md), [technical decisions](TDR/README.md) and [reference observations](TDR/OBSERVATIONS.md). Contributions should include a reproducible test. Keep customer drawings, proprietary binaries and credentials out of pull requests.
