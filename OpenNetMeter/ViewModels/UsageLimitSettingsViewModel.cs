using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using OpenNetMeter.Models;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.ViewModels;

/// <summary>
/// The Settings page's usage limit card. The switches and lists apply at once. The number boxes don't: they report
/// every keystroke, and "5" on the way to "50" would be a limit that is already exceeded. They edit the *Input
/// properties, which take effect in <see cref="CommitInputs"/> (Enter, leaving the box, the arrows).
/// </summary>
public sealed class UsageLimitSettingsViewModel : INotifyPropertyChanged
{
    private readonly AppSettings settings;
    private readonly Action save;
    private string connectedProfile = string.Empty;
    private bool isRebuildingProfiles;
    private decimal? amountInput;
    private decimal? resetDayInput;
    private decimal? warningPercentInput;
    private string statusText = string.Empty;

    public UsageLimitSettingsViewModel()
        : this(SettingsManager.Current, SettingsManager.Save)
    {
    }

    internal UsageLimitSettingsViewModel(AppSettings settings, Action save)
    {
        this.settings = settings;
        this.save = save;
        ResetInputs();
        ApplyProfiles([]);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The limit changed and was saved.</summary>
    public event Action? Changed;

    internal UsageLimit Limit => UsageLimit.Create(
        settings.UsageLimitEnabled,
        settings.UsageLimitProfile,
        settings.UsageLimitAmount,
        settings.UsageLimitUnit,
        settings.UsageLimitDecimalUnits,
        settings.UsageLimitPeriod,
        settings.UsageLimitResetDay,
        settings.UsageLimitWarningEnabled,
        settings.UsageLimitWarningPercent);

    public bool Enabled
    {
        get => settings.UsageLimitEnabled;
        set
        {
            if (settings.UsageLimitEnabled == value)
                return;

            settings.UsageLimitEnabled = value;
            AdoptConnectedProfileIfNoneChosen();
            Apply(nameof(Enabled));
        }
    }

    public ObservableCollection<string> Profiles { get; } = [];

    public string? SelectedProfile
    {
        get => settings.UsageLimitProfile.Length == 0 ? null : settings.UsageLimitProfile;
        set
        {
            // The ComboBox clears its selection while the list is rebuilt; ApplyProfiles restores it.
            if (isRebuildingProfiles || string.IsNullOrEmpty(value) || settings.UsageLimitProfile == value)
                return;

            settings.UsageLimitProfile = value;
            Apply(nameof(SelectedProfile));
        }
    }

    public decimal? AmountInput
    {
        get => amountInput;
        set => SetInput(ref amountInput, value, nameof(AmountInput));
    }

    public string[] Units { get; } = ["MB", "GB"];

    public int SelectedUnitIndex
    {
        get => UsageLimit.NormalizeUnit(settings.UsageLimitUnit);
        set
        {
            if (value < 0 || settings.UsageLimitUnit == value)
                return;

            settings.UsageLimitUnit = value;
            Apply(nameof(SelectedUnitIndex));
        }
    }

    public bool DecimalUnits
    {
        get => settings.UsageLimitDecimalUnits;
        set
        {
            if (settings.UsageLimitDecimalUnits == value)
                return;

            settings.UsageLimitDecimalUnits = value;
            Apply(nameof(DecimalUnits));
        }
    }

    public bool IsDaily
    {
        get => UsageLimit.NormalizePeriod(settings.UsageLimitPeriod) == UsageLimit.PeriodDaily;
        set
        {
            if (value)
                SetPeriod(UsageLimit.PeriodDaily);
        }
    }

    public bool IsMonthly
    {
        get => !IsDaily;
        set
        {
            if (value)
                SetPeriod(UsageLimit.PeriodMonthly);
        }
    }

    public decimal? ResetDayInput
    {
        get => resetDayInput;
        set => SetInput(ref resetDayInput, value, nameof(ResetDayInput));
    }

    public bool WarningEnabled
    {
        get => settings.UsageLimitWarningEnabled;
        set
        {
            if (settings.UsageLimitWarningEnabled == value)
                return;

            settings.UsageLimitWarningEnabled = value;
            Apply(nameof(WarningEnabled));
        }
    }

    public decimal? WarningPercentInput
    {
        get => warningPercentInput;
        set => SetInput(ref warningPercentInput, value, nameof(WarningPercentInput));
    }

    /// <summary>Usage so far against the limit, kept current by <see cref="UsageLimitMonitor"/>.</summary>
    public string StatusText
    {
        get => statusText;
        set
        {
            if (statusText == value)
                return;

            statusText = value;
            OnPropertyChanged(nameof(StatusText));
        }
    }

    /// <summary>Applies what the number boxes hold. An emptied box goes back to the saved value.</summary>
    public void CommitInputs()
    {
        var old = Limit;
        if (amountInput is { } amount)
            settings.UsageLimitAmount = UsageLimit.NormalizeAmount((double)amount);
        if (resetDayInput is { } day)
            settings.UsageLimitResetDay = UsageLimit.NormalizeResetDay((int)Math.Clamp(day, 1, 31));
        if (warningPercentInput is { } percent)
        {
            settings.UsageLimitWarningPercent = UsageLimit.NormalizeWarningPercent(
                (int)Math.Clamp(percent, UsageLimit.MinWarningPercent, UsageLimit.MaxWarningPercent));
        }

        ResetInputs();
        if (Limit == old)
            return;

        save();
        Changed?.Invoke();
    }

    /// <summary>The connected network: always in the list, and the default when the limit is on without one.</summary>
    public void NoteConnectedProfile(string profile)
    {
        connectedProfile = profile;
        if (!Profiles.Contains(profile))
            ApplyProfiles([.. Profiles]);

        if (Enabled && AdoptConnectedProfileIfNoneChosen())
            Apply(nameof(SelectedProfile));
    }

    /// <summary>Reloads the list of known networks. The database is read off the UI thread.</summary>
    public async void RefreshProfiles()
    {
        try
        {
            ApplyProfiles(await Task.Run(() => UsageDatabase.ReadProfiles(UsageDatabase.ResolveDatabasePath())));
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to read the networks for the usage limit", ex);
        }
    }

    internal void ApplyProfiles(IReadOnlyList<string> stored)
    {
        // The chosen network stays listed even if its history is gone, so the choice isn't lost.
        var profiles = stored
            .Append(connectedProfile)
            .Append(settings.UsageLimitProfile)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Rebuilding the list closes an open dropdown, so leave it alone when nothing changed.
        if (Profiles.SequenceEqual(profiles))
            return;

        isRebuildingProfiles = true;
        try
        {
            Profiles.Clear();
            foreach (var profile in profiles)
                Profiles.Add(profile);
        }
        finally
        {
            isRebuildingProfiles = false;
        }

        OnPropertyChanged(nameof(SelectedProfile));
    }

    private bool AdoptConnectedProfileIfNoneChosen()
    {
        if (settings.UsageLimitProfile.Length > 0 || connectedProfile.Length == 0)
            return false;

        settings.UsageLimitProfile = connectedProfile;
        OnPropertyChanged(nameof(SelectedProfile));
        return true;
    }

    private void SetPeriod(int period)
    {
        if (UsageLimit.NormalizePeriod(settings.UsageLimitPeriod) == period)
            return;

        settings.UsageLimitPeriod = period;
        OnPropertyChanged(nameof(IsDaily));
        Apply(nameof(IsMonthly));
    }

    private void SetInput(ref decimal? field, decimal? value, string propertyName)
    {
        if (field == value)
            return;

        field = value;
        OnPropertyChanged(propertyName);
    }

    private void ResetInputs()
    {
        var limit = Limit;
        AmountInput = (decimal)limit.Amount;
        ResetDayInput = limit.ResetDay;
        WarningPercentInput = limit.WarningPercent;
    }

    private void Apply(string propertyName)
    {
        save();
        OnPropertyChanged(propertyName);
        Changed?.Invoke();
    }

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
