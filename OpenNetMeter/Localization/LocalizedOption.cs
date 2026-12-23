using System;
using System.ComponentModel;

namespace OpenNetMeter.Localization;

/// <summary>
/// A dropdown entry whose text follows the app's language. The entry itself stays the same object when the language
/// changes, so the dropdown keeps its selection.
/// </summary>
public sealed class LocalizedOption(Func<string> getText) : INotifyPropertyChanged
{
    public string Text => getText();

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RefreshText() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));

    // Used by the dropdown for typing to select and by screen readers.
    public override string ToString() => Text;
}
