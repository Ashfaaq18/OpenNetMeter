using System.Collections.Specialized;
using OpenNetMeter.Properties;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>Works on its own settings object, so the user's real settings are never touched.</summary>
public class UsageLimitSettingsViewModelTests
{
    private readonly AppSettings settings = new();
    private int saves;
    private int changes;

    private UsageLimitSettingsViewModel Create()
    {
        var viewModel = new UsageLimitSettingsViewModel(settings, () => saves++);
        viewModel.Changed += () => changes++;
        return viewModel;
    }

    [Fact]
    public void Defaults_AreOffWithAMonthly50GigabyteLimit()
    {
        var vm = Create();
        Assert.False(vm.Enabled);
        Assert.Equal(50, vm.AmountInput);
        Assert.Equal(1, vm.SelectedUnitIndex);
        Assert.False(vm.DecimalUnits);
        Assert.True(vm.IsMonthly);
        Assert.Equal(80, vm.WarningPercentInput);
        Assert.Equal(0, saves);
    }

    [Fact]
    public void Typing_ChangesNothingUntilItIsCommitted()
    {
        var vm = Create();
        vm.AmountInput = 7;
        vm.AmountInput = 75;
        Assert.Equal(50, vm.Limit.Amount);
        Assert.Equal(0, changes);

        vm.CommitInputs();
        Assert.Equal(75, vm.Limit.Amount);
        Assert.Equal(1, changes);
        Assert.Equal(1, saves);

        // Enter followed by leaving the box.
        vm.CommitInputs();
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Commit_RestoresEmptiedBoxes_AndClampsTheRest()
    {
        var vm = Create();
        vm.AmountInput = null;
        vm.ResetDayInput = 45;
        vm.WarningPercentInput = 250;
        vm.CommitInputs();

        Assert.Equal(50, vm.AmountInput);
        Assert.Equal(31, vm.ResetDayInput);
        Assert.Equal(99, vm.WarningPercentInput);
        Assert.Equal(31, settings.UsageLimitResetDay);
        Assert.Equal(99, settings.UsageLimitWarningPercent);
    }

    [Fact]
    public void TurningItOn_PicksTheConnectedNetwork_ButNeverReplacesAChoice()
    {
        var vm = Create();
        vm.NoteConnectedProfile("Wi-Fi(Home)");
        Assert.Null(vm.SelectedProfile);

        vm.Enabled = true;
        Assert.Equal("Wi-Fi(Home)", vm.SelectedProfile);

        vm.NoteConnectedProfile("Wi-Fi(Hotspot)");
        Assert.Equal("Wi-Fi(Home)", vm.SelectedProfile);
        Assert.Equal(["Wi-Fi(Home)", "Wi-Fi(Hotspot)"], vm.Profiles);
    }

    [Fact]
    public void TurnedOnWhileOffline_TakesTheFirstNetworkThatConnects()
    {
        var vm = Create();
        vm.Enabled = true;
        Assert.False(vm.Limit.IsActive);

        vm.NoteConnectedProfile("Ethernet");
        Assert.True(vm.Limit.IsActive);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void ProfileList_KeepsAChosenNetworkThatHasNoHistory()
    {
        settings.UsageLimitProfile = "Wi-Fi(Old)";
        var vm = Create();
        // What the ComboBox does while its items are replaced.
        vm.Profiles.CollectionChanged += (_, _) => vm.SelectedProfile = null;

        vm.ApplyProfiles(["Ethernet", "Wi-Fi(Home)"]);

        Assert.Equal(["Ethernet", "Wi-Fi(Home)", "Wi-Fi(Old)"], vm.Profiles);
        Assert.Equal("Wi-Fi(Old)", vm.SelectedProfile);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void ProfileList_IsUpdatedInPlace_SoTheDropdownKeepsItsSelection()
    {
        settings.UsageLimitProfile = "Wi-Fi(Home)";
        var vm = Create();
        vm.ApplyProfiles(["Ethernet", "Wi-Fi(Cafe)"]);

        // The ComboBox loses its selection for good if the selected item leaves the list, even for a moment.
        vm.Profiles.CollectionChanged += (_, e) =>
        {
            Assert.NotEqual(NotifyCollectionChangedAction.Reset, e.Action);
            Assert.Contains("Wi-Fi(Home)", vm.Profiles);
        };
        vm.ApplyProfiles(["Alpha", "wi-fi(home)", "Wi-Fi(Work)"]);

        Assert.Equal(["Alpha", "Wi-Fi(Home)", "wi-fi(home)", "Wi-Fi(Work)"], vm.Profiles);
    }

    [Fact]
    public void PeriodPills_SwitchTogether()
    {
        var vm = Create();
        vm.IsDaily = true;
        vm.IsMonthly = false;
        Assert.True(vm.IsDaily);
        Assert.False(vm.IsMonthly);
        Assert.Equal(1, changes);
    }
}
