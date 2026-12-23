using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Media;
using OpenNetMeter.Localization;
using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.ViewModels;

/// <summary>
/// Read-only summary of a stopped traffic recording, shown in the results dialog, with CSV/JSON/HTML export.
/// </summary>
public sealed class RecordingResultsViewModel : INotifyPropertyChanged
{
    private readonly TrafficRecording recording;
    private readonly DateTime stoppedAt;
    private readonly IFileSaveDialogService fileSaveDialogService;
    private readonly RelayCommand exportCommand;
    private bool isExporting;

    // Internal because TrafficRecording is; the view model itself is public so XAML can bind to it.
    internal RecordingResultsViewModel(
        TrafficRecording recording,
        IProcessIconService processIconService,
        IExternalLinkService externalLinkService,
        IFileSaveDialogService fileSaveDialogService,
        IFileRevealService fileRevealService)
    {
        this.recording = recording;
        stoppedAt = recording.StoppedAt
            ?? throw new ArgumentException("The recording must be stopped before its results are shown.", nameof(recording));
        this.fileSaveDialogService = fileSaveDialogService;
        ExportStatus = new ExportStatusViewModel(fileRevealService);

        DurationText = TrafficRecording.FormatElapsed(recording.GetDuration(stoppedAt));
        TotalDownloadText = ByteSizeFormatter.FormatBytes(recording.TotalDownload);
        TotalUploadText = ByteSizeFormatter.FormatBytes(recording.TotalUpload);

        Rows = [];
        foreach (var process in recording.GetProcesses())
        {
            var row = new HistoryRowViewModel(process.Process, process.DownloadBytes, process.UploadBytes, externalLinkService, processIconService.GetCachedIcon(process.Process) as IImage);
            ProcessIconLoader.Attach(processIconService, process.Process, icon => row.Icon = icon);
            Rows.Add(row);
        }

        exportCommand = new RelayCommand(async () => await ExportAsync(), () => !isExporting);
    }

    public string StartedText => FormatDateTime(recording.StartedAt);
    public string EndedText => stoppedAt.Date == recording.StartedAt.Date
        ? stoppedAt.ToString("t", CultureInfo.CurrentCulture)
        : FormatDateTime(stoppedAt);
    public string DurationText { get; }
    public string AdaptersText => recording.Adapters.Count > 0
        ? string.Join(Strings.Format_ListSeparator, recording.Adapters)
        : Strings.Recording_NoNetwork;
    public string TotalDownloadText { get; }
    public string TotalUploadText { get; }

    public ObservableCollection<HistoryRowViewModel> Rows { get; }
    public bool HasRows => Rows.Count > 0;

    public ExportStatusViewModel ExportStatus { get; }
    public ICommand ExportCommand => exportCommand;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Refreshes the texts built here after the app's language changed.</summary>
    public void RefreshLanguage()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StartedText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EndedText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AdaptersText)));
        ExportStatus.RefreshLanguage();
    }

    private async Task ExportAsync()
    {
        if (isExporting)
            return;

        isExporting = true;
        ExportStatus.Clear();
        exportCommand.RaiseCanExecuteChanged();
        try
        {
            string? path = await fileSaveDialogService.PickSavePathAsync(
                Strings.Recording_ExportDialogTitle,
                $"OpenNetMeter-recording-{recording.StartedAt.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture)}",
                UsageExporter.FileTypes);
            if (string.IsNullOrWhiteSpace(path))
                return;

            ExportStatus.ShowProgress();
            await RecordingExporter.ExportAsync(recording, path);
            ExportStatus.ShowSuccess(Rows.Count, path);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error exporting recording", ex);
            ExportStatus.ShowError();
        }
        finally
        {
            isExporting = false;
            exportCommand.RaiseCanExecuteChanged();
        }
    }

    private static string FormatDateTime(DateTime value) =>
        DisplayDateFormat.DateTime(value);
}
