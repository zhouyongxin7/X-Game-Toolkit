using Microsoft.Win32;

namespace XGameToolkitApp
{
    // Winhance 公开文档借鉴的持久化游戏优化开关：注册表路径与值来自公开文档，
    // 实现为本项目自写代码（ReversibleReg 备份恢复 + Settings 偏好 + 日志）。
    // 会话期策略不适用：这些值需重启或重新登录才生效，所以做成持久开关——
    // 首次开启前备份原值（缺省也记为缺省），关闭恢复原值。
    internal static class GamingTweaks
    {
        internal enum Key
        {
            Hags,
            GameMode,
            PrioritySeparation,
            NetThrottle,
            MouseAccel
        }

        private sealed class Spec
        {
            public readonly Key Id;

            public readonly ReversibleReg Reg;

            public readonly object GamingValue;

            public readonly string PreferenceKey;

            public readonly string TitleKey;

            public Spec(Key id, RegistryKey hive, string subKey, string valueName, RegistryValueKind kind, string slot, object gamingValue, string preferenceKey, string titleKey)
            {
                Id = id;
                Reg = new ReversibleReg(hive, subKey, valueName, kind, slot);
                GamingValue = gamingValue;
                PreferenceKey = preferenceKey;
                TitleKey = titleKey;
            }
        }

        private static readonly Spec[] Specs = new Spec[]
        {
            new Spec(Key.Hags, Registry.LocalMachine, "SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", RegistryValueKind.DWord, "PrevGtHags", 2, "GtHags", "set.gtweaks.hags"),
            new Spec(Key.GameMode, Registry.CurrentUser, "Software\\Microsoft\\GameBar", "AutoGameModeEnabled", RegistryValueKind.DWord, "PrevGtGameMode", 1, "GtGameMode", "set.gtweaks.gamemode"),
            new Spec(Key.PrioritySeparation, Registry.LocalMachine, "SYSTEM\\CurrentControlSet\\Control\\PriorityControl", "Win32PrioritySeparation", RegistryValueKind.DWord, "PrevGtPrioritySep", 38, "GtPrioritySeparation", "set.gtweaks.priority"),
            new Spec(Key.NetThrottle, Registry.LocalMachine, "SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile", "NetworkThrottlingIndex", RegistryValueKind.DWord, "PrevGtNetThrottle", 10, "GtNetThrottle", "set.gtweaks.netthrottle"),
            new Spec(Key.MouseAccel, Registry.CurrentUser, "Control Panel\\Mouse", "MouseSpeed", RegistryValueKind.String, "PrevGtMouseSpeed", "0", "GtMouseAccel", "set.gtweaks.mouse"),
        };

        private static readonly object lk = new object();

        private static Spec Find(Key key)
        {
            foreach (Spec spec in Specs)
            {
                if (spec.Id == key)
                {
                    return spec;
                }
            }
            return null;
        }

        internal static bool IsEnabled(Key key)
        {
            Spec spec = Find(key);
            if (spec == null)
            {
                return false;
            }
            return Settings.Load(spec.PreferenceKey, false);
        }

        internal static bool SetEnabled(Key key, bool enabled)
        {
            Spec spec = Find(key);
            if (spec == null)
            {
                return false;
            }
            lock (lk)
            {
                return SetEnabledLocked(spec, enabled);
            }
        }

        private static bool SetEnabledLocked(Spec spec, bool enabled)
        {
            bool ok = enabled ? spec.Reg.Apply(spec.GamingValue) : spec.Reg.Restore();
            if (!ok)
            {
                Logger.Info(() => Lang.F(enabled ? "log.gtweaks.3" : "log.gtweaks.4", Lang.T(spec.TitleKey)));
                return false;
            }
            Settings.Save(spec.PreferenceKey, enabled);
            Logger.Success(() => Lang.F(enabled ? "log.gtweaks.1" : "log.gtweaks.2", Lang.T(spec.TitleKey)));
            return true;
        }

        internal static bool RestoreAll()
        {
            lock (lk)
            {
                bool allOk = true;
                foreach (Spec spec in Specs)
                {
                    if (!Settings.Load(spec.PreferenceKey, false))
                    {
                        continue;
                    }
                    if (!SetEnabledLocked(spec, false))
                    {
                        allOk = false;
                    }
                }
                return allOk;
            }
        }
    }
}
