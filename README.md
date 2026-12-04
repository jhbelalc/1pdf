# 1PDF - Merge Multiple PDFs into One

Convert multiple PDF files into a single PDF with a simple and intuitive Windows desktop application.
**The biggest benefit of this application is that you can use it locally and not expose your PDFs online, since for security reasons it is not good practice to use "free" online tools to merge PDFs.**

![Build](https://github.com/jhbelalc/1pdf/actions/workflows/dotnet.yml/badge.svg)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

![Main Screen 1PDF](1pdf/Resources/1%20PDF%20Main%20Screen%20with%20Preview%20v2.png)

Double-click any file in the list to inspect it in its own preview window — open as many as you need side by side, with page navigation and zoom:

![Multiple preview windows](1pdf/Resources/1PDF%20multiple%20preview%20screens.png)

## ✨ Features

- **Drag & Drop Support**: Simply drag and drop PDF files from your explorer
- **Easy File Management**: Add multiple files with a user-friendly interface
- **Reorder Pages**: Move files up or down to arrange the final PDF order
- **Preview**: View PDF files before merging
- **Batch Operations**: Merge multiple PDFs in one click
- **Custom Naming**: Name your merged PDF or use an auto-generated name based on the first file
- **Bilingual Support**: Spanish and English interfaces

## 📋 Requirements

- **Operating System**: Windows 10 or later
- **RAM**: Minimum 2 GB (4 GB recommended)
- No additional dependencies — the runtime is bundled inside the executable

## 🚀 Installation

### Option 1: Download Release (Recommended)

1. Go to [Releases](https://github.com/jhbelalc/1pdf/releases)
2. Download the latest `1pdf.exe`
3. Double-click to run — no installation needed

### Option 2: Build from Source

1. Clone the repository:
   ```bash
   git clone https://github.com/jhbelalc/1pdf.git
   cd 1pdf
   ```
2. Ensure you have Visual Studio 2022 or later with .NET 10.0 SDK installed
3. Open `1pdf.sln` in Visual Studio
4. Build the solution (`Ctrl+Shift+B`)
5. Run the application from Visual Studio (`F5`)

Or from the command line:

```bash
dotnet test            # run the unit tests
dotnet run --project 1pdf
```

## 📖 How to Use

1. **Add PDF Files**: Click "Select or drag and drop", or drag PDFs (or whole folders) into the list. Multiple files can be selected at once.
2. **Arrange Order**: Use "Move Up" / "Move Down" or drag items inside the list. Remove files with "Remove selected" or the `Delete` key.
3. **Set Output Name**: Type a name or full path, click the label above the box to auto-generate one from the first file, or use the "..." button. A name without a folder is saved next to the first file, and `.pdf` is added if missing.
4. **Merge**: Click "Convert to 1 PDF". If the file already exists you are asked before it is replaced.

## 🛠️ Technologies Used

- **Language**: C# (.NET 10.0)
- **UI Framework**: Windows Forms
- **PDF Library**: [iText7](https://github.com/itext/itext7-dotnet) — PDF manipulation
- **PDF Rendering**: [PDFtoImage](https://github.com/sungaila/PDFtoImage) — preview and viewer, on an up-to-date [PDFium](https://github.com/bblanchon/pdfium-binaries) build

## 📦 Dependencies

- `itext7` — PDF creation and manipulation
- `itext7.bouncy-castle-adapter` — encryption support for password-protected PDFs
- `PDFtoImage` — PDF page rendering (bundles current PDFium and SkiaSharp native libraries)

## 🐛 Troubleshooting

**Application won't start:**
- Ensure you are on Windows 10 or later
- Try right-clicking the `.exe` and selecting "Run as administrator"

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

**John Harold Belalcazar Lozano** — [GitHub](https://github.com/jhbelalc)

## 📞 Support

- **Report Issues**: [GitHub Issues](https://github.com/jhbelalc/1pdf/issues)
- **Discussions**: [GitHub Discussions](https://github.com/jhbelalc/1pdf/discussions)
