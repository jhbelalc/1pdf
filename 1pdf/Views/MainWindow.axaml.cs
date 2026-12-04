using _1pdf.Localization;
using _1pdf.Services;
using _1pdf.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

namespace _1pdf.Views;

public partial class MainWindow : Window, IDialogService
{
    /// <summary>In-process format used to drag a card to a new position.</summary>
    private static readonly DataFormat<PdfItemViewModel> CardFormat =
        DataFormat.CreateInProcessFormat<PdfItemViewModel>("1pdf.card");

    private const double DragThreshold = 6;

    private PointerPressedEventArgs? _pressArgs;
    private PdfItemViewModel? _pressedItem;
    private Border? _pressedCard;
    private Point _pressPoint;
    private PdfItemViewModel? _draggedItem;

    public MainWindow()
    {
        InitializeComponent();

        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);

        Cards.AddHandler(PointerPressedEvent, OnCardPointerPressed);
        Cards.AddHandler(PointerMovedEvent, OnCardPointerMoved);
        Cards.AddHandler(PointerReleasedEvent, OnCardPointerReleased);
        Cards.AddHandler(DoubleTappedEvent, OnCardDoubleTapped);

        ViewerScroll.SizeChanged += (_, _) => UpdateViewerViewport();
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty) UpdateTitleBarInsets();
        };

        UpdateTitleBarInsets();
    }

    private MainWindowViewModel? ViewModel => DataContext as MainWindowViewModel;

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        UpdateTitleBarInsets();
    }

    // ----- Window chrome -------------------------------------------------

    /// <summary>
    /// Keeps the app's own title bar content clear of the system caption
    /// buttons (right side on Windows, traffic lights on the left on macOS).
    /// </summary>
    private void UpdateTitleBarInsets()
    {
        bool extended = IsExtendedIntoWindowDecorations;
        TitleBarBrand.Margin = new Thickness(extended && OperatingSystem.IsMacOS() ? 80 : 16, 0, 0, 0);
        TitleBarActions.Margin = new Thickness(0, 0, extended && OperatingSystem.IsWindows() ? 146 : 12, 0);
    }

    /// <summary>
    /// The app draws its own title bar, so it moves the window itself:
    /// drag to move, double-click to maximize or restore. Buttons in the
    /// bar handle their own presses, so they never start a move.
    /// </summary>
    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        if (e.ClickCount == 2 && CanResize)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        else
        {
            BeginMoveDrag(e);
        }

        e.Handled = true;
    }

    // ----- Keyboard ------------------------------------------------------

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var viewer = ViewModel?.Viewer;
        if (viewer is { IsOpen: true })
        {
            e.Handled = true;
            switch (e.Key)
            {
                case Key.Escape:
                    viewer.CloseCommand.Execute(null);
                    break;
                case Key.Left or Key.PageUp or Key.Up when !ViewerCanScroll(e.Key):
                    _ = viewer.GoToPage(viewer.PageNumber - 1);
                    break;
                case Key.Right or Key.PageDown or Key.Down when !ViewerCanScroll(e.Key):
                    _ = viewer.GoToPage(viewer.PageNumber + 1);
                    break;
                case Key.Home:
                    _ = viewer.GoToPage(1);
                    break;
                case Key.End:
                    _ = viewer.GoToPage(viewer.PageCount);
                    break;
                case Key.Add or Key.OemPlus:
                    viewer.ZoomInCommand.Execute(null);
                    break;
                case Key.Subtract or Key.OemMinus:
                    viewer.ZoomOutCommand.Execute(null);
                    break;
                case Key.D0 or Key.NumPad0:
                    viewer.FitPageCommand.Execute(null);
                    break;
                default:
                    e.Handled = false;
                    break;
            }
        }

        if (!e.Handled) base.OnKeyDown(e);
    }

    /// <summary>
    /// When zoomed in, arrow keys scroll the page instead of flipping it.
    /// </summary>
    private bool ViewerCanScroll(Key key)
    {
        if (key is Key.PageUp or Key.PageDown) return false;
        var extent = ViewerScroll.Extent;
        var viewport = ViewerScroll.Viewport;
        return key is Key.Left or Key.Right
            ? extent.Width > viewport.Width + 1
            : extent.Height > viewport.Height + 1;
    }

    private void UpdateViewerViewport()
    {
        // Leave room for the page margin and shadow.
        ViewModel?.Viewer.SetViewport(ViewerScroll.Bounds.Width - 48, ViewerScroll.Bounds.Height - 48, RenderScaling);
    }

    // ----- Reordering cards ----------------------------------------------

    private static PdfItemViewModel? ItemFrom(object? source) =>
        FindCard(source as Visual)?.DataContext as PdfItemViewModel;

    private static Border? FindCard(Visual? visual)
    {
        for (var v = visual; v is not null; v = v.GetVisualParent())
        {
            if (v is Border b && b.Classes.Contains("card")) return b;
        }
        return null;
    }

    private void OnCardPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _pressedCard = FindCard(e.Source as Visual);
        _pressedItem = _pressedCard?.DataContext as PdfItemViewModel;
        _pressArgs = e;
        _pressPoint = e.GetPosition(this);
    }

    private async void OnCardPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_pressedItem is null || _pressArgs is null || _draggedItem is not null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressedItem = null;
            return;
        }

        var delta = e.GetPosition(this) - _pressPoint;
        if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold) return;

        _draggedItem = _pressedItem;
        var card = _pressedCard;
        card?.Classes.Add("dragging");
        try
        {
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(CardFormat, _draggedItem));
            await DragDrop.DoDragDropAsync(_pressArgs, data, DragDropEffects.Move);
        }
        finally
        {
            card?.Classes.Remove("dragging");
            _draggedItem = null;
            _pressedItem = null;
            _pressArgs = null;
        }
    }

    private void OnCardPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _pressedItem = null;
        _pressArgs = null;
    }

    private void OnCardDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (ItemFrom(e.Source) is { } item) ViewModel?.PreviewCommand.Execute(item);
    }

    // ----- Drag and drop -------------------------------------------------

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;

        if (e.DataTransfer.Contains(CardFormat))
        {
            e.DragEffects = DragDropEffects.Move;
            // Live reorder: the dragged card takes the place of the card under the pointer.
            if (_draggedItem is not null && ItemFrom(e.Source) is { } target && target != _draggedItem)
            {
                vm.Move(_draggedItem, vm.Items.IndexOf(target));
            }
            return;
        }

        if (e.DataTransfer.Contains(DataFormat.File) && !vm.Viewer.IsOpen)
        {
            e.DragEffects = DragDropEffects.Copy;
            vm.IsDragOver = true;
        }
        else
        {
            e.DragEffects = DragDropEffects.None;
        }
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        // DragLeave also fires when moving between child elements; only hide
        // the overlay when the pointer really left the window.
        var p = e.GetPosition(this);
        if (p.X > 0 && p.Y > 0 && p.X < Bounds.Width && p.Y < Bounds.Height) return;
        if (ViewModel is { } vm) vm.IsDragOver = false;
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        var vm = ViewModel;
        if (vm is null) return;
        vm.IsDragOver = false;

        if (e.DataTransfer.Contains(CardFormat)) return;

        var files = e.DataTransfer.TryGetFiles();
        if (files is null) return;
        vm.AddFiles(files.Select(f => f.TryGetLocalPath()).OfType<string>());
    }

    // ----- IDialogService ------------------------------------------------

    /// <summary>
    /// Before the window is shown RenderScaling is still 1, so fall back to
    /// the primary screen's scaling to keep startup thumbnails sharp.
    /// </summary>
    double IDialogService.RenderScaling => Math.Max(RenderScaling, Screens.Primary?.Scaling ?? 1);

    public async Task<IReadOnlyList<string>> PickPdfFilesAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.Instance["OpenFilesTitle"],
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType(Loc.Instance["PdfFiles"])
                {
                    Patterns = ["*.pdf"],
                    MimeTypes = ["application/pdf"],
                    AppleUniformTypeIdentifiers = ["com.adobe.pdf"],
                },
            ],
        });

        return files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }

    public async Task<string?> PickFolderAsync(string? startFolder)
    {
        var start = string.IsNullOrEmpty(startFolder) ? null : await StorageProvider.TryGetFolderFromPathAsync(startFolder);
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = Loc.Instance["ChooseFolderTitle"],
            SuggestedStartLocation = start,
        });

        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    public Task<string?> AskPasswordAsync(string fileName, bool previousAttemptFailed) =>
        new PasswordDialog(fileName, previousAttemptFailed).ShowDialog<string?>(this);

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText) =>
        await new ConfirmDialog(title, message, confirmText).ShowDialog<bool?>(this) == true;

    public Task ShowAboutAsync() => new AboutWindow().ShowDialog(this);
}
