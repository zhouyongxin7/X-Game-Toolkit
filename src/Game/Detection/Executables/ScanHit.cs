namespace XGameToolkitApp
{
    internal class ScanHit
    {
        public string Name;

        public string Proc;

        public string Root;

        public string Exe;

        // 扫描来源平台（只在能确定时填，如 "WeGame"；未知为 null）。ACE 压制只给 WeGame 的游戏。
        public string Platform;

        public bool NeedsChoice;
    }
}
