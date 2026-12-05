# Changelog

All notable changes to 1PDF will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [3.0.2] - 2026-12-05

### Fixed
- The About button (and the other title bar buttons near the window controls) can be clicked again: an invisible full-screen button was on top of it and switched the window to full screen

## [3.0.1] - 2026-12-04

### Added
- The About window shows the developer's website (belvicto.com) and contact email

### Fixed
- The window can be moved again by dragging the title bar; double-clicking it maximizes or restores the window

## [3.0.0] - 2026-12-04

### Changed
- New user interface built with Avalonia 12 (Fluent design) replacing Windows Forms
- The app now runs on Windows, macOS (Apple Silicon) and Linux; releases include a `.app` bundle and a Linux archive
- Files are shown as cards with a first-page thumbnail and their position number; drag a card to reorder
- Password-protected files are marked with a padlock and unlocked on demand instead of prompting while adding
- The viewer opens inside the main window instead of separate windows
- The merge result appears as a notification with "Open PDF" and "Show in folder"
- The output name and folder are edited separately, suggested from the first file
- PDF logic moved to a cross-platform `1pdf.Core` library; tests target it directly
- PDFtoImage pinned to 5.2.1, the newest release on SkiaSharp 3 (the version Avalonia 12 uses)

### Added
- Light and dark themes (follow the system or choose one)
- Language, theme and "Open when finished" are remembered between sessions
- Open PDFs passed on the command line ("Open with 1PDF")
- "Sort by name", "Clear all", and a card menu with move to start/end
- Keyboard shortcuts: Ctrl+O (add), Ctrl+Enter (merge), and +/-/0 zoom in the viewer

## [2.1.0] - 2026-12-04

### Changed
- Replaced the abandoned PdfiumViewer (2017, .NET Framework only) and its 2018 PDFium binary with PDFtoImage, which ships a current PDFium build with years of security fixes for opening untrusted PDFs
- Removed the committed `pdfium.dll` and the code that extracted it to `%TEMP%` at startup; native libraries are now bundled by the SDK
- Updated iText to 9.8.0
- Modernized the code base: nullable reference types, implicit usings, file-scoped namespaces, `ApplicationConfiguration` startup
- Merging runs in the background with a wait cursor, so the window no longer freezes on large files
- The merged PDF uses full compression (smaller output)
- Release executable is compressed: about 64 MB instead of ~140 MB
- CI actions updated to their Node.js 24 versions (removes the Node.js 20 deprecation warnings) and the build now fails when tests fail

### Added
- Unit test project (`1pdf.Tests`) covering file list, merging (including protected files) and rendering
- Dropping a folder adds the PDFs inside it; mixed drops add the PDFs and report the ignored files
- `Delete` key removes the selected files; viewer supports Page Up/Down, Home/End, Ctrl+0 and Esc
- Unexpected errors are shown in a message instead of closing the application

### Fixed
- Choosing an output name equal to one of the input files destroyed that file; it is now refused
- An existing output file was overwritten silently; the user is now asked first
- A failed merge left a half-written PDF (or destroyed the previous file); output is now written to a temporary file and moved into place only on success
- Output names with line breaks, quotes, no folder or no `.pdf` extension produced invalid paths
- Save dialog, preview errors and error titles were always shown in Spanish or English regardless of the selected language
- The "click here to suggest a name" hint was lost in the localized label
- Preview images were never disposed (memory leak when browsing pages)
- The preview stayed blurry after resizing or maximizing the window
- The same file could be added twice with a different letter case
- Zooming the viewer after scrolling misplaced the page
- Prev/next buttons in the viewer stayed enabled on the first/last page
- Tab order of the main window followed creation order instead of layout
- Removed the stale `Resources.es.Designer.cs` (`Resources___Copia` class) and an unused `OpenFileDialog`

## [2.0.0] - 2026-07-09

### Added
- Full PDF viewer window: double-click a file in the list (or the preview image) to open it in a separate non-modal window with page navigation
- Zoom controls in the viewer (+/− buttons, Ctrl + mouse wheel, Ctrl +/−) with sharp re-rendering at each zoom level, like a browser
- Support for password-protected PDFs: the app asks for the password when a protected file is added and uses it for preview, viewer, and merge
- Passwords are kept only in memory for the current session — never saved to disk, and all are discarded when the program closes
- Drag & drop reordering of files inside the list (in addition to the Move Up / Move Down buttons)
- Multi-select in the file list (Ctrl/Shift/Ctrl+A) so several files can be removed at once via the "Remove selected" button
- About window with the 1PDF neon logo, version, author info, and links, styled to match the logo colors
- Application icon (`favicon.ico`) applied to the executable and all windows
- Page indicator "1 of N" / "1 de N" that follows the selected file and current preview page

### Changed
- Window title, preview prompt, and all new UI texts now switch correctly between English and Spanish
- "Remove" button renamed to "Remove selected" / "Eliminar seleccionados"
- Buttons with icons no longer overlap their captions (icon is laid out before the text)
- The browse ("...") button keeps its standard caption instead of a clipped localized text
- Project version is now tracked in `1pdf.csproj` and displayed in the About window

### Fixed
- Page label showed the literal text "LabelPages" due to a resource key mismatch
- Preview prompt stayed in Spanish after switching the language to English
- Selecting a different PDF kept the previous page number in the page selector
- Viewer window could not be opened due to a `BinaryFormatter` crash in the PdfiumViewer UI control on modern .NET (pages are now rendered directly via Pdfium)

## [1.0.4] - 2026-07-08

### Changed
- Refactored `Form1.cs` to separate concerns into dedicated `Services` and `Models` layers — the form now only handles UI wiring and state reflection
- Extracted localization logic into `Services/LocalizationService.cs`
- Extracted PDF merge logic into `Services/PdfMergeService.cs`
- Extracted PDF preview logic into `Services/PdfPreviewService.cs`
- Extracted file list state management into `Models/PdfFileList.cs`

## [1.0.3] - 2026-06-26

### Fixed
- PDF preview now works correctly in the standalone single-file executable
- Resolved `DllNotFoundException` caused by `pdfium.dll` not being available at runtime in single-file publish mode
- `pdfium.dll` is now embedded as a resource inside the executable and extracted to a temp folder on first run — no external files required

### Changed
- `Program.cs` updated to extract and load `pdfium.dll` from embedded resources before the app starts
- `1pdf.csproj` updated with a `BeforeBuild` target that automatically copies `pdfium.dll` from the NuGet package cache and embeds it as a resource

## [1.0.2] - 2026-06-26

### Fixed
- PDF merge was failing with `iText.Kernel.Exceptions.PdfException: Unknown PdfException`
- Resolved `NotSupportedException` caused by missing BouncyCastle cryptography adapter required by iText7
- Added `itext7.bouncy-castle-adapter` NuGet package which was missing from the project dependencies

## [1.0.1] - 2026-06-25

### Added
- MIT License (LICENSE file)
- CHANGELOG.md to track version history
- Build and License badges in README.md

### Changed
- GitHub Actions workflow now publishes a self-contained standalone `1pdf.exe` (no .NET installation required by the user)
- Workflow no longer generates a ZIP file — release now ships a single clean `.exe`
- Added `permissions: contents: write` to workflow to fix release creation error
- README.md updated to reference LICENSE and CHANGELOG

### Fixed
- GitHub Actions `create-release` job was failing with "Resource not accessible by integration" due to missing permissions
- Corrected `dotnet publish` output path and flags for single-file self-contained build

## [1.0.0] - 2026-06-25

### Added
- Drag & drop support for adding PDF files directly from Windows Explorer
- Multi-file selection for adding multiple PDFs at once
- File list with reorder controls (Move Up / Move Down)
- Delete individual files from the merge list
- PDF preview panel before merging
- One-click merge into a single PDF output
- Custom output file naming
- Auto-generated name based on the first file in the list
- Bilingual interface supporting Spanish and English
- GitHub Actions CI/CD pipeline for automated builds and releases

### Technologies
- C# with .NET 10.0 (Windows)
- Windows Forms UI framework
- iText7 for PDF creation and manipulation
- PdfiumViewer for PDF preview rendering

[Unreleased]: https://github.com/jhbelalc/1pdf/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/jhbelalc/1pdf/compare/v1.0.4...v2.0.0
[1.0.4]: https://github.com/jhbelalc/1pdf/compare/v1.0.3...v1.0.4
[1.0.3]: https://github.com/jhbelalc/1pdf/compare/v1.0.2...v1.0.3
[1.0.2]: https://github.com/jhbelalc/1pdf/compare/v1.0.1...v1.0.2
[1.0.1]: https://github.com/jhbelalc/1pdf/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/jhbelalc/1pdf/releases/tag/v1.0.0
