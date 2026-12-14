# Compatibility and qualification

The direct adapter targets full AutoCAD on Windows with a registered automation interface. [Autodesk's Application reference](https://help.autodesk.com/cloudhelp/2026/PTB/AutoCAD-LT-ActiveX-Reference/files/GUID-0225808C-8C91-407B-990C-15AB966FFFA8.htm) describes version-specific ProgIDs and first-instance lookup. [Autodesk platform limitations](https://help.autodesk.com/cloudhelp/2024/ENU/AutoCAD-MAC-AutoLisp/files/GUID-A0E9D801-8BE9-4BF1-85E8-3807E15F3B71.htm) prevent a universal ActiveX promise.

| Host | Proposed route | Verification |
|---|---|---|
| Windows full 2024 | Versioned COM, DXF | Pending real host |
| Windows full 2025 | Versioned COM, DXF | Pending real host |
| Windows full 2026 | Versioned COM, DXF | Pending real host |
| Windows 2027, 2018–2023 and earlier | Probe registrations separately per release, check DXF format | Pending individually |
| Civil 3D, Architecture, Map 3D, Mechanical | Base entities only, no vertical objects | Pending per product and release |
| LT on Windows | Open exported DXF if format supported | No external automation guarantee |
| Mac full and LT | Transfer DXF from Windows | No native client or COM |
| AutoCAD Web and mobile | Separate import evaluation | Out of scope for direct writes |

## Repeat on every candidate build

Record product, build, OS, UI language, ProgID, supported DXF versions, document units and evidence. Use a blank disposable DWG, world UCS, unlocked layer 0 and Model tab. Run both programs as the same Windows user and privilege level.

1. Open two drawings. Refresh the list, select a running version, verify full document path. Cancel and check zero additions. Switch documents during confirmation and expect refusal.
2. Apply a 5000 by 4000 rectangle at origin, centered circle of radius 300 and one label. Expect four lines, one circle and one text entity. Check layers, endpoints, radius, height and extents with LIST or Properties. Confirm no save. One U should revert the group.
3. Repeat while busy, in a layout, on locked layers, in read-only mode and with two AutoCAD processes. Check that errors are visible and no automatic repeat occurs. In case of partial creation inspect before using U. Close the disposable file without saving.
4. Open the exported DXF separately, run AUDIT, zoom extents and compare geometry. Repeat for negative coordinates, localized decimal settings and Arabic text. Confirm drawing units before insertion.
5. Publish pass, fail or blocked per row with a reproduction and sanitized fixture. Never publish customer DWGs or account data.
