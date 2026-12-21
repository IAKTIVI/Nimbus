using System.Windows.Controls;
using Nimbus.Core;

namespace Nimbus.UI.Controls;

/// <summary>Potato | Balanced | Quality. Nothing is selected while the options match none of them.</summary>
public sealed class ProfilePicker : ListBox
{
    private bool _loading;

    public ProfilePicker()
    {
        SetResourceReference(StyleProperty, "Segmented");
        foreach (var profile in Profiles.BuiltIn)
            Items.Add(new ListBoxItem { Content = profile.Name });
        Refresh();
    }

    /// <summary>The user picked a profile; it's applied and saved already.</summary>
    public event Action? Picked;

    /// <summary>One line about the profile in use.</summary>
    public static string Describe()
    {
        var current = Profiles.Current(App.Settings);
        return current == Profiles.Potato ? Loc.T("Graphics.PotatoShort")
            : current == Profiles.Balanced ? Loc.T("Graphics.BalancedShort")
            : current == Profiles.Quality ? Loc.T("Graphics.QualityShort")
            : current?.Name ?? Loc.T(Profiles.Matches(App.Settings.Engine, new EngineSettings()) ? "Profiles.RobloxDefaults" : "Graphics.OwnMix");
    }

    public void Refresh()
    {
        _loading = true;
        var current = Profiles.Current(App.Settings);
        SelectedIndex = Profiles.BuiltIn.ToList().FindIndex(p => p == current);
        _loading = false;
    }

    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        base.OnSelectionChanged(e);
        if (_loading || SelectedIndex < 0)
            return;

        Profiles.Apply(App.Settings, Profiles.BuiltIn[SelectedIndex]);
        App.SaveSettings();
        Picked?.Invoke();
    }
}
