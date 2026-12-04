using _1pdf.Models;
using _1pdf.Services;

namespace _1pdf;

/// <summary>
/// Main window. Responsible only for UI wiring and state reflection.
/// Business logic lives in Services/ and Models/.
/// </summary>
public partial class Form1 : Form
{
    // Custom drag format used to reorder items inside the list. The
    // dragged index lives in a field, so no object is serialized.
    private const string ReorderDragFormat = "1pdf.reorder";

    private readonly PdfFileList _fileList = new();
    private readonly PdfMergeService _mergeService = new();
    private readonly LocalizationService _localization = new();
    private readonly PdfPasswordStore _passwords = new();
    private readonly Font _promptFont = new("Segoe UI", 12f);

    private int _totalPages;
    private bool _busy;
    private FormWindowState _lastWindowState;

    // Output path the user already confirmed in the Save dialog, so the
    // overwrite question is not asked twice for the same file.
    private string? _confirmedOutputPath;

    // Drag-to-reorder state: index being dragged and where the
    // mouse went down, so a drag only starts past the threshold.
    private int _mouseDownIndex = -1;
    private int _draggingIndex = -1;
    private Point _dragStart;

    public Form1()
    {
        InitializeComponent();
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        // Use the app icon (already sized for small rendering)
        // on the About button, like the other buttons' icons.
        if (Icon is not null)
        {
            using var appIcon = new Icon(Icon, new Size(24, 24));
            btnAbout.Image = appIcon.ToBitmap();
        }

        InitializeLanguageSelector();
        ApplyLocalization();

        listBox1.AllowDrop = true;
        listBox1.DragEnter += ListBox1_DragOver;
        listBox1.DragOver += ListBox1_DragOver;
        listBox1.DragDrop += ListBox1_DragDrop;
        listBox1.SelectedIndexChanged += listBox1_SelectedIndexChanged;
        listBox1.MouseDoubleClick += OpenViewer_DoubleClick;
        listBox1.MouseDown += ListBox1_MouseDown;
        listBox1.MouseMove += ListBox1_MouseMove;
        listBox1.MouseUp += (_, _) => _mouseDownIndex = -1;
        listBox1.KeyDown += ListBox1_KeyDown;
        pictureBox1.DoubleClick += OpenViewer_DoubleClick;
        txtnombre.TextChanged += (_, _) => _confirmedOutputPath = null;

        // Re-render the preview at the new size so it stays sharp.
        _lastWindowState = WindowState;
        ResizeEnd += (_, _) => RefreshPreview();
        SizeChanged += (_, _) =>
        {
            if (WindowState != _lastWindowState)
            {
                _lastWindowState = WindowState;
                RefreshPreview();
            }
        };

        FormClosing += (_, e) => e.Cancel = _busy;
        FormClosed += (_, _) =>
        {
            pictureBox1.Image?.Dispose();
            _promptFont.Dispose();
        };
    }

    #region Localization

    private void InitializeLanguageSelector()
    {
        comboBoxLanguage.Items.AddRange(["English", "Español"]);
        comboBoxLanguage.SelectedIndex = _localization.IsSpanish ? 1 : 0;

        comboBoxLanguage.SelectedIndexChanged += (_, _) =>
        {
            string culture = comboBoxLanguage.SelectedIndex == 0 ? "en-US" : "es-ES";
            _localization.SetCulture(culture);
            ApplyLocalization();
        };
    }

    private void ApplyLocalization()
    {
        Text = _localization.GetString("FormTitle");
        btnRemove.Text = _localization.GetString("ButtonRemove");
        btnArriba.Text = _localization.GetString("ButtonUp");
        btnAbajo.Text = _localization.GetString("ButtonDown");
        lblNombre.Text = _localization.GetString("LabelName");
        btnSelectFiles.Text = _localization.GetString("ButtonSelectFiles");
        btnGenerar.Text = _localization.GetString(_busy ? "Merging" : "ButtonGenerate");
        btnAbout.Text = _localization.GetString("AboutTitle");
        UpdatePageLabel();
        // Repaint so the "select a PDF" prompt drawn in
        // pictureBox1_Paint picks up the new language.
        pictureBox1.Invalidate();
    }

    private void btnAbout_Click(object? sender, EventArgs e)
    {
        using var about = new AboutForm(_localization);
        about.ShowDialog(this);
    }

    #endregion

    #region File list management

    private void RefreshListBox(params int[] selectedIndices)
    {
        listBox1.BeginUpdate();
        try
        {
            listBox1.Items.Clear();
            foreach (string file in _fileList.Files)
            {
                listBox1.Items.Add(file);
            }

            foreach (int index in selectedIndices)
            {
                if (index >= 0 && index < listBox1.Items.Count)
                {
                    listBox1.SetSelected(index, true);
                }
            }
        }
        finally
        {
            listBox1.EndUpdate();
        }

        if (listBox1.SelectedIndices.Count == 0)
        {
            ClearPreview();
        }
    }

    private void ListBox1_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete)
        {
            btnRemove_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.A)
        {
            listBox1.BeginUpdate();
            for (int i = 0; i < listBox1.Items.Count; i++)
            {
                listBox1.SetSelected(i, true);
            }
            listBox1.EndUpdate();
            e.SuppressKeyPress = true;
        }
    }

    private void ListBox1_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _mouseDownIndex = listBox1.IndexFromPoint(e.Location);
        _dragStart = e.Location;
    }

    private void ListBox1_MouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || _mouseDownIndex < 0) return;

        // Only start dragging once the mouse leaves the system drag
        // rectangle, so plain clicks and double-clicks keep working.
        var dragSize = SystemInformation.DragSize;
        if (Math.Abs(e.X - _dragStart.X) < dragSize.Width &&
            Math.Abs(e.Y - _dragStart.Y) < dragSize.Height)
        {
            return;
        }

        _draggingIndex = _mouseDownIndex;
        _mouseDownIndex = -1;
        try
        {
            listBox1.DoDragDrop(new DataObject(ReorderDragFormat, ReorderDragFormat), DragDropEffects.Move);
        }
        finally
        {
            _draggingIndex = -1;
        }
    }

    private void ListBox1_DragOver(object? sender, DragEventArgs e)
    {
        if (_busy)
        {
            e.Effect = DragDropEffects.None;
        }
        else if (_draggingIndex >= 0 && e.Data?.GetDataPresent(ReorderDragFormat) == true)
        {
            e.Effect = DragDropEffects.Move;
        }
        else if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            e.Effect = DragDropEffects.Copy;
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void ListBox1_DragDrop(object? sender, DragEventArgs e)
    {
        if (_busy || e.Data is null) return;

        if (_draggingIndex >= 0 && e.Data.GetDataPresent(ReorderDragFormat))
        {
            int toIndex = listBox1.IndexFromPoint(listBox1.PointToClient(new Point(e.X, e.Y)));

            // Dropping below the last item moves it to the end.
            if (toIndex < 0) toIndex = _fileList.Count - 1;

            int newIndex = _fileList.Move(_draggingIndex, toIndex);
            RefreshListBox(newIndex);
        }
        else if (e.Data.GetData(DataFormats.FileDrop) is string[] dropped)
        {
            AddDroppedPaths(dropped);
        }
    }

    /// <summary>
    /// Adds dropped PDF files and the PDFs found directly inside any
    /// dropped folder. Warns once when non-PDF files were ignored.
    /// </summary>
    private void AddDroppedPaths(IEnumerable<string> dropped)
    {
        var files = new List<string>();
        bool ignoredSome = false;

        foreach (string path in dropped)
        {
            if (Directory.Exists(path))
            {
                files.AddRange(Directory
                    .EnumerateFiles(path, "*.pdf", SearchOption.TopDirectoryOnly)
                    .Order(StringComparer.CurrentCultureIgnoreCase));
            }
            else if (PdfFileList.IsPdf(path))
            {
                files.Add(path);
            }
            else
            {
                ignoredSome = true;
            }
        }

        AddFiles(files);

        if (ignoredSome)
        {
            MessageBox.Show(
                this,
                _localization.GetString("SomeFilesIgnored"),
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    private void btnSelectFiles_Click(object? sender, EventArgs e)
    {
        using var openFileDialog = new OpenFileDialog
        {
            Filter = _localization.GetString("PdfFileFilter"),
            Multiselect = true,
        };

        if (openFileDialog.ShowDialog(this) == DialogResult.OK)
        {
            AddFiles(openFileDialog.FileNames);
        }
    }

    /// <summary>
    /// Adds files to the list, prompting for the password of any
    /// protected PDF. Files whose password prompt is cancelled are
    /// not added, so preview and merge never hit password errors.
    /// </summary>
    private void AddFiles(IEnumerable<string> paths)
    {
        var added = _fileList.AddRange(paths);

        foreach (string file in added)
        {
            if (!TryEnsurePassword(file))
            {
                _fileList.Remove(file);
                MessageBox.Show(
                    this,
                    _localization.GetString("FileNotAdded", Path.GetFileName(file)),
                    _localization.GetString("PasswordTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        // Keep the current selection when appending files.
        var selected = listBox1.SelectedIndices.Cast<int>().ToArray();
        RefreshListBox(selected);
    }

    /// <summary>
    /// Verifies the file can be opened, asking the user for a password
    /// when it is protected. Passwords live only in the in-memory store
    /// for this session, so a file already unlocked (even after being
    /// removed and re-added) is not asked again. Returns false when the
    /// user cancels the prompt.
    /// </summary>
    private bool TryEnsurePassword(string filePath)
    {
        bool previousAttemptFailed = false;

        while (true)
        {
            try
            {
                if (PdfRenderService.CanOpen(filePath, _passwords.Get(filePath)))
                {
                    return true;
                }
            }
            catch
            {
                // Not a password problem (corrupt file, I/O error, ...):
                // let it surface through the preview/merge error handling.
                return true;
            }

            using var prompt = new PasswordPromptForm(
                Path.GetFileName(filePath), previousAttemptFailed, _localization);
            if (prompt.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }

            _passwords.Set(filePath, prompt.Password);
            previousAttemptFailed = true;
        }
    }

    private void btnRemove_Click(object? sender, EventArgs e)
    {
        if (_busy || listBox1.SelectedIndices.Count == 0) return;

        // Remove from the highest index down so the remaining
        // indices stay valid while deleting.
        var indices = listBox1.SelectedIndices.Cast<int>().OrderDescending().ToList();
        foreach (int index in indices)
        {
            _fileList.RemoveAt(index);
        }

        // Select the item that now occupies the first removed position,
        // so several files can be removed in a row with the keyboard.
        int next = Math.Min(indices[^1], _fileList.Count - 1);
        RefreshListBox(next);
    }

    private void btnArriba_Click(object? sender, EventArgs e)
    {
        if (listBox1.SelectedIndices.Count != 1) return;

        int newIndex = _fileList.MoveUp(listBox1.SelectedIndex);
        RefreshListBox(newIndex);
    }

    private void btnAbajo_Click(object? sender, EventArgs e)
    {
        if (listBox1.SelectedIndices.Count != 1) return;

        int newIndex = _fileList.MoveDown(listBox1.SelectedIndex);
        RefreshListBox(newIndex);
    }

    #endregion

    #region Output name

    private void btnArchivo_Click(object? sender, EventArgs e)
    {
        string current = NormalizeOutputText(txtnombre.Text);
        string? initialDir = null;
        string fileName = _localization.GetString("DefaultOutputFileName");

        try
        {
            if (current.Length > 0 && Path.IsPathFullyQualified(current))
            {
                initialDir = Path.GetDirectoryName(current);
                fileName = Path.GetFileName(current);
            }
            else if (_fileList.Count > 0)
            {
                initialDir = Path.GetDirectoryName(_fileList.Files[0]);
            }
        }
        catch (ArgumentException)
        {
            // Invalid text in the box: fall back to the defaults.
        }

        using var saveFileDialog = new SaveFileDialog
        {
            Filter = _localization.GetString("PdfFileFilter"),
            Title = _localization.GetString("SaveDialogTitle"),
            FileName = fileName,
            DefaultExt = "pdf",
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (initialDir is not null && Directory.Exists(initialDir))
        {
            saveFileDialog.InitialDirectory = initialDir;
        }

        if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
        {
            txtnombre.Text = saveFileDialog.FileName;
            // Set after the text so TextChanged does not clear it.
            _confirmedOutputPath = saveFileDialog.FileName;
        }
    }

    private void lblNombre_Click(object? sender, EventArgs e)
    {
        if (_fileList.Count <= 1)
        {
            MessageBox.Show(
                this,
                _localization.GetString("NotSelected"),
                _localization.GetString("ErrorNotSelected"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Stop);
            return;
        }

        txtnombre.Text = _fileList.BuildDefaultOutputName();
    }

    /// <summary>
    /// The text box is multi-line to show long paths, so strip line
    /// breaks and surrounding quotes a paste may have brought in.
    /// </summary>
    private static string NormalizeOutputText(string text) =>
        text.ReplaceLineEndings(string.Empty).Trim().Trim('"').Trim();

    /// <summary>
    /// Turns the text box content into a full output path: relative names
    /// go next to the first file and ".pdf" is appended when missing.
    /// Returns null (after telling the user why) when it is not usable.
    /// </summary>
    private string? ResolveOutputPath()
    {
        string text = NormalizeOutputText(txtnombre.Text);
        if (text.Length == 0)
        {
            ShowStop("MissingParameterMessage", "MissingParameterTitle");
            return null;
        }

        try
        {
            if (!Path.IsPathFullyQualified(text))
            {
                string baseDir = Path.GetDirectoryName(_fileList.Files[0]) ?? Environment.CurrentDirectory;
                text = Path.Combine(baseDir, text);
            }

            if (!PdfFileList.IsPdf(text))
            {
                text += ".pdf";
            }

            string fullPath = Path.GetFullPath(text);
            string? directory = Path.GetDirectoryName(fullPath);
            string fileName = Path.GetFileName(fullPath);

            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory) ||
                fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                ShowStop("InvalidOutputPath", "MissingParameterTitle");
                return null;
            }

            return fullPath;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            ShowStop("InvalidOutputPath", "MissingParameterTitle");
            return null;
        }
    }

    private void ShowStop(string messageKey, string titleKey) =>
        MessageBox.Show(
            this,
            _localization.GetString(messageKey),
            _localization.GetString(titleKey),
            MessageBoxButtons.OK,
            MessageBoxIcon.Stop);

    #endregion

    #region Merge

    private async void btnGenerar_Click(object? sender, EventArgs e)
    {
        if (_busy) return;

        if (_fileList.Count <= 1)
        {
            ShowStop("NotSelected", "ErrorTitle");
            return;
        }

        string? outputFile = ResolveOutputPath();
        if (outputFile is null) return;

        if (_fileList.Files.Any(f => PdfMergeService.IsSamePath(f, outputFile)))
        {
            ShowStop("OutputIsInput", "ErrorTitle");
            return;
        }

        bool alreadyConfirmed = _confirmedOutputPath is not null &&
            PdfMergeService.IsSamePath(_confirmedOutputPath, outputFile);
        if (File.Exists(outputFile) && !alreadyConfirmed &&
            MessageBox.Show(
                this,
                _localization.GetString("OverwriteConfirm", outputFile),
                _localization.GetString("OverwriteTitle"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        txtnombre.Text = outputFile;
        // Snapshot the list so the background merge never sees changes.
        var files = _fileList.Files.ToArray();

        SetBusy(true);
        try
        {
            await _mergeService.MergeAsync(files, outputFile, _passwords.Get);

            MessageBox.Show(
                this,
                _localization.GetString("FileCreatedSuccess", outputFile),
                _localization.GetString("SuccessTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                _localization.GetString("FileCreationError", outputFile) +
                Environment.NewLine + ex.Message,
                _localization.GetString("ErrorTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UseWaitCursor = busy;
        foreach (Control control in new Control[]
                 {
                     listBox1, btnSelectFiles, btnRemove, btnArriba, btnAbajo,
                     txtnombre, btnArchivo, lblNombre, btnGenerar, comboBoxLanguage
                 })
        {
            control.Enabled = !busy;
        }
        btnGenerar.Text = _localization.GetString(busy ? "Merging" : "ButtonGenerate");
    }

    #endregion

    #region Preview

    private void OpenViewer_DoubleClick(object? sender, EventArgs e)
    {
        if (listBox1.SelectedItems.Count != 1 || listBox1.SelectedItem is not string file) return;

        var viewer = new PdfViewerForm(file, _localization, _passwords.Get(file));
        viewer.Show();
    }

    private void listBox1_SelectedIndexChanged(object? sender, EventArgs e)
    {
        // Preview only applies to a single selected file; with a
        // multi-selection (or none) the preview area shows the prompt.
        if (listBox1.SelectedItems.Count != 1 || listBox1.SelectedItem is not string file)
        {
            ClearPreview();
            return;
        }

        if (numericUpDownPage.Value != 1)
        {
            // Triggers numericUpDownPage_ValueChanged, which renders page 1.
            numericUpDownPage.Value = 1;
        }
        else
        {
            ShowPreview(file, 1);
        }
    }

    private void numericUpDownPage_ValueChanged(object? sender, EventArgs e) => RefreshPreview();

    private void RefreshPreview()
    {
        if (listBox1.SelectedItems.Count == 1 && listBox1.SelectedItem is string file)
        {
            ShowPreview(file, (int)numericUpDownPage.Value);
        }
    }

    private void ClearPreview()
    {
        SetPreviewImage(null);
        _totalPages = 0;
        UpdatePageLabel();
    }

    private void SetPreviewImage(Image? image)
    {
        var old = pictureBox1.Image;
        pictureBox1.Image = image;
        old?.Dispose();
        pictureBox1.Invalidate();
    }

    private void ShowPreview(string filePath, int pageNumber)
    {
        if (pictureBox1.Width <= 0 || pictureBox1.Height <= 0) return;

        try
        {
            var result = PdfRenderService.RenderPreview(
                filePath, pageNumber, pictureBox1.Width, pictureBox1.Height,
                _passwords.Get(filePath));

            _totalPages = result.TotalPages;
            numericUpDownPage.Maximum = Math.Max(1, result.TotalPages);
            UpdatePageLabel();

            if (!result.IsValidPage)
            {
                MessageBox.Show(
                    this,
                    _localization.GetString("TextInvalidPage"),
                    _localization.GetString("ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            SetPreviewImage(result.Image);
        }
        catch (Exception ex)
        {
            ClearPreview();
            MessageBox.Show(
                this,
                _localization.GetString("PreviewError", ex.Message),
                _localization.GetString("ErrorTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void UpdatePageLabel()
    {
        label1.Text = _totalPages > 0
            ? _localization.GetString("LabelPages", (int)numericUpDownPage.Value, _totalPages)
            : string.Empty;
    }

    private void pictureBox1_Paint(object? sender, PaintEventArgs e)
    {
        if (pictureBox1.Image is not null) return;

        TextRenderer.DrawText(
            e.Graphics,
            _localization.GetString("TextSelectPreview"),
            _promptFont,
            pictureBox1.ClientRectangle,
            SystemColors.GrayText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    #endregion
}
