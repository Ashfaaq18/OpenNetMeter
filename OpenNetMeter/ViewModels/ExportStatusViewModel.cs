using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using OpenNetMeter.Localization;
using OpenNetMeter.PlatformAbstractions;

namespace OpenNetMeter.ViewModels;

/// <summary>
/// Inline feedback for an export: progress, a success message that hides itself after a few seconds
/// (with an "Open folder" action), or a failure that stays until the next export.
/// </summary>
public sealed class ExportStatusViewModel : INotifyPropertyChanged
{
    public static readonly TimeSpan DefaultSuccessDisplayTime = TimeSpan.FromSeconds(5);

    private readonly IFileRevealService fileRevealService;
    private readonly TimeSpan successDisplayTime;
    private readonly RelayCommand revealCommand;
    private CancellationTokenSource? hideCts;
    // Builds the message in the current language; null when there is none.
    private Func<string>? getMessage;
    private bool isError;
    private bool isShown;
    private string? filePath;

    public ExportStatusViewModel(IFileRevealService fileRevealService)
        : this(fileRevealService, DefaultSuccessDisplayTime)
    {
    }

    public ExportStatusViewModel(IFileRevealService fileRevealService, TimeSpan successDisplayTime)
    {
        this.fileRevealService = fileRevealService;
        this.successDisplayTime = successDisplayTime;
        revealCommand = new RelayCommand(Reveal, () => CanReveal);
    }

    public string Message => getMessage?.Invoke() ?? string.Empty;
    public bool IsError => isError;
    public bool IsSuccess => filePath != null && !isError;
    // Cleared messages and the auto-hide both turn this off; the auto-hide keeps the text so the view can fade it out.
    public bool IsVisible => isShown;
    public string? FilePath => filePath;
    public string FileName => filePath == null ? string.Empty : Path.GetFileName(filePath);
    public bool CanReveal => IsSuccess && isShown;
    public ICommand RevealCommand => revealCommand;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void ShowProgress() => Set(() => Strings.Export_InProgress, isError: false, path: null);

    public void ShowSuccess(int rowCount, string path)
    {
        // The file name is shown separately (see FileName) so the view can trim it independently.
        Set(() => Localizer.Format(rowCount == 1 ? Strings.Export_SuccessOne : Strings.Export_Success, rowCount.ToString("N0")), isError: false, path);
        HideAfterDelay();
    }

    public void ShowError() => Set(() => Strings.Export_Failed, isError: true, path: null);

    public void Clear() => Set(null, isError: false, path: null);

    /// <summary>Refreshes the message after the app's language changed.</summary>
    public void RefreshLanguage() => OnPropertyChanged(nameof(Message));

    private void Reveal()
    {
        if (filePath != null)
            fileRevealService.Reveal(filePath);
    }

    private async void HideAfterDelay()
    {
        var cts = new CancellationTokenSource();
        hideCts = cts;
        try
        {
            await Task.Delay(successDisplayTime, cts.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        if (ReferenceEquals(hideCts, cts))
            Hide();
    }

    private void Hide()
    {
        // Message and file path are kept so the text stays rendered while the view fades it out.
        isShown = false;

        OnPropertyChanged(nameof(IsVisible));
        OnPropertyChanged(nameof(CanReveal));
        revealCommand.RaiseCanExecuteChanged();
    }

    private void Set(Func<string>? newMessage, bool isError, string? path)
    {
        // Any new state replaces a pending auto-hide.
        hideCts?.Cancel();
        hideCts = null;

        getMessage = newMessage;
        this.isError = isError;
        filePath = path;
        isShown = newMessage != null;

        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(IsError));
        OnPropertyChanged(nameof(IsSuccess));
        OnPropertyChanged(nameof(IsVisible));
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(CanReveal));
        revealCommand.RaiseCanExecuteChanged();
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
