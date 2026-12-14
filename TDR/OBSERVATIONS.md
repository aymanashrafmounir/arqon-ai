# Reference inspection · 2026-12-14

The local Windows installer registration identified Anyxa 0.3.25. A read-only static inspection used [Ghidra 12.2](https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.2_build) in headless mode with JDK 25. The original installation was left intact. The temporary analysis project was discarded. No executable, recovered code, user data, prompts, branding or UI assets are distributed here.

| Observation | Interpretation and limit |
|---|---|
| Native PE x86-64, 1,014 functions recognized, imports from USER32, COMCTL32, KERNEL32, ADVAPI32 and GDI32 | Native launcher inventory. Function count is analyzer-specific |
| PyInstaller, Python initialization and extraction markers, bundled Python 3.12 runtime | The native layer primarily starts a packaged Python program. Native imports alone cannot establish how the CAD adapter works |
| Distribution includes webview, Python/Windows integration, speech inference and media libraries | Consistent with an embedded desktop UI, Windows integration and voice features. Neither the exact runtime path nor offline availability was verified |
| Visible UI controls for projects, knowledge, host/model selection, attachments, voice, account, usage and updates | Inputs to the [feature roadmap](../PRD/ROADMAP.md). A control does not prove service availability |
| No AutoCAD registration found on the development machine | No comparative drawing run or supported-version claim |

To repeat on a permitted local installation, use Ghidra's headless importer on the launcher with a disposable project. Record executable format, processor, function count, external library names and packaging markers in defined strings. Check those against the distributed runtime names and visible controls. Do not infer service protocols, pricing or version support from strings. The independent design uses documented interfaces only.
