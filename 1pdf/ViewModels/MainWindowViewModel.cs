using System.Collections.ObjectModel;
using System.Collections.Specialized;
using _1pdf.Localization;
using _1pdf.Models;
using _1pdf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace _1pdf.ViewModels;

/// <summary>
/// State and actions of the main window: the ordered PDF cards, the output
/// settings, the merge itself and the result notification.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly IDialogService _dialogs;
    private readonly PdfFileList _files = new();
    private readonly PdfPasswordStore _passwords = new();
    private readonly PdfMergeService _merger = new();
    private CancellationTokenSource? _toastCts;
    private bool _outputNameEdited;
    private bool _outputFolderChosen;
    private bool _settingOutputName;

    public MainWindowViewModel(AppSettings settings, IDialogService dialogs)
    {
        _settings = settings;
        _dialogs = dialogs;
        OpenWhenDone = settings.OpenWhenDone;
        Items.CollectionChanged += OnItemsChanged;
        Loc.Instance.CultureChanged += (_, _) => RefreshTexts();
    }

    public ObservableCollection<PdfItemViewModel> Items { get; } = [];

    public ViewerViewModel Viewer { get; } = new();

    public bool HasFiles => Items.Count > 0;

    public int TotalPages => Items.Sum(i => i.PageCount);

    public string Summary => Loc.Instance.Format("FilesSummary", Items.Count, TotalPages,
        Shell.FormatSize(Items.Sum(i => i.SizeBytes), Loc.Instance.Culture));

    public string MergeButtonText => IsBusy
        ? Loc.Instance["Merging"]
        : Items.Count < 2 ? Loc.Instance["MergeNeedTwo"] : Loc.Instance.Format("MergeButton", TotalPages);

    public bool CanMerge => Items.Count >= 2 && !IsBusy;

    [ObservableProperty]
    public partial string OutputName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OutputFolderDisplay))]
    public partial string OutputFolder { get; set; } =
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    public string OutputFolderDisplay =>
        string.IsNullOrEmpty(OutputFolder) ? "…" : Path.GetFileName(Path.TrimEndingDirectorySeparator(OutputFolder)) is { Length: > 0 } name
            ? name
            : OutputFolder;

    [ObservableProperty]
    public partial bool OpenWhenDone { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMerge), nameof(MergeButtonText))]
    [NotifyCanExecuteChangedFor(nameof(MergeCommand))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool IsDragOver { get; set; }

    // Notification shown at the bottom of the file area.
    [ObservableProperty]
    public partial bool IsToastVisible { get; set; }

    [ObservableProperty]
    public partial bool ToastIsError { get; set; }

    [ObservableProperty]
    public partial string ToastTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? ToastMessage { get; set; }

    [ObservableProperty]
    public partial string? LastOutputPath { get; set; }

    public bool ToastHasActions => !ToastIsError && LastOutputPath is not null;

    public AppTheme Theme => _settings.Theme;

    partial void OnOutputNameChanged(string value)
    {
        if (!_settingOutputName) _outputNameEdited = !string.IsNullOrWhiteSpace(value);
    }

    partial void OnOpenWhenDoneChanged(bool value)
    {
        _settings.OpenWhenDone = value;
        _settings.Save();
    }

    partial void OnToastIsErrorChanged(bool value) => OnPropertyChanged(nameof(ToastHasActions));

    partial void OnLastOutputPathChanged(string? value) => OnPropertyChanged(nameof(ToastHasActions));

    // ----- Adding files --------------------------------------------------

    /// <summary>
    /// Adds PDFs (and the PDFs inside dropped folders) to the end of the list.
    /// Non-PDF files are reported once; duplicates are skipped silently.
    /// </summary>
    public void AddFiles(IEnumerable<string> paths)
    {
        var candidates = new List<string>();
        int ignored = 0;

        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                try
                {
                    candidates.AddRange(Directory.EnumerateFiles(path)
                        .Where(PdfFileList.IsPdf)
                        .Order(StringComparer.CurrentCultureIgnoreCase));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    ignored++;
                }
            }
            else if (PdfFileList.IsPdf(path))
            {
                candidates.Add(path);
            }
            else if (!string.IsNullOrWhiteSpace(path))
            {
                ignored++;
            }
        }

        foreach (var added in _files.AddRange(candidates))
        {
            var item = new PdfItemViewModel(added, this);
            item.PropertyChanged += OnItemPropertyChanged;
            Items.Add(item);
            _ = item.LoadAsync(_passwords.Get(added), _dialogs.RenderScaling);
        }

        if (ignored > 0)
        {
            ShowToast(isError: true, Loc.Instance.Format("SomeFilesIgnored", ignored), null);
        }
    }

    [RelayCommand]
    private async Task ChooseFiles()
    {
        AddFiles(await _dialogs.PickPdfFilesAsync());
    }

    // ----- Ordering ------------------------------------------------------

    /// <summary>
    /// Moves a card to a new position (used by drag and drop).
    /// </summary>
    public void Move(PdfItemViewModel item, int newIndex)
    {
        int oldIndex = Items.IndexOf(item);
        if (oldIndex < 0) return;
        newIndex = Math.Clamp(newIndex, 0, Items.Count - 1);
        if (newIndex == oldIndex) return;

        _files.Move(oldIndex, newIndex);
        Items.Move(oldIndex, newIndex);
    }

    [RelayCommand]
    private void MoveFirst(PdfItemViewModel item) => Move(item, 0);

    [RelayCommand]
    private void MoveLast(PdfItemViewModel item) => Move(item, Items.Count - 1);

    [RelayCommand]
    private void SortByName()
    {
        var sorted = Items.OrderBy(i => i.FileName, StringComparer.CurrentCultureIgnoreCase).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            Move(sorted[i], i);
        }
    }

    [RelayCommand]
    private void Remove(PdfItemViewModel item)
    {
        _files.Remove(item.FilePath);
        item.PropertyChanged -= OnItemPropertyChanged;
        Items.Remove(item);
        item.Dispose();
    }

    [RelayCommand]
    private void ClearAll()
    {
        foreach (var item in Items.ToList())
        {
            Remove(item);
        }
        _outputNameEdited = false;
        IsToastVisible = false;
    }

    // ----- Protected files and preview -----------------------------------

    [RelayCommand]
    private async Task Unlock(PdfItemViewModel item)
    {
        bool failed = false;
        while (true)
        {
            string? password = await _dialogs.AskPasswordAsync(item.FileName, failed);
            if (password is null) return;

            bool ok = await Task.Run(() => PdfRenderService.CanOpen(item.FilePath, password));
            if (ok)
            {
                _passwords.Set(item.FilePath, password);
                await item.LoadAsync(password, _dialogs.RenderScaling);
                return;
            }

            failed = true;
        }
    }

    [RelayCommand]
    private async Task Preview(PdfItemViewModel item)
    {
        if (item.IsLocked)
        {
            await Unlock(item);
            if (item.IsLocked) return;
        }

        await Viewer.OpenAsync(item, _passwords.Get(item.FilePath));
    }

    // ----- Output and merge ----------------------------------------------

    [RelayCommand]
    private async Task ChangeFolder()
    {
        var folder = await _dialogs.PickFolderAsync(OutputFolder);
        if (folder is null) return;
        OutputFolder = folder;
        _outputFolderChosen = true;
    }

    [RelayCommand(CanExecute = nameof(CanMerge))]
    private async Task Merge()
    {
        if (Items.Any(i => i.IsLocked))
        {
            ShowToast(isError: true, Loc.Instance["UnlockFirst"], null);
            return;
        }

        string name = OutputName.Trim();
        if (!name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name += ".pdf";
        if (name.Length <= 4 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            ShowToast(isError: true, Loc.Instance["InvalidOutputName"], null);
            return;
        }

        string output = Path.Combine(OutputFolder, name);
        if (Items.Any(i => PdfMergeService.IsSamePath(i.FilePath, output)))
        {
            ShowToast(isError: true, Loc.Instance["OutputIsInput"], null);
            return;
        }

        if (File.Exists(output) && !await _dialogs.ConfirmAsync(
                Loc.Instance["OverwriteTitle"], Loc.Instance.Format("OverwriteConfirm", name), Loc.Instance["Replace"]))
        {
            return;
        }

        IsBusy = true;
        IsToastVisible = false;
        try
        {
            await _merger.MergeAsync(Items.Select(i => i.FilePath).ToList(), output, _passwords.Get);
            LastOutputPath = output;
            ShowToast(isError: false, Loc.Instance["MergeDone"], name);
            if (OpenWhenDone) Shell.Open(output);
        }
        catch (Exception ex)
        {
            ShowToast(isError: true, Loc.Instance["MergeFailed"], ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenOutput()
    {
        if (LastOutputPath is not null && File.Exists(LastOutputPath)) Shell.Open(LastOutputPath);
    }

    [RelayCommand]
    private void RevealOutput()
    {
        if (LastOutputPath is not null) Shell.Reveal(LastOutputPath);
    }

    [RelayCommand]
    private void DismissToast() => IsToastVisible = false;

    private void ShowToast(bool isError, string title, string? message)
    {
        if (isError) LastOutputPath = null;
        ToastIsError = isError;
        ToastTitle = title;
        ToastMessage = message;
        IsToastVisible = true;

        _toastCts?.Cancel();
        var cts = _toastCts = new CancellationTokenSource();
        _ = HideToastLaterAsync(cts.Token);
    }

    private async Task HideToastLaterAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            IsToastVisible = false;
        }
        catch (OperationCanceledException)
        {
            // A newer notification took over.
        }
    }

    // ----- Preferences ---------------------------------------------------

    [RelayCommand]
    private void SetTheme(AppTheme theme)
    {
        _settings.Theme = theme;
        _settings.Save();
        App.ApplyTheme(theme);
        OnPropertyChanged(nameof(Theme));
    }

    [RelayCommand]
    private void SetLanguage(string culture)
    {
        _settings.Language = culture;
        _settings.Save();
        Loc.Instance.SetCulture(culture);
    }

    [RelayCommand]
    private Task About() => _dialogs.ShowAboutAsync();

    // ----- Bookkeeping ---------------------------------------------------

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            Items[i].Number = i + 1;
        }

        UpdateSuggestedOutput();
        OnPropertyChanged(nameof(HasFiles));
        RefreshTexts();
        MergeCommand.NotifyCanExecuteChanged();
    }

    private void OnItemPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PdfItemViewModel.PageCount)) RefreshTexts();
    }

    private void RefreshTexts()
    {
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(MergeButtonText));
        OnPropertyChanged(nameof(CanMerge));
    }

    /// <summary>
    /// Until the user types a name or picks a folder, the output follows
    /// the first file: same folder, "_1PDF-" + its name.
    /// </summary>
    private void UpdateSuggestedOutput()
    {
        string suggestion = _files.BuildDefaultOutputName();
        if (string.IsNullOrEmpty(suggestion)) return;

        if (!_outputFolderChosen)
        {
            OutputFolder = Path.GetDirectoryName(suggestion) ?? OutputFolder;
        }

        if (!_outputNameEdited)
        {
            _settingOutputName = true;
            OutputName = Path.GetFileNameWithoutExtension(suggestion);
            _settingOutputName = false;
        }
    }
}
