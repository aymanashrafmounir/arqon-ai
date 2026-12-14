# Run geometry inside AutoCAD

## Direct Windows connection

Open an editable drawing on the Model tab. Leave AutoCAD idle. In Arqon AI click **Refresh AutoCAD**, choose the version and active drawing, and select **Inspect**. The version picker checks both Windows registry views. The application attaches to a running session only. A registered ProgID can be stale. If multiple sessions share one version, Windows can return the first. Verify the actual name and path, or use the in-drawing command below.

For the built-in write test, use an empty, untitled model and choose **Yes** in Inspect. Confirm the target. The test adds nine objects and checks the count and selected measurements through COM. Use Zoom Extents, then U and verify the drawing is empty. Do not save this scratch drawing. A pass only covers the tested methods on that build.

For normal use, generate and review a plan. Choose **Run in AutoCAD** and approve the exact target. Creation uses WCS XY at Z=0. A selection edit operates on existing model entities using their original elevations. Stop on errors and inspect for partial edits before undoing. Never retry blindly.

| Offline input | Interpretation |
|---|---|
| `line 0 0 30 80 WALLS` | Endpoints with optional layer |
| `rect 0 0 5000 4000` | Opposite corners, four lines |
| `circle 2500 2000 300` | Center, radius |
| `arc 0 0 900 0 90 DOOR` | Center, radius, start and end degrees counterclockwise |
| `polyline 0 0 200 0 200 100` | Vertices in order |
| `closed 0 0 200 0 200 100 0 100` | Closed path, omit duplicate start |
| `dim 0 0 5000 0 -450 DIM` | Aligned dimension, signed offset to the left |
| `hatch 0 0 500 300 50` | Diagonal line fill within opposite corners, X spacing |
| `text 10 10 25 Studio` | Insertion point, height, single line on layer 0 |
| `move 100 -25` or `copy 100 -25` | One operation on preselected objects, displacement XY |
| `rotate 0 0 90` or `scale 0 0 2` | One operation on preselected objects, pivot XY and degrees or factor |

Select 1–250 supported objects with PICKFIRST on. Keep the same selection through confirmation. Selection edits are isolated, never mixed with new entities. Arqon AI does not send selected entity data to the model. The edit preview shows the transform, not a reconstruction of the current drawing. Changing the geometry of an object while keeping its handle is outside the identity check.

## In-drawing command

1. Save **Arqon.lsp** from the **AutoLISP / Script** menu or use [the checked-in file](Arqon.lsp). Inspect it and load it with APPLOAD in the target drawing using your normal trusted location. Keep AutoCAD security settings enabled.
2. Generate a creation plan, review it and choose **Stage current plan for ARQON**. This replaces the previous local staging file at `%LOCALAPPDATA%\ArqonAI\pending.arq`. Staging stores drawing data in plain text until replaced or deleted.
3. Type **ARQON** in the intended drawing, check the name and entity count, and answer Yes. The default is No. Running twice makes two copies. Use **ARQONFILE** to pick an exported .arq file, including on another machine.
4. The loader reads line-based data, validates the entire list before writing and passes fixed entity types to entmake. It does not evaluate file contents. Use your own reviewed files only. A script interruption can leave partial changes.

## Older installations

**Save geometry for SCRIPT** produces an ASCII .scr file for compatible installations. Run it with SCRIPT inside a disposable model using World UCS, decimal units, normal undo settings, current layer on and unlocked, and no command in progress. Run .scr files only inside AutoCAD. Prompts can change across releases. The script accepts geometric plans without text or dimensions. Arcs become straight segments. DXF is a separate file exchange route.

| Representation | Direct COM | ARQON / DXF | SCRIPT |
|---|---|---|---|
| Line / circle | Native | Native | Native |
| Arc | Native | Native | Chords |
| Open or closed path | Lightweight polyline | Lines | Lines |
| Aligned dimension | Native using host style | Lines and text | Rejected |
| Diagonal fill | Lines | Lines | Lines |
| Text | Host style | Unicode escape support varies | Rejected |
| Layer names | Retained | Retained | Current layer |
| Selected edits | Supported subset | Rejected | Rejected |

All integration routes need [qualification](../TDR/COMPATIBILITY.md) on real hosts.
