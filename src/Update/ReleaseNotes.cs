using System;

namespace XGameToolkitApp
{
    internal static class ReleaseNotes
    {
        private const string SeenKey = "LastSeenNotesVersion";

        public static readonly ReleaseNote[] All = new ReleaseNote[3]
        {
            new ReleaseNote("1.0.0.0", "2026-12-01",
                new string[][]
                {
                    new[] { "设置新增「鸣谢」页，展示作者、代码贡献者和支持者，名单随官网更新。",
                        "Settings adds a Credits tab listing the author, code contributors and supporters. The list updates from the website." },
                    new[] { "设置新增「关闭更新检查」，开启后不再检查新版本，也不显示任何更新提示，仍可在关于页手动检查与更新。",
                        "Settings adds Turn off update checks. When on, XGameToolkit stops checking for new versions and shows no update prompts. You can still check and update manually on the About page." },
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "渲染线程和线程提优的识别等待缩短，默认只采集画面提交事件；绑定后定期复查提交线程是否更换。",
                        "Render thread and thread boost identification waits less and samples only frame-presentation events by default. After binding, XGameToolkit periodically checks whether the presenting thread has changed." },
                    new[] { "渲染线程绑核和普通线程清核分开处理，修复长时间对局后绑核失效。",
                        "Render thread pinning and ordinary thread core clearing are now handled separately, fixing pinning that stopped working in long matches." },
                    new[] { "清核改为整批记录和恢复，减少磁盘写入；新线程每 3 秒补扫一次。",
                        "Core clearing now records and restores threads in batches with fewer disk writes, and new threads are picked up every 3 seconds." },
                    new[] { "重点压制的 CPU 硬上限统一为整机 CPU 时间的 0.01%。",
                        "Focused suppression now uses a hard CPU cap of 0.01% of total system CPU time on every PC." },
                    new[] { "ReBAR 大小上限按驱动的 64 位类型写入，兼容旧的 32 位值，可选 1 GB 或 1.5 GB。",
                        "The ReBAR size limit is written as the driver's 64-bit value, older 32-bit values are still read, and 1 GB or 1.5 GB can be selected." },
                    new[] { "系统增强的虚拟化项按系统实际状态显示，被策略或 UEFI 拦下时写明原因；应用失败时可直接关闭开关，或点状态文字重试。",
                        "Virtualization items in System enhancements show the actual system state and say when a policy or UEFI blocks them. When applying fails, you can switch the item off or click the status text to retry." },
                    new[] { "游戏库保存失败时只还原并退出，不再清空数据；文件读不了时先询问，同意后备份旧库再新建。",
                        "If the Library fails to save, XGameToolkit restores it and exits instead of clearing data. If the file cannot be read, XGameToolkit asks first and, once you agree, backs up the old library before creating a new one." },
                    new[] { "英雄联盟相关后台线程改为按需启动。",
                        "League of Legends background threads now start only when needed." },
                    new[] { "概览 GPU 占用读取失败和线程识别未通过改为普通日志，不再标为警告。",
                        "Overview GPU usage read failures and unsuccessful thread identification are now logged as normal entries instead of warnings." },
                    new[] { "修复部分 Windows 版本无法查询电源节流豁免时没有提升计时器精度。",
                        "Fixed timer resolution not being raised on Windows versions that cannot query the power throttling exemption." },
                }),

            new ReleaseNote("1.0.1.0", "2026-12-05",
                new string[][]
                {
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "版本号升至 1.0.1。",
                        "Version bumped to 1.0.1." },
                    new[] { "清理全仓残留的 Pavise 名称，并删除 README 里「窗口与外观」「界面动效」两处过期文案。",
                        "Finished the repo-wide Pavise naming sweep and removed the two stale README rows about Window and appearance and interface animations." },
                    new[] { "渲染线程和线程提优的识别等待缩短，默认只采集画面提交事件；绑定后定期复查提交线程是否更换。",
                        "Render thread and thread boost identification waits less and samples only frame-presentation events by default. After binding, XGameToolkit periodically checks whether the presenting thread has changed." },
                    new[] { "渲染线程绑核和普通线程清核分开处理，修复长时间对局后绑核失效。",
                        "Render thread pinning and ordinary thread core clearing are now handled separately, fixing pinning that stopped working in long matches." },
                    new[] { "清核改为整批记录和恢复，减少磁盘写入；新线程每 3 秒补扫一次。",
                        "Core clearing now records and restores threads in batches with fewer disk writes, and new threads are picked up every 3 seconds." },
                    new[] { "重点压制的 CPU 硬上限统一为整机 CPU 时间的 0.01%。",
                        "Focused suppression now uses a hard CPU cap of 0.01% of total system CPU time on every PC." },
                    new[] { "ReBAR 大小上限按驱动的 64 位类型写入，兼容旧的 32 位值，可选 1 GB 或 1.5 GB。",
                        "The ReBAR size limit is written as the driver's 64-bit value, older 32-bit values are still read, and 1 GB or 1.5 GB can be selected." },
                    new[] { "系统增强的虚拟化项按系统实际状态显示，被策略或 UEFI 拦下时写明原因；应用失败时可直接关闭开关，或点状态文字重试。",
                        "Virtualization items in System enhancements show the actual system state and say when a policy or UEFI blocks them. When applying fails, you can switch the item off or click the status text to retry." },
                    new[] { "游戏库保存失败时只还原并退出，不再清空数据；文件读不了时先询问，同意后备份旧库再新建。",
                        "If the Library fails to save, XGameToolkit restores it and exits instead of clearing data. If the file cannot be read, XGameToolkit asks first and, once you agree, backs up the old library before creating a new one." },
                    new[] { "英雄联盟相关后台线程改为按需启动。",
                        "League of Legends background threads now start only when needed." },
                    new[] { "概览 GPU 占用读取失败和线程识别未通过改为普通日志，不再标为警告。",
                        "Overview GPU usage read failures and unsuccessful thread identification are now logged as normal entries instead of warnings." },
                    new[] { "修复部分 Windows 版本无法查询电源节流豁免时没有提升计时器精度。",
                        "Fixed timer resolution not being raised on Windows versions that cannot query the power throttling exemption." },
                }),

            new ReleaseNote("1.1.0.0", "2026-12-05",
                new string[][]
                {
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "版本号升至 1.1.0。",
                        "Version bumped to 1.1.0." },
                    new[] { "性能页新增「游戏优化」区：硬件加速 GPU 调度、游戏模式、前台程序优先调度、网络节流与关闭鼠标加速 5 项持久开关，默认全部关闭，首次开启前备份原值，关闭恢复原值。",
                        "The Performance page adds a Gaming tweaks section: five persistent switches for hardware-accelerated GPU scheduling, Game Mode, foreground program priority scheduling, network throttling and disabling mouse acceleration. All are off by default; originals are backed up before first use and restored when switched off." },
                    new[] { "硬件加速 GPU 调度将 HwSchMode 设为 2，需重启电脑才生效。",
                        "Hardware-accelerated GPU scheduling sets HwSchMode to 2 and takes effect after a PC restart." },
                    new[] { "游戏模式开关确保 AutoGameModeEnabled 为 1。",
                        "The Game Mode switch makes sure AutoGameModeEnabled is 1." },
                    new[] { "前台程序优先调度将 Win32PrioritySeparation 设为 38；其余多媒体调度值仍在「系统增强」→「调整」→「多媒体调度」里单独开关。",
                        "Foreground program priority scheduling sets Win32PrioritySeparation to 38; the other multimedia scheduling values remain individually switchable in System enhancements → Adjust → Multimedia scheduling." },
                    new[] { "网络节流开关将 NetworkThrottlingIndex 设为 10（轻节流）；系统增强里仍可选择完全关闭网络节流。",
                        "The network throttling switch sets NetworkThrottlingIndex to 10 (minimal throttling); System enhancements still offers disabling network throttling entirely." },
                    new[] { "关闭鼠标加速将 MouseSpeed 设为 0，需重启电脑才生效。",
                        "Disabling mouse acceleration sets MouseSpeed to 0 and takes effect after a PC restart." },
                    new[] { "这些注册表项重启或重新登录才生效，因此做成持久开关而非对局期策略；开关的每次改动都会记录日志。",
                        "These registry values only take effect after a restart or re-login, so they are persistent switches rather than per-match policies; every switch change is logged." },
                    new[] { "TcpAckFrequency / TCPNoDelay 不做改动：各方对 Nagle 开关的说法冲突，不赌一个值。",
                        "TcpAckFrequency / TCPNoDelay are left untouched: sources disagree on the Nagle switch, so no value is gambled on." },
                    new[] { "删除了无人引用的旧金色图标 docs/icon.svg；README 与软件一直用 docs/icon.png，窗口图标是 src/Assets/XGame.ico。",
                        "Removed the unreferenced old gold icon docs/icon.svg; the README and the app use docs/icon.png, and the window icon is src/Assets/XGame.ico." },
                    new[] { "Game DVR 与按游戏禁用全屏优化早已实现，本次未改动：前者在对局期间关闭后台录制，后者在游戏库深度调优里按游戏开关。",
                        "Game DVR and per-game fullscreen optimization disabling were already implemented and are unchanged: the former turns off background recording during matches, the latter is toggled per game in Library deep tuning." },
                    new[] { "中英文 README 已同步更新到 1.1。",
                        "The Chinese and English READMEs are updated to 1.1." },
                }),

        };

        public static ReleaseNote Current
        {
            get
            {
                ReleaseNote[] all = All;
                foreach (ReleaseNote releaseNote in all)
                {
                    if (string.Equals(releaseNote.Version, App.Version, StringComparison.OrdinalIgnoreCase))
                    {
                        return releaseNote;
                    }
                }
                return null;
            }
        }

        public static bool HasUnseen
        {
            get
            {
                return !string.Equals(Settings.LoadStr(SeenKey, ""), App.Version, StringComparison.OrdinalIgnoreCase);
            }
        }

        public static bool MarkSeen()
        {
            string saved;
            return Settings.SaveStrDurable(SeenKey, App.Version)
                && Settings.TryLoadStr(SeenKey, out saved)
                && string.Equals(saved, App.Version, StringComparison.OrdinalIgnoreCase);
        }
    }
}
