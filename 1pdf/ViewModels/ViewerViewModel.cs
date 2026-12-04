using System.Drawing;
using _1pdf.Localization;
using _1pdf.Services;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace _1pdf.ViewModels;

/// <summary>
/// The in-window page viewer: renders one page at a time, sized to the
/// available space (times the zoom level) at the screen's real pixel density.
/// </summary>
public sealed partial class ViewerViewModel : ObservableObject
{
    private const double MinZoom = 0.5;
    private const double MaxZoom = 4;
    private const int MaxPixels = 8000;

    private string? _path;
    private string? _password;
    private IReadOnlyList<SizeF> _sizes = [];
    private double _viewportWidth;
    private double _viewportHeight;
    private double _scaling = 1;
    private CancellationTokenSource? _renderCts;

    public ViewerViewModel()
    {
        Loc.Instance.CultureChanged += (_, _) => OnPropertyChanged(nameof(PageText));
    }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    public partial int PageNumber { get; set; } = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    public partial int PageCount { get; set; }

    [ObservableProperty]
    public partial Bitmap? Image { get; set; }

    [ObservableProperty]
    public partial double ImageWidth { get; set; }

    [ObservableProperty]
    public partial double ImageHeight { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ZoomText))]
    public partial double Zoom { get; set; } = 1;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => Error is not null;

    public string PageText => Loc.Instance.Format("ViewerPage", PageNumber, PageCount);

    public string ZoomText => $"{Math.Round(Zoom * 100)}%";

    public async Task OpenAsync(PdfItemViewModel item, string? password)
    {
        _path = item.FilePath;
        _password = password;
        Title = item.FileName;
        Error = null;
        Zoom = 1;
        PageNumber = 1;
        PageCount = 0;
        SetImage(null);
        IsOpen = true;
        IsLoading = true;

        try
        {
            string path = _path;
            _sizes = await Task.Run(() => PdfRenderService.GetPageSizes(path, password));
            PageCount = _sizes.Count;
            await RenderAsync();
        }
        catch (Exception ex)
        {
            IsLoading = false;
            Error = Loc.Instance.Format("ViewerError", ex.Message);
        }
    }

    /// <summary>
    /// Called by the view whenever the space available for the page changes.
    /// </summary>
    public void SetViewport(double width, double height, double scaling)
    {
        if (Math.Abs(width - _viewportWidth) < 1 && Math.Abs(height - _viewportHeight) < 1 && scaling == _scaling) return;
        _viewportWidth = width;
        _viewportHeight = height;
        _scaling = scaling;
        if (IsOpen) _ = RenderAsync();
    }

    [RelayCommand]
    private void Close()
    {
        _renderCts?.Cancel();
        IsOpen = false;
        SetImage(null);
        _sizes = [];
        _path = null;
        _password = null;
    }

    private bool CanGoPrevious() => PageNumber > 1;

    private bool CanGoNext() => PageNumber < PageCount;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPage() => GoToPage(PageNumber - 1);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPage() => GoToPage(PageNumber + 1);

    public Task GoToPage(int page)
    {
        page = Math.Clamp(page, 1, Math.Max(1, PageCount));
        if (page == PageNumber) return Task.CompletedTask;
        PageNumber = page;
        return RenderAsync();
    }

    [RelayCommand]
    private Task ZoomIn() => SetZoom(Zoom * 1.25);

    [RelayCommand]
    private Task ZoomOut() => SetZoom(Zoom / 1.25);

    [RelayCommand]
    private Task FitPage() => SetZoom(1);

    private Task SetZoom(double zoom)
    {
        zoom = Math.Clamp(zoom, MinZoom, MaxZoom);
        if (Math.Abs(zoom - Zoom) < 0.001) return Task.CompletedTask;
        Zoom = zoom;
        return RenderAsync();
    }

    private async Task RenderAsync()
    {
        if (_path is null || _sizes.Count == 0 || _viewportWidth < 10 || _viewportHeight < 10) return;

        _renderCts?.Cancel();
        var cts = _renderCts = new CancellationTokenSource();
        string path = _path;
        string? password = _password;
        int pageIndex = PageNumber - 1;

        var (fitWidth, fitHeight) = PdfRenderService.FitInside(
            _sizes[pageIndex], (int)(_viewportWidth * _scaling), (int)(_viewportHeight * _scaling));
        double factor = Math.Min(Zoom, (double)MaxPixels / Math.Max(fitWidth, fitHeight));
        int width = Math.Max(1, (int)(fitWidth * factor));
        int height = Math.Max(1, (int)(fitHeight * factor));

        IsLoading = true;
        try
        {
            // Small debounce so resizing or fast page flipping only renders the last request.
            await Task.Delay(40, cts.Token);
            var bitmap = await Task.Run(() =>
                (Bitmap)PdfRenderService.RenderPage(path, pageIndex, width, height, password).ToBitmap(), cts.Token);

            if (cts.IsCancellationRequested)
            {
                bitmap.Dispose();
                return;
            }

            SetImage(bitmap);
            ImageWidth = width / _scaling;
            ImageHeight = height / _scaling;
            Error = null;
        }
        catch (OperationCanceledException)
        {
            // A newer render request replaced this one.
        }
        catch (Exception ex)
        {
            Error = Loc.Instance.Format("ViewerError", ex.Message);
        }
        finally
        {
            if (!cts.IsCancellationRequested) IsLoading = false;
        }
    }

    private void SetImage(Bitmap? bitmap)
    {
        var old = Image;
        Image = bitmap;
        old?.Dispose();
    }
}
