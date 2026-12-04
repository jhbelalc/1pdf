using _1pdf.Services;

namespace _1pdf;

/// <summary>
/// Non-modal window that displays the full content of a PDF file,
/// one page at a time with navigation and zoom controls.
/// Page sizes are read and each page is rendered on a background
/// thread so a large or damaged file never blocks the main window.
/// </summary>
public class PdfViewerForm : Form
{
    private const int MaxRenderDimension = 4000;
    private const double MinZoom = 1.0;
    private const double MaxZoom = 5.0;
    private const double ZoomStep = 1.25;

    private readonly string _filePath;
    private readonly string? _password;
    private readonly LocalizationService _localization;

    private readonly Panel _scrollPanel;
    private readonly PictureBox _pictureBox;
    private readonly Label _loadingLabel;
    private readonly Button _btnPrev;
    private readonly Button _btnNext;
    private readonly NumericUpDown _pageSelector;
    private readonly Label _pageCountLabel;
    private readonly Button _btnZoomOut;
    private readonly Button _btnZoomIn;
    private readonly Label _zoomLabel;

    private IReadOnlyList<SizeF> _pageSizes = [];
    private bool _rendering;
    private bool _renderQueued;
    private int _currentPage = 1;
    private double _zoom = 1.0;

    public PdfViewerForm(string filePath, LocalizationService localization, string? password = null)
    {
        _filePath = filePath;
        _password = password;
        _localization = localization;

        Text = Path.GetFileName(filePath);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(900, 700);
        MinimumSize = new Size(420, 300);
        KeyPreview = true;

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 36 };

        _btnPrev = new Button { Text = "◀", Width = 32, Height = 26, Left = 8, Top = 5, Enabled = false };
        _btnNext = new Button { Text = "▶", Width = 32, Height = 26, Left = 44, Top = 5, Enabled = false };
        _pageSelector = new NumericUpDown { Minimum = 1, Maximum = 1, Width = 70, Left = 84, Top = 7, Enabled = false };
        _pageCountLabel = new Label { AutoSize = true, Left = 160, Top = 10 };
        _btnZoomOut = new Button { Text = "−", Width = 32, Height = 26, Left = 250, Top = 5, Enabled = false };
        _btnZoomIn = new Button { Text = "+", Width = 32, Height = 26, Left = 286, Top = 5, Enabled = false };
        _zoomLabel = new Label { AutoSize = true, Left = 324, Top = 10, Text = "100%" };

        toolbar.Controls.AddRange(
        [
            _btnPrev, _btnNext, _pageSelector, _pageCountLabel,
            _btnZoomOut, _btnZoomIn, _zoomLabel
        ]);

        _pictureBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };

        _scrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.DarkGray
        };
        _scrollPanel.Controls.Add(_pictureBox);

        _loadingLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 14),
            Text = _localization.GetString("ViewerLoading")
        };

        Controls.Add(_scrollPanel);
        Controls.Add(_loadingLabel);
        Controls.Add(toolbar);
        _loadingLabel.BringToFront();

        _btnPrev.Click += (_, _) => GoToPage(_currentPage - 1);
        _btnNext.Click += (_, _) => GoToPage(_currentPage + 1);
        _pageSelector.ValueChanged += (_, _) => _ = RenderPageAsync((int)_pageSelector.Value);

        _btnZoomIn.Click += (_, _) => SetZoom(_zoom * ZoomStep);
        _btnZoomOut.Click += (_, _) => SetZoom(_zoom / ZoomStep);
        _scrollPanel.Resize += (_, _) => UpdateLayout();
        ResizeEnd += (_, _) => _ = RenderPageAsync(_currentPage);

        MouseWheel += Form_MouseWheel;
        _scrollPanel.MouseWheel += Form_MouseWheel;
        _pictureBox.MouseWheel += Form_MouseWheel;

        KeyDown += Form_KeyDown;

        Shown += async (_, _) => await LoadDocumentAsync();
        FormClosed += (_, _) =>
        {
            _pictureBox.Image?.Dispose();
            _loadingLabel.Font.Dispose();
        };
    }

    private bool IsLoaded => _pageSizes.Count > 0;

    private void GoToPage(int page)
    {
        if (!IsLoaded) return;
        _pageSelector.Value = Math.Clamp(page, 1, _pageSizes.Count);
    }

    private void Form_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.Oemplus or Keys.Add:
                    SetZoom(_zoom * ZoomStep);
                    e.Handled = true;
                    break;
                case Keys.OemMinus or Keys.Subtract:
                    SetZoom(_zoom / ZoomStep);
                    e.Handled = true;
                    break;
                case Keys.D0 or Keys.NumPad0:
                    SetZoom(1.0);
                    e.Handled = true;
                    break;
            }
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.PageDown:
                GoToPage(_currentPage + 1);
                e.Handled = true;
                break;
            case Keys.PageUp:
                GoToPage(_currentPage - 1);
                e.Handled = true;
                break;
            case Keys.Home when !_pageSelector.Focused:
                GoToPage(1);
                e.Handled = true;
                break;
            case Keys.End when !_pageSelector.Focused:
                GoToPage(_pageSizes.Count);
                e.Handled = true;
                break;
            case Keys.Escape:
                Close();
                break;
        }
    }

    private void Form_MouseWheel(object? sender, MouseEventArgs e)
    {
        if (ModifierKeys != Keys.Control) return;
        SetZoom(e.Delta > 0 ? _zoom * ZoomStep : _zoom / ZoomStep);
    }

    private void SetZoom(double zoom)
    {
        if (!IsLoaded) return;

        double newZoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        if (newZoom == _zoom) return;

        _zoom = newZoom;
        _zoomLabel.Text = $"{_zoom * 100:0}%";
        // Rescale the current bitmap immediately for responsiveness,
        // then re-render at the new resolution for sharpness.
        UpdateLayout();
        _ = RenderPageAsync(_currentPage);
    }

    /// <summary>
    /// Sizes the page image to the fit-to-window size multiplied by the
    /// zoom factor, centered when smaller than the viewport.
    /// </summary>
    private void UpdateLayout()
    {
        var image = _pictureBox.Image;
        if (image is null) return;

        var client = _scrollPanel.ClientSize;
        if (client.Width <= 0 || client.Height <= 0) return;

        var fit = PdfRenderService.FitInside(image.Size, client.Width, client.Height);
        int width = (int)(fit.Width * _zoom);
        int height = (int)(fit.Height * _zoom);

        _pictureBox.SuspendLayout();
        _pictureBox.Size = new Size(width, height);
        _pictureBox.Location = new Point(
            Math.Max(0, (client.Width - width) / 2) + _scrollPanel.AutoScrollPosition.X,
            Math.Max(0, (client.Height - height) / 2) + _scrollPanel.AutoScrollPosition.Y);
        _pictureBox.ResumeLayout();
    }

    private async Task LoadDocumentAsync()
    {
        try
        {
            var sizes = await Task.Run(() => PdfRenderService.GetPageSizes(_filePath, _password));
            if (IsDisposed) return;

            if (sizes.Count == 0)
            {
                throw new InvalidDataException();
            }

            _pageSizes = sizes;
            _pageSelector.Maximum = sizes.Count;
            _pageSelector.Enabled = true;
            _btnPrev.Enabled = true;
            _btnNext.Enabled = true;
            _btnZoomIn.Enabled = true;
            _btnZoomOut.Enabled = true;

            await RenderPageAsync(1);
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;

            ShowLoadError(ex);
            Close();
        }
    }

    private async Task RenderPageAsync(int pageNumber)
    {
        if (!IsLoaded) return;

        bool pageChanged = pageNumber != _currentPage;
        _currentPage = pageNumber;

        // Coalesce: if a render is in flight, remember that a newer
        // request exists and let the running loop pick it up.
        if (_rendering)
        {
            _renderQueued = true;
            return;
        }

        _rendering = true;
        try
        {
            do
            {
                _renderQueued = false;
                int page = _currentPage;
                var renderSize = GetRenderSize(page);

                var image = await Task.Run(() =>
                    PdfRenderService.RenderPage(_filePath, page - 1, renderSize.Width, renderSize.Height, _password));

                if (IsDisposed)
                {
                    image.Dispose();
                    return;
                }

                var old = _pictureBox.Image;
                _pictureBox.Image = image;
                old?.Dispose();
                _loadingLabel.Visible = false;
                if (pageChanged)
                {
                    _scrollPanel.AutoScrollPosition = Point.Empty;
                    pageChanged = false;
                }
                UpdateLayout();

                _pageCountLabel.Text = _localization.GetString("LabelPages", page, _pageSizes.Count);
                _btnPrev.Enabled = page > 1;
                _btnNext.Enabled = page < _pageSizes.Count;
            }
            while (_renderQueued);
        }
        catch (Exception ex)
        {
            if (!IsDisposed) ShowLoadError(ex);
        }
        finally
        {
            _rendering = false;
        }
    }

    private void ShowLoadError(Exception ex) =>
        MessageBox.Show(
            this,
            _localization.GetString("ViewerLoadError", _filePath) +
            Environment.NewLine + ex.Message,
            _localization.GetString("ErrorTitle"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);

    /// <summary>
    /// Pixel size to render the page at: the on-screen size at the current
    /// zoom, multiplied by the display DPI scale so text stays sharp,
    /// capped to keep memory usage bounded.
    /// </summary>
    private Size GetRenderSize(int pageNumber)
    {
        var client = _scrollPanel.ClientSize;
        var fit = PdfRenderService.FitInside(
            _pageSizes[pageNumber - 1],
            Math.Max(100, client.Width),
            Math.Max(100, client.Height));

        double scale = _zoom * (DeviceDpi / 96.0);
        int width = (int)(fit.Width * scale);
        int height = (int)(fit.Height * scale);

        if (width > MaxRenderDimension || height > MaxRenderDimension)
        {
            double cap = Math.Min(
                (double)MaxRenderDimension / width,
                (double)MaxRenderDimension / height);
            width = (int)(width * cap);
            height = (int)(height * cap);
        }

        return new Size(Math.Max(1, width), Math.Max(1, height));
    }
}
