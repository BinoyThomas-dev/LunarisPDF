# Changelog — Lunaris PDF

All notable changes to **Lunaris PDF** (Blue Moon Foundation / Binoy Thomas) are documented here.

## [1.7.0] — 2026-12-14
### Added
- **Continuous Smooth Scroll & `Ctrl+Wheel` Zoom:** Seamlessly scroll across pages without manual clicking, zoom smoothly with `Ctrl + Mouse Wheel`, and benefit from background next-page LRU pre-warming for instant low-RAM page transitions.
- **Direct Text Selection & Instant Copy (`Ctrl+C`):** Drag directly over text on any PDF page in normal reading mode to highlight, copy (`Ctrl+C`), or jump straight into editing without switching tools.
- **Bookmarks / Table of Contents (`Outline`) Sidebar Tab:** Added a **Contents** tab alongside `Pages` and `Search` that extracts hierarchical PDF outlines offline via `PdfPig`, supports personal local page bookmarks, and shows a live reading progress indicator.
- **Interactive PDF Form Filler (`AcroForm`) + Flatten & Save:** Fill text boxes, checkboxes, and dropdowns inside interactive PDF forms 100% locally (with zero PDF JavaScript execution) and optionally flatten into a read-only copy.
- **Batch Processing Studio:** Optimize, watermark, password-protect, merge, or export up to 100 PDFs at once into a separate output folder with live progress, cancellation, and per-file magic-byte validation.

### Security & Performance
- Recursive outline depth and node-count caps prevent malformed or cyclic PDF outlines from crashing or freezing the reader.
- All AcroForm filling runs strictly without PDF JavaScript or XFA execution and writes atomically with `Ctrl+Z` undo backups.

## [1.6.0] — 2026-12-11
- Added Clean Reader View (`Ctrl+Shift+R` / `Esc`) with floating page, tint, and zoom controls.
- Added dedicated transparent PDF document file icon (`lunaris-pdf-doc.ico` / `PdfDocLogo.png`) for Windows Explorer and MSIX.
- Added Windows-compliant Default PDF App prompt and installer registration.
- Added optional 10th-day Buy Me a Coffee support prompt, animated coffee button, and updated `PRIVACY.md`.

## [1.5.0] — 2026-12-10
- Redesigned Word-inspired smooth Fluent Ribbon UI, rounded dropdown menus, centered search pill, and 50%–250% Zoom Slider.
- Added live Light Mode & Dark Mode switching across all windows and dialogs.
- Added optional local AutoSave snapshots with configurable intervals (`1–15` min).
- Added interactive Select & Edit Text tool and permanent Unicode escape encoding fix.

## [1.4.0] — 2026-12-09
- Added bidirectional Office & Image conversions (Word, Excel, PowerPoint, Images <-> PDF).
- Added Update, Restructure & Organize Pages dialog and Microsoft Store MSIX environment detection.
