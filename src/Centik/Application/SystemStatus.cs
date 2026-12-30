using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Centik;

internal readonly record struct PowerReading(bool HasBattery, double Percent, bool Charging, bool PluggedIn);
internal readonly record struct NetworkReading(bool Online, string Kind);

internal static class SystemStatus
{
    public static PowerReading Power()
    {
        var p = Forms.SystemInformation.PowerStatus;
        // Desktops report NoSystemBattery (or an unknown 255% reading).
        bool none = p.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.NoSystemBattery) || p.BatteryLifePercent > 1f;
        double percent = Math.Clamp(p.BatteryLifePercent, 0, 1);
        bool plugged = p.PowerLineStatus == Forms.PowerLineStatus.Online;
        bool charging = p.BatteryChargeStatus.HasFlag(Forms.BatteryChargeStatus.Charging) || plugged && percent < 0.995;
        return new(!none, percent, charging, plugged);
    }
    public static NetworkReading Network()
    {
        try
        {
            if (!NetworkInterface.GetIsNetworkAvailable()) return new(false, "");
            var up = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up
                && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                && !n.Description.Contains("Virtual", StringComparison.OrdinalIgnoreCase) && !n.Description.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase)
                && n.GetIPProperties().GatewayAddresses.Any()).ToList();
            if (up.Count == 0) return new(false, "");
            return new(true, up.Any(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) ? "Wi-Fi" : "Ethernet");
        }
        catch { return new(true, ""); }
    }
}

// Listens for clipboard changes on the given window (WM_CLIPBOARDUPDATE).
internal sealed class ClipboardWatcher : IDisposable
{
    private HwndSource? source;
    private readonly Action changed;
    public ClipboardWatcher(System.Windows.Window window, Action changed)
    {
        this.changed = changed;
        source = HwndSource.FromHwnd(Native.Handle(window));
        source?.AddHook(Hook);
        if (source != null) Native.AddClipboardFormatListener(source.Handle);
    }
    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == 0x031D) changed();
        return IntPtr.Zero;
    }
    public void Dispose()
    {
        if (source == null) return;
        Native.RemoveClipboardFormatListener(source.Handle); source.RemoveHook(Hook); source = null;
    }
}
