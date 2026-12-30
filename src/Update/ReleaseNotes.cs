using System;

namespace XGameToolkitApp
{
    internal static class ReleaseNotes
    {
        private const string SeenKey = "LastSeenNotesVersion";

        public static readonly ReleaseNote[] All = new ReleaseNote[10]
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

            new ReleaseNote("26.12.5.0", "2026-12-05",
                new string[][]
                {
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "版本号升至 26.12.5。",
                        "Version bumped to 26.12.5." },
                    new[] { "性能页「游戏优化」区新增 8 项持久开关：按游戏 QoS 标记、网卡节能全关、阿里公共 DNS、前台锁定超时归零、关视觉特效、禁用 DiagTrack 服务、MSI 中断优先级与 TCP 自动调谐，默认全部关闭，首次开启前备份原值，关闭恢复原值。",
                        "The Performance page Gaming tweaks section gains eight more persistent switches: per-game QoS marking, NIC power saving off, Alibaba public DNS, foreground lock timeout, visual effects off, DiagTrack service disable, MSI interrupt priority and TCP auto-tuning. All are off by default; originals are backed up before first use and restored when switched off." },
                    new[] { "按游戏 QoS 标记为无畏契约、堡垒之夜、三角洲行动、永劫无间、英雄联盟、PUBG、CS2、Apex 的流量打 DSCP 46 标记；标记出局域网后一般会被运营商忽略。",
                        "Per-game QoS marking tags traffic from Valorant, Fortnite, Delta Force, Naraka: Bladepoint, League of Legends, PUBG, CS2 and Apex with DSCP 46; ISPs usually ignore the mark outside the LAN." },
                    new[] { "网卡节能全关关闭约 20 项节能、休眠与唤醒特性，需重启电脑（或禁用再启用网卡）才生效。",
                        "Turning off NIC power saving disables about 20 power-saving, sleep and wake features and takes effect after a PC restart (or after disabling and re-enabling the adapter)." },
                    new[] { "阿里公共 DNS 将已连接网卡的 DNS 改为 223.5.5.5 / 223.6.6.6，只改 DNS，不动 IP、网关等其他网络设置；「DNS 一键修复」另可清理 DNS 缓存、重置 Winsock 与 TCP/IP、释放并重新获取 IP。",
                        "Alibaba public DNS sets connected adapters to 223.5.5.5 / 223.6.6.6 and changes only DNS, not IP, gateway or other network settings; One-click DNS repair also flushes the DNS cache, resets Winsock and TCP/IP, and releases and renews the IP address." },
                    new[] { "前台锁定超时归零将 ForegroundLockTimeout 设为 0；关视觉特效将 VisualFXSetting 设为 2（最佳性能），需注销并重新登录才生效。",
                        "Foreground lock timeout sets ForegroundLockTimeout to 0; disabling visual effects sets VisualFXSetting to 2 (best performance) and takes effect after logging out and back in." },
                    new[] { "禁用 DiagTrack 服务停止诊断跟踪服务并将其启动类型设为禁用；关闭恢复原来的启动类型，服务在下次开机时按原设置启动。",
                        "Disabling the DiagTrack service stops the diagnostics tracking service and sets its start type to disabled; turning it off restores the original start type, and the service starts at next boot as before." },
                    new[] { "MSI 中断优先级只改显卡与网卡，把中断优先级设为高（DevicePriority=3），需重启电脑才生效；其他设备不动。",
                        "MSI interrupt priority only touches the GPU and network adapter, setting their interrupt priority to High (DevicePriority=3); it takes effect after a PC restart and leaves other devices alone." },
                    new[] { "TCP 自动调谐设为 normal（Windows 默认值），收益有限：主要修复自动调谐被关掉的系统。",
                        "TCP auto-tuning is set to normal (the Windows default); the benefit is limited, as it mainly repairs systems where auto-tuning was turned off." },
                    new[] { "这次新增的 8 项同样是持久开关而非对局期策略；开关的每次改动都会记录日志。",
                        "These eight new items are also persistent switches rather than per-match policies; every switch change is logged." },
                    new[] { "「恢复默认」一键还原全部 13 项游戏优化开关。",
                        "Restore defaults reverts all thirteen Gaming tweaks switches at once." },
                    new[] { "中英文 README 已同步更新到 1.2。",
                        "The Chinese and English READMEs are updated to 1.2." },
                }),

            new ReleaseNote("26.12.6.0", "2026-12-06",
                new string[][]
                {
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "版本号升至 26.12.6。",
                        "Version bumped to 26.12.6." },
                    new[] { "启动时新增开场动画：黑场中红色 HUD 边框划入，大 X 通电亮起，「Game Toolkit」逐字点亮，底部细红条加载，约 3.5 秒后淡入主界面；点一下或按任意键立即跳过。",
                        "Startup now opens with a splash animation: red HUD corner brackets draw in from black, the big X powers on, \"Game Toolkit\" lights up letter by letter, and a thin red loading bar fills at the bottom before fading into the main window in about 3.5 seconds; click or press any key to skip it." },
                    new[] { "新增安装包 XGameToolkit-setup.exe：装到 Program Files 下的 X Game Toolkit，自动创建桌面快捷方式和开始菜单快捷方式，带卸载程序，装完可勾选立即运行；便携版 zip 继续提供。",
                        "A new installer XGameToolkit-setup.exe is available: it installs to X Game Toolkit under Program Files, creates desktop and Start menu shortcuts, includes an uninstaller, and offers to run the app right after installing; the portable zip is still provided." },
                    new[] { "性能页「游戏优化」区新增 8 项持久开关：按游戏 QoS 标记、网卡节能全关、阿里公共 DNS、前台锁定超时归零、关视觉特效、禁用 DiagTrack 服务、MSI 中断优先级与 TCP 自动调谐，默认全部关闭，首次开启前备份原值，关闭恢复原值。",
                        "The Performance page Gaming tweaks section gains eight more persistent switches: per-game QoS marking, NIC power saving off, Alibaba public DNS, foreground lock timeout, visual effects off, DiagTrack service disable, MSI interrupt priority and TCP auto-tuning. All are off by default; originals are backed up before first use and restored when switched off." },
                    new[] { "按游戏 QoS 标记为无畏契约、堡垒之夜、三角洲行动、永劫无间、英雄联盟、PUBG、CS2、Apex 的流量打 DSCP 46 标记；标记出局域网后一般会被运营商忽略。",
                        "Per-game QoS marking tags traffic from Valorant, Fortnite, Delta Force, Naraka: Bladepoint, League of Legends, PUBG, CS2 and Apex with DSCP 46; ISPs usually ignore the mark outside the LAN." },
                    new[] { "网卡节能全关关闭约 20 项节能、休眠与唤醒特性，需重启电脑（或禁用再启用网卡）才生效。",
                        "Turning off NIC power saving disables about 20 power-saving, sleep and wake features and takes effect after a PC restart (or after disabling and re-enabling the adapter)." },
                    new[] { "阿里公共 DNS 将已连接网卡的 DNS 改为 223.5.5.5 / 223.6.6.6，只改 DNS，不动 IP、网关等其他网络设置；「DNS 一键修复」另可清理 DNS 缓存、重置 Winsock 与 TCP/IP、释放并重新获取 IP。",
                        "Alibaba public DNS sets connected adapters to 223.5.5.5 / 223.6.6.6 and changes only DNS, not IP, gateway or other network settings; One-click DNS repair also flushes the DNS cache, resets Winsock and TCP/IP, and releases and renews the IP address." },
                    new[] { "前台锁定超时归零将 ForegroundLockTimeout 设为 0；关视觉特效将 VisualFXSetting 设为 2（最佳性能），需注销并重新登录才生效。",
                        "Foreground lock timeout sets ForegroundLockTimeout to 0; disabling visual effects sets VisualFXSetting to 2 (best performance) and takes effect after logging out and back in." },
                    new[] { "禁用 DiagTrack 服务停止诊断跟踪服务并将其启动类型设为禁用；关闭恢复原来的启动类型，服务在下次开机时按原设置启动。",
                        "Disabling the DiagTrack service stops the diagnostics tracking service and sets its start type to disabled; turning it off restores the original start type, and the service starts at next boot as before." },
                    new[] { "MSI 中断优先级只改显卡与网卡，把中断优先级设为高（DevicePriority=3），需重启电脑才生效；其他设备不动。",
                        "MSI interrupt priority only touches the GPU and network adapter, setting their interrupt priority to High (DevicePriority=3); it takes effect after a PC restart and leaves other devices alone." },
                    new[] { "TCP 自动调谐设为 normal（Windows 默认值），收益有限：主要修复自动调谐被关掉的系统。",
                        "TCP auto-tuning is set to normal (the Windows default); the benefit is limited, as it mainly repairs systems where auto-tuning was turned off." },
                    new[] { "「恢复默认」一键还原全部 13 项游戏优化开关。",
                        "Restore defaults reverts all thirteen Gaming tweaks switches at once." },
                }),

            new ReleaseNote("26.12.6.1", "2026-12-06",
                new string[][]
                {
                    new[] { "「维护」页并入「常规」页。",
                        "The Maintenance tab is merged into General." },
                    new[] { "版本号升至 26.12.6.1。",
                        "Version bumped to 26.12.6.1." },
                    new[] { "启动时新增开场动画：黑场中红色 HUD 边框划入，大 X 通电亮起，「Game Toolkit」逐字点亮，底部细红条加载，约 3.5 秒后淡入主界面；点一下或按任意键立即跳过。",
                        "Startup now opens with a splash animation: red HUD corner brackets draw in from black, the big X powers on, \"Game Toolkit\" lights up letter by letter, and a thin red loading bar fills at the bottom before fading into the main window in about 3.5 seconds; click or press any key to skip it." },
                    new[] { "新增安装包 XGameToolkit-setup.exe：装到 Program Files 下的 X Game Toolkit，自动创建桌面快捷方式和开始菜单快捷方式，带卸载程序，装完可勾选立即运行；便携版 zip 继续提供。",
                        "A new installer XGameToolkit-setup.exe is available: it installs to X Game Toolkit under Program Files, creates desktop and Start menu shortcuts, includes an uninstaller, and offers to run the app right after installing; the portable zip is still provided." },
                    new[] { "性能页「游戏优化」区新增 8 项持久开关：按游戏 QoS 标记、网卡节能全关、阿里公共 DNS、前台锁定超时归零、关视觉特效、禁用 DiagTrack 服务、MSI 中断优先级与 TCP 自动调谐，默认全部关闭，首次开启前备份原值，关闭恢复原值。",
                        "The Performance page Gaming tweaks section gains eight more persistent switches: per-game QoS marking, NIC power saving off, Alibaba public DNS, foreground lock timeout, visual effects off, DiagTrack service disable, MSI interrupt priority and TCP auto-tuning. All are off by default; originals are backed up before first use and restored when switched off." },
                    new[] { "按游戏 QoS 标记为无畏契约、堡垒之夜、三角洲行动、永劫无间、英雄联盟、PUBG、CS2、Apex 的流量打 DSCP 46 标记；标记出局域网后一般会被运营商忽略。",
                        "Per-game QoS marking tags traffic from Valorant, Fortnite, Delta Force, Naraka: Bladepoint, League of Legends, PUBG, CS2 and Apex with DSCP 46; ISPs usually ignore the mark outside the LAN." },
                    new[] { "网卡节能全关关闭约 20 项节能、休眠与唤醒特性，需重启电脑（或禁用再启用网卡）才生效。",
                        "Turning off NIC power saving disables about 20 power-saving, sleep and wake features and takes effect after a PC restart (or after disabling and re-enabling the adapter)." },
                    new[] { "阿里公共 DNS 将已连接网卡的 DNS 改为 223.5.5.5 / 223.6.6.6，只改 DNS，不动 IP、网关等其他网络设置；「DNS 一键修复」另可清理 DNS 缓存、重置 Winsock 与 TCP/IP、释放并重新获取 IP。",
                        "Alibaba public DNS sets connected adapters to 223.5.5.5 / 223.6.6.6 and changes only DNS, not IP, gateway or other network settings; One-click DNS repair also flushes the DNS cache, resets Winsock and TCP/IP, and releases and renews the IP address." },
                    new[] { "前台锁定超时归零将 ForegroundLockTimeout 设为 0；关视觉特效将 VisualFXSetting 设为 2（最佳性能），需注销并重新登录才生效。",
                        "Foreground lock timeout sets ForegroundLockTimeout to 0; disabling visual effects sets VisualFXSetting to 2 (best performance) and takes effect after logging out and back in." },
                    new[] { "禁用 DiagTrack 服务停止诊断跟踪服务并将其启动类型设为禁用；关闭恢复原来的启动类型，服务在下次开机时按原设置启动。",
                        "Disabling the DiagTrack service stops the diagnostics tracking service and sets its start type to disabled; turning it off restores the original start type, and the service starts at next boot as before." },
                    new[] { "MSI 中断优先级只改显卡与网卡，把中断优先级设为高（DevicePriority=3），需重启电脑才生效；其他设备不动。",
                        "MSI interrupt priority only touches the GPU and network adapter, setting their interrupt priority to High (DevicePriority=3); it takes effect after a PC restart and leaves other devices alone." },
                    new[] { "TCP 自动调谐设为 normal（Windows 默认值），收益有限：主要修复自动调谐被关掉的系统。",
                        "TCP auto-tuning is set to normal (the Windows default); the benefit is limited, as it mainly repairs systems where auto-tuning was turned off." },
                    new[] { "「恢复默认」一键还原全部 13 项游戏优化开关。",
                        "Restore defaults reverts all thirteen Gaming tweaks switches at once." },
                    new[] { "修复「环境」页上下滚动时壁纸图案重叠、错位的问题：滚轮、拖动滚动条、键盘切换焦点滚动后，壁纸都会按真实位置重新绘制。",
                        "Fixed the wallpaper overlapping and drifting when scrolling the Environment page: after scrolling with the mouse wheel, the scrollbar or keyboard focus, the wallpaper is now redrawn at its true position." },
                }),

            new ReleaseNote("26.12.30.0", "2026-12-30",
                new string[][]
                {
                    new[] { "反作弊文案全界面统一为只保护、不压制：游戏库、AI 调优目录与葡萄牙语界面口径一致，历史压制设置不再生效。",
                        "Anti-cheat wording is now consistently protection-only across the interface: Library, the AI tuning catalog and the Portuguese UI agree, and historical suppression settings no longer take effect." },
                    new[] { "版本号升至 26.12.30。",
                        "Version bumped to 26.12.30." },
                }),

            new ReleaseNote("26.12.18.0", "2026-12-18",
                new string[][]
                {
                    new[] { "反作弊组件一律只保护、不压制：ACE、EasyAntiCheat、BattlEye、Vanguard 和游戏自带组件不纳入后台治理，优先级和核心范围保持不变。",
                        "Anti-cheat components now receive protection only and are never suppressed: ACE, EasyAntiCheat, BattlEye, Vanguard and game-bundled components stay outside background governance, with their priority and core range untouched." },
                    new[] { "普通后台进程限制在三个逻辑 CPU 内运行，并避开游戏占用的整个物理核；安全核不足时不收核。",
                        "Ordinary background processes are confined to three logical CPUs, avoiding the whole physical cores used by the game; no confinement is applied when safe cores are insufficient." },
                }),

            new ReleaseNote("26.12.8.0", "2026-12-07",
                new string[][]
                {
                    new[] { "整个界面统一为液态玻璃：所有控件的切角外形改为圆角，主窗口和全部弹窗改为大圆角，联系弹窗和导航栏同步。",
                        "The whole interface is now liquid glass: every control's cut-corner shape becomes rounded, and the main window and all dialogs get large rounded corners, with the contact dialog and navigation rail following." },
                    new[] { "版本号升至 26.12.8。",
                        "Version bumped to 26.12.8." },
                }),

            new ReleaseNote("26.12.7.0", "2026-12-07",
                new string[][]
                {
                    new[] { "界面升级为液态玻璃风格：卡片和面板背后是磨砂模糊的壁纸，边框改为大圆角加渐变光边、内侧柔光和顶部镜面高光。",
                        "The interface moves to a liquid-glass style: cards and panels sit on frosted, blurred wallpaper, with large rounded corners, a gradient light edge, an inner glow and a top specular highlight." },
                    new[] { "壁纸的磨砂层只在设置了壁纸时生效，且缓存复用，滚动和切换页面不会反复模糊；无壁纸时界面保持原样。",
                        "The frosted layer only applies when a wallpaper is set and is cached, so scrolling and switching pages do not re-blur; without a wallpaper the interface is unchanged." },
                    new[] { "版本号升至 26.12.7。",
                        "Version bumped to 26.12.7." },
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
