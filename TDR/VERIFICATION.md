# Preview verification · 2026-12-14

| Check | Observed result |
|---|---|
| Windows x64 framework build | Portable managed EXE compiled with the framework C# compiler |
| Offline suite | 55 offline checks passed, including JSON bounds, malformed operations, local geometry, stale previews, project reload, simulated host readback success and failure, selection changes, cancellation, changed document, locked layer, read-only state and partial failure |
| ChatGPT via Codex CLI 0.177.4 | Existing account detected. Live Arabic test returned a 5000 × 4000 rectangle at the origin with a circle at (2500, 2000), radius 300 |
| Independent DXF read | ezdxf 1.4.5 read the live export as four lines and one circle with the expected coordinates. Audit reported zero errors and zero fixes. The offline example also contained one text label. An advanced fixture passed audit with one arc, 11 lines and one text entity |
| Synthetic two-page PDF | Windows rendered page 2 locally. Codex returned a 440 × 360 rectangle at the origin and radius 40 centered at (220, 180), matching the annotated page |
| Integrity | SHA-256 of the locally installed reference launcher matched before and after inspection |
| Real AutoCAD | Blocked by absence of an accessible registered host. The test double verifies control flow only. APPLOAD, ARQON and SCRIPT also need actual host runs. Follow the [qualification checklist](COMPATIBILITY.md) |
| Remaining work | Fresh browser sign-in, account exhaustion, spoken output, Arabic font behavior in actual readers, high-DPI layouts and all real hosts require field testing |

## Reproducible checks

Run `./build.ps1 -Test` from PowerShell. For a separate live run use `./build.ps1 -Live` with a signed-in ChatGPT account. This sends a synthetic prompt and uses account allowance. The offline DXF is written to build/example.dxf and the live one to build/live.dxf. For independent verification run `python tests/check_dxf.py` with ezdxf installed. Add `--live` to include the live file. Runtime use of Arqon AI does not require Python.

To repeat the PDF check, make a two-page document with a blank cover. Draw a rectangle and centered circle on the second page, label the width, height, radius and origin with the values above, then attach page 2. Ask for the rectangle and circle using those dimensions. Compare the returned numeric properties against the labels, independent of the visual scale.

A second real Arabic request returned a closed 5000 × 4000 path, a 900-radius quarter arc, and an aligned dimension with offset −450. Both portable data and DXF were generated from this result. The project logo and desktop preview were reviewed visually. The Windows desktop recognizer inventory included US English on the test machine. Audio input and other languages remain unverified.
