using Microsoft.Win32;

namespace XGameApp
{
    internal static class GlobalTimerResTweak
    {
        private const string KernelKey = "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel";

        private const string OnKey = "GlobalTimerResByXGame";

        private static readonly ReversibleReg Global = new ReversibleReg(Registry.LocalMachine, KernelKey, "GlobalTimerResolutionRequests", RegistryValueKind.DWord, "PrevGlobalTimerRes");

        private static readonly object lk = new object();

        public static bool EnabledByXGame
        {
            get
            {
                return Settings.Load("GlobalTimerResByXGame", false);
            }
        }

        public static bool OwnsState
        {
            get
            {
                if (!EnabledByXGame)
                {
                    return Global.HasBackup;
                }
                return true;
            }
        }

        public static bool CurrentlyOn()
        {
            return Global.Matches(1);
        }

        public static bool Enable()
        {
            lock (lk)
            {
                if (!Native.IsElevated())
                {
                    return false;
                }
                if (!Global.Apply(1))
                {
                    Logger.Info(() => Lang.T("log.gtimer.1"));
                    return false;
                }
                if (!Settings.Save("GlobalTimerResByXGame", true))
                {
                    return false;
                }
                Logger.Warn(() => Lang.T("log.gtimer.2"));
                return true;
            }
        }

        public static bool Restore()
        {
            lock (lk)
            {
                if (!Global.Restore())
                {
                    Logger.Info(() => Lang.T("log.gtimer.3"));
                    return false;
                }
                if (!Settings.Save("GlobalTimerResByXGame", false))
                {
                    return false;
                }
                Logger.Warn(() => Lang.T("log.gtimer.4"));
                return true;
            }
        }
    }
}
