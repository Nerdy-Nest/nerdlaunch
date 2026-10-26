using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using NerdLaunch.Core.Shortcuts;
using NerdLaunch.Settings.Services;
using NerdLaunch.Windows;
using Windows.System;
using Windows.UI.Core;

namespace NerdLaunch.Settings.Controls;

/// <summary>
/// "Press the key on your macropad": while focused, records the next key
/// combination pressed. The agent's hotkeys are suspended meanwhile, so the
/// key reaches this window instead of running its action.
/// Plain Tab, Shift+Tab and Escape are never recorded, so keyboard users can
/// always move on or close the dialog.
/// </summary>
public sealed partial class ShortcutRecorder : UserControl
{
    public static readonly DependencyProperty ShortcutProperty = DependencyProperty.Register(
        nameof(Shortcut), typeof(Shortcut), typeof(ShortcutRecorder), new PropertyMetadata(null, (d, _) => ((ShortcutRecorder)d).ShowShortcut()));

    private bool _listening;

    public ShortcutRecorder()
    {
        InitializeComponent();
        ShowShortcut();
    }

    public Shortcut? Shortcut
    {
        get => (Shortcut?)GetValue(ShortcutProperty);
        set => SetValue(ShortcutProperty, value);
    }

    /// <summary>
    /// Lets the agent have its hotkeys back. Called when the dialog closes, in
    /// case focus is still here.
    /// </summary>
    public void StopListening()
    {
        if (_listening)
        {
            _listening = false;
            AgentMessages.Send(AgentCommand.Resume);
            ShowShortcut();
        }
    }

    private void OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (!_listening)
        {
            _listening = true;
            AgentMessages.Send(AgentCommand.Suspend);
            ShowShortcut();
        }
    }

    private void OnLostFocus(object sender, RoutedEventArgs e) => StopListening();

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e) => Focus(FocusState.Pointer);

    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var key = e.Key;
        if (IsModifierKey(key))
        {
            return; // wait for the key that goes with it
        }

        var modifiers = ModifierKeys.None;
        if (IsDown(VirtualKey.Control))
        {
            modifiers |= ModifierKeys.Ctrl;
        }

        if (IsDown(VirtualKey.Menu))
        {
            modifiers |= ModifierKeys.Alt;
        }

        if (IsDown(VirtualKey.Shift))
        {
            modifiers |= ModifierKeys.Shift;
        }

        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows))
        {
            modifiers |= ModifierKeys.Win;
        }

        // Tab and Escape are recorded only with Ctrl, Alt or Win, so they can still move focus or close the dialog.
        var hasCommandModifier = (modifiers & (ModifierKeys.Ctrl | ModifierKeys.Alt | ModifierKeys.Win)) != 0;
        if (key is VirtualKey.Tab or VirtualKey.Escape && !hasCommandModifier)
        {
            return;
        }

        var name = VirtualKeys.GetName((uint)key);
        if (name is null)
        {
            return; // not a key NerdLaunch supports
        }

        e.Handled = true;
        Shortcut = new Shortcut(modifiers, name);
        Announce(Strings.Format("Recorder_Recorded", Strings.Speak(Shortcut)));
    }

    private void ShowShortcut()
    {
        var shortcut = Shortcut;
        Caps.ItemsSource = shortcut?.KeyCaps;
        PromptText.Text = shortcut is not null ? "" : Strings.Get(_listening ? "Recorder_Listening" : "Recorder_Prompt");

        Box.BorderThickness = new Thickness(_listening ? 2 : 1);
        Box.BorderBrush = (Brush)Application.Current.Resources[_listening ? "AccentFillColorDefaultBrush" : "ControlStrokeColorDefaultBrush"];
        Box.Padding = new Thickness(_listening ? 11 : 12, _listening ? 5 : 6, _listening ? 11 : 12, _listening ? 5 : 6);

        AutomationProperties.SetItemStatus(this, shortcut is null ? "" : Strings.Speak(shortcut));
    }

    private void Announce(string text)
    {
        Announcement.Text = text;
        FrameworkElementAutomationPeer.FromElement(Announcement)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private static bool IsDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static bool IsModifierKey(VirtualKey key) => key is
        VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl or
        VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or
        VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu or
        VirtualKey.LeftWindows or VirtualKey.RightWindows;
}
