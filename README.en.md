<div align="center">

<img src="docs/icon.png" width="88" height="88" alt="X Game Toolkit logo">

# X Game Toolkit

[简体中文](README.md) · **English**

### Keep resources for your game. -Yongxin

This project is a free, open-source runtime resource orchestrator for Windows games.

Intelligent background suppression during play helps your existing hardware devote more of its performance to the current game.

Author: Zhou Yongxin

Contact: zhouyongxin777@gmail.com

**Source version 26.12.6.1 · Intelligent background · Game configuration · Diagnostic logs**

</div>

## Why runtime resource orchestration?

X Game Toolkit is a free, open-source **runtime resource orchestrator for Windows games**. Built around intelligent background suppression during play, it coordinates CPU placement, critical threads, performance priorities, and power policies for the current game.

**X Game Toolkit focuses on how resources are allocated and used while a game is running.** Game-thread placement, CPU selection, power states, and competing workloads all shape the gaming experience. Per-game configuration, execution checks, and restoration after play give players control over runtime scheduling and help them get more from the hardware they already own.

Our goal is to make **professional Windows gaming resource management freely available to every player, for a smoother and more consistent gaming experience.** Players should not need expensive optimization software to make good use of their own hardware. That is why X Game Toolkit remains free and open source: its implementation can be read, its behavior can be checked, and its tools are available to everyone.

## At its core: intelligent background suppression

**X Game Toolkit reduces competition from background activity during play, leaving more of your hardware's existing performance available to the game.** Browsers, launchers, updaters, and other background applications share CPU, disk, and GPU resources with your game. X Game Toolkit manages eligible background workloads according to the selected mode and current load.

Once the guard is enabled and a game is detected, X Game Toolkit can, according to your settings:

- **Make eligible background work yield** by setting CPU priority to Idle and suppressing timer requests on the first pass. Keep efficiency mode, disk I/O priority 0 and memory-page priority 1 in effect.
- **Adjust to the situation:** Smart mode adapts to foreground status and sustained load; Competitive mode keeps background governance active throughout the game session, including when you switch away.
- **Protect applications you need:** ordinary background governance protects the game, essential dependencies, and allowlisted applications. Add voice chat, streaming tools, and other applications that need their resources to the whitelist.
- **Restore owned changes after play.** The diagnostic log records suppression and restoration results.

CPU scheduling, thread coordination, power, and graphics settings can work alongside background suppression. Choose each module according to your PC and the needs of each game.

## Before you start

**Most features apply only during a game session and restore their changes afterward. Features that do not restore on game exit are marked separately.** Persistent settings have their own disable or restore actions, and some require a restart. Deleted files and cleared caches are not reversible setting changes.

**Avoid running X Game Toolkit alongside other tools that manage process priorities or CPU affinity**, as they may repeatedly overwrite each other's settings.

**Security software and allowlisting:** depending on the features you select, X Game Toolkit changes process scheduling, services, power settings, and registry values; some actions use PowerShell. Security software may detect, block, or flag these operations. Download from an official source and verify its origin before adding X Game Toolkit to your security software's allowlist. **If you have concerns about these operations, review the public source code or build it yourself before deciding whether to run it with administrator privileges.**

Results depend on the game, hardware, drivers, and background load. Compare smoothness, stutter, and responsiveness in a repeatable scene.

## Build from source

Use the .NET Framework C# compiler and Windows PowerShell included with Windows, plus `link.exe`, `lib.exe` and `rc.exe` from Visual Studio Build Tools (MSVC x64 tools and a Windows SDK). The build script finds these tools with vswhere, or you can point `XGAMETOOLKIT_MSVC_ENV` at your own environment script. The ETW and CPUID object files are precompiled with Zig and stored in `src/Interop/NativeEtwImage.cs` and `src/Interop/NativeCpuImage.cs`. The standard build links them into `XGameToolkit.exe` without requiring Zig. The [source guide](docs/SOURCE-GUIDE.md) maps the current directories and build entry points.

```bat
build.cmd -b prod
```

The output is `build\XGameToolkit.exe`. It imports only KERNEL32 and mscoree and needs no VC runtime; the build checks the implementation and version identity. `build.cmd -b dev <output> --il-only` builds a pure IL twin from the same sources for tests and release checks that load the program as an assembly; it is not for release.

## Complete feature list

The following lists the features and sub-capabilities in the current 26.12.6.1 source. Availability depends on Windows, hardware, drivers, and the game.

<details>
<summary>View the complete feature list</summary>

| Group | Features |
| --- | --- |
| **Guard and overview** | Guard switch, Smart and Competitive modes, game and guard status, hardware and utilization monitoring, live CPU, GPU, and memory readings, and session counters for suppressed processes and paused services. |
| **Intelligent background suppression (core)** | Background governance switch, dynamic scope expansion under load, focused suppression, background CPU, disk I/O and memory-page priority reduction, efficiency mode (EcoQoS), timer request suppression, Delivery Optimization download yielding, automatic maintenance limits during play, game and essential dependency protection, and restoration after play. |
| **Game library and detection** | Game executable detection; adding an EXE or a running game; selecting minimized or tray games; Steam and WeGame scanning; automatic library additions; ignore list and undo; search; renaming games; replacing or restoring covers; removing games. |
| **Per-game tuning** | Per-game configuration; forced optimization trigger; disabling fullscreen optimizations; disabling CFG per game; NVIDIA ReBAR; NVIDIA low latency; advanced tuning grouped into CPU and Other with saved values shown inline; game core range and isolation; a separate render-thread affinity switch with Auto dual core and Manual modes and optional whole-core avoidance; per-game opt-out of Performance priority and Game thread boost. |
| **Suppress family processes (LoL)** | Add League of Legends.exe to the library and enter a match so X Game Toolkit can observe rendering. Once enabled, eligible related apps and launchers follow ordinary background rules during matches and are restored afterward. Game, whitelist, and platform protection still apply. |
| **CPU placement and isolation** | All-core, P-core, E-core, CCD, and cache-domain selection; manual logical processor selection; keeping one thread per core or including SMT siblings; whole-core background avoidance; draft CPU selections with Save and Reload saved; CPU-range restoration. |
| **Performance priority, thread boost, and render thread affinity** | Advanced tuning offers two per-game switches that are on by default. Performance priority raises the game's process, disk and GPU priorities and locks high-performance QoS. Game thread boost uses lightweight presentation sampling to raise the frame-submitting thread, with a busiest-thread fallback when the identification budget is exhausted. Auto dual core pins the render thread to the two best physical cores, and Manual pins it to chosen CPUs. Changes apply next session and owned changes are restored when it is turned off, the game ends, or the app exits. Game memory priority adjustment and its legacy recovery path have been removed. |
| **In-game power** | No-switch, managed, or existing power plans; managed power and dynamic parameters; separate AC and DC settings; CPU-topology matching; core parking, EPP, and boost coordination; plan and parameter verification; an in-game power-plan guard; original-plan restoration; laptop vendor performance modes; Lenovo SmartFan and ASUS G-Helper integration; original vendor-mode restoration; handheld compatibility; keeping the system awake during play. |
| **Timers** | Global timer resolution; high-resolution timer requests during play; timer readback and post-restart verification; timer-state restoration. |
| **Memory and caches** | Turn Standby memory cleanup on or off in Environment. Open Parameters to choose Default, Conservative, Aggressive, or Custom and adjust the standby-list size threshold, available-memory threshold, and polling interval. Other features include manual deep cleanup, reclaiming X Game Toolkit's own memory during play, and a display of changes in available physical memory. |
| **Graphics and presentation** | NVIDIA maximum-performance preference and shader-cache size; disabling background game recording. |
| **System performance** | System enhancements opens an Adjust dialog with 11 individual switches: VBS, memory integrity, hypervisor launch, basic and extended CPU software mitigations, keeping audio awake on AC power, and five multimedia scheduling items. Extended mitigations are available only on supported processors. Upgrading preserves existing choices. Enabling it reduces protection and can affect Hyper-V and WSL2. Restart Windows after applying or restoring these settings. Windows Update services can be paused separately when a match begins and are restored when the session ends. |
| **Gaming tweaks** | The Performance page's Gaming tweaks section offers 13 persistent switches, all off by default: hardware-accelerated GPU scheduling (HwSchMode set to 2), Game Mode (AutoGameModeEnabled set to 1), foreground program priority scheduling (Win32PrioritySeparation set to 38), network throttling 10 (NetworkThrottlingIndex set to 10, keeping only minimal throttling), and disabling mouse acceleration (MouseSpeed set to 0); plus per-game QoS marking (DSCP 46 for Valorant, Fortnite, Delta Force, Naraka: Bladepoint, League of Legends, PUBG, CS2 and Apex), NIC power saving off (about 20 items), Alibaba public DNS (223.5.5.5 / 223.6.6.6, with one-click DNS repair), foreground lock timeout zero (ForegroundLockTimeout set to 0), visual effects off (VisualFXSetting set to 2, best performance), DiagTrack service disable, MSI interrupt priority (GPU and NIC only, DevicePriority set to 3), and TCP auto-tuning (normal, the Windows default, limited benefit). Originals are backed up before first use and restored when switched off; GPU scheduling, processor scheduling, network throttling and mouse acceleration need a PC restart to take effect, as do NIC power saving and MSI interrupt priority, while visual effects need a log-out and log-in. The other multimedia scheduling values (background CPU reserve, Games task scheduling category / priority / GPU priority / disk I/O priority) are switched individually in System enhancements → Adjust → Multimedia scheduling; TcpAckFrequency / TCPNoDelay are left untouched. |
| **Audio** | Keeping audio awake on AC power; original audio setting restoration. |
| **Performance laboratory** | EPP power yielding, maximum GPU clock requests (raise the clock floor on supported AMD GPUs or request a clock lock on NVIDIA), maximum power limits on supported AMD and NVIDIA discrete GPUs, CPU idle policy (original policy or higher idle threshold), and laboratory-state checks and restoration. |
| **GPU spoofing** | In Environment, choose a GPU model from the list to change the names of eligible discrete PCI GPUs in Windows. The model names depend on the GPU vendor and device type. Intel discrete GPUs use NVIDIA names. Laptops and handhelds use laptop names. Desktops and unknown device types use desktop names. The card shows the original and visible names for each GPU. All apps can see the new names. Confirm to restart the graphics drivers when switching models or choosing No spoofing to restore the original names. The selection is disabled while a game is preparing or running. Pending changes offer Retry unless Windows requires a PC restart. A driver update may restore the original names. |
| **Anti-cheat suppression and protection** | The per-game ACE suppression switch in the Library is off by default. It applies to eligible ACE processes during matches, using a Job to lock Idle priority and one logical processor, and restores settings when the match ends. EasyAntiCheat, BattlEye, Vanguard and game-bundled components receive protection only. Other anti-cheat software is protected or recorded. Anti-cheat software stays outside ordinary background governance. |
| **Whitelist and dependency protection** | Adding running processes, services, EXEs, or files by drag and drop; path and family protection; name search; scope inspection; removal; restoring platform and preset lists; protection for Windows system processes, gaming network accelerators, GPU drivers, hardware power and cooling tools, anti-cheat and game-protection components (marked protection only or record only), input/audio/peripheral driver chains, and streaming tools; viewing and clearing the process access restriction history. View detected keyboards, mice, and headsets with their connection state. Verified peripheral background programs are exempt during games. |
| **League of Legends and WeGame** | Dedicated LoL enhancements; auxiliary-process cleanup and restoration; immediate cleanup or restore; headless LoL client; lobby restoration; LoL add-on inspection and removal; overlay-cleanup notices; login and update dependency protection. |
| **System checkup** | Sampling; cancellation and rerun; findings, evidence levels, and action links; restoration records; one-click repair. |
| **Checkup: platform and CPU** | Platform capabilities; GPU inventory; NVIDIA interfaces; CPU Sets partitioning; EcoQoS; Windows version; 3D V-Cache driver; Windows Game Mode; CPU and background load; CPU topology; throttling events from the last seven days; top three background consumers; resident RGB software detection. |
| **Checkup: memory** | Capacity, usage, and remaining memory; page file; memory speed; module count and channel layout; memory compression; page combining. |
| **Checkup: display and graphics** | Primary and multiple-display refresh rates; NVIDIA throttle flags; ReBAR; HAGS; MPO; Game DVR. |
| **Checkup: power and system** | Current power plan; energy-saving mode; AC or battery status; core parking; input-idle demotion; Windows-version guidance for Ryzen branch-prediction improvements; foreground time-slice inspection and restoring records left by X Game Toolkit. |
| **Checkup: input chain** | Keyboard and mouse connection types, including Bluetooth; Filter Keys; accessibility hotkey interception; third-party ThreadDpcEnable changes. |
| **Checkup: storage and network** | DirectStorage and BypassIO; reasons passthrough is blocked; network links; default route; network throttling settings. |
| **Checkup: GPU interrupts and drivers** | GPU interrupt inspection; ISR/DPC placement and P99 sampling; interrupt placement; post-restart verification; rollback on regression; original GPU interrupt configuration restoration; separate GPU MSI repair and restoration; driver latency diagnosis; maximum duration, P99, and device clues. |
| **Checkup: repair and restoration** | Memory compression; network throttling; wired-network preference; Fault Tolerant Heap (FTH); separate repair and restore actions. |
| **General and maintenance** | Startup at sign-in; automatic hiding when a game begins; exit grace period (0, 2, 5, 8, 15, or 30 seconds); shader-cache cleanup; settings reset; restoration-record protection; automatic restoration on the next start after an abnormal exit. |
| **Logs and AI tuning** | In the diagnostic log, **Issues** shows warnings and errors. **Information** shows informational and success entries. Refresh or clear the log, copy selected entries, or choose a location and filename to export the complete raw log from either tab. Entries cover scheduling role identification, actual CPU placement, priority verification, and restoration. Log writing can be switched off. The AI tuning prompt summarizes this PC's hardware, features, and current settings. You can enter a tuning goal, preview the prompt, and copy it. |
| **Updates, about, and support** | Version information and release notes; source links; in-app update checks; signature verification; download, verification, and installation progress; cancelling checks or downloads; rollback on failure; manual updates; GitHub and Quark alternatives; preserving personal data during upgrades; restore and uninstall. |

</details>

**Performance priority** and **Game thread boost** are two per-game switches in Library → Advanced tuning, on by default for every game; there is no global switch. Turn either off for a game that does not need it; the change applies next session.

- Performance priority: during matches the game process runs at High (an existing Realtime category is kept), disk I/O and GPU scheduling priority are raised, and high-performance QoS is locked so the game is not moved to efficiency cores when unfocused or covered. Original values are recorded and restored when it is turned off or the game ends; later changes by other programs are preserved.
- **Game thread boost** samples frame presentations for about 1.6 seconds once the renderer has run for about 3 seconds and the game is in the foreground. It sets the identified frame-submitting thread to TIME_CRITICAL. X Game Toolkit reserves one Windows trace session at startup for this feature. Switching away discards a capture in progress. A retry starts after the game has been back in the foreground for 5 seconds. After at most 5 unsuccessful captures per phase, a fallback raises the busiest thread two levels (unavailable in Handheld). X Game Toolkit checks boosted threads every 5 seconds and releases them if the game changes their priority or they exit. Other apps such as voice, streaming, or recording may slow down when the CPU is saturated.

**Render thread affinity** in Library → Advanced tuning is a per-game switch, off by default, with a warning that results vary by game and hardware. It only decides which cores threads run on and never changes thread or process priority. The dialog offers two modes. Enabling affinity uses the saved mode. If there is no supported saved mode, it defaults to Auto dual core.

| Mode | What it does |
| --- | --- |
| **Auto dual core** | Pins the identified render thread to the two most suitable physical cores (four logical CPUs with SMT), with optional whole-core avoidance. Nothing is pinned with fewer than three usable physical cores. It does not depend on load, so it also pins in GPU-bound games. |
| **Manual** | Choose one to four logical CPUs in the core grid; the render thread runs only on them, with optional whole-core avoidance. Choose again after changing the processor or the game's CPU range. |

Auto dual core and Manual identify the render thread by lightly sampling frame presentation events. Auto dual core prioritizes performance cores on hybrid CPUs, then cores preferred by Windows (the 3D V-Cache CCD on X3D CPUs). Among otherwise equal cores, it avoids CPU 0 and picks the lowest-numbered cores, two in total. Whole-core avoidance only constrains covered game threads and leaves at least two physical cores for them; system tasks can still use those cores, so it is not system-wide exclusivity. New game threads are checked every 3 seconds, with a rescan 2 seconds later (at most twice in a row) when coverage is incomplete.

Strategies that only adjusted priority (Game priority, Render priority, Dependency coordination) are now handled by the two per-game switches and their saved rules run as off. Rules saved under either name, Automatic or Multicore coordination, are treated as off. Dedicated rendering runs as Auto dual core, and Enhanced dedicated rendering also enables whole-core avoidance. Changes apply next session; turning it off revokes write eligibility at once and restores owned changes. Real frame-time gains must be judged by comparing 1% lows in a fixed scene, not inferred from setting readback.

Auto dual core and Manual capture for about 1.6 seconds at a time and retry every 30 seconds after a failed identification until it succeeds. Captures run only while the game is in the foreground, and a capture interrupted by switching away does not count as a failure. When system capture slots are taken, X Game Toolkit waits for a free slot. Leaving the match or disabling affinity cancels pending retries. When a critical role exits, X Game Toolkit restores the original plan, including any avoidance limits on other threads, and then identifies the replacement role.

## Background governance

Turn **Background governance** on or off in Strategy settings. Smart and Competitive determine when and how broadly it applies. Ordinary background governance protects games, manually allowlisted applications, and essential dependencies.

| Mode | Behavior |
| --- | --- |
| **Smart** | Adjusts governance scope according to load while the game is in the foreground, expands it under sustained high load, and contracts it as load falls. Switching away releases background governance while retaining the session's power plan and affinity. |
| **Competitive** | Keeps wider governance active throughout the session. Bringing an eligible application to the foreground does not exempt it. Switching away retains background governance, the power plan, affinity and thread scheduling. Any active Windows Update pause, automatic maintenance block and background download pause also continue. |

Ordinary governance verifies and reapplies EcoQoS, I/O priority 0 and memory page priority 1 per process, with no CPU or disk rate caps. It sets Idle CPU priority and suppresses timer resolution requests on the first pass per process each game. It preserves later app changes to those two settings. Returning in Smart reapplies only the settings restored when switching away.

**Focused suppression** in Process rules starts empty and applies when background governance is on. It matches selected programs by process name and executable path, including new instances after restart. Grouped processes share a Job with a hard cap of 0.01% of total system CPU time and locked Idle priority. X Game Toolkit requests a 10 MiB/s disk cap per Job. Processes that cannot join get the same limits individually, and the entry shows Per-process limits. The same cap applies on PCs with one or two logical cores. These limits also apply if you manually add a game or one of its descendants. The whitelist, platform-client protection, and other independent protections still apply. They prevent a protected program from being added and mark an existing entry inactive if it later qualifies for protection. Removing an entry, turning governance off, leaving the game or switching away in Smart clears the Job limits. Music players and similar apps may stutter after being added.

Background governance leaves system services and system components in the Windows folder alone: session 0 processes that host services such as diagnostics and search indexing are not governed, and wide scope only adds apps with visible windows, never the Windows folder.

Advanced tuning in the Library offers a per-game ACE suppression switch, off by default. During matches it applies only to eligible ACE services and their verified clients installed in the standard location under Program Files\AntiCheatExpert. It uses the lowest CPU and I/O priorities, memory priority 1, efficiency mode, and ignores timer resolution requests. A separate Job for each process locks Idle priority and the last available logical processor, with per-process settings as fallback when Job assignment fails. The feature runs without CPU or disk caps and keeps processes running. Settings are restored when the match ends, the game exits or the switch is turned off, and at the next start after an abnormal exit. EasyAntiCheat, BattlEye, Vanguard, game-bundled components and components with unreadable paths receive protection only. Anti-cheat software stays outside ordinary background governance. The WeGame main process follows ordinary background governance even when it launches League of Legends.

Clear core reclaims a normal game thread's record only after verifying its exit and the updated restoration ledger. New threads can use the released capacity without refilling failure budgets. Live threads, unknown identities, and records with pending restoration are retained. Capacity limits and scan intervals can still leave coverage gaps.

Game CPU selections and isolation remain drafts until Save is clicked. Their separate enable switch is in Advanced tuning. Leaving the editing page or switching games does not save the draft. Refreshes and scaling preserve it; a failed save keeps it, and Reload saved loads the stored configuration. Selecting all logical CPUs without isolation adds no extra game CPU-range constraint, avoiding the corresponding Job, guardian, and periodic audit. Existing game ranges and pending restoration obligations remain respected, including checks for render placement and clear core.

Render placement and whole-core avoidance stay within the game's allowed CPU range and avoid physical cores reserved by other features. With game core range disabled, X Game Toolkit adds no selection limit but still respects the game's existing process range. Ordinary strategy saves and CPU-range changes apply in the next session; explicit enable follows the discovery-phase rules above. Disabling immediately stops correction and restores owned changes. Pinning a thread is not whole-core exclusivity; system interrupts and protected processes remain under Windows control.

## Power

Smart and Competitive share power parameters. With managed power, laptops retain the previous policy and desktops use CPU-matched presets. If a high-performance template is missing, the original plan can be checked and copied as a candidate. Supported handhelds leave power management to Windows and vendor software.

While a game session owns a power plan, the guard keeps verifying the active plan and managed parameters and writes back external changes. Repeated external edits do not change the user's choice to No switching. Checks and writes are serial; repeated conflicts slow the response interval to at most 15 seconds, with rate-limited logs. Initial acquisition, plan creation, write failures, monitor-registration failures, and restoration retain finite retry budgets. Restoration preserves later external changes. Reselect the power plan if an older version changed it to No switching.

## Software architecture

The main application handles configuration, game detection, and session coordination. CPU, background, power, and system modules act when their conditions are met. After an abnormal exit, applied changes are restored from the restoration records on the next start. Configuration, restoration records, and logs are stored locally and separately.

## Game optimization execution flow

Detect the game → establish a session and configuration snapshot → apply eligible actions → verify and log → restore after play. Each feature follows its own switch and capability requirements.

Initial discovery, acquisition, write failures, and restoration retries have execution limits. Acquired fields and the in-game power-plan guard follow their ongoing verification rules; uncertain identity or legal ranges pause the affected writes. Once a recovery budget is exhausted, active attempts stop while restoration records and held resources are retained. Logs report the actual restoration state.
