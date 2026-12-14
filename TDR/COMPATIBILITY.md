# Compatibility and qualification

The direct adapter targets full AutoCAD on Windows with a registered automation interface. [Autodesk's Application reference](https://help.autodesk.com/cloudhelp/2026/PTB/AutoCAD-LT-ActiveX-Reference/files/GUID-0225808C-8C91-407B-990C-15AB966FFFA8.htm) describes version-specific ProgIDs and first-instance lookup. [Autodesk platform limitations](https://help.autodesk.com/cloudhelp/2024/ENU/AutoCAD-MAC-AutoLisp/files/GUID-A0E9D801-8BE9-4BF1-85E8-3807E15F3B71.htm) prevent a universal ActiveX promise.

| Host | Proposed route | Verification |
|---|---|---|
| Windows full 2024 | Versioned COM, DXF | Pending real host |
| Windows full 2025 | Versioned COM, DXF | Pending real host |
| Windows full 2026 | Versioned COM, DXF | Pending real host |
| Windows 2027, 2018–2023 and earlier | Probe registrations separately per release, check DXF format | Pending individually |
| Civil 3D, Architecture, Map 3D, Mechanical | Base entities only, no vertical objects | Pending per product and release |
| LT Windows 2024 and later | APPLOAD + ARQON, SCRIPT or DXF | Pending, no external COM |
| LT Windows 2023 and earlier | Geometry-only SCRIPT or DXF | Pending per version |
| Mac full | Transfer .arq and use ARQONFILE or DXF | Pending, no native client or COM |
| LT Mac | SCRIPT or DXF where supported | Pending, no AutoLISP or external COM |
| AutoCAD Web and mobile | Separate import evaluation | Out of scope for direct writes |

[Autodesk’s interface matrix](https://help.autodesk.com/cloudhelp/2024/ENU/AutoCAD-LT-Customization/files/GUID-E6429154-36DF-4D84-8ABC-9FCA15B66158.htm) limits external COM to full Windows hosts. [AutoLISP in Windows LT](https://help.autodesk.com/cloudhelp/2024/ENU/AutoCAD-LT-WhatsNew/files/GUID-5FB57480-C9BE-4E3D-BEDF-D86035928FFA.htm) starts in 2024. [Script prompts](https://help.autodesk.com/view/ACDLTM/2026/ENU/?caas=caas%2Fdocumentation%2FACD%2F2014%2FENU%2Ffiles%2FGUID-95BB6824-0700-4019-9672-E6B502659E9E-htm.html) can vary across releases. See [setup and limitations](../autocad/README.md).

## Repeat on every candidate build

Record product, build, OS, UI language, ProgID, supported DXF versions, document units and evidence. Use a blank disposable DWG, world UCS, unlocked layer 0 and Model tab. Run both programs as the same Windows user and privilege level.

1. Open two drawings. Refresh the list, select a running version, verify full document path. Cancel and check zero additions. Switch documents during confirmation and expect refusal.
2. Apply a 5000 by 4000 rectangle at origin, centered circle of radius 300 and one label. Expect four lines, one circle and one text entity. Check layers, endpoints, radius, height and extents with LIST or Properties. Confirm no save. One U should revert the group.
3. Repeat while busy, in a layout, on locked layers, in read-only mode and with two AutoCAD processes. Check that errors are visible and no automatic repeat occurs. In case of partial creation inspect before using U. Close the disposable file without saving.
4. Open the exported DXF separately, run AUDIT, zoom extents and compare geometry. Repeat for negative coordinates, localized decimal settings and Arabic text. Confirm drawing units before insertion.
5. Publish pass, fail or blocked per row with a reproduction and sanitized fixture. Never publish customer DWGs or account data.

6. Run Inspect in an empty untitled model, approve its nine-object check, record the readback and undo. Test a preselection change during confirmation, then move, copy, rotate and scale one line separately. Compare endpoints after each edit and undo.
7. For AutoLISP, repeat with ARQON and ARQONFILE. Test missing input, truncated data, a locked target layer, cancelled confirmation and the same valid plan imported twice. Compare counts against the portable geometry column. For SCRIPT check the command line ended idle and all entities landed on the current layer.
