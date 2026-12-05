namespace XGameToolkitApp
{
    // 反作弊压制按游戏开启 默认关闭 对局中仅作用于已核验的 ACE 进程
    // 退局 游戏退出或关掉开关时撤销本方写入并按回执恢复 Vanguard 只保护 其他反作弊只保护或只记录
    // ACE 只给 WeGame 的游戏：WeGame 的 ACE（AntiCheatExpert）只随 WeGame 的游戏装，
    // Steam/Epic 等游戏没有 ACE，开关对它们没有意义，所以判定和显示都只认 WeGame。
    internal static class AntiCheatSuppressionPolicy
    {
        internal const string Key = "GameAntiCheatSuppressionV2";

        internal const string Off = "0";

        internal const string On = "1";

        internal const string WeGamePlatform = "WeGame";

        // 这款游戏是不是 WeGame 的：扫描时记下的平台优先；老库条目没有平台记录时，
        // 看 exe/根目录是否在 WeGameApps 下——WeGame 只把游戏装在 <盘>:\WeGameApps、
        // Program Files\WeGameApps、Program Files (x86)\WeGameApps 这三个位置（见 GameScan.FromWeGameApps）。
        internal static bool IsWeGameGame(GameProfile profile)
        {
            if (profile == null)
            {
                return false;
            }
            if (string.Equals(profile.Platform, WeGamePlatform, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return IsUnderWeGameApps(profile.ExecutablePath) || IsUnderWeGameApps(profile.Root);
        }

        private static bool IsUnderWeGameApps(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }
            // 路径里含 "\WeGameApps\" 即为 WeGame 的游戏目录；根目录本身就是 WeGameApps 时也算。
            string lower = path.ToLowerInvariant();
            return lower.Contains("\\wegameapps\\") || lower.EndsWith("\\wegameapps");
        }

        internal static bool Enabled(GameProfile profile)
        {
            string value;
            return profile != null && IsWeGameGame(profile) && profile.Overrides.TryGetValue(Key, out value) && value == On;
        }
    }
}
