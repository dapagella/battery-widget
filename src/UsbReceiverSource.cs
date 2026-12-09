using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BatteryWidget
{
    /// <summary>Shows that a wireless USB receiver is plugged in even when the widget cannot read anything from it (a brand it does not
    /// know yet). No percentage is invented: the entry says "not recognized". Receivers of brands that have their own reader are left to
    /// those readers.</summary>
    public class UsbReceiverSource : ISource
    {
        public string Name { get { return "usbunknown"; } }
        public int IntervalSec { get { return 60; } }
        public void Kick() { }

        // vendors that have a dedicated reader (or are plain Microsoft/Apple hardware): never reported here
        static readonly ushort[] Handled = { 0x046D, 0x0951, 0x1B1C, 0x1532, 0x3537, 0x054C, 0x045E, 0x05AC };
        static readonly Regex Wireless = new Regex(@"receiver|dongle|2\.4\s*g|wireless|\brf\b", RegexOptions.IgnoreCase);

        public static bool LooksLikeReceiver(string product, ushort vid)
        {
            if (Array.IndexOf(Handled, vid) >= 0) return false;
            return !string.IsNullOrEmpty(product) && Wireless.IsMatch(product);
        }

        public List<DeviceInfo> Poll()
        {
            var res = new List<DeviceInfo>(); var seen = new HashSet<string>();
            try
            {
                foreach (var h in Native.FindHid(0, null))
                {
                    if (h.Path.ToLowerInvariant().Contains("{0000")) continue;       // Bluetooth HID nodes belong to the Bluetooth source
                    if (!LooksLikeReceiver(h.Product, h.Vid)) continue;
                    string key = "usb:" + h.Vid.ToString("x4") + ":" + h.Pid.ToString("x4");
                    if (!seen.Add(key)) continue;
                    res.Add(new DeviceInfo { Key = key, Name = h.Product, Kind = KindGuess.FromName(h.Product), Connection = "Receptor USB", Source = Name, Unknown = true });
                }
            }
            catch (Exception e) { Log.W("usbunknown: " + e.Message); return null; }
            return res;
        }
    }
}
