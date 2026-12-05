using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using Microsoft.Win32;

namespace XGameToolkitApp
{
    // RyanTool 借鉴的第二批持久化游戏优化开关：只借鉴功能点子与公开的注册表/
    // 系统做法（内嵌 .bat 文本里的注册表路径、值与 netsh 命令），实现为本项目
    // 自写代码。RyanTool 本体是 PyInstaller 打包的 Python 程序（授权不明），其
    // 代码、二进制、资源、文案一概未复制。
    // 持久开关：首次开启前备份原值（缺省也记为缺省），关闭恢复原值；做成会话期
    // 策略不适用（这些值需重启、重新登录或重启用网卡才生效）。没有开机重写钩子：
    // 注册表本身就是持久状态。没有崩溃自动恢复：持久选择应 survive 崩溃。
    internal static class GamingTweaks2
    {
        internal enum Key
        {
            Qos,
            NicPowerSave,
            Dns,
            ForegroundLock,
            VisualFx,
            DiagTrack,
            MsiPriority,
            TcpAutotune
        }

        private static readonly object lk = new object();

        internal static bool IsEnabled(Key key)
        {
            return Settings.Load(PreferenceKey(key), false);
        }

        internal static bool SetEnabled(Key key, bool enabled)
        {
            lock (lk)
            {
                return SetEnabledLocked(key, enabled);
            }
        }

        private static string PreferenceKey(Key key)
        {
            switch (key)
            {
            case Key.Qos: return "Gt2Qos";
            case Key.NicPowerSave: return "Gt2NicPowerSave";
            case Key.Dns: return "Gt2Dns";
            case Key.ForegroundLock: return "Gt2ForegroundLock";
            case Key.VisualFx: return "Gt2VisualFx";
            case Key.DiagTrack: return "Gt2DiagTrack";
            case Key.MsiPriority: return "Gt2MsiPriority";
            default: return "Gt2TcpAutotune";
            }
        }

        private static string TitleKey(Key key)
        {
            switch (key)
            {
            case Key.Qos: return "set.gtweaks2.qos";
            case Key.NicPowerSave: return "set.gtweaks2.nicpowersave";
            case Key.Dns: return "set.gtweaks2.dns";
            case Key.ForegroundLock: return "set.gtweaks2.foregroundlock";
            case Key.VisualFx: return "set.gtweaks2.visualfx";
            case Key.DiagTrack: return "set.gtweaks2.diagtrack";
            case Key.MsiPriority: return "set.gtweaks2.msi";
            default: return "set.gtweaks2.tcpautotune";
            }
        }

        private static bool SetEnabledLocked(Key key, bool enabled)
        {
            bool ok;
            switch (key)
            {
            case Key.Qos:
                ok = enabled ? QosApply() : QosRestore();
                break;
            case Key.NicPowerSave:
                ok = enabled ? NicApply() : NicRestore();
                break;
            case Key.Dns:
                ok = enabled ? DnsApply() : DnsRestore();
                break;
            case Key.ForegroundLock:
                ok = enabled ? ForegroundLockReg.Apply(0) : ForegroundLockReg.Restore();
                break;
            case Key.VisualFx:
                ok = enabled ? VisualFxReg.Apply(2) : VisualFxReg.Restore();
                break;
            case Key.DiagTrack:
                ok = enabled ? DiagTrackApply() : DiagTrackReg.Restore();
                break;
            case Key.MsiPriority:
                ok = enabled ? MsiApply() : MsiRestore();
                break;
            default:
                ok = enabled ? TcpAutotuneApply() : TcpAutotuneRestore();
                break;
            }
            if (!ok)
            {
                Logger.Info(() => Lang.F(enabled ? "log.gtweaks2.3" : "log.gtweaks2.4", Lang.T(TitleKey(key))));
                return false;
            }
            Settings.Save(PreferenceKey(key), enabled);
            Logger.Success(() => Lang.F(enabled ? "log.gtweaks2.1" : "log.gtweaks2.2", Lang.T(TitleKey(key))));
            return true;
        }

        internal static bool RestoreAll()
        {
            lock (lk)
            {
                bool allOk = true;
                foreach (Key key in (Key[])Enum.GetValues(typeof(Key)))
                {
                    if (!Settings.Load(PreferenceKey(key), false))
                    {
                        continue;
                    }
                    if (!SetEnabledLocked(key, false))
                    {
                        allOk = false;
                    }
                }
                return allOk;
            }
        }

        // 单值注册表开关：沿用 batch13 的 ReversibleReg 模式。
        private static readonly ReversibleReg ForegroundLockReg = new ReversibleReg(
            Registry.CurrentUser, "Control Panel\\Desktop", "ForegroundLockTimeout",
            RegistryValueKind.DWord, "PrevGt2ForegroundLock");

        private static readonly ReversibleReg VisualFxReg = new ReversibleReg(
            Registry.CurrentUser, "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects",
            "VisualFXSetting", RegistryValueKind.DWord, "PrevGt2VisualFx");

        private static readonly ReversibleReg DiagTrackReg = new ReversibleReg(
            Registry.LocalMachine, "SYSTEM\\CurrentControlSet\\Services\\DiagTrack", "Start",
            RegistryValueKind.DWord, "PrevGt2DiagTrack");

        private static bool DiagTrackApply()
        {
            if (SvcState.Query("DiagTrack") == 0)
            {
                Logger.Info(() => Lang.F("log.gtweaks2.3", Lang.T("set.gtweaks2.diagtrack")));
                return false;
            }
            if (!DiagTrackReg.Apply(4))
            {
                return false;
            }
            bool confirmed;
            bool stopped = SvcCtl.StopIfRunning("DiagTrack", out confirmed);
            if (!stopped && SvcState.Query("DiagTrack") == 4)
            {
                Logger.Info(() => Lang.T("log.gtweaks2.7"));
            }
            return true;
        }

        // 多值注册表备份恢复：一个 Settings 字符串槽存一整个开关的原值与已应用值。
        // 槽格式：第 1 行 "1"；第 2 行原值条目（\u001e 分隔）；第 3 行已应用值条目。
        // 条目字段以 \u001f 分隔：hive(L/C) | 子键 | 值名 | 种类(D/S/K) | 值编码。
        // 值编码："A" = 原来缺省；"D" + 十进制 = DWORD；"S" + 文本 = 字符串。
        // 种类 K 是子键存在性记录（值名空）：原值 "A" = 子键原来不存在，"E" = 已存在；
        // 恢复时若子键原来不存在且已空，就把子键删掉。注册表值里不会出现分隔符。
        private sealed class RegSetEntry
        {
            public RegistryKey Hive;
            public string SubKey;
            public string Name;
            public RegistryValueKind Kind;
            public object NewValue;
        }

        private static RegistryKey HiveFrom(char c)
        {
            return c == 'C' ? Registry.CurrentUser : Registry.LocalMachine;
        }

        private static char HiveTo(RegistryKey hive)
        {
            return hive == Registry.CurrentUser ? 'C' : 'L';
        }

        private static string EncodeSetValue(RegistryValueKind kind, object value)
        {
            if (value == null)
            {
                return "A";
            }
            if (kind == RegistryValueKind.DWord)
            {
                return "D" + Convert.ToInt64(value).ToString();
            }
            return "S" + value.ToString();
        }

        private static bool DecodeSetValue(string encoded, RegistryValueKind kind, out object value)
        {
            value = null;
            if (encoded == null || encoded.Length == 0 || encoded == "A")
            {
                return false;
            }
            if (kind == RegistryValueKind.DWord)
            {
                if (encoded[0] != 'D')
                {
                    return false;
                }
                long parsed;
                if (!long.TryParse(encoded.Substring(1), out parsed))
                {
                    return false;
                }
                value = (int)parsed;
                return true;
            }
            if (encoded[0] != 'S')
            {
                return false;
            }
            value = encoded.Substring(1);
            return true;
        }

        private static bool SetValuesEqual(RegistryValueKind kind, object a, object b)
        {
            try
            {
                if (a == null || b == null)
                {
                    return a == b;
                }
                if (kind == RegistryValueKind.DWord)
                {
                    return Convert.ToInt64(a) == Convert.ToInt64(b);
                }
                return string.Equals(a.ToString(), b.ToString(), StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }

        private static bool RegSetApply(string slot, List<RegSetEntry> targets, List<RegSetEntry> keyMarks)
        {
            string stored = Settings.LoadStr(slot, "");
            List<string> origEntries = new List<string>();
            bool haveBackup = stored.Length > 0;
            if (!haveBackup)
            {
                foreach (RegSetEntry target in targets)
                {
                    string orig = "A";
                    try
                    {
                        using (RegistryKey key = target.Hive.OpenSubKey(target.SubKey))
                        {
                            if (key != null)
                            {
                                object current = key.GetValue(target.Name);
                                if (current != null)
                                {
                                    RegistryValueKind currentKind = RegistryValueKind.Unknown;
                                    try
                                    {
                                        currentKind = key.GetValueKind(target.Name);
                                    }
                                    catch
                                    {
                                    }
                                    orig = EncodeSetValue(currentKind, current);
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                    origEntries.Add(string.Concat(HiveTo(target.Hive), "\u001f", target.SubKey, "\u001f", target.Name, "\u001f",
                        target.Kind == RegistryValueKind.DWord ? "D" : "S", "\u001f", orig));
                }
                foreach (RegSetEntry mark in keyMarks)
                {
                    bool exists = false;
                    try
                    {
                        using (RegistryKey key = mark.Hive.OpenSubKey(mark.SubKey))
                        {
                            exists = key != null;
                        }
                    }
                    catch
                    {
                    }
                    origEntries.Add(string.Concat(HiveTo(mark.Hive), "\u001f", mark.SubKey, "\u001f", "\u001fK\u001f", exists ? "E" : "A"));
                }
                stored = "1\n" + string.Join("\u001e", origEntries.ToArray()) + "\n";
                Settings.SaveStr(slot, stored);
                if (Settings.LoadStr(slot, "") != stored)
                {
                    Logger.Info(() => Lang.F("log.gtweaks2.3", ""));
                    return false;
                }
            }
            else
            {
                string[] parts = stored.Split('\n');
                if (parts.Length < 2 || parts[0] != "1")
                {
                    Settings.SaveStr(slot, "");
                    Logger.Info(() => Lang.F("log.gtweaks2.3", ""));
                    return false;
                }
                foreach (string entry in parts[1].Split(new char[] { '\u001e' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    origEntries.Add(entry);
                }
            }
            List<string> appliedEntries = new List<string>();
            foreach (RegSetEntry target in targets)
            {
                appliedEntries.Add(string.Concat(HiveTo(target.Hive), "\u001f", target.SubKey, "\u001f", target.Name, "\u001f",
                    target.Kind == RegistryValueKind.DWord ? "D" : "S", "\u001f", EncodeSetValue(target.Kind, target.NewValue)));
            }
            bool written = true;
            foreach (RegSetEntry target in targets)
            {
                try
                {
                    using (RegistryKey key = target.Hive.CreateSubKey(target.SubKey))
                    {
                        if (key == null)
                        {
                            written = false;
                            break;
                        }
                        key.SetValue(target.Name, target.NewValue, target.Kind);
                        object readback = key.GetValue(target.Name);
                        if (!SetValuesEqual(target.Kind, readback, target.NewValue))
                        {
                            written = false;
                            break;
                        }
                    }
                }
                catch
                {
                    written = false;
                    break;
                }
            }
            if (!written)
            {
                RegSetRestoreOriginals(origEntries);
                return false;
            }
            string full = "1\n" + string.Join("\u001e", origEntries.ToArray()) + "\n" + string.Join("\u001e", appliedEntries.ToArray());
            Settings.SaveStr(slot, full);
            return Settings.LoadStr(slot, "") == full;
        }

        private static void RegSetRestoreOriginals(List<string> origEntries)
        {
            foreach (string entry in origEntries)
            {
                string[] fields = entry.Split('\u001f');
                if (fields.Length != 5 || fields[3] == "K")
                {
                    continue;
                }
                try
                {
                    RegistryKey hive = HiveFrom(fields[0][0]);
                    RegistryValueKind kind = fields[3] == "D" ? RegistryValueKind.DWord : RegistryValueKind.String;
                    object value;
                    using (RegistryKey key = hive.OpenSubKey(fields[1], true))
                    {
                        if (key == null)
                        {
                            continue;
                        }
                        if (!DecodeSetValue(fields[4], kind, out value))
                        {
                            key.DeleteValue(fields[2], false);
                        }
                        else
                        {
                            key.SetValue(fields[2], value, kind);
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private static bool RegSetRestore(string slot)
        {
            string stored = Settings.LoadStr(slot, "");
            if (stored.Length == 0)
            {
                return true;
            }
            string[] parts = stored.Split('\n');
            if (parts.Length < 2 || parts[0] != "1")
            {
                Settings.SaveStr(slot, "");
                Logger.Info(() => Lang.F("log.gtweaks2.4", ""));
                return false;
            }
            List<string> origEntries = new List<string>();
            foreach (string entry in parts[1].Split(new char[] { '\u001e' }, StringSplitOptions.RemoveEmptyEntries))
            {
                origEntries.Add(entry);
            }
            if (parts.Length >= 3 && parts[2].Length > 0)
            {
                foreach (string entry in parts[2].Split(new char[] { '\u001e' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] fields = entry.Split('\u001f');
                    if (fields.Length != 5)
                    {
                        continue;
                    }
                    try
                    {
                        RegistryKey hive = HiveFrom(fields[0][0]);
                        RegistryValueKind kind = fields[3] == "D" ? RegistryValueKind.DWord : RegistryValueKind.String;
                        object expected;
                        if (!DecodeSetValue(fields[4], kind, out expected))
                        {
                            continue;
                        }
                        using (RegistryKey key = hive.OpenSubKey(fields[1]))
                        {
                            object current = key == null ? null : key.GetValue(fields[2]);
                            if (!SetValuesEqual(kind, current, expected))
                            {
                                Settings.SaveStr(slot, "");
                                Logger.Info(() => Lang.F("log.gtweaks2.4", ""));
                                return true;
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }
            RegSetRestoreOriginals(origEntries);
            foreach (string entry in origEntries)
            {
                string[] fields = entry.Split('\u001f');
                if (fields.Length != 5 || fields[3] != "K" || fields[4] != "A")
                {
                    continue;
                }
                try
                {
                    RegistryKey hive = HiveFrom(fields[0][0]);
                    using (RegistryKey key = hive.OpenSubKey(fields[1]))
                    {
                        if (key == null || key.ValueCount != 0 || key.SubKeyCount != 0)
                        {
                            continue;
                        }
                    }
                    hive.DeleteSubKey(fields[1], false);
                }
                catch
                {
                }
            }
            Settings.SaveStr(slot, "");
            return Settings.LoadStr(slot, "").Length == 0;
        }

        // 1. 按游戏 QoS 标记 DSCP 46：RyanTool 网络调整2.bat 的 8 款游戏固定清单。
        // 做成一个全局开关，不做按游戏开关：按游戏要动游戏库档案结构与深度调优
        // 界面；这 8 条策略在对应 exe 不运行时不起作用，所以一个开关安全简单。
        // New-NetQosPolicy 写的是同一个组策略 QoS 存储，注册表写入就是其机制，
        // 不另起 PowerShell。DSCP 标记出局域网后一般会被运营商忽略。
        private static readonly string[] QosExes = new string[]
        {
            "VALORANT-Win64-Shipping.exe",
            "FortniteClient-Win64-Shipping.exe",
            "DeltaForceClient-Win64-Shipping.exe",
            "NarakaBladepoint.exe",
            "LeagueClient.exe",
            "TslGame.exe",
            "cs2.exe",
            "r5apex.exe"
        };

        private static readonly string[][] QosValues = new string[][]
        {
            new string[] { "Version", "1.0" },
            new string[] { "Application Name", null },
            new string[] { "Protocol", "*" },
            new string[] { "Local Port", "*" },
            new string[] { "Local IP", "*" },
            new string[] { "Local IP Prefix Length", "*" },
            new string[] { "Remote Port", "*" },
            new string[] { "Remote IP", "*" },
            new string[] { "Remote IP Prefix Length", "*" },
            new string[] { "DSCP Value", "46" },
            new string[] { "Throttle Rate", "-1" }
        };

        private static bool QosApply()
        {
            List<RegSetEntry> targets = new List<RegSetEntry>();
            List<RegSetEntry> marks = new List<RegSetEntry>();
            foreach (string exe in QosExes)
            {
                string subKey = "SOFTWARE\\Policies\\Microsoft\\Windows\\QoS\\" + exe;
                marks.Add(new RegSetEntry { Hive = Registry.LocalMachine, SubKey = subKey });
                foreach (string[] pair in QosValues)
                {
                    targets.Add(new RegSetEntry
                    {
                        Hive = Registry.LocalMachine,
                        SubKey = subKey,
                        Name = pair[0],
                        Kind = RegistryValueKind.String,
                        NewValue = pair[1] == null ? exe : pair[1]
                    });
                }
            }
            return RegSetApply("PrevGt2Qos", targets, marks);
        }

        private static bool QosRestore()
        {
            return RegSetRestore("PrevGt2Qos");
        }

        // 2. 网卡节能全关：RyanTool 网络调整.bat 的 22 项，只写已存在的值（与 .bat
        // 的 reg query 守卫一致），只动带 *SpeedDuplex 的网卡类子键。需重启电脑
        // （或禁用再启用网卡）才生效。
        private static readonly string[][] NicValues = new string[][]
        {
            new string[] { "*DeviceSleepOnDisconnect", "S" },
            new string[] { "*EEE", "S" },
            new string[] { "*ModernStandbyWoLMagicPacket", "S" },
            new string[] { "*SelectiveSuspend", "S" },
            new string[] { "*WakeOnMagicPacket", "S" },
            new string[] { "*WakeOnPattern", "S" },
            new string[] { "AutoPowerSaveModeEnabled", "S" },
            new string[] { "EEELinkAdvertisement", "S" },
            new string[] { "EeePhyEnable", "S" },
            new string[] { "EnableGreenEthernet", "S" },
            new string[] { "EnableModernStandby", "S" },
            new string[] { "GigaLite", "S" },
            new string[] { "PnPCapabilities", "D" },
            new string[] { "PowerDownPll", "S" },
            new string[] { "PowerSavingMode", "S" },
            new string[] { "ReduceSpeedOnPowerDown", "S" },
            new string[] { "S5WakeOnLan", "S" },
            new string[] { "SavePowerNowEnabled", "S" },
            new string[] { "ULPMode", "S" },
            new string[] { "WakeOnLink", "S" },
            new string[] { "WakeOnSlot", "S" },
            new string[] { "WakeUpModeCap", "S" }
        };

        private const string NicClassKey = "SYSTEM\\CurrentControlSet\\Control\\Class\\{4d36e972-e325-11ce-bfc1-08002be10318}";

        private static List<RegSetEntry> NicTargets()
        {
            List<RegSetEntry> targets = new List<RegSetEntry>();
            try
            {
                using (RegistryKey classKey = Registry.LocalMachine.OpenSubKey(NicClassKey))
                {
                    if (classKey == null)
                    {
                        return targets;
                    }
                    foreach (string sub in classKey.GetSubKeyNames())
                    {
                        string subKey = NicClassKey + "\\" + sub;
                        try
                        {
                            using (RegistryKey adapter = Registry.LocalMachine.OpenSubKey(subKey))
                            {
                                if (adapter == null || adapter.GetValue("*SpeedDuplex") == null)
                                {
                                    continue;
                                }
                                foreach (string[] pair in NicValues)
                                {
                                    if (adapter.GetValue(pair[0]) == null)
                                    {
                                        continue;
                                    }
                                    targets.Add(new RegSetEntry
                                    {
                                        Hive = Registry.LocalMachine,
                                        SubKey = subKey,
                                        Name = pair[0],
                                        Kind = pair[1] == "D" ? RegistryValueKind.DWord : RegistryValueKind.String,
                                        NewValue = pair[1] == "D" ? (object)24 : (object)"0"
                                    });
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch
            {
            }
            return targets;
        }

        private static bool NicApply()
        {
            List<RegSetEntry> targets = NicTargets();
            if (targets.Count == 0)
            {
                Logger.Info(() => Lang.F("log.gtweaks2.3", Lang.T("set.gtweaks2.nicpowersave")));
                return false;
            }
            return RegSetApply("PrevGt2Nic", targets, new List<RegSetEntry>());
        }

        private static bool NicRestore()
        {
            return RegSetRestore("PrevGt2Nic");
        }

        // 7. MSI 中断优先级：只动 PCI 枚举里 Class 为 Display（显卡）或 Net
        // （网卡）的设备，把 DevicePriority 设为 3（高）。MSISupported 不动
        // （改中断模式风险更大）。需重启电脑才生效；不用 MSI 的设备不受影响。
        private static bool MsiApply()
        {
            List<RegSetEntry> targets = new List<RegSetEntry>();
            List<RegSetEntry> marks = new List<RegSetEntry>();
            try
            {
                using (RegistryKey pci = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Enum\\PCI"))
                {
                    if (pci == null)
                    {
                        return false;
                    }
                    foreach (string device in pci.GetSubKeyNames())
                    {
                        using (RegistryKey deviceKey = pci.OpenSubKey(device))
                        {
                            if (deviceKey == null)
                            {
                                continue;
                            }
                            foreach (string instance in deviceKey.GetSubKeyNames())
                            {
                                string instancePath = "SYSTEM\\CurrentControlSet\\Enum\\PCI\\" + device + "\\" + instance;
                                try
                                {
                                    using (RegistryKey inst = Registry.LocalMachine.OpenSubKey(instancePath))
                                    {
                                        if (inst == null)
                                        {
                                            continue;
                                        }
                                        object cls = inst.GetValue("Class");
                                        if (cls == null || (cls.ToString() != "Display" && cls.ToString() != "Net"))
                                        {
                                            continue;
                                        }
                                    }
                                }
                                catch
                                {
                                    continue;
                                }
                                string policyKey = instancePath + "\\Device Parameters\\Interrupt Management\\Affinity Policy";
                                marks.Add(new RegSetEntry { Hive = Registry.LocalMachine, SubKey = policyKey });
                                targets.Add(new RegSetEntry
                                {
                                    Hive = Registry.LocalMachine,
                                    SubKey = policyKey,
                                    Name = "DevicePriority",
                                    Kind = RegistryValueKind.DWord,
                                    NewValue = 3
                                });
                            }
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            if (targets.Count == 0)
            {
                Logger.Info(() => Lang.F("log.gtweaks2.3", Lang.T("set.gtweaks2.msi")));
                return false;
            }
            return RegSetApply("PrevGt2Msi", targets, marks);
        }

        private static bool MsiRestore()
        {
            return RegSetRestore("PrevGt2Msi");
        }

        // 3. DNS：开关只改 DNS 服务器（阿里 223.5.5.5 / 223.6.6.6），不改 IP、
        // 网关等其他网络设置；按钮做 .bat 里的一键修复流程（清理缓存、重置
        // Winsock 与 TCP/IP、释放并重新获取 IP）。
        private const string DnsPrimary = "223.5.5.5";

        private const string DnsSecondary = "223.6.6.6";

        private static string[] DnsActiveAdapters()
        {
            List<string> names = new List<string>();
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    if (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet &&
                        nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211)
                    {
                        continue;
                    }
                    string name = nic.Name;
                    if (name == null || name.Length == 0 || name.IndexOf('"') >= 0)
                    {
                        continue;
                    }
                    names.Add(name);
                }
            }
            catch
            {
            }
            return names.ToArray();
        }

        private static List<string> DnsServers(string adapterName)
        {
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.Name != adapterName)
                    {
                        continue;
                    }
                    List<string> list = new List<string>();
                    foreach (System.Net.IPAddress address in nic.GetIPProperties().DnsAddresses)
                    {
                        list.Add(address.ToString());
                    }
                    return list;
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool DnsApply()
        {
            string[] adapters = DnsActiveAdapters();
            if (adapters.Length == 0)
            {
                Logger.Info(() => Lang.F("log.gtweaks2.3", Lang.T("set.gtweaks2.dns")));
                return false;
            }
            string stored = Settings.LoadStr("PrevGt2Dns", "");
            if (stored.Length == 0)
            {
                List<string> entries = new List<string>();
                foreach (string adapter in adapters)
                {
                    List<string> servers = DnsServers(adapter);
                    if (servers == null)
                    {
                        continue;
                    }
                    entries.Add(adapter + "\u001f" + string.Join(",", servers.ToArray()));
                }
                if (entries.Count == 0)
                {
                    return false;
                }
                stored = string.Join("\u001e", entries.ToArray());
                Settings.SaveStr("PrevGt2Dns", stored);
                if (Settings.LoadStr("PrevGt2Dns", "") != stored)
                {
                    Logger.Info(() => Lang.F("log.gtweaks2.3", ""));
                    return false;
                }
            }
            bool allOk = true;
            foreach (string adapter in adapters)
            {
                string output;
                bool setOk = RunTool("netsh", "interface ip set dns name=\"" + adapter + "\" static " + DnsPrimary, 30000, out output);
                bool addOk = setOk && RunTool("netsh", "interface ip add dns name=\"" + adapter + "\" " + DnsSecondary + " index=2", 30000, out output);
                List<string> servers = DnsServers(adapter);
                if (!addOk || servers == null || servers.Count == 0 || servers[0] != DnsPrimary)
                {
                    allOk = false;
                }
            }
            return allOk;
        }

        private static bool DnsRestore()
        {
            string stored = Settings.LoadStr("PrevGt2Dns", "");
            if (stored.Length == 0)
            {
                return true;
            }
            bool allOk = true;
            foreach (string entry in stored.Split(new char[] { '\u001e' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] fields = entry.Split('\u001f');
                if (fields.Length != 2)
                {
                    continue;
                }
                string adapter = fields[0];
                if (DnsServers(adapter) == null)
                {
                    continue;
                }
                string output;
                string[] original = fields[1].Length == 0
                    ? new string[0]
                    : fields[1].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                bool ok;
                if (original.Length == 0)
                {
                    ok = RunTool("netsh", "interface ip set dns name=\"" + adapter + "\" dhcp", 30000, out output);
                }
                else
                {
                    ok = RunTool("netsh", "interface ip set dns name=\"" + adapter + "\" static " + original[0], 30000, out output);
                    for (int i = 1; ok && i < original.Length; i++)
                    {
                        ok = RunTool("netsh", "interface ip add dns name=\"" + adapter + "\" " + original[i] + " index=" + (i + 1), 30000, out output);
                    }
                }
                if (!ok)
                {
                    allOk = false;
                }
            }
            if (allOk)
            {
                Settings.SaveStr("PrevGt2Dns", "");
                return Settings.LoadStr("PrevGt2Dns", "").Length == 0;
            }
            return false;
        }

        // DNS 一键修复：.bat 的流程。调用方在后台线程跑，跑完回 UI 线程弹结果。
        internal static bool RunDnsRepair()
        {
            string output;
            bool flushOk = RunTool("ipconfig", "/flushdns", 30000, out output);
            bool winsockOk = RunTool("netsh", "winsock reset", 60000, out output);
            string temp = Environment.GetEnvironmentVariable("TEMP");
            string resetLog = (temp == null || temp.Length == 0)
                ? "resetlog.txt"
                : System.IO.Path.Combine(temp, "XGameToolkit-ip-reset.log");
            bool ipOk = RunTool("netsh", "int ip reset \"" + resetLog + "\"", 60000, out output);
            bool releaseOk = RunTool("ipconfig", "/release", 120000, out output);
            bool renewOk = RunTool("ipconfig", "/renew", 120000, out output);
            bool ok = flushOk && winsockOk && ipOk && releaseOk && renewOk;
            Logger.Info(() => Lang.T(ok ? "log.gtweaks2.5" : "log.gtweaks2.6"));
            return ok;
        }

        // 8. TCP 自动调谐：normal 就是 Windows 默认值；开关主要修复自动调谐被
        // 关掉的系统。取值从 netsh 回显里解析（值本身恒为英文），解析失败就
        // 拒绝执行（备份不了就不敢改）。
        private static readonly string[] TcpLevels = new string[]
        {
            "normal", "disabled", "highlyrestricted", "restricted", "experimental"
        };

        private static string TcpAutotuneLevel()
        {
            string output;
            if (!RunTool("netsh", "int tcp show global", 30000, out output))
            {
                return null;
            }
            string[] lines = output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line.IndexOf("Auto-Tuning", StringComparison.OrdinalIgnoreCase) < 0 &&
                    line.IndexOf("自动调谐", StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                int colon = line.LastIndexOf(':');
                if (colon < 0)
                {
                    continue;
                }
                string value = line.Substring(colon + 1).Trim().ToLowerInvariant();
                foreach (string level in TcpLevels)
                {
                    if (value == level)
                    {
                        return value;
                    }
                }
                return null;
            }
            return null;
        }

        private static bool TcpAutotuneApply()
        {
            string stored = Settings.LoadStr("PrevGt2TcpAutotune", "");
            if (stored.Length == 0)
            {
                string current = TcpAutotuneLevel();
                if (current == null)
                {
                    Logger.Info(() => Lang.F("log.gtweaks2.3", Lang.T("set.gtweaks2.tcpautotune")));
                    return false;
                }
                Settings.SaveStr("PrevGt2TcpAutotune", current);
                if (Settings.LoadStr("PrevGt2TcpAutotune", "") != current)
                {
                    return false;
                }
            }
            string output;
            if (!RunTool("netsh", "int tcp set global autotuninglevel=normal", 30000, out output))
            {
                return false;
            }
            RunTool("ipconfig", "/flushdns", 30000, out output);
            return TcpAutotuneLevel() == "normal";
        }

        private static bool TcpAutotuneRestore()
        {
            string stored = Settings.LoadStr("PrevGt2TcpAutotune", "");
            if (stored.Length == 0)
            {
                return true;
            }
            string output;
            bool ok = RunTool("netsh", "int tcp set global autotuninglevel=" + stored, 30000, out output);
            if (ok)
            {
                Settings.SaveStr("PrevGt2TcpAutotune", "");
                return Settings.LoadStr("PrevGt2TcpAutotune", "").Length == 0;
            }
            return false;
        }

        private static bool RunTool(string fileName, string arguments, int timeoutMs, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = fileName;
                info.Arguments = arguments;
                info.UseShellExecute = false;
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
                info.CreateNoWindow = true;
                using (Process process = Process.Start(info))
                {
                    if (process == null)
                    {
                        return false;
                    }
                    string stdout = process.StandardOutput.ReadToEnd();
                    string stderr = process.StandardError.ReadToEnd();
                    if (!process.WaitForExit(timeoutMs))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch
                        {
                        }
                        return false;
                    }
                    output = stdout + stderr;
                    return process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                Logger.Info(() => fileName + " " + ex.Message);
                return false;
            }
        }
    }
}
