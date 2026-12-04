using _1pdf.Localization;
using _1pdf.Services;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace _1pdf.ViewModels;

/// <summary>
/// One PDF card in the merge list: file facts plus its first-page thumbnail.
/// </summary>
public sealed partial class PdfItemViewModel : ObservableObject, IDisposable
{
    /// <summary>Thumbnail box in device-independent pixels.</summary>
    public const int ThumbnailWidth = 148;
    public const int ThumbnailHeight = 192;

    public PdfItemViewModel(string filePath, MainWindowViewModel owner)
    {
        FilePath = filePath;
        Owner = owner;
        try { SizeBytes = new FileInfo(filePath).Length; } catch (IOException) { }
        Loc.Instance.CultureChanged += OnCultureChanged;
    }

    public string FilePath { get; }

    /// <summary>
    /// The list this card belongs to; card buttons and menus bind to its commands.
    /// </summary>
    public MainWindowViewModel Owner { get; }

    public string FileName => Path.GetFileName(FilePath);

    public long SizeBytes { get; }

    [ObservableProperty]
    public partial int Number { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial int PageCount { get; set; }

    [ObservableProperty]
    public partial Bitmap? Thumbnail { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial bool IsLocked { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details), nameof(HasError))]
    public partial string? Error { get; set; }

    public bool HasError => Error is not null;

    public string Details
    {
        get
        {
            var loc = Loc.Instance;
            string size = Shell.FormatSize(SizeBytes, loc.Culture);
            if (IsLocked) return loc["Locked"];
            if (HasError) return loc["NoPreview"];
            return PageCount == 1 ? loc.Format("OnePageAndSize", size) : loc.Format("PagesAndSize", PageCount, size);
        }
    }

    /// <summary>
    /// Reads the page count and renders the first page. Marks the item as
    /// locked when the file needs a password that is not known yet.
    /// </summary>
    public async Task LoadAsync(string? password, double renderScaling)
    {
        IsLoading = true;
        Error = null;
        try
        {
            int width = (int)Math.Ceiling(ThumbnailWidth * renderScaling);
            int height = (int)Math.Ceiling(ThumbnailHeight * renderScaling);

            var (locked, pages, bitmap) = await Task.Run(() =>
            {
                if (!PdfRenderService.CanOpen(FilePath, password))
                {
                    return (true, 0, (Bitmap?)null);
                }

                var preview = PdfRenderService.RenderPreview(FilePath, 1, width, height, password);
                return (false, preview.TotalPages, (Bitmap?)preview.Image?.ToBitmap());
            });

            IsLocked = locked;
            PageCount = pages;
            var old = Thumbnail;
            Thumbnail = bitmap;
            old?.Dispose();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OnCultureChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(Details));

    public void Dispose()
    {
        Loc.Instance.CultureChanged -= OnCultureChanged;
        Thumbnail?.Dispose();
        Thumbnail = null;
    }
}
