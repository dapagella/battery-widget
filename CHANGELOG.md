# Changelog

## 1.2.12
- Fixed: the widget could disappear "out of nowhere" and never come back. If Windows closed it (for example while updating an app), nothing restarted it: the 5-minute safety net was attached to the sign-in trigger and Windows never fired it. The startup task now has a separate clock trigger that relaunches the widget within about 2 minutes whenever it is not running (tested: killed it, it was back in 38 s). It is upgraded automatically the next time the widget starts.
- The log now says why Windows asked the session to end.

## 1.2.11
- New: anything connected that the widget cannot read is now shown instead of hidden. A Bluetooth device that sends no battery appears with its name and "--" ("no battery data"); a wireless USB receiver of a brand the widget does not know appears as "Connected, not recognized". No percentage is invented. "Save diagnostics" lists unrecognized receivers.
- Changed: values that are estimates (a Bluetooth speaker that sends no battery, a device that reports a false 100 % when plugged in, a GameSir pad while charging) are drawn in grey, so they cannot be mistaken for real readings.

## 1.2.10
- Fixed: a device source could freeze for good (for example the Bluetooth speaker not showing until you restarted the widget) when Windows blocked one reading while a device was connecting. Every reading now has a 25 s limit; if it hangs it is skipped and tried again on the next round.
- Faster: switching a USB-receiver headset off now shows within about 35 s instead of up to ~2 min (HyperX is read every 10 s, other receivers every 15 s, and the double grace period is gone).

## 1.2.9
- New: a GameSir pad that is charging now shows a percentage instead of "--". The receiver only says "charging" and gives no level, so the widget starts from the last real reading (remembered between runs) and estimates about 0.8 %/min while charging, marked "estimated" in the tooltip. Once the pad stops charging, the real value is shown again. With no earlier real reading it still shows "--".

## 1.2.8
- New: right-click → **Uninstall**. After you confirm, it removes the widget and nothing else: the program, its settings, its start-with-Windows entries (startup task and Run key), its "Installed apps" entry and shortcut. A portable copy removes only its own exe and settings, never its folder. Other programs and vendor software are not touched.

## 1.2.7
- Fixed: a GameSir pad on its receiver showed twice (one entry from the receiver, one from XInput) since 1.2.5. The two sources no longer race each other.
- Improved: a pad that went to sleep shows up within ~10 s of touching it (XInput is checked every 10 s instead of 30 s).
- Internal: the widget's horizontal placement is now a pure function with tests, including screens with negative coordinates; removed unused code.

## 1.2.6
- Fixed: on a screen to the left of (or above) the main one the widget was stuck over the clock and could not be moved. The "left limit" used 0 when unknown, which is wrong when coordinates are negative.
- "Save diagnostics" also listens to each GameSir collection for 2 s.

## 1.2.5
- Fixed: a GameSir pad on its 2.4 GHz receiver (T4 Nova Lite) did not show at all when its battery could not be read, because the receiver reports every pad as wired. It is now listed while the pad is on, with "--" if no percentage is available.

## 1.2.4
- Fixed: with the second screen to the left of (or above) the main one, the widget could end up in the wrong place, over the weather widget. The taskbar is now matched to its screen through Windows itself, the widget is always kept fully inside its screen, and it is placed again once Windows has finished moving it between screens of different scale.
- New: every GameSir 2.4 GHz receiver is read, not just one model (T4 Nova Lite and others of the family).
- "Save diagnostics" now also lists screens, taskbar placement, what the GameSir receiver answers and what XInput reports.

## 1.2.3
- Fixed: the right-click menu stayed open (blurry) until you clicked the widget. It now closes with a click anywhere outside it, or Esc.
- Fixed: notices, the hover card, the size box and the menu no longer overlap. A notice waits while a menu or the size box is open, the hover card stays away while a notice shows, and nothing is placed past the screen edge.

## 1.2.2
- Fixed: a Bluetooth device (gamepad, headset...) kept showing its battery for about two minutes after you switched Bluetooth off or it disconnected. Bluetooth and XInput devices now disappear as soon as Windows reports them gone; only USB receivers keep the short grace period that stops them blinking.

## 1.2.1
- Fixed: devices that are on and connected sometimes vanished for a moment. A device is now kept on screen with its last reading until it has been missing for 90 s or more, so a missed poll can no longer make it blink out.
- Fixed: DualShock 4 over Bluetooth was never found (only USB). Windows names Bluetooth HID paths differently (`vid&0002054c`); the matcher now understands both. Tests cover both path forms.

## 1.2.0
- Fixed: the widget sometimes crashed right after sign-in (Windows event: clr.dll, 0xC0000005). Overlapped USB/HID reads used memory the garbage collector could move while Windows was still finishing them; all HID I/O now uses fixed memory, never frees memory a cancelled request may still touch, runs one conversation at a time, and the first readings are staggered.
- Fixed: a safety net. The logon task now also relaunches the widget every 5 minutes if it is not running (it does nothing after you chose Exit yourself, until you sign in again).
- Fixed: settings. The newest of the settings file and its backup always wins, what is written is read back and verified, settings are also saved when Windows shuts down, and `startup.log` records every load and save.
- New: any Bluetooth LE device with the standard Battery Service is read directly (mice, keyboards, headsets, earbuds, trackers from any brand).
- Improved: DualShock 4 over Bluetooth asks for both calibration reports and listens longer; "Save diagnostics" shows exactly what the pad answers.

## 1.1.1
- Notifications are now stricter: a reading must hold for 30 s before it is announced (one glitchy reading can't fire an alert); estimates and coarse readings (4-step gamepads) never trigger; "fully charged" only counts a real climb to 100 %. 19 scripted scenarios in `tests/` run on every build.

## 1.1.0
- New: notifications. Low battery at 20 % and 10 %, and once when a charging device reaches 100 %. Cards rise from the widget, never take focus and wait while a full-screen app is running. Switch them (and the sound) off in right-click -> Alerts.
- New: time left. The tooltip shows an estimate such as "~ 14 h left", learned from the device's own battery history (kept locally for two weeks).
- New: updates. One daily check of the GitHub releases; a notification offers a one-click update (checksum verified). Right-click -> Updates to check now or turn it off.

## 1.0.5
- Fixed: start with Windows. It now registers a Task Scheduler logon task (the installer asks Windows for permission when it is needed) in addition to the Run key, and re-creates it on every launch if it went missing.
- Fixed: your look (style, background, shape, size, position) is always kept: settings are saved atomically with a backup copy, a locked or damaged file falls back to the backup, and a failed read can never overwrite your settings with defaults.
- Fixed: installer messages showed garbled accents in 1.0.4.

## 1.0.4 (1.0.3 was published by mistake with the 1.0.2 code)
- New: right-click -> "Save diagnostics" writes `%APPDATA%\BatteryWidget\diagnostic.txt` (Bluetooth devices, USB/HID collections of the supported brands, what Corsair and PlayStation devices answer). Attach it to an issue to get a device supported.

## 1.0.2
- Corsair: the Katar / Slipstream family talks to its dongle with an unnumbered report; the widget now tries both framings and every vendor HID collection (with a back-off so it stays cheap). `--debug` lists the Corsair collections it sees.

## 1.0.1
- Fixed: the widget no longer vanishes and reappears when a device connects or disconnects (removal is confirmed before it is applied; Windows device events are handled at once).
- Fixed: with an auto-hiding taskbar the widget now shows and hides together with the taskbar, without the ~2 s delay.
- Fixed: a charging cable no longer makes devices read 100 %; the last real level is kept and the charge is estimated until the device is trustworthy again.
- New: Corsair mice/headsets over the "Bragi" protocol (Katar, Slipstream dongle, Virtuoso, HS80) and PlayStation DualShock 4 (Bluetooth/USB).
- New: crash/error log in `%APPDATA%\BatteryWidget\error.log`; the installer verifies the widget actually started; the "no devices" icon is easier to see.

## 1.0.0
- Live battery of wireless devices on the Windows 11 taskbar, only while they are connected.
- Logitech (via G HUB), HyperX Cloud II Wireless, GameSir 2.4 GHz, Bluetooth devices that report battery, wireless XInput pads.
- Green / amber / red by level, per device. Drag to move, double-click to resize, multi-monitor aware.
- Per-user installer that enables start with Windows; uninstaller registered in "Installed apps".
- Line icons; hides while any app is full screen on the same monitor; stays above the taskbar when you use Start/tray.
- More brands: Logitech HID++ (no G HUB needed), Razer, Corsair and more HyperX headsets, Bluetooth LE devices (ASUS, Redragon, ...).

