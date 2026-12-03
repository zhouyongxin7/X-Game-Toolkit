using Microsoft.Win32;

namespace XGameToolkitApp
{
    internal static class MpoTweak
    {
        private const string Val = "OverlayTestMode";

        private const int DisableValue = 5;

        private static readonly ReversibleReg Overlay = new ReversibleReg(Registry.LocalMachine, "SOFTWARE\\Microsoft\\Windows\\Dwm", Val, RegistryValueKind.DWord, "PrevMpoOverlay");

        public static bool DisabledByXGameToolkit
        {
            get
            {
                return Settings.Load("MpoOffByXGameToolkit", false);
            }
        }

        public static bool CurrentlyDisabled()
        {
            try
            {
                using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\Dwm"))
                {
                    if (registryKey == null)
                    {
                        return false;
                    }
                    object value = registryKey.GetValue(Val);
                    return value is int && (int)value == DisableValue;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool Restore()
        {
            try
            {
                bool hadOwnedSetting = false;
                bool restored = true;
                if (Overlay.HasBackup)
                {
                    restored = Overlay.Restore();
                    hadOwnedSetting = true;
                }
                else if (DisabledByXGameToolkit && CurrentlyDisabled())
                {
                    restored = RemoveValue();
                    hadOwnedSetting = true;
                }
                if (!restored)
                {
                    return false;
                }
                Settings.Save("MpoOffByXGameToolkit", false);
                if (Settings.Load("MpoOffByXGameToolkit", true))
                {
                    return false;
                }
                if (hadOwnedSetting)
                {
                    Logger.Warn(() => Lang.T("log.mpotweak.1"));
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool RemoveValue()
        {
            try
            {
                using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\Dwm", true))
                {
                    if (registryKey == null)
                    {
                        return true;
                    }
                    if (registryKey.GetValue(Val) != null)
                    {
                        registryKey.DeleteValue(Val, false);
                    }
                    return registryKey.GetValue(Val) == null;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
