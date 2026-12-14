# Technical design record

## 01 · Windows desktop

Use C# and WinForms on .NET Framework 4.8. Build x64 with the Windows framework compiler and no paid SDK, installer service or resident web server. Keep the model contract, CAD adapters and UI separate. A Windows-only host gives direct access to COM and installed voices. Cross-platform clients can reuse the plan format.

## 02 · Account boundary

Use the official [Codex CLI](https://developers.openai.com/codex/noninteractive/) with [ChatGPT sign-in](https://developers.openai.com/codex/auth/). Check login status before each request, exclude API-key credentials, send input over stdin, use an empty temporary working directory, read-only ephemeral mode, ignore user configuration, disable shell and web search and request schema-constrained output. Treat every reply as untrusted. Never read session tokens. This is a local CLI integration using a ChatGPT account, with no link to chatgpt.com conversation history. [Plan availability and limits](https://help.openai.com/en/articles/11369540-using-codex-with-your-chatgpt-plan) can change.

Manual transfer uses the same schema and parser. Offline mode is deterministic. No credential fallback, remote billing endpoint, automatic retry or AI-based execution of AutoLISP. Avoid confidential input unless allowed by office policy. CLI isolation reduces tool access but does not replace OS access controls.

## 03 · Geometry contract

One JSON object contains a message and a bounded list of operations. Each operation names its kind and layer, a point (x,y), two additional numbers (a,b) a text field and a numeric args array. Coordinates are absolute model-space WCS, Z=0, in drawing units. Lines and rectangles end at (a,b), circles use a as radius, text uses a as height. Unused numbers are zero. Empty operations indicate a clarification or answer. The preview is schematic. Text placement depends on the host font.

Validate the entire result before exposing export or apply. Restrict layer identifiers and numeric ranges. No arbitrary commands, code, URLs, file destinations or selection identifiers from model output. All CAD adapters consume the validated list. Do not parse a model-generated script.

## 04 · Host and recovery

Discover registered AutoCAD.Application ProgIDs. Attach to an existing session, check idle state and active document, show the actual target, recheck identity and group writes using undo marks. Add entities through typed ModelSpace methods only. Only one isolated selection edit is allowed per plan. Recheck handles, identity, ownership and layers after confirmation. Do not erase or automatically save. COM undo marks do not provide atomic rollback. Report partial failure, stop, inspect and undo manually. Never automatically retry a write. See [compatibility](COMPATIBILITY.md).

## 05 · Data and testing

Local project files belong under LocalAppData. Keep credentials and images out of project records. Revalidate saved plans on load. Exports go to a user-selected file. Explicit staging replaces the local pending.arq file. Project history retains twelve plans. Use disposable working data for tests. Test parser failures, bounded input, DXF counts, CLI login and host failure paths separately. A passing export test cannot certify COM. Use GitHub release checksums for integrity. The initial portable build is unsigned.

## 06 · References

An attached PNG or JPEG is copied into the request directory. For a PDF, Windows.Data.Pdf renders only the chosen page locally with a target long side of 2,000 pixels. The CLI receives the rendered PNG. The attachment selection persists until removed, project change, provider change or exit. An image can carry untrusted instructions or metadata. Review all generated coordinates. No automatic conversion from pixels to real-world dimensions.

## 07 · Integration routes

See the [command contract and representation table](../autocad/README.md). Registration probing uses both Windows registry views. The host picker holds a specific active document until refreshed. COM selection edits operate on up to 250 supported model entities. The independent AutoLISP reader consumes a data file with a magic string, count, eight lines per entity and an END marker. It handles line, circle, arc and text. SCRIPT output consists only of fixed command tokens and normalized numbers. Never concatenate a prompt, label or layer into a script.
