using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace XGameToolkitApp
{
    internal partial class PanelForm : Form
    {
        private void BuildAuditPage()
        {
            Native.Dark(pageAudit);
            int pageHeaderResult = PageHeader(pageAudit, Lang.T("nav.audit"), Lang.T("audit.sub"), 2, false);
            btnAuditRun = new PillButton(Lang.F("audit.rerun", 120), BtnKind.Primary);
            btnAuditRun.SetBounds(Theme.S(30), Theme.S(pageHeaderResult), Theme.S(150), Theme.S(34));
            btnAuditRun.Click += delegate
            {
                StartAudit();
            };
            pageAudit.Controls.Add(btnAuditRun);
            int auditPageValue = 158;
            int auditPageValue2 = 150;
            lblAuditStatus = CardLabel(pageAudit, "", 30 + auditPageValue, pageHeaderResult + 8, ContentW - auditPageValue - auditPageValue2 - 12, 20, 8f, false, Theme.Dim);
            btnAuditFixAll = new PillButton(Lang.T("audit.fixall.none"), BtnKind.Primary);
            btnAuditFixAll.SetBounds(Theme.S(30 + ContentW - auditPageValue2), Theme.S(pageHeaderResult), Theme.S(auditPageValue2), Theme.S(34));
            btnAuditFixAll.Enabled = false;
            btnAuditFixAll.Click += delegate
            {
                OnAuditFixAllClick();
            };
            pageAudit.Controls.Add(btnAuditFixAll);
            btnAuditCancel = new PillButton(Lang.T("dlg.cancel"), BtnKind.Normal);
            btnAuditCancel.Name = "auditCancel";
            btnAuditCancel.Bounds = btnAuditFixAll.Bounds;
            btnAuditCancel.Visible = false;
            btnAuditCancel.Click += delegate
            {
                auditCancelRequested = true;
                btnAuditCancel.Enabled = false;
                auditScan.ReportProgress(0f, Lang.T("irqcheck.dialog.stopping"));
            };
            pageAudit.Controls.Add(btnAuditCancel);
            pageHeaderResult += 44;
            auditScroll = new DBPanel();
            auditScroll.SetBounds(Theme.S(20), Theme.S(pageHeaderResult), Theme.S(PageW - 40), Theme.S(Math.Max(180, PageH - pageHeaderResult - 8)));
            auditScroll.BackColor = Theme.Bg;
            auditScroll.AutoScroll = true;
            auditScroll.Visible = false;
            Native.Dark(auditScroll);
            pageAudit.Controls.Add(auditScroll);
            auditScan = new ScanView();
            auditScan.SetBounds(Theme.S(30), Theme.S(pageHeaderResult + 6), Theme.S(ContentW), Theme.S(Math.Max(380, PageH - pageHeaderResult - 20)));
            pageAudit.Controls.Add(auditScan);
            btnAuditStart = new PillButton(Lang.T("audit.start"), BtnKind.Primary);
            btnAuditStart.Bg = Theme.Card;
            btnAuditStart.Click += delegate
            {
                StartAudit();
            };
            auditScan.Controls.Add(btnAuditStart);
            RestoreAuditPagePresentation();
            pageAudit.SizeChanged += delegate
            {
                LayoutAuditViewport();
            };
            LayoutAuditViewport();
        }
        private Dictionary<string, AuditFix> BuildAuditFixes()
        {
            Dictionary<string, AuditFix> dictionary = new Dictionary<string, AuditFix>(StringComparer.Ordinal);
            dictionary.Add("memcompress", new AuditFix
            {
                CanFix = () => auditReport != null && auditReport.MemoryCompressionCanEnable,
                CanRevert = () => MemCompressTweak.OwnsState,
                FixWithResult = MemCompressTweak.EnableCompression,
                RevertWithResult = MemCompressTweak.Restore,
                UseWorker = true,
                ShowOutcome = ShowAuditMemoryCompressionOutcome,
                FixLabel = "audit.mem.enable"
            });
            dictionary.Add("gpuirq", new AuditFix
            {
                CanFix = () => auditReport != null && auditReport.GpuIrq != null && (auditReport.GpuIrq.Outcome == GpuIrqOutcome.NeedsPlacement || auditReport.GpuIrq.Outcome == GpuIrqOutcome.NeedsVerification) && !GpuIrqCheck.AwaitingReboot(GpuIrqCheck.LoadState()) && !gameMode.IsActive,
                CanRevert = () => false,
                Fix = delegate
                {
                    auditIrqFix = RunIrqCheck();
                },
                FixLabel = ((auditReport != null && auditReport.GpuIrq != null && auditReport.GpuIrq.Outcome == GpuIrqOutcome.NeedsVerification) ? "irqcheck.btn.verify" : "audit.irq.apply")
            });
            dictionary.Add("gpuirqrestore", new AuditFix
            {
                CanFix = () => false,
                CanRevert = () => GpuIrqCheck.HasResidue,
                Revert = delegate
                {
                    OnIrqRestore(null, EventArgs.Empty);
                }
            });
            dictionary.Add("msi", new AuditFix
            {
                CanFix = () => MsiModeTweak.Disabled().Count > 0,
                CanRevert = () => MsiModeTweak.EnabledByXGameToolkit,
                Fix = delegate
                {
                    MsiModeTweak.Enable();
                },
                Revert = delegate
                {
                    MsiModeTweak.Restore();
                },
                ConfirmKey = "audit.msi.confirm"
            });
            // 前台时间片已下线 体检只负责把 XGameToolkit 自己留下的时间片记录恢复回去
            dictionary.Add("quantum", new AuditFix
            {
                CanFix = () => false,
                CanRevert = () => QuantumAudit.HasRestorableRecord(),
                RevertWithResult = QuantumTweak.Restore
            });
            dictionary.Add("net", new AuditFix
            {
                CanFix = () => NetTweak.NeedsRepair(),
                CanRevert = () => NetTweak.RepairedByXGameToolkit,
                Fix = delegate
                {
                    NetTweak.Repair();
                },
                RevertWithResult = NetTweak.Restore
            });
            dictionary.Add("linkmetric", new AuditFix
            {
                CanFix = () => auditReport != null && auditReport.Machine.Exists(row => row.FixKey == "linkmetric" && row.Warn),
                CanRevert = () => LinkMetricTweak.RepairedByXGameToolkit,
                FixWithResult = LinkMetricTweak.Repair,
                RevertWithResult = () => LinkMetricTweak.Restore() && !LinkMetricTweak.RepairedByXGameToolkit,
                UseWorker = true
            });
            dictionary.Add("fth", new AuditFix
            {
                CanFix = () => FthTweak.NeedsRepair(),
                CanRevert = () => FthTweak.RepairedByXGameToolkit,
                Fix = delegate
                {
                    FthTweak.Repair();
                },
                Revert = delegate
                {
                    FthTweak.Restore();
                },
                ConfirmKey = "audit.fth.confirm"
            });
            return dictionary;
        }
        private void BuildEnvironmentTimerOptions(Control parent, ref int y)
        {
            AddEnvironmentPerformanceOption(parent, ref y, "AutoGlobalTimer", "set.gtimer", "env.gtimer.manual");
            SyncEnvironmentPerformanceOptions();
        }
        private void BuildEnvironmentRecordingOption(Control parent, ref int y)
        {
            swEnvironmentGameDvr = MakeSwitch(gameMode.KillGameDvr, OnEnvironmentGameDvrToggle);
            swEnvironmentGameDvr.Name = "environmentGameDvrOff";
            swEnvironmentGameDvr.AccessibleName = Lang.T("set.dvr");
            string accessibleDescriptionValue = PerformanceRecordingDetail();
            swEnvironmentGameDvr.AccessibleDescription = accessibleDescriptionValue;
            int used;
            cardEnvironmentGameDvr = MakeAutoCard(parent, 6, y, ScrollContentW, FullTextCardHeight(accessibleDescriptionValue, ScrollContentW, swEnvironmentGameDvr, 88), Lang.T("set.dvr"), accessibleDescriptionValue, swEnvironmentGameDvr, out used);
            cardEnvironmentGameDvr.Height += Theme.S(17);
            y += used + 17 + 8;
            SyncEnvironmentGameDvr();
        }
        private void BuildGamingTweaksOptions(Control parent, ref int y)
        {
            BuildGamingTweakCard(parent, ref y, GamingTweaks.Key.Hags, "environmentGtHags", "set.gtweaks.hags", "set.gtweaks.hags.n", OnGtHagsToggle, out swGtHags, out cardGtHags);
            BuildGamingTweakCard(parent, ref y, GamingTweaks.Key.GameMode, "environmentGtGameMode", "set.gtweaks.gamemode", "set.gtweaks.gamemode.n", OnGtGameModeToggle, out swGtGameMode, out cardGtGameMode);
            BuildGamingTweakCard(parent, ref y, GamingTweaks.Key.PrioritySeparation, "environmentGtPrioritySeparation", "set.gtweaks.priority", "set.gtweaks.priority.n", OnGtPrioritySeparationToggle, out swGtPrioritySeparation, out cardGtPrioritySeparation);
            BuildGamingTweakCard(parent, ref y, GamingTweaks.Key.NetThrottle, "environmentGtNetThrottle", "set.gtweaks.netthrottle", "set.gtweaks.netthrottle.n", OnGtNetThrottleToggle, out swGtNetThrottle, out cardGtNetThrottle);
            BuildGamingTweakCard(parent, ref y, GamingTweaks.Key.MouseAccel, "environmentGtMouseAccel", "set.gtweaks.mouse", "set.gtweaks.mouse.n", OnGtMouseAccelToggle, out swGtMouseAccel, out cardGtMouseAccel);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.Qos, "environmentGt2Qos", "set.gtweaks2.qos", "set.gtweaks2.qos.n", OnGt2QosToggle, out swGt2Qos, out cardGt2Qos);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.NicPowerSave, "environmentGt2NicPowerSave", "set.gtweaks2.nicpowersave", "set.gtweaks2.nicpowersave.n", OnGt2NicPowerSaveToggle, out swGt2NicPowerSave, out cardGt2NicPowerSave);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.Dns, "environmentGt2Dns", "set.gtweaks2.dns", "set.gtweaks2.dns.n", OnGt2DnsToggle, out swGt2Dns, out cardGt2Dns);
            btnGt2DnsRepair = new PillButton(Lang.T("set.gtweaks2.dnsrepair.btn"));
            btnGt2DnsRepair.Name = "environmentGt2DnsRepair";
            btnGt2DnsRepair.Bg = Theme.Card;
            btnGt2DnsRepair.Size = new Size(Theme.S(136), Theme.S(40));
            btnGt2DnsRepair.Click += OnGt2DnsRepairClick;
            int usedDnsRepair;
            MakeAutoCard(parent, 6, y, ScrollContentW, FullTextCardHeight(Lang.T("set.gtweaks2.dnsrepair.n"), ScrollContentW, btnGt2DnsRepair, 88), Lang.T("set.gtweaks2.dnsrepair"), Lang.T("set.gtweaks2.dnsrepair.n"), btnGt2DnsRepair, out usedDnsRepair);
            y += usedDnsRepair + 8;
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.ForegroundLock, "environmentGt2ForegroundLock", "set.gtweaks2.foregroundlock", "set.gtweaks2.foregroundlock.n", OnGt2ForegroundLockToggle, out swGt2ForegroundLock, out cardGt2ForegroundLock);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.VisualFx, "environmentGt2VisualFx", "set.gtweaks2.visualfx", "set.gtweaks2.visualfx.n", OnGt2VisualFxToggle, out swGt2VisualFx, out cardGt2VisualFx);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.DiagTrack, "environmentGt2DiagTrack", "set.gtweaks2.diagtrack", "set.gtweaks2.diagtrack.n", OnGt2DiagTrackToggle, out swGt2DiagTrack, out cardGt2DiagTrack);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.MsiPriority, "environmentGt2MsiPriority", "set.gtweaks2.msi", "set.gtweaks2.msi.n", OnGt2MsiPriorityToggle, out swGt2MsiPriority, out cardGt2MsiPriority);
            BuildGamingTweak2Card(parent, ref y, GamingTweaks2.Key.TcpAutotune, "environmentGt2TcpAutotune", "set.gtweaks2.tcpautotune", "set.gtweaks2.tcpautotune.n", OnGt2TcpAutotuneToggle, out swGt2TcpAutotune, out cardGt2TcpAutotune);
            PillButton restoreButton = new PillButton(Lang.T("set.gtweaks.restore.btn"));
            restoreButton.Name = "environmentGtRestore";
            restoreButton.Bg = Theme.Card;
            restoreButton.Size = new Size(Theme.S(136), Theme.S(40));
            restoreButton.Click += OnGtRestoreDefaults;
            int used;
            MakeAutoCard(parent, 6, y, ScrollContentW, FullTextCardHeight(Lang.T("set.gtweaks.restore.n"), ScrollContentW, restoreButton, 88), Lang.T("set.gtweaks.restore"), Lang.T("set.gtweaks.restore.n"), restoreButton, out used);
            y += used + 8;
            SyncGamingTweaks();
        }
        private void BuildGamingTweakCard(Control parent, ref int y, GamingTweaks.Key key, string name, string titleKey, string descKey, EventHandler handler, out Toggle toggle, out SettingCard card)
        {
            toggle = MakeSwitch(GamingTweaks.IsEnabled(key), handler);
            toggle.Name = name;
            toggle.AccessibleName = Lang.T(titleKey);
            string desc = Lang.T(descKey);
            toggle.AccessibleDescription = desc;
            int used;
            card = MakeAutoCard(parent, 6, y, ScrollContentW, FullTextCardHeight(desc, ScrollContentW, toggle, 88), Lang.T(titleKey), desc, toggle, out used);
            y += used + 8;
        }
        private void BuildGamingTweak2Card(Control parent, ref int y, GamingTweaks2.Key key, string name, string titleKey, string descKey, EventHandler handler, out Toggle toggle, out SettingCard card)
        {
            toggle = MakeSwitch(GamingTweaks2.IsEnabled(key), handler);
            toggle.Name = name;
            toggle.AccessibleName = Lang.T(titleKey);
            string desc = Lang.T(descKey);
            toggle.AccessibleDescription = desc;
            int used;
            card = MakeAutoCard(parent, 6, y, ScrollContentW, FullTextCardHeight(desc, ScrollContentW, toggle, 88), Lang.T(titleKey), desc, toggle, out used);
            y += used + 8;
        }
        private void SyncGamingTweaks()
        {
            if (swGtHags != null)
            {
                swGtHags.SetSilently(GamingTweaks.IsEnabled(GamingTweaks.Key.Hags));
            }
            if (swGtGameMode != null)
            {
                swGtGameMode.SetSilently(GamingTweaks.IsEnabled(GamingTweaks.Key.GameMode));
            }
            if (swGtPrioritySeparation != null)
            {
                swGtPrioritySeparation.SetSilently(GamingTweaks.IsEnabled(GamingTweaks.Key.PrioritySeparation));
            }
            if (swGtNetThrottle != null)
            {
                swGtNetThrottle.SetSilently(GamingTweaks.IsEnabled(GamingTweaks.Key.NetThrottle));
            }
            if (swGtMouseAccel != null)
            {
                swGtMouseAccel.SetSilently(GamingTweaks.IsEnabled(GamingTweaks.Key.MouseAccel));
            }
            SyncGamingTweaks2();
        }
        private void SyncGamingTweaks2()
        {
            if (swGt2Qos != null)
            {
                swGt2Qos.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.Qos));
            }
            if (swGt2NicPowerSave != null)
            {
                swGt2NicPowerSave.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.NicPowerSave));
            }
            if (swGt2Dns != null)
            {
                swGt2Dns.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.Dns));
            }
            if (swGt2ForegroundLock != null)
            {
                swGt2ForegroundLock.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.ForegroundLock));
            }
            if (swGt2VisualFx != null)
            {
                swGt2VisualFx.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.VisualFx));
            }
            if (swGt2DiagTrack != null)
            {
                swGt2DiagTrack.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.DiagTrack));
            }
            if (swGt2MsiPriority != null)
            {
                swGt2MsiPriority.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.MsiPriority));
            }
            if (swGt2TcpAutotune != null)
            {
                swGt2TcpAutotune.SetSilently(GamingTweaks2.IsEnabled(GamingTweaks2.Key.TcpAutotune));
            }
        }
        private void BuildPerformanceTuningEnvironment(Control parent, ref int y)
        {
            string title = Lang.T("env.enhance.title");
            string buttonText = Lang.T("env.enhance.adjust");
            string summary = SystemEnhancementSummary();
            systemEnhancementAdjust = new GameCardDetailsButton
            {
                Name = "environment" + PerformanceTuning.EnvironmentBundleKey,
                ShowAdjustLabel = true,
                Text = buttonText,
                AccessibleName = title + " · " + buttonText,
                AccessibleDescription = summary,
                Size = new Size(Theme.S(82), Theme.S(30))
            };
            systemEnhancementAdjust.Click += ShowSystemEnhancementDialog;
            int used;
            cardPerformanceEnvironmentBundle = MakeAutoCard(parent, 6, y, ScrollContentW, 100,
                title, summary, systemEnhancementAdjust, out used);
            y += used + 8;
        }
        private void BuildSettingsPage()
        {
            Interlocked.Increment(ref slowVersion);
            InitializeSettingsWorkspace();
            Control scroll = settingsTabPanels[0];
            swAuto = MakeSwitch(TaskHelper.IsStartupTaskEnabledCached(), OnAutoToggle);
            swAuto.Enabled = Volatile.Read(ref startupTaskChanging) == 0;
            AddSettingsTile(scroll, "SettingsStartup", Lang.T("set.autostart"), Lang.T("set.autostart.n"), "startup", swAuto).Summary = AutoText("登录后在托盘启动", "Start in the tray after sign-in");
            swAutoHide = MakeSwitch(Settings.Load("AutoHideOnGame", true), OnAutoHideToggle);
            AddSettingsTile(scroll, "SettingsAutoHide", Lang.T("set.autohide"), Lang.T("set.autohide.n"), "hide", swAutoHide).Summary = Lang.T("set.autohide.n");
            int[] exitGraceChoices = new int[6] { 0, 2, 5, 8, 15, 30 };
            TierPicker pickExitGrace = new TierPicker
            {
                Name = "GameExitGracePicker"
            };
            string[] labelsValue = new string[exitGraceChoices.Length];
            for (int i = 0; i < exitGraceChoices.Length; i++)
            {
                labelsValue[i] = Lang.F("set.exitgrace.seconds", exitGraceChoices[i]);
            }
            pickExitGrace.Labels = labelsValue;
            pickExitGrace.Index = Array.IndexOf(exitGraceChoices, gameMode.ExitGraceSeconds);
            pickExitGrace.Size = new Size(Theme.S(404), Theme.S(40));
            pickExitGrace.IndexChanged = delegate(int index)
            {
                if (index >= 0 && index < exitGraceChoices.Length && !gameMode.TrySetExitGraceSeconds(exitGraceChoices[index]))
                {
                    pickExitGrace.Index = Array.IndexOf(exitGraceChoices, gameMode.ExitGraceSeconds);
                    XGameToolkitDialog.Warn(this, "X Game Toolkit", Lang.T("set.exitgrace.fail"));
                }
            };
            AddSettingsTile(scroll, "SettingsExitGrace", Lang.T("set.exitgrace"), Lang.T("set.exitgrace.n"), "clock", pickExitGrace).Summary = AutoText("默认 8 秒 · 修改后立即生效", "Default: 8 s · Changes apply immediately");
            TierPicker tierPicker = new TierPicker();
            tierPicker.Name = "SettingsLanguagePicker";
            TierPicker tierPicker2 = tierPicker;
            // 只保留中英双语：之前存过葡萄牙语的用户，打开设置时迁回中文（葡萄牙语表格本身不动，回归检查照常跑）。
            if (Lang.Cur == Lang.Portuguese)
            {
                Lang.Set(Lang.Chinese);
            }
            tierPicker2.Labels = new string[2]
            {
                Lang.T("lang.zh"),
                Lang.T("lang.en")
            };
            tierPicker2.Index = Lang.Cur == Lang.English ? 1 : 0;
            tierPicker2.Size = new Size(Theme.S(232), Theme.S(40));
            tierPicker2.IndexChanged = delegate(int index)
            {
                if (!Lang.Set(index == 1 ? Lang.English : Lang.Chinese))
                {
                    XGameToolkitDialog.Warn(this, "X Game Toolkit", Lang.T("env.performance.savefail"));
                }
                // 失败时按原语言重建 选择器也回到原值
                BeginInvoke(new MethodInvoker(RebuildUi));
            };
            AddSettingsTile(scroll, "SettingsLanguage", Lang.T("set.lang"), Lang.T("set.lang.n"), "language", tierPicker2).Summary = AutoText("界面与新日志一并切换", "Switch the UI and new log messages together");
            BuildAiTuningSettingsCard(scroll);
            // 维护项并入常规页
            PillButton pillButton = new PillButton(Lang.T("workflow.attention.action.logs"));
            pillButton.Name = "settingsOpenLogs";
            pillButton.Bg = Theme.Card;
            pillButton.Size = new Size(Theme.S(136), Theme.S(40));
            PillButton pillButton2 = pillButton;
            pillButton2.Click += delegate
            {
                nav.Select(7);
            };
            AddSettingsTile(scroll, "SettingsLogs", Lang.Ui("log.category.diagnostics"), Lang.Ui("v20.log.sub"), "logs", pillButton2).Summary = AutoText("查看运行记录与故障详情", "View activity and failure details");
            btnWipeAll = new PillButton(Lang.T("btn.wipe"), BtnKind.Normal)
            {
                Bg = Theme.Card,
                Size = new Size(Theme.S(136), Theme.S(40))
            };
            btnWipeAll.Click += delegate
            {
                OnWipeAll();
            };
            AddSettingsTile(scroll, "SettingsReset", Lang.T("btn.wipe"), Lang.T("set.reset.desc"), "reset", btnWipeAll).Summary = AutoText("恢复本软件修改并清除配置", "Restore XGameToolkit changes and clear its settings");
            btnUninstall = new PillButton(Lang.T("btn.uninstall"), BtnKind.Danger)
            {
                Bg = Theme.Card,
                Size = new Size(Theme.S(128), Theme.S(40))
            };
            btnUninstall.Click += delegate
            {
                OnUninstall();
            };
            AddSettingsTile(scroll, "SettingsUninstall", Lang.T("btn.uninstall"), Lang.T("set.uninstall.desc"), "uninstall", btnUninstall).Summary = AutoText("恢复修改后移除 XGameToolkit", "Restore changes, then remove XGameToolkit");
            btnShaderGo = new PillButton(Lang.T("btn.clean"))
            {
                Size = new Size(Theme.S(112), Theme.S(40))
            };
            btnShaderGo.Click += delegate(object s, EventArgs e)
            {
                OnShaderClean((PillButton)s);
            };
            cardShader = AddSettingsTile(scroll, "SettingsShader", Lang.T("btn.shader"), Lang.T("set.shader.n"), "shader", btnShaderGo);
            ((SettingsWorkspaceTile)cardShader).Summary = AutoText("清理后首次启动游戏需重新编译", "Games recompile shaders on their next launch");
            cardShader.Value = " ";
            SyncShaderCleanupPresentation();
            LayoutSettingsWorkspace();
        }
    }
}
