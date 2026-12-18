namespace XGameToolkitApp
{
    // 反作弊一律只保护、不压制（借鉴上游 Pavise v3.3.2.2：ACE 压制退役）
    // ACE、EasyAntiCheat、BattlEye、Vanguard 及游戏自带组件都不纳入后台治理、不改优先级/亲和性
    // 旧版本保存的逐游戏 ACE 压制开关不再生效；历史写入仍由原有回执在退局/启动时恢复
    // ACE 行只在 WeGame 游戏的深度调优里显示保护状态：WeGame 的 ACE（AntiCheatExpert）
    // 只随 WeGame 的游戏装，Steam/Epic 等游戏没有 ACE，所以显示仍只认 WeGame。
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

        // 压制已退役：无论旧开关保存的是什么，都不再压制任何反作弊进程。
        internal static bool Enabled(GameProfile profile)
        {
            return false;
        }
    }
}
