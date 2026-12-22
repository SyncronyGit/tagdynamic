using System.Windows;
using System.Windows.Input;

namespace DynIsland;

public partial class SettingsWindow : Window
{
    private readonly MainWindow island;
    public SettingsWindow(MainWindow island)
    {
        this.island = island;
        InitializeComponent();
        var s = SettingsStore.Current;
        C_Enabled.IsChecked = s.IslandEnabled;
        S_Scale.Value = s.IslandScale; S_Opacity.Value = s.IslandOpacity;
        T_Hotkey.Text = MainWindow.HotkeyText(s.HotkeyMods, s.HotkeyVk);
        C_24h.IsChecked = s.Use24Hour; C_Sec.IsChecked = s.ShowSeconds; C_ShowTime.IsChecked = s.ShowTime;
        C_ShowWx.IsChecked = s.ShowWeather; C_AutoLoc.IsChecked = s.AutoLocation; T_Loc.Text = s.ManualLocation;
        C_F.IsChecked = s.UseFahrenheit; T_Refresh.Text = s.WeatherRefreshMinutes.ToString();
        C_Controls.IsChecked = s.ShowControls;
        C_Notif.IsChecked = s.NotificationsEnabled; T_NotifSec.Text = s.NotificationSeconds.ToString();
        T_TimerMin.Text = s.TimerMinutes.ToString();
        // Grey out dependent rows until their parent toggle is on.
        TimeParent_Changed(this, new RoutedEventArgs());
        WxParent_Changed(this, new RoutedEventArgs());
        LocMode_Changed(this, new RoutedEventArgs());
        NotifParent_Changed(this, new RoutedEventArgs());
    }

    // ---- parent toggles: dim the rows that depend on them ----
    // Handlers also fire while XAML is still loading (Checked on the initial
    // value), so every handler bails out until its sibling fields exist.
    private static void Dim(FrameworkElement c, bool on)
    {
        if (c is null) return;
        c.IsEnabled = on;
        // Text fields keep full opacity: they use the style's sunken disabled
        // look, because opacity-dimming made them vanish into the tile.
        if (c is System.Windows.Controls.TextBox) { c.Opacity = 1; return; }
        c.Opacity = on ? 1 : 0.4;
    }

    private void TimeParent_Changed(object sender, RoutedEventArgs e)
    {
        if (C_24h is null || C_Sec is null) return;
        bool on = C_ShowTime.IsChecked == true;
        Dim(C_24h, on); Dim(C_Sec, on);
    }

    private void WxParent_Changed(object sender, RoutedEventArgs e)
    {
        if (C_AutoLoc is null || C_F is null || T_Refresh is null) return;
        bool on = C_ShowWx.IsChecked == true;
        Dim(C_AutoLoc, on); Dim(C_F, on); Dim(T_Refresh, on);
        LocMode_Changed(sender, e);
    }

    private void LocMode_Changed(object sender, RoutedEventArgs e)
    {
        if (C_ShowWx is null || C_AutoLoc is null || T_Loc is null) return;
        bool manual = C_ShowWx.IsChecked == true && C_AutoLoc.IsChecked != true;
        Dim(T_Loc, manual);
    }

    private void NotifParent_Changed(object sender, RoutedEventArgs e)
    {
        if (T_NotifSec is null) return;
        Dim(T_NotifSec, C_Notif.IsChecked == true);
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var s = SettingsStore.Current;
        s.IslandEnabled = C_Enabled.IsChecked == true;
        s.IslandScale = S_Scale.Value; s.IslandOpacity = S_Opacity.Value;
        // The error takes the hint's line instead of adding one, so the tile
        // never grows past the window (a scrollbar would appear).
        T_HotkeyStatus.Visibility = Visibility.Collapsed;
        T_HotkeyHint.Visibility = Visibility.Visible;
        if (!MainWindow.TryParseHotkey(T_Hotkey.Text, out uint hm, out uint hk))
        {
            T_HotkeyStatus.Text = "Use e.g. Ctrl+Shift+D (modifiers + letter, digit, or F-key).";
            T_HotkeyHint.Visibility = Visibility.Collapsed;
            T_HotkeyStatus.Visibility = Visibility.Visible;
            T_Hotkey.Text = MainWindow.HotkeyText(s.HotkeyMods, s.HotkeyVk);
            return;
        }
        s.HotkeyMods = hm; s.HotkeyVk = hk;
        s.Use24Hour = C_24h.IsChecked == true; s.ShowSeconds = C_Sec.IsChecked == true; s.ShowTime = C_ShowTime.IsChecked == true;
        s.ShowWeather = C_ShowWx.IsChecked == true; s.AutoLocation = C_AutoLoc.IsChecked == true; s.ManualLocation = T_Loc.Text.Trim();
        // Accept either "City Name" or explicit "lat, lon" coordinates.
        s.ManualLat = double.NaN; s.ManualLon = double.NaN;
        if (!s.AutoLocation)
        {
            var parts = s.ManualLocation.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2
                && double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lat)
                && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lon)
                && lat >= -90 && lat <= 90 && lon >= -180 && lon <= 180)
            { s.ManualLat = lat; s.ManualLon = lon; }
        }
        s.UseFahrenheit = C_F.IsChecked == true;
        if (int.TryParse(T_Refresh.Text, out int m)) s.WeatherRefreshMinutes = Math.Clamp(m, 5, 180);
        s.ShowControls = C_Controls.IsChecked == true;
        s.NotificationsEnabled = C_Notif.IsChecked == true;
        if (int.TryParse(T_NotifSec.Text, out int n)) s.NotificationSeconds = Math.Clamp(n, 2, 30);
        SettingsStore.Save();
        island.ApplySettings();
        if (!island.HotkeyActive)
        {
            T_HotkeyStatus.Text = "That hotkey is taken by another app — pick a different one.";
            T_HotkeyHint.Visibility = Visibility.Collapsed;
            T_HotkeyStatus.Visibility = Visibility.Visible;
            return;
        }
        Close();
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_Drag(object sender, MouseButtonEventArgs e)
    {
        try { if (e.ChangedButton == MouseButton.Left) DragMove(); } catch { }
    }
    private void TimerStart_Click(object sender, RoutedEventArgs e)
    {
        if (double.TryParse(T_TimerMin.Text, out double m) && m >= 1 && m <= 1440)
        {
            island.StartTimer(TimeSpan.FromMinutes(m));
            T_TimerStatus.Text = $"Timer running: {m} min.";
        }
        else T_TimerStatus.Text = "Enter 1–1440 minutes.";
    }
    private void TimerCancel_Click(object sender, RoutedEventArgs e)
    {
        island.CancelTimer();
        T_TimerStatus.Text = "Timer cancelled.";
    }
}
