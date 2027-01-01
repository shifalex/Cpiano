using GestureSample.Maui.Data;
using GestureSample.Maui.Handlers;
using GestureSample.Maui.Models;
using Microsoft.Maui.Controls.Shapes;

namespace GestureSample.Maui.Views;

public sealed class GripSoundSettingsView : ContentView
{
    private GripSoundPlayer? _preview;
    private readonly bool _gripping;
    private readonly Switch _enabled = new() { AutomationId = "GripSoundsEnabled", OnColor = Color.FromArgb("#A94F16") };
    private readonly Label _title = new() { FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#34253A") };
    private readonly Label _hint = new() { FontSize = 13, TextColor = Color.FromArgb("#615465") };
    private readonly Button _rhodes = new() { AutomationId = "GripRhodes" };
    private readonly Button _piano = new() { AutomationId = "GripAcoustic" };
    private bool _loading;

    public GripSoundSettingsView(bool gripping = true)
    {
        _gripping = gripping;
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        _title.VerticalOptions = LayoutOptions.Center;
        header.Add(_title);
        header.Add(_enabled, 1);
        var choices = new Grid
        {
            ColumnSpacing = 8,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
        };
        choices.Add(_rhodes);
        choices.Add(_piano, 1);
        Content = new Border
        {
            BackgroundColor = Color.FromArgb("#FFF5EC"), StrokeThickness = 0,
            Padding = 16, StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Content = new VerticalStackLayout { Spacing = 10, Children = { header, choices, _hint } }
        };
        _enabled.Toggled += (_, e) =>
        {
            if (_loading) return;
            GripSoundPreferences.Enabled = e.Value;
            if (!e.Value) _preview?.StopAll();
            Reload();
        };
        _rhodes.Clicked += (_, _) => SelectInstrument(GripInstrument.Rhodes);
        _piano.Clicked += (_, _) => SelectInstrument(GripInstrument.Acoustic);
        Loaded += (_, _) => Reload();
        Unloaded += (_, _) => { _preview?.Dispose(); _preview = null; };
        Reload();
    }

    private void SelectInstrument(GripInstrument instrument)
    {
        GripSoundPreferences.Instrument = instrument;
        Reload();
        _preview ??= ServiceHelper.GetService<SoundService>()?.CreateGripSoundPlayer();
        // Preview the same two keys every time so only the timbre changes.
        if (_preview != null) _ = _preview.PlayQuestionAsync(new[] { true, false, false, false, true, false }, 3, 2);
    }

    public void Reload()
    {
        _loading = true;
        string T(string text) => AppLanguage.Text(text, _gripping);
        _enabled.IsToggled = GripSoundPreferences.Enabled;
        _title.Text = T("Grip sounds");
        SemanticProperties.SetDescription(_enabled, _title.Text);
        _hint.Text = T("Applies to all Grip stages. Tap an instrument to hear it.");
        var selected = GripSoundPreferences.Instrument;
        foreach (var (button, instrument, name) in new[] {
            (_rhodes, GripInstrument.Rhodes, "Rhodes"),
            (_piano, GripInstrument.Acoustic, T("Acoustic piano")) })
        {
            bool active = selected == instrument;
            button.Text = (active ? "✓ " : "") + name;
            button.FontSize = 15;
            button.Padding = new Thickness(6, 10);
            button.MinimumHeightRequest = 48;
            button.CornerRadius = 12;
            button.IsEnabled = _enabled.IsToggled;
            button.BackgroundColor = active ? Color.FromArgb("#633657") : Colors.White;
            button.TextColor = active ? Colors.White : Color.FromArgb("#39263B");
        }
        _loading = false;
    }
}
