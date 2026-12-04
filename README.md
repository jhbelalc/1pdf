# 1PDF - Merge Multiple PDFs into One

Merge multiple PDF files into a single PDF with a modern desktop app for **Windows, macOS and Linux**.
**The biggest benefit of this application is that you can use it locally and not expose your PDFs online, since for security reasons it is not good practice to use "free" online tools to merge PDFs.**

![Build](https://github.com/jhbelalc/1pdf/actions/workflows/dotnet.yml/badge.svg)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Avalonia](https://img.shields.io/badge/UI-Avalonia%2012-8B44AC)](https://avaloniaui.net)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

![1PDF main screen](docs/screenshots/main.png)

Every PDF is a card with a thumbnail of its first page. Drag the cards to set the order, then merge:

![Merged PDF notification](docs/screenshots/merged-es.png)

Double-click a card (or use the eye button) to read it in the built-in viewer, with page navigation and zoom:

![Built-in viewer](docs/screenshots/viewer.png)

## ✨ Features

- **Drag & drop**: drop PDFs, or whole folders, anywhere in the window
- **Visual ordering**: thumbnails of every file, numbered in merge order; drag a card to move it, or use its right-click menu (move to start/end, remove)
- **Password-protected PDFs**: locked files show a padlock; unlock them with their password (kept in memory only, never saved)
- **Built-in viewer**: page navigation, zoom and keyboard shortcuts (arrows, Page Up/Down, Home/End, +/-, 0, Esc)
- **Safe output**: never overwrites one of the files being merged, asks before replacing an existing file, and never leaves a half-written PDF
- **Open when finished**: or jump to the file in its folder from the notification
- **Light and dark themes**: follows the system, or choose one
- **English and Spanish**: switch at any time; preferences are remembered
- **Shortcuts**: `Ctrl+O` add files, `Ctrl+Enter` merge

## 📋 Requirements

- **Windows** 10 or later (x64), **macOS** 12 or later (Apple Silicon) or **Linux** x64
- No additional dependencies — the runtime is bundled inside the download

## 🚀 Installation

### Option 1: Download Release (Recommended)

Go to [Releases](https://github.com/jhbelalc/1pdf/releases) and download the file for your system:

| System | File | How to run |
|---|---|---|
| Windows | `1pdf.exe` | Double-click it. No installation needed. |
| macOS | `1pdf-macos-arm64.zip` | Unzip, then right-click `1PDF.app` → Open the first time (the app is not notarized). |
| Linux | `1pdf-linux-x64.tar.gz` | Extract, then run `./1pdf`. |

### Option 2: Build from Source

```bash
git clone https://github.com/jhbelalc/1pdf.git
cd 1pdf
dotnet test                 # run the unit tests
dotnet run --project 1pdf   # start the app
```

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Any editor works; Visual Studio, Rider and VS Code (with the Avalonia extension) offer XAML previews.

## 📖 How to Use

1. **Add PDF files**: drop them on the window or click "Choose files". You can also open PDFs with 1PDF from your file manager.
2. **Arrange the order**: drag the cards, or click "Sort by name". The number on each card is its position in the merged PDF.
3. **Unlock protected files**: click "Unlock" on any card with a padlock and enter its password.
4. **Name the result**: the name and folder are suggested from the first file; change them on the right panel.
5. **Merge**: click "Merge N pages". When it finishes, open the PDF or show it in its folder.

## 🗂️ Project Structure

| Project | Contents |
|---|---|
| `1pdf` | Avalonia desktop app (views, view models, localization) |
| `1pdf.Core` | Cross-platform PDF logic: merging (iText), rendering (PDFium), file list |
| `1pdf.Tests` | xUnit tests for `1pdf.Core` |

## 🛠️ Technologies Used

- **Language**: C# (.NET 10.0)
- **UI Framework**: [Avalonia 12](https://avaloniaui.net) with the Fluent theme and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)
- **PDF Library**: [iText](https://github.com/itext/itext-dotnet) — merging, including encrypted PDFs
- **PDF Rendering**: [PDFtoImage](https://github.com/sungaila/PDFtoImage) on an up-to-date [PDFium](https://github.com/bblanchon/pdfium-binaries) build — thumbnails and viewer

## 🐛 Troubleshooting

**Application won't start:**
- Windows: if SmartScreen warns about an unknown publisher, click "More info" → "Run anyway"
- macOS: right-click `1PDF.app` → Open (needed once because the app is not notarized)
- Linux: make sure the file is executable (`chmod +x 1pdf`)

**PDFs not merging:**
- Verify all PDF files are not corrupted
- Try with a single PDF first to test
- Check available disk space

**Performance issues:**
- Large PDF files may take time to process
- Close other applications to free up RAM

## 🤝 Contributing

Contributions are welcome!

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/my-feature`
3. Commit your changes: `git commit -m 'Add my feature'`
4. Push to the branch: `git push origin feature/my-feature`
5. Open a Pull Request

## 📝 Changelog

See [CHANGELOG.md](CHANGELOG.md) for the full history of changes.

## 📄 License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.

## 👨‍💻 Author

**John Harold Belalcazar Lozano** — [belvicto.com](https://belvicto.com) · [belvictodeveloper@gmail.com](mailto:belvictodeveloper@gmail.com) · [GitHub](https://github.com/jhbelalc)

## 📞 Support

- **Report Issues**: [GitHub Issues](https://github.com/jhbelalc/1pdf/issues)
- **Discussions**: [GitHub Discussions](https://github.com/jhbelalc/1pdf/discussions)
