using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace XGameToolkitApp
{
    internal static partial class Program
    {
        private static void RunPrimaryInstance(string[] args, Mutex mutex, bool isAutostart)
        {
            bool createdNew;
            bool elevated = IsElevated();
            bool resetRestart = args.Length > 0 && args[0] == "--reset-restart";
            bool updateRestart = args.Length > 0 && (args[0] == "--update-restart" || args[0] == "--update-rollback");
            try
            {
                Paths.Init((isAutostart || resetRestart || updateRestart) ? Paths.ResolveStartupDataArgument(args) : null);
            }
            catch (Exception ex)
            {
                Logger.Error(Logger.Format("启动 {0}", "STARTUP {0}", ex.Message));
                return;
            }
            // 读任何回执之前先把设置和数据目录锁成仅管理员可写
            if (elevated) ProtectedStorage.ReleaseAtStartup(Paths.Data);
            bool startupTaskMatches = false;
            bool repairStartupTask = false;
            if (!elevated && TaskHelper.TaskExists())
            {
                string command;
                string arguments;
                startupTaskMatches = TaskHelper.TryReadTaskTarget(out command, out arguments) && TaskHelper.IsCurrentTaskTarget(Application.ExecutablePath, Paths.Data, command, arguments);
                repairStartupTask = !startupTaskMatches;
            }
            if (!elevated && startupTaskMatches)
            {
                InvalidateMainInstanceBootstrap();
                mutex.ReleaseMutex();
                mutex.Close();
                SetPendingPanelRequest(!isAutostart);
                if (TaskHelper.Run("/Run /TN XGameToolkitAuto") == 0)
                {
                    return;
                }
                SetPendingPanelRequest(false);
                try
                {
                    mutex = new Mutex(true, "Global\\XGameToolkit_SingleInstance", out createdNew);
                }
                catch
                {
                    createdNew = false;
                }
                if (!createdNew)
                {
                    if (ShouldSignalExistingPanel(isAutostart))
                    {
                        SignalShowPanel();
                    }
                    return;
                }
            }
            using (MainInstanceBootstrapLease originalMain = AcquireMainInstanceBootstrap(mutex))
            {
                SharedSpiBootstrap.Prepare(originalMain);
                EventWaitHandle showEvt = CreateSignalEvent("Global\\XGameToolkit_ShowPanel");
                EventWaitHandle exitEvt = CreateSignalEvent("Global\\XGameToolkit_Exit");
                Lang.Init();
                try
                {
                    Theme.SetLight(Settings.Load("UiLight", false));
                }
                catch
                {
                }
                try
                {
                    Backdrop.Init();
                }
                catch
                {
                }
                try
                {
                    for (int i = 0; i <= 4; i++)
                    {
                        Color c;
                        if (PresetValue.IsValid(i) && Col.TryHex(Settings.LoadStr("ModeAccent" + i, ""), out c))
                        {
                            Theme.SetModeColorOverride((PerformancePreset)i, c);
                        }
                    }
                }
                catch
                {
                }
                string dir = Paths.Data;
                Logger.LogPath = Path.Combine(dir, "XGameToolkit.log");
                Logger.WritesEnabled = Settings.Load("LogWritesEnabled", true);
                Logger.RuntimeIdentity();
                ProtectedStorage.FlushReport();
                AutostartJobHandoff.LogOutcome();
                try { SecurityProductCatalog.StartupScanOnce(); }
                catch (SecurityProbeTerminationException error)
                { Logger.Error(error.Message); Environment.ExitCode = 15; return; }
                if (repairStartupTask)
                {
                    Logger.Log(() => Lang.T("log.program.1"));
                }
                Settings.Remove("EvidenceMode");
                LaboratorySession.Recover();
                if (!LaboratoryManualActions.RecoverStartup()) Logger.Warn(Logger.Text("手动实验室恢复仍未完成", "Manual laboratory recovery remains pending"));
                PowerPlan.HealFromCrash();
                try
                {
                    PowerPlan.SweepUntrackedManagedPlansOnce();
                }
                catch (Exception sweepError)
                {
                    Logger.InfoFormat("电源 事件=遗留清理 失败详情={0}", "POWER event=orphan-sweep failure={0}", sweepError.GetType().Name);
                }
                try
                {
                    if (PowerPlan.HasParkResidue())
                    {
                        PowerPlan.RestoreParkState();
                    }
                }
                catch
                {
                }
                try
                {
                    UpdatePause.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    MaintenancePause.HealFromCrash();
                }
                catch
                {
                }
                GameDvr.HealFromCrash();
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        ProcessorPowerPlatform.Interface current = ProcessorPowerPlatform.Current;
                    }
                    catch
                    {
                    }
                });
                try
                {
                    PresenceQos.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    PowerOverlay.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    LaptopPerfMode.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    AdlxTweaks.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    InterruptAttribution.CleanupStaleSession();
                }
                catch
                {
                }
                RenderLane.HealFromCrash();
                try
                {
                    FrameCoordination.HealFromCrash(false);
                }
                catch
                {
                }
                try
                {
                    AppGpuPreferences.HealFromCrash();
                }
                catch
                {
                }
                try
                {
                    PerformanceTuning.RestoreSession();
                }
                catch
                {
                }
                if (!CoreIsolationRecovery.Recover(new CoreIsolationSettingsStore()))
                {
                    Logger.Warn(Lang.T("schedule.isolation.pending"));
                }
                // 线程回执要在 Job 亲和性恢复之前结清 进程亲和性写入会重置线程亲和性
                HardThreadStorageDomain.SettleHistorical(dir);
                string jobAffinityRecoveryReason;
                bool jobAffinityRecovered = GameAffinityJobLease.Recover(out jobAffinityRecoveryReason);
                if (!jobAffinityRecovered) Logger.Warn(Logger.Format("游戏亲和性 Job 等待恢复： {0}", "Game affinity Job recovery pending: {0}", jobAffinityRecoveryReason));
                // 后台资源 Job 的系统调用在这里注入 崩溃恢复要按名字解除上次留下的限制
                SuppressionCore.ResourceJobPlatform = new BackgroundResourceJobPlatform();
                SuppressionCore.AntiCheatJobs = new AntiCheatJobPlatform();
                AntiCheatAffinityLease.BeforeConstraintRestore = SuppressionCore.ClearRecordedAntiCheatJob;
                // 释放时按进程快照找出继承了压制值的子孙
                SuppressionCore.InheritanceCandidates = InheritedDescendants.Find;
                NativeEtw.RetireExtractedFiles();
                if (jobAffinityRecovered)
                {
                    int suppressionRestored = SuppressionCore.HealFromCrash(Path.Combine(dir, "XGameToolkit.suppression.state"));
                    if (suppressionRestored > 0) Logger.Log(() => Lang.T("log.program.2") + suppressionRestored + Lang.T("log.program.3"));
                }
                if (jobAffinityRecovered && !new AntiCheatAffinityLease().Recover()) Logger.Warn(Logger.Text("反作弊亲和性等待恢复", "AC AFFINITY recovery pending"));
                if (jobAffinityRecovered && !HardThreadFileStore.CanonicalRootHasRecoveryDebt(Path.Combine(dir, HardThreadStorageDomain.StoreDirectory)))
                {
                    CrashGuard.HealFromCrash();
                }
                else
                {
                    Logger.Warn(Logger.Text("线程或 Job 亲和性恢复尚未结清，保留进程亲和性恢复记录", "Thread or Job affinity restore is unresolved; process-affinity restore records were retained"));
                }
                if (BlockIfOsTooOld(dir))
                {
                    return;
                }
                bool requested = Settings.Load("ShowPanelOnNextStart", false);
                long result2;
                long.TryParse(Settings.LoadStr("ShowPanelRequestUtcTicks", ""), out result2);
                SetPendingPanelRequest(false);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    try
                    {
                        Logger.AppendCrash(Path.Combine(dir, "crash.log"), string.Concat(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Logger.Text("  [界面] ", "  [UI] "), e.Exception, Environment.NewLine));
                    }
                    catch
                    {
                    }
                };
                bool shouldShowStartupPanel = ShouldShowStartupPanel(isAutostart, requested, result2, DateTime.UtcNow.Ticks);
                RetiredBackgroundCpuCap.Retire();
                // 游戏漏洞缓解 OpenGL 多线程和存储电源已删掉 它们留下的恢复记录直接丢弃 免得卸载和重置一直报未还原
                try { PerformanceActionStore.DiscardRemoved(); } catch { }
                SuppressionCore core3 = new SuppressionCore(Path.Combine(dir, "XGameToolkit.suppression.state"));
                PeripheralUserKeywords.Load();
                GameMode gameMode = new GameMode(dir, core3);
                Tamer tamer = new Tamer(core3);
                tamer.AffinityGameContext = gameMode.GetAntiCheatAffinityContext;
                tamer.SessionChoice = gameMode.GetAntiCheatSessionChoice;
                gameMode.AntiCheatSessionChanged = tamer.Poke;
                gameMode.ReadVerifiedAceAffinity = tamer.ReadVerifiedAceCoreMask;
                tamer.AceCoreMarkersChanged = gameMode.NotifyCorePlacementChanged;
                gameMode.InitializeAutomation();
                gameMode.Enabled = Settings.Load("GameModeOn", true);
                if (gameMode.ProfileStoreReadUnavailable)
                {
                    // 只是暂时读不到 不清用户数据 停下已启动的部分后退出
                    tamer.Stop();
                    gameMode.Stop();
                    XGameToolkitDialog.Error(null, Lang.T("store.savefatal.title"), Lang.F("store.readbusy.body", dir));
                    return;
                }
                if (gameMode.ProfileStoreSaveFailed)
                {
                    // 写失败时磁盘上的旧库还在 任何情况都不删用户数据
                    bool tamerStopped = tamer.Stop();
                    bool gameStopped = gameMode.Stop();
                    if (!gameMode.ProfileStoreUnreadable)
                    {
                        XGameToolkitDialog.Error(null, Lang.T("store.savefatal.title"), Lang.F(tamerStopped && gameStopped ? "store.savefatal.body" : "store.savefatal.stopfail", dir));
                    }
                    else if (XGameToolkitDialog.Confirm(null, Lang.T("store.savefatal.title"), Lang.F("store.unreadable.body", dir), DlgKind.Warn,
                        Lang.T("store.unreadable.aside"), Lang.T("store.unreadable.exit")))
                    {
                        try
                        {
                            GameProfileStore.SetAside(dir);
                        }
                        catch (Exception error)
                        {
                            XGameToolkitDialog.Error(null, Lang.T("store.savefatal.title"), Lang.F("store.unreadable.asidefail", dir, error.Message));
                        }
                    }
                    return;
                }
                object startGate = new object();
                bool exiting = false;
                int updateRuntimeReady = 0;
                Thread bootThread = new Thread((ThreadStart)delegate
                {
                    try
                    {
                        DoTweak.HealFromCrash();
                    }
                    catch
                    {
                    }
                    try
                    {
                        OptionalServicePause.HealFromCrash();
                    }
                    catch
                    {
                    }
                    lock (startGate)
                    {
                        if (exiting)
                        {
                            return;
                        }
                        LegacyMonitoringCleanup.Start();
                        tamer.Start();
                        gameMode.StartFrameCaptureReservation();
                        gameMode.Start();
                        GameExtension.Start();
                    }
                    if (elevated && !Volatile.Read(ref exiting))
                    {
                        try
                        {
                            TaskHelper.RefreshStartupTask();
                        }
                        catch
                        {
                        }
                    }
                    Volatile.Write(ref updateRuntimeReady, 1);
                });
                bootThread.IsBackground = true;
                bootThread.Start();
                ProcNotify procNotify = new ProcNotify();
                procNotify.CaptureStartIdentity = (string name, int session) => gameMode.NeedsWhitelistParentIdentity(session) || gameMode.NeedsGameFamilyIdentity(session) || gameMode.NeedsGameProcessIdentity(name, session) || GameExtension.NeedsProcessIdentity(name);
                procNotify.CaptureParentIdentity = (int parentPid, string name, int session) => gameMode.NeedsWhitelistParentIdentity(session) || gameMode.NeedsGameFamilyIdentity(session) || gameMode.NeedsLauncherChildParentIdentity(parentPid, name, session);
                procNotify.BatchChanged += delegate(ProcessChangeBatch batch)
                {
                    gameMode.NotifyProcessChanges(batch);
                    tamer.NotifyProcessChanges(batch);
                    GameExtension.NotifyProcessChanges(batch);
                };
                SystemAudit.LibraryPaths = gameMode.LibraryExecutablePaths;
                procNotify.FastTrackEnabled = gameMode.AllowsEtwProcessStart;
                procNotify.FastTrack = gameMode.MatchesFastGameStart;
                procNotify.FastStart += gameMode.KickGameDetectionNow;
                procNotify.AvailabilityChanged += delegate(bool available)
                {
                    gameMode.ProcessEventsAvailable = available;
                    tamer.ProcessEventsAvailable = available;
                };
                procNotify.Start();
                PerformancePreset runtimeIconMode = gameMode.ActivePreset;
                bool runtimeIconEnabled = gameMode.Enabled;
                Icon icon3 = IconArt.MakeMultiIcon(runtimeIconMode, runtimeIconEnabled);
                PanelForm panel = new PanelForm(gameMode, icon3, elevated);
                GC.KeepAlive(panel.Handle);
                if (shouldShowStartupPanel)
                {
                    // 先播约 3.5 秒启动动画（点一下或按任意键跳过），再淡入主界面；
                    // 动画任何一步出错都不挡启动，ShowSplash 内部兜底后仍正常显示主界面。
                    SplashForm.ShowSplash(panel, gameMode.ActivePreset, gameMode.Enabled);
                    panel.ShowPanel();
                }
                if (elevated)
                {
                    Native.AllowTaskbarCreatedMessage();
                }
                NotifyIcon icon = new NotifyIcon();
                icon.Icon = (Icon)icon3.Clone();
                icon3.Dispose();
                icon.Text = (elevated ? Lang.T("tray.idle") : Lang.T("tray.noelev"));
                System.Windows.Forms.Timer trayTip = null;
                RuntimeUiDispatcher uiDispatcher = new RuntimeUiDispatcher();
                int runtimeStopStarted = 0;
                int runtimeStopped = 0;
                int resetStarted = 0;
                int normalExitStarted = 0;
                int normalExitCompleted = 0;
                int storeFailurePending = 0;
                Func<bool> panelRequestsStopping = () => Volatile.Read(ref normalExitStarted) != 0
                    || Volatile.Read(ref resetStarted) != 0 || Volatile.Read(ref exiting);
                bool restartAfterReset = false;
                Action<string> reportResetProgress = delegate(string message)
                {
                    uiDispatcher.Post(delegate
                    {
                        if (!panel.IsDisposed)
                        {
                            panel.SetResetProgress(message);
                        }
                    });
                };
                Action finishShutdown = delegate
                {
                    try
                    {
                        panel.FinishRuntimeShutdown();
                        panel.Dispose();
                    }
                    finally
                    {
                        Application.Exit();
                    }
                };
                Action<Exception> shutdownFailed = delegate(Exception error)
                {
                    if (!uiDispatcher.Post(delegate
                    {
                        try
                        {
                            XGameToolkitDialog.Warn(panel.IsDisposed ? null : panel, "X Game Toolkit", PerformancePolicy.Text("安全退出未完成，恢复记录已保留", "Safe shutdown incomplete; recovery records retained") + "\r\n\r\n" + error.GetType().Name);
                        }
                        finally
                        {
                            finishShutdown();
                        }
                    }))
                    {
                        try
                        {
                            Application.Exit();
                        }
                        catch
                        {
                        }
                    }
                };
                Func<bool> stopRuntime = delegate
                {
                    if (Interlocked.CompareExchange(ref runtimeStopStarted, 1, 0) != 0)
                    {
                        return Volatile.Read(ref runtimeStopped) != 0;
                    }
                    lock (startGate)
                    {
                        exiting = true;
                    }

                    bool succeeded = true;
                    try
                    {
                        if (!uiDispatcher.TrySend(delegate
                        {
                            panel.BeginRuntimeShutdown(Lang.T("wipe.progress.stop"));
                            if (Volatile.Read(ref resetStarted) == 0)
                            {
                                panel.Hide();
                            }
                            if (trayTip != null)
                            {
                                trayTip.Stop();
                                trayTip.Dispose();
                            }
                            icon.Visible = false;
                            icon.Dispose();
                        }))
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    if (!panel.StopAuditFixWrites(120000))
                    {
                        succeeded = false;
                    }
                    try
                    {
                        procNotify.Stop();
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    try
                    {
                        if (!tamer.Stop())
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    try
                    {
                        GameExtension.Shutdown(4000);
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    try
                    {
                        if (!gameMode.Stop() && (Volatile.Read(ref resetStarted) == 0 || !gameMode.ShutdownWritersStopped))
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        if (Volatile.Read(ref resetStarted) == 0 || !gameMode.ShutdownWritersStopped)
                        {
                            succeeded = false;
                        }
                    }
                    try
                    {
                        if (bootThread == Thread.CurrentThread || !bootThread.Join(8000))
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        succeeded = false;
                    }

                    try
                    {
                        if (!PerformanceTuning.CloseEnvironmentWork(8000))
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    try
                    {
                        if (!PrivacyControl.CloseWork(8000))
                        {
                            succeeded = false;
                        }
                    }
                    catch
                    {
                        succeeded = false;
                    }
                    if (!TaskHelper.StopStartupTaskUiChanges(8000))
                    {
                        succeeded = false;
                    }
                    Volatile.Write(ref runtimeStopped, succeeded ? 1 : 0);
                    return succeeded;
                };
                Action<bool> exitAfterStoreFailure = null;
                Action doExit = delegate
                {
                    if (Volatile.Read(ref resetStarted) == 0)
                    {
                        if (gameMode.ProfileStoreSaveFailed && exitAfterStoreFailure != null)
                        {
                            exitAfterStoreFailure(true);
                        }
                        else if (Interlocked.CompareExchange(ref normalExitStarted, 1, 0) == 0)
                        {
                            StartShutdownWorker(delegate
                            {
                                stopRuntime();
                                Volatile.Write(ref normalExitCompleted, 1);
                                if (!uiDispatcher.Post(delegate
                                {
                                    if (gameMode.ProfileStoreSaveFailed || Volatile.Read(ref storeFailurePending) != 0)
                                    {
                                        exitAfterStoreFailure(true);
                                    }
                                    else if (Volatile.Read(ref resetStarted) == 0)
                                    {
                                        finishShutdown();
                                    }
                                }))
                                {
                                    throw new InvalidOperationException("UI shutdown result could not be dispatched");
                                }
                            }, shutdownFailed);
                        }
                    }
                };
                panel.ExitApp = doExit;
                panel.UninstallApp = delegate
                {
                    if (Volatile.Read(ref normalExitStarted) == 0 && Interlocked.CompareExchange(ref resetStarted, 1, 0) == 0)
                    {
                        string exePath = Application.ExecutablePath;
                        panel.BeginRuntimeShutdown(PerformancePolicy.Text("正在卸载并还原系统改动", "Uninstalling and restoring system changes"));
                        StartShutdownWorker(delegate
                        {
                            UninstallReport report2;
                            try
                            {
                                report2 = UninstallMode.ExecuteInteractive(dir, exePath, stopRuntime, reportResetProgress);
                            }
                            catch (Exception ex3)
                            {
                                report2 = new UninstallReport
                                {
                                    Failure = Lang.T("wipe.cleanupfail") + " (" + ex3.GetType().Name + ")"
                                };
                            }
                            string finalizerFailure = null;
                            bool finalizerStarted = report2.RuntimeStopped && report2.Failure == null && !report2.KeepExecutable && UninstallFinalizer.Launch(exePath, out finalizerFailure);
                            if (!uiDispatcher.Post(delegate
                            {
                                DataOperationCompletion.CompleteUninstall(report2, finalizerStarted, finalizerFailure, delegate(bool warning, string message)
                                {
                                    if (warning)
                                    {
                                        XGameToolkitDialog.Warn(panel, "X Game Toolkit", message);
                                    }
                                    else
                                    {
                                        XGameToolkitDialog.Success(panel, "X Game Toolkit", message);
                                    }
                                }, finishShutdown);
                            }))
                            {
                                throw new InvalidOperationException("UI uninstall result could not be dispatched");
                            }
                        }, shutdownFailed);
                    }
                };
                exitAfterStoreFailure = delegate(bool closeApplication)
                {
                    // 只停机还原并退出 不删用户数据
                    if (closeApplication || uiDispatcher.IsOwnerThread)
                    {
                        if (closeApplication && Volatile.Read(ref normalExitStarted) != 0 && Volatile.Read(ref normalExitCompleted) == 0)
                        {
                            Volatile.Write(ref storeFailurePending, 1);
                        }
                        else if (Interlocked.CompareExchange(ref resetStarted, 1, 0) == 0)
                        {
                            if (closeApplication)
                            {
                                panel.BeginRuntimeShutdown(PerformancePolicy.Text("正在停止运行并还原系统改动", "Stopping and restoring system changes"));
                            }
                            Action action2 = delegate
                            {
                                bool stopped = false;
                                try
                                {
                                    stopped = stopRuntime();
                                }
                                catch (Exception error)
                                {
                                    Logger.LogFailure(Logger.Text("游戏库写入失败后的停机", "Shutdown after a game library write failure"), error);
                                }
                                Action action3 = delegate
                                {
                                    try
                                    {
                                        IWin32Window owner = (panel.IsDisposed ? null : panel);
                                        XGameToolkitDialog.Error(owner, Lang.T("store.savefatal.title"), Lang.F(stopped ? "store.savefatal.body" : "store.savefatal.stopfail", dir));
                                    }
                                    finally
                                    {
                                        if (closeApplication)
                                        {
                                            finishShutdown();
                                        }
                                    }
                                };
                                if (closeApplication)
                                {
                                    if (!uiDispatcher.Post(action3))
                                    {
                                        throw new InvalidOperationException("UI reset result could not be dispatched");
                                    }
                                }
                                else
                                {
                                    action3();
                                }
                            };
                            if (closeApplication)
                            {
                                StartShutdownWorker(action2, shutdownFailed);
                            }
                            else
                            {
                                action2();
                            }
                        }
                    }
                };
                panel.ResetApp = delegate
                {
                    if (Volatile.Read(ref normalExitStarted) == 0 && Interlocked.CompareExchange(ref resetStarted, 1, 0) == 0)
                    {
                        panel.BeginRuntimeShutdown(Lang.T("wipe.progress.stop"));
                        StartShutdownWorker(delegate
                        {
                            bool stopped = false;
                            ResetDataReport report;
                            try
                            {
                                report = AppDataReset.Execute(dir, () => stopped = stopRuntime(), reportResetProgress);
                            }
                            catch (Exception ex2)
                            {
                                report = new ResetDataReport
                                {
                                    Failure = Lang.T("wipe.cleanupfail") + " (" + ex2.GetType().Name + ")"
                                };
                            }
                            if (!uiDispatcher.Post(delegate
                            {
                                DataOperationCompletion.CompleteReset(report, stopped, delegate(string message)
                                {
                                    XGameToolkitDialog.Warn(panel, "X Game Toolkit", message);
                                }, delegate
                                {
                                    restartAfterReset = true;
                                }, finishShutdown);
                            }))
                            {
                                throw new InvalidOperationException("UI reset result could not be dispatched");
                            }
                        }, shutdownFailed);
                    }
                };
                Action action = delegate
                {
                    if (!uiDispatcher.Post(delegate
                    {
                        exitAfterStoreFailure(true);
                    }))
                    {
                        try
                        {
                            Application.Exit();
                        }
                        catch
                        {
                        }
                    }
                };
                Application.ApplicationExit += delegate
                {
                    try
                    {
                        lock (startGate)
                        {
                            exiting = true;
                        }
                    }
                    catch
                    {
                    }
                    if (gameMode.ProfileStoreSaveFailed)
                    {
                        exitAfterStoreFailure(false);
                    }
                };
                gameMode.ProfileStoreSaveFailure += action;
                if (gameMode.ProfileStoreSaveFailed)
                {
                    action();
                }
                TrayMenu trayMenu = new TrayMenu(gameMode, doExit, delegate
                {
                    panel.SyncAllToggles();
                });
                if (exitEvt != null)
                {
                    Thread thread2 = new Thread((ThreadStart)delegate
                    {
                        exitEvt.WaitOne();
                        try
                        {
                            panel.BeginInvoke(doExit);
                        }
                        catch
                        {
                        }
                    });
                    thread2.IsBackground = true;
                    thread2.Start();
                }
                icon.ContextMenuStrip = trayMenu.Strip;
                bool notificationAreaPresentSucceeded;
                try
                {
                    icon.Visible = true;
                    notificationAreaPresentSucceeded = Native.NotificationAreaPresent();
                }
                catch
                {
                    notificationAreaPresentSucceeded = false;
                }
                if (!notificationAreaPresentSucceeded)
                {
                    if (ShouldShowPanelForMissingTray(isAutostart, shouldShowStartupPanel))
                    {
                        Logger.Warn(() => Lang.T("log.program.10"));
                        try
                        {
                            panel.ShowPanel();
                        }
                        catch
                        {
                        }
                    }
                    else
                    {
                        Logger.Info(Lang.T("log.program.autostart.traywaiting"));
                    }
                }
                try
                {
                    SystemEvents.PowerModeChanged += delegate { LaboratoryPower.NoteQualificationChange(); };
                    LaboratoryPower.PowerStatusNotifications = true;
                }
                catch (InvalidOperationException) { }
                catch (System.Runtime.InteropServices.ExternalException) { }
                SystemEvents.SessionEnded += delegate
                {
                    lock (startGate) exiting = true;
                    FrameCaptureReservation.RequestStopRuntime();
                    try { gameMode.Enabled = false; } catch { }
                    try { tamer.PanicRestore(); } catch { }
                    bool labClosed = false;
                    try { labClosed = gameMode.Laboratory.Close(8000); } catch { }
                    try
                    {
                        OptionalServicePause.Restore();
                    }
                    catch
                    {
                    }
                    try
                    {
                        LaptopPerfMode.Restore();
                    }
                    catch
                    {
                    }
                    try
                    {
                        if (labClosed) PowerPlan.Restore();
                    }
                    catch
                    {
                    }
                    try
                    {
                        GameDvr.Restore();
                    }
                    catch
                    {
                    }
                    try
                    {
                        PresenceQos.Restore();
                    }
                    catch
                    {
                    }
                    try
                    {
                        PowerOverlay.Restore();
                    }
                    catch
                    {
                    }
                };
                gameMode.SessionEnded += delegate(string msg)
                {
                    try
                    {
                        panel.BeginInvoke((MethodInvoker)delegate
                        {
                            try
                            {
                                icon.ShowBalloonTip(10000, "X Game Toolkit", msg, ToolTipIcon.Info);
                            }
                            catch
                            {
                            }
                        });
                    }
                    catch
                    {
                    }
                };
                gameMode.LibraryChanged += delegate
                {
                    try
                    {
                        panel.NotifyLibraryChanged();
                    }
                    catch
                    {
                    }
                };
                gameMode.SessionBriefed += delegate(string brief)
                {
                    try
                    {
                        panel.NotifyLastSession(brief);
                    }
                    catch
                    {
                    }
                };
                trayTip = new System.Windows.Forms.Timer();
                trayTip.Interval = 1500;
                trayTip.Tick += delegate
                {
                    int intervalValue = (gameMode.IsActive ? 6000 : 1500);
                    if (trayTip.Interval != intervalValue)
                    {
                        trayTip.Interval = intervalValue;
                    }
                    PerformancePreset activePreset = gameMode.ActivePreset;
                    bool enabled = gameMode.Enabled;
                    if (activePreset != runtimeIconMode || enabled != runtimeIconEnabled)
                    {
                        runtimeIconMode = activePreset;
                        runtimeIconEnabled = enabled;
                        using (Icon icon5 = IconArt.MakeMultiIcon(activePreset, enabled))
                        {
                            Icon icon4 = icon.Icon;
                            icon.Icon = (Icon)icon5.Clone();
                            panel.SetRuntimeIcon(icon5);
                            if (icon4 != null)
                            {
                                icon4.Dispose();
                            }
                        }
                    }
                    string textValue;
                    if (!elevated)
                    {
                        textValue = Lang.T("tray.noelev");
                    }
                    else
                    {
                        string activeGame = gameMode.ActiveGame;
                        string armedGame = ((activeGame == null) ? gameMode.ArmedGame : null);
                        textValue = ((activeGame != null) ? Lang.F("tray.active", activeGame) : ((armedGame != null) ? Lang.F("tray.armed", armedGame) : Lang.T("tray.idle")));
                    }
                    if (textValue.Length > 63)
                    {
                        textValue = textValue.Substring(0, 62) + " ";
                    }
                    if (icon.Text != textValue)
                    {
                        icon.Text = textValue;
                    }
                };
                trayTip.Start();
                if (!elevated)
                {
                    icon.ShowBalloonTip(8000, "X Game Toolkit", Lang.T("bal.noelev"), ToolTipIcon.Warning);
                }
                icon.DoubleClick += delegate
                {
                    if (!panelRequestsStopping()) panel.ShowPanel();
                };
                RegisteredWaitHandle panelShowWait = showEvt == null ? null : ThreadPool.RegisterWaitForSingleObject(showEvt,
                    delegate { uiDispatcher.PostPanelShow(panelRequestsStopping, panel.ShowPanel); }, null, Timeout.Infinite, false);
                try
                {
                    Application.Run();
                }
                finally
                {
                    lock (startGate) exiting = true;
                    if (panelShowWait != null) panelShowWait.Unregister(null);
                    if (Volatile.Read(ref runtimeStopped) == 0) FrameCaptureReservation.FinishAfterUiExit();
                    uiDispatcher.Dispose();
                }
                InvalidateMainInstanceBootstrap();
                try
                {
                    if (mutex != null)
                    {
                        mutex.ReleaseMutex();
                    }
                }
                catch
                {
                }
                if (mutex != null)
                {
                    mutex.Dispose();
                }
                try
                {
                    if (showEvt != null)
                    {
                        showEvt.Dispose();
                    }
                }
                catch
                {
                }
                try
                {
                    if (exitEvt != null)
                    {
                        exitEvt.Dispose();
                    }
                }
                catch
                {
                }
                if (!restartAfterReset)
                {
                    return;
                }
                try
                {
                    ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--reset-restart --autostart-data " + TaskHelper.QuoteCommandArgument(dir));
                    processStartInfo.UseShellExecute = false;
                    processStartInfo.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);
                    Process.Start(processStartInfo);
                    return;
                }
                catch
                {
                    XGameToolkitDialog.Warn(null, "X Game Toolkit", Lang.T("wipe.restartfail"));
                    return;
                }
            }
        }
    }
}
