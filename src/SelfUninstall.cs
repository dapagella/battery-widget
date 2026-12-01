using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace BatteryWidget
{
    /// <summary>The "Uninstall" menu item: removes this widget and nothing else (its files, its settings, its startup entries, its
    /// "Installed apps" entry and shortcut). Other programs, drivers and vendor software are never touched.</summary>
    public static class SelfUninstall
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\BatteryWidget";

        /// <summary>The cleanup script: waits for the widget's exe to be gone (it is still running when the script starts), then removes
        /// its settings folder and, when installed, its install folder. installDir = null for a portable copy (only the exe is removed).
        /// Pure text so it can be tested.</summary>
        public static string BuildScript(string exe, string dataDir, string installDir, string tempDir)
        {
            Func<string, string> q = p => "\"" + p.Replace("%", "%%") + "\"";
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("set n=0");
            sb.AppendLine(":w");
            sb.AppendLine("del /f /q " + q(exe) + " >nul 2>&1");
            sb.AppendLine("if not exist " + q(exe) + " goto d");
            sb.AppendLine("set /a n+=1");
            sb.AppendLine("if %n% GEQ 60 goto d");           // give up after about a minute
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("goto w");
            sb.AppendLine(":d");
            if (dataDir != null) sb.AppendLine("rmdir /s /q " + q(dataDir) + " >nul 2>&1");
            if (installDir != null) sb.AppendLine("rmdir /s /q " + q(installDir) + " >nul 2>&1");
            sb.AppendLine("del /f /q " + q(Path.Combine(tempDir, "BatteryWidget-Setup-*.exe")) + " >nul 2>&1");    // leftovers of the updater
            sb.AppendLine("(goto) 2>nul & del /f /q \"%~f0\"");
            return sb.ToString();
        }

        /// <summary>Asks nothing (the caller already confirmed). Stops everything that would start the widget again, starts the cleanup
        /// script and returns true when the widget may now exit. Never throws.</summary>
        public static bool Run(out bool startupTaskRemoved)
        {
            startupTaskRemoved = true;
            try
            {
                string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string dir = Path.GetDirectoryName(exe).TrimEnd('\\');
                string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\BatteryWidget");
                bool installed = string.Equals(dir, installDir, StringComparison.OrdinalIgnoreCase);
                // only ever our own folder: never recurse into anything that is not exactly the settings folder
                string dataDir = Path.GetFileName(Config.Dir) == "BatteryWidget" ? Config.Dir : null;

                UserQuit.Mark();     // belt and braces: if the startup task survives, its relaunch does nothing
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) { if (k != null) k.DeleteValue("BatteryWidget", false); } } catch { }
                try { startupTaskRemoved = AutoStartTask.Delete(true); } catch { startupTaskRemoved = false; }   // may show Windows' permission prompt
                try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
                try { var lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Battery Widget.lnk"); if (File.Exists(lnk)) File.Delete(lnk); } catch { }

                string script = Path.Combine(Path.GetTempPath(), "BatteryWidget-uninstall-" + Guid.NewGuid().ToString("N") + ".cmd");
                File.WriteAllText(script, BuildScript(exe, dataDir, installed ? installDir : null, Path.GetTempPath()), Encoding.Default);
                Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + script + "\"") { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
                return true;
            }
            catch (Exception e) { Log.Err("uninstall: " + e); return false; }
        }
    }
}
