# From reference workflows to releases

Scope comes from the visible desktop controls and packaged runtime inventory of Anyxa 0.3.25. A visible control establishes a user story only. No server behavior, host coverage or output quality was assumed. Arqon AI implements independent workflows. See [technical observations](../TDR/OBSERVATIONS.md).

| Area | First usable slice | Follow-up and exit condition |
|---|---|---|
| Projects, chat and knowledge | Local projects, notes, rename, archive and twelve plans | Search and full multi-turn history. Reopen two projects and prove isolation after a crash |
| Host picker and reconnect | Running Windows AutoCAD, version selector, document confirmation, inspection, AutoLISP, SCRIPT, DXF | Qualify each host using the [test matrix](../TDR/COMPATIBILITY.md). For multiple instances enumerate documents and bind a specific identity |
| Language and model | Arabic, English and mixed requests through ChatGPT account. Offline numeric commands and manual JSON | Evaluate local model on 50 bilingual fixtures. Require exact units and coordinates on at least 45, zero unreviewed writes |
| Drafting | Lines, rectangles, circles, layers, labels, polylines, arcs, aligned dimensions, fill strokes and four selection edits | Add blocks, associative hatches and richer dimensions. Round-trip fixtures and undo for each |
| Drawing awareness | User supplies measurements and origin | Read only selected entities after consent. Show a redacted snapshot before sending. Reject stale handles and edited selections |
| Attachment | Drop, paste, PNG, JPEG or locally rendered PDF page | Scale calibration and page thumbnails. Test skewed plan, missing scale and large files |
| Voice | Installed Windows voices, local microphone dictation where available | Local Arabic and English transcription with optional downloadable weights, push-to-talk, cancel, spoken preview. Never accept voice as write approval |
| Usage, settings and updates | Visible provider, account login, no internal billing, GitHub releases | User-configurable retention, signed releases when funded, rollback and opt-in update checks |
| Commercial administration | Exclude activation gates, payment requests, credit sales and device approval | A self-hosted team edition needs separate demand and a threat review. No phone admin server in the default build |

## Release sequence

1. **0.1 preview** — ship source, reproducible build instructions, runnable EXE, contract tests, offline export and real account smoke test. Label COM experimental until host testing.
2. **0.2 preview and pending host qualification** — first target full Windows AutoCAD 2024, 2025 and 2026 on clean licensed machines. Capture screenshots, undo results and exported fixtures. Regress busy, locked, switched drawing and localized hosts. Block stable direct writes on failures.
3. **0.3 production drafting** — selected context, scale and dimension checks, project history, batch review. Require a complete two-room plan with openings, tags and dimensions validated by a drafter.
4. **0.4 accessibility and inputs** — PDF and speech pipeline, bilingual keyboard and screen-reader pass, local inference evaluation. Ship optional components separately with licenses and sizes.
5. **1.0** — publish exact host coverage, failed cases, upgrade/migration tests, recovery guide and signed artifact plan. Track Windows LT, verticals, legacy releases and Mac separately. Native Mac UI, mobile and web are separate projects.

## Decisions still needing field evidence

Collect anonymized drawings with permission, office layer standards, languages, required versions and typical plot scales. Start with millimetres as an example only. Never guess the scale of a scanned plan. Keep structural, code compliance and fabrication decisions with qualified reviewers.
