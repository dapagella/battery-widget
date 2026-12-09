using System;
using System.Collections.Generic;
using BatteryWidget;

// Feeds the real AlertEngine with scripted readings and a fake clock; prints what it would announce.
class FakeSource : ISource
{
    readonly int delayMs; public FakeSource(int ms) { delayMs = ms; }
    public string Name { get { return "fake"; } } public int IntervalSec { get { return 10; } } public void Kick() { }
    public List<DeviceInfo> Poll() { System.Threading.Thread.Sleep(delayMs); return new List<DeviceInfo> { new DeviceInfo { Key = "fake", Name = "fake", Kind = Kind.Mouse, Percent = 50, Source = "fake" } }; }
}

static class T
{
    static int fails;
    static DateTime t0 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc), now;
    static List<ToastItem> got = new List<ToastItem>();
    static AlertEngine e;

    static DeviceInfo D(string key, int pct, bool charging = false, bool est = false, string src = "ghub")
    { return new DeviceInfo { Key = key, Name = key, Kind = Kind.Mouse, Percent = pct, Charging = charging, Estimated = est, Source = src }; }
    static void Step(int sec, params DeviceInfo[] devs) { now = t0.AddSeconds(sec); e.Process(devs); }
    static void Expect(string name, int count) { bool ok = got.Count == count; if (!ok) fails++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name + " -> alerts: " + got.Count + " (expected " + count + ")" + (got.Count > 0 ? "  [" + got[got.Count - 1].Title + ": " + got[got.Count - 1].Body + "]" : "")); got.Clear(); }
    static void Fresh() { var cfg = new Config(); got.Clear(); e = new AlertEngine(cfg, t => got.Add(t), () => now); }

    static void Path(string name, string p, ushort vid, ushort[] pids, bool want) { bool ok = Native.PathMatches(p.ToLowerInvariant(), vid, pids) == want; if (!ok) fails++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }

    static bool XmlOk(string xml) { try { new System.Xml.XmlDocument().LoadXml(xml.Substring(xml.IndexOf("<Task"))); return true; } catch { return false; } }
    static void Check(string name, bool ok) { if (!ok) fails++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }

    static void Main()
    {
        Fresh(); Step(0, D("mouse", 90)); Step(15, D("mouse", 90)); Step(60, D("mouse", 90)); Expect("mouse stays at 90 %: nothing", 0);
        Fresh(); Step(0, D("headset", 61)); Step(15, D("headset", 61)); Step(120, D("headset", 61)); Expect("headset steady at 61 %: nothing", 0);
        Fresh(); Step(0, D("hs", 61)); Step(15, D("hs", 8)); Step(30, D("hs", 61)); Step(60, D("hs", 61)); Expect("one glitchy 8 % reading between two 61 %: nothing", 0);
        Fresh(); Step(0, D("kb", 25)); Step(15, D("kb", 18)); Expect("first low reading alone: not yet", 0);
        Step(30, D("kb", 18)); Expect("still 18 % 15 s later: not yet (needs 30 s)", 0);
        Step(46, D("kb", 17)); Expect("held 30 s below 20 %: ONE low-battery alert", 1);
        Step(70, D("kb", 17)); Step(100, D("kb", 16)); Expect("keeps draining 17->16: no repeat", 0);
        Step(130, D("kb", 9)); Step(165, D("kb", 9)); Expect("drops under 10 % and holds: ONE critical alert", 1);
        Step(200, D("kb", 8)); Step(240, D("kb", 8)); Expect("8 % afterwards: no repeat", 0);
        Fresh(); Step(0, D("a", 15, true)); Step(40, D("a", 15, true)); Step(80, D("a", 16, true)); Expect("low but CHARGING: nothing", 0);
        Fresh(); Step(0, D("pad", 10, false, false, "xinput")); Step(60, D("pad", 10, false, false, "xinput")); Expect("XInput pad bucket value 10: nothing (coarse)", 0);
        Fresh(); Step(0, D("spk", 5, false, true)); Step(60, D("spk", 5, false, true)); Expect("estimated speaker 5 %: nothing", 0);
        Fresh(); Step(0, D("m", 98, true)); Step(20, D("m", 99, true)); Step(40, D("m", 100, true)); Expect("reaches 100 % charging: not yet", 0);
        Step(75, D("m", 100, true)); Expect("100 % held 30+ s: ONE fully-charged alert", 1);
        Step(120, D("m", 100, true)); Step(300, D("m", 100, true)); Expect("stays at 100 %: no repeat", 0);
        Fresh(); Step(0, D("n", 100, true)); Step(40, D("n", 100, true)); Step(80, D("n", 100, true)); Expect("plugged in already at 100 % (never saw it charge up): nothing", 0);
        Fresh(); Step(0, D("u", 60, true)); Step(30, D("u", 61, true)); Step(60, D("u", 100, false)); Step(100, D("u", 100, false)); Expect("unplugged then reads 100 % without charging: nothing", 0);
        Fresh(); Step(0, D("g", 98, true)); Step(20, D("g", 99, true)); Step(40, D("g", 100, false)); Step(80, D("g", 100, false)); Expect("climbs 98 -> 99 -> 100 and the device stops flagging charging: ONE fully-charged alert", 1);
        Fresh(); Step(0, D("c", 18)); Step(40, D("c", 18)); got.Clear(); Step(60, D("c", 40, true)); Step(3600, D("c", 90)); Step(7200, D("c", 19)); Step(7240, D("c", 19)); Expect("after a full recharge it can warn again", 1);
        var ds4 = new ushort[] { 0x05C4, 0x09CC, 0x0BA0 };
        Path("USB DualShock 4 path", @"\\?\hid#vid_054c&pid_09cc&col01#7&1#{4d1e55b2}", 0x054C, ds4, true);
        Path("Bluetooth DualShock 4 path", @"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_dev_vid&0002054c_pid&09cc_rev&0100_aabbcc#9&2&0000#{4d1e55b2}", 0x054C, ds4, true);
        Path("other Bluetooth vendor", @"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_dev_vid&0002046d_pid&b023_rev&0100#9&2&0000", 0x054C, ds4, false);
        int bx; const int N = WidgetWindow.NoEdge;
        // main screen 0..1920, taskbar 1032..1080, widget 104 wide
        Check("main screen: sits left of the tray guess (x=1920-170-104-4)", WidgetWindow.PlaceX(0, 1920, N, N, 104, 0, 1, false, 0, 1920, out bx) == 1642);
        Check("main screen: real tray edge wins", WidgetWindow.PlaceX(0, 1920, 1700, N, 104, 0, 1, true, 0, 1920, out bx) == 1592);
        Check("main screen: never over the app buttons", WidgetWindow.PlaceX(0, 1920, N, 1700, 104, -500, 1, true, 0, 1920, out bx) == 1706);
        Check("left screen (-1920..0): ends inside its screen", WidgetWindow.PlaceX(-1920, 0, N, N, 104, 0, 1, false, -1920, 0, out bx) == -278);
        Check("left screen: can be dragged further left (the 1.2.5 bug pinned it over the clock)", WidgetWindow.PlaceX(-1920, 0, N, N, 104, -300, 1, false, -1920, 0, out bx) == -578);
        Check("left screen: app buttons limit works with negative coordinates", WidgetWindow.PlaceX(-1920, 0, N, -900, 104, -2000, 1, false, -1920, 0, out bx) == -894);
        Check("left screen: huge positive offset stays on screen", WidgetWindow.PlaceX(-1920, 0, N, N, 104, 5000, 1, false, -1920, 0, out bx) == -106);
        var hub = new DeviceHub { PollTimeoutSec = 1 };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var stuck = hub.PollWithTimeout(new FakeSource(4000));
        Check("hub: a reading that hangs is abandoned after the limit (counts as a failed read)", stuck == null && sw.ElapsedMilliseconds < 3000);
        var fine = hub.PollWithTimeout(new FakeSource(0));
        Check("hub: a normal reading still returns its devices", fine != null && fine.Count == 1 && fine[0].Name == "fake");
        var tx = AutoStartTask.Xml(@"C:\x\BatteryWidget.exe", @"PC\user");
        Check("startup task: has a sign-in trigger and a separate 2-minute clock repetition", tx.Contains("<LogonTrigger>") && tx.Contains("<TimeTrigger><Repetition><Interval>PT2M</Interval>") && !tx.Contains("<LogonTrigger><Repetition>"));
        Check("startup task: the clock trigger starts in the past (so it fires at once) and the XML is well formed", tx.Contains("<StartBoundary>20") && new System.Xml.XmlDocument().CreateNavigator() != null && XmlOk(tx));
        Check("receiver detection: an unknown brand's '2.4G Wireless Receiver' is flagged", UsbReceiverSource.LooksLikeReceiver("2.4G Wireless Receiver", 0x1234));
        Check("receiver detection: a wired keyboard is not", !UsbReceiverSource.LooksLikeReceiver("Gaming KB", 0x258A));
        Check("receiver detection: brands with their own reader are skipped", !UsbReceiverSource.LooksLikeReceiver("USB Receiver", 0x046D) && !UsbReceiverSource.LooksLikeReceiver("XBOX 360 For Windows Wireless", 0x3537));
        Check("receiver detection: no product name, nothing to say", !UsbReceiverSource.LooksLikeReceiver("", 0x1234));
        Check("GameSir charging estimate: starts at the last real level", GameSirSource.ChargeEstimate(20, 0) == 20);
        Check("GameSir charging estimate: grows ~0.8 %/min", GameSirSource.ChargeEstimate(20, 50) == 60);
        Check("GameSir charging estimate: never reaches 100 by guessing", GameSirSource.ChargeEstimate(90, 600) == 99);
        var us = SelfUninstall.BuildScript(@"C:\Users\x\AppData\Local\Programs\BatteryWidget\BatteryWidget.exe", @"C:\Users\x\AppData\Roaming\BatteryWidget", @"C:\Users\x\AppData\Local\Programs\BatteryWidget", @"C:\Temp\");
        Check("uninstall script: installed copy removes exe, settings and install folder", us.Contains("rmdir /s /q \"C:\\Users\\x\\AppData\\Roaming\\BatteryWidget\"") && us.Contains("rmdir /s /q \"C:\\Users\\x\\AppData\\Local\\Programs\\BatteryWidget\"") && us.Contains("del /f /q \"C:\\Users\\x\\AppData\\Local\\Programs\\BatteryWidget\\BatteryWidget.exe\""));
        var up = SelfUninstall.BuildScript(@"D:\Downloads\BatteryWidget.exe", @"C:\Users\x\AppData\Roaming\BatteryWidget", null, @"C:\Temp\");
        Check("uninstall script: portable copy removes only its own exe and settings (never its folder)", up.Contains("del /f /q \"D:\\Downloads\\BatteryWidget.exe\"") && !up.Contains("rmdir /s /q \"D:\\Downloads") && up.Split(new[] { "rmdir" }, StringSplitOptions.None).Length == 2);
        Check("uninstall script: percent signs in paths are escaped", SelfUninstall.BuildScript(@"C:\a%b\w.exe", null, null, @"C:\Temp\").Contains("C:\\a%%b\\w.exe"));
        Console.WriteLine(fails == 0 ? "\nALL PASSED" : "\nFAILURES: " + fails);
        Environment.Exit(fails == 0 ? 0 : 1);
    }
}
