using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace WorkBuddyPortable
{
    internal sealed class LauncherForm : Form
    {
        private readonly PortableEnvironment env;
        private readonly Panel pages;
        private readonly Panel startPage;
        private readonly Panel maintainPage;
        private readonly Label pageTitle;
        private readonly Label statusLabel;
        private readonly Label detailLabel;
        private readonly Label sidebarDevice;
        private readonly Label sidebarVersion;
        private readonly Label metricRoot;
        private readonly Label metricVersion;
        private readonly Label metricUpdate;
        private readonly Label metricCleanup;
        private readonly Label outputCaption;
        private readonly StatusVisual statusVisual;
        private readonly PillLabel heroVersion;
        private readonly PillLabel heroDrive;
        private readonly PillLabel heroPolicy;
        private readonly NavButton navStart;
        private readonly NavButton navMaintain;
        private readonly ModernButton mainButton;
        private readonly ModernButton restartButton;
        private readonly ModernButton workspaceButton;
        private readonly ModernButton logsButton;
        private readonly ModernButton checkButton;
        private readonly ModernButton repairButton;
        private readonly ModernButton upgradeButton;
        private readonly ModernButton cleanButton;
        private readonly TextBox logBox;
        private readonly System.Windows.Forms.Timer runningTimer;
        private readonly ReferenceDashboard fidelity;
        private bool busy;
        private bool appRunning;
        private bool monitorBusy;
        private bool maintenanceMode;
        private bool dragging;
        private Point dragOrigin;

        public LauncherForm(PortableEnvironment environment)
        {
            env = environment;
            Text = "WorkBuddy 便携控制中心";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1384, 844);
            MinimumSize = new Size(1384, 844);
            MaximumSize = new Size(1384, 844);
            BackColor = UiTheme.Canvas;
            Font = new Font("Microsoft YaHei UI", 9F);
            AutoScaleMode = AutoScaleMode.None;
            Icon = Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName);
            DoubleBuffered = true;

            var sidebar = BuildSidebar(out navStart, out navMaintain, out sidebarDevice, out sidebarVersion);
            Controls.Add(sidebar);

            pages = new Panel
            {
                Location = new Point(236, 0),
                Size = new Size(764, 680),
                BackColor = UiTheme.Canvas
            };
            Controls.Add(pages);

            var topBar = BuildTopBar(out pageTitle);
            pages.Controls.Add(topBar);

            startPage = new Panel
            {
                Location = new Point(0, 54),
                Size = new Size(764, 626),
                BackColor = UiTheme.Canvas
            };
            maintainPage = new Panel
            {
                Location = new Point(0, 54),
                Size = new Size(764, 626),
                BackColor = UiTheme.Canvas,
                Visible = false
            };
            pages.Controls.Add(startPage);
            pages.Controls.Add(maintainPage);

            BuildStartPage(
                startPage,
                out statusVisual,
                out statusLabel,
                out detailLabel,
                out heroVersion,
                out heroDrive,
                out heroPolicy,
                out mainButton,
                out restartButton,
                out metricRoot,
                out metricVersion,
                out metricUpdate,
                out metricCleanup,
                out workspaceButton,
                out logsButton);

            BuildMaintenancePage(
                maintainPage,
                out checkButton,
                out repairButton,
                out upgradeButton,
                out cleanButton,
                out logBox,
                out outputCaption);

            runningTimer = new System.Windows.Forms.Timer { Interval = 800 };
            runningTimer.Tick += delegate { MonitorRunningState(); };

            fidelity = new ReferenceDashboard(env);
            fidelity.MainActionRequested += MainAction;
            fidelity.MaintenanceRequested += delegate { Navigate(true); };
            fidelity.StartRequested += delegate { Navigate(false); };
            fidelity.WorkspaceRequested += delegate { OpenFolder(Path.Combine(env.Root, "workspace")); };
            fidelity.LogsRequested += delegate { OpenFolder(Path.Combine(env.Root, "logs")); };
            fidelity.SelfCheckRequested += RunSelfCheck;
            fidelity.RepairRequested += RunRepair;
            fidelity.UpgradeRequested += RunUpgrade;
            fidelity.CleanRequested += RunCleanup;
            fidelity.MinimizeRequested += delegate { WindowState = FormWindowState.Minimized; };
            fidelity.CloseRequested += delegate { Close(); };
            Controls.Add(fidelity);
            fidelity.BringToFront();

            navStart.Click += delegate { Navigate(false); };
            navMaintain.Click += delegate { Navigate(true); };
            Resize += delegate { ApplyWindowRegion(); };
            Load += delegate
            {
                ApplyWindowRegion();
                RefreshState();
                if (!appRunning)
                {
                    StartWorkBuddy(false);
                }
            };
            FormClosed += delegate
            {
                runningTimer.Stop();
                runningTimer.Dispose();
            };
        }

        private Panel BuildSidebar(
            out NavButton startNav,
            out NavButton maintainNav,
            out Label deviceLabel,
            out Label versionLabel)
        {
            var sidebar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(236, 680),
                BackColor = UiTheme.Sidebar
            };

            var logo = new BrandMark
            {
                Location = new Point(24, 25),
                Size = new Size(42, 42),
            };
            sidebar.Controls.Add(logo);

            var brand = new Label
            {
                Text = "WorkBuddy",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold),
                Location = new Point(78, 20)
            };
            var brandSub = new Label
            {
                Text = "PORTABLE CONTROL",
                AutoSize = true,
                ForeColor = UiTheme.SidebarMuted,
                Font = new Font("Segoe UI", 6.5F, FontStyle.Bold),
                Location = new Point(79, 49)
            };
            sidebar.Controls.Add(brand);
            sidebar.Controls.Add(brandSub);

            var navCaption = new Label
            {
                Text = "工作空间",
                AutoSize = true,
                ForeColor = UiTheme.SidebarMuted,
                Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold),
                Location = new Point(26, 105)
            };
            sidebar.Controls.Add(navCaption);

            startNav = new NavButton
            {
                Text = "启动中心",
                IconGlyph = "\uE80F",
                Location = new Point(10, 132),
                Size = new Size(216, 44),
                Selected = true
            };
            maintainNav = new NavButton
            {
                Text = "维护中心",
                IconGlyph = "\uE713",
                Location = new Point(10, 182),
                Size = new Size(216, 44)
            };
            sidebar.Controls.Add(startNav);
            sidebar.Controls.Add(maintainNav);

            var deviceCaption = new Label
            {
                Text = "当前设备",
                AutoSize = true,
                ForeColor = UiTheme.SidebarMuted,
                Font = new Font("Microsoft YaHei UI", 8F),
                Location = new Point(26, 592)
            };
            deviceLabel = new Label
            {
                Text = "U盘便携版",
                AutoSize = false,
                Size = new Size(184, 24),
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Location = new Point(26, 614)
            };
            versionLabel = new Label
            {
                Text = "版本 5.13.1",
                AutoSize = false,
                Size = new Size(184, 22),
                ForeColor = UiTheme.SidebarMuted,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Location = new Point(26, 640)
            };
            sidebar.Controls.Add(deviceCaption);
            sidebar.Controls.Add(deviceLabel);
            sidebar.Controls.Add(versionLabel);

            var divider = new Panel
            {
                Location = new Point(24, 570),
                Size = new Size(188, 1),
                BackColor = UiTheme.Border
            };
            sidebar.Controls.Add(divider);
            return sidebar;
        }

        private Panel BuildTopBar(out Label title)
        {
            var topBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(764, 54),
                BackColor = UiTheme.Canvas
            };
            Label titleLabel = new Label
            {
                Text = "启动中心",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Location = new Point(28, 17)
            };
            title = titleLabel;
            topBar.Controls.Add(titleLabel);

            var minimize = new WindowButton
            {
                Text = "\uE921",
                Location = new Point(676, 10),
                Size = new Size(34, 32)
            };
            var close = new WindowButton
            {
                Text = "\uE8BB",
                Location = new Point(716, 10),
                Size = new Size(34, 32),
                Danger = true
            };
            minimize.Click += delegate { WindowState = FormWindowState.Minimized; };
            close.Click += delegate { Close(); };
            topBar.Controls.Add(minimize);
            topBar.Controls.Add(close);

            topBar.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragOrigin = e.Location;
                }
            };
            topBar.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (dragging)
                {
                    Point screen = topBar.PointToScreen(e.Location);
                    Location = new Point(screen.X - dragOrigin.X, screen.Y - dragOrigin.Y);
                }
            };
            topBar.MouseUp += delegate { dragging = false; };
            titleLabel.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    dragging = true;
                    dragOrigin = new Point(e.X + titleLabel.Left, e.Y + titleLabel.Top);
                }
            };
            titleLabel.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (dragging)
                {
                    Point screen = titleLabel.PointToScreen(e.Location);
                    Location = new Point(
                        screen.X - e.X - titleLabel.Left,
                        screen.Y - e.Y - titleLabel.Top);
                }
            };
            titleLabel.MouseUp += delegate { dragging = false; };
            return topBar;
        }

        private void BuildStartPage(
            Panel page,
            out StatusVisual visual,
            out Label status,
            out Label detail,
            out PillLabel versionPill,
            out PillLabel drivePill,
            out PillLabel policyPill,
            out ModernButton main,
            out ModernButton restart,
            out Label rootValue,
            out Label versionValue,
            out Label updateValue,
            out Label cleanupValue,
            out ModernButton workspace,
            out ModernButton logs)
        {
            var heading = new Label
            {
                Text = "WorkBuddy 便携控制中心",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                Location = new Point(28, 20)
            };
            page.Controls.Add(heading);

            var hero = new RoundedPanel
            {
                Location = new Point(28, 92),
                Size = new Size(708, 214),
                Radius = 12,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(226, 232, 240),
                BorderWidth = 1
            };
            page.Controls.Add(hero);

            visual = new StatusVisual { Location = new Point(34, 50) };
            hero.Controls.Add(visual);

            status = new Label
            {
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold),
                Location = new Point(152, 31)
            };
            detail = new Label
            {
                AutoSize = false,
                Size = new Size(320, 52),
                ForeColor = UiTheme.Muted,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Location = new Point(154, 67),
                Visible = false
            };
            hero.Controls.Add(status);
            hero.Controls.Add(detail);

            main = new ModernButton
            {
                Text = "正在启动",
                IconGlyph = "\uE7E8",
                Primary = true,
                Location = new Point(520, 50),
                Size = new Size(160, 40),
                Enabled = false
            };
            restart = new ModernButton
            {
                Text = "重启应用",
                IconGlyph = "\uE72C",
                AccentOutline = true,
                Location = new Point(520, 98),
                Size = new Size(160, 34),
                Visible = false
            };
            main.Click += delegate { MainAction(); };
            restart.Click += delegate { RestartWithConfirmation(); };
            hero.Controls.Add(main);
            hero.Controls.Add(restart);

            versionPill = new PillLabel
            {
                Location = new Point(146, 148),
                Size = new Size(140, 26),
                IconGlyph = "\uE835"
            };
            drivePill = new PillLabel
            {
                Location = new Point(292, 148),
                Size = new Size(160, 26),
                IconGlyph = "\uEDA2",
                FillColor = Color.FromArgb(236, 253, 245),
                TextColor = UiTheme.Green
            };
            policyPill = new PillLabel
            {
                Location = new Point(458, 148),
                Size = new Size(168, 26),
                IconGlyph = "\uE7BA",
                FillColor = Color.FromArgb(255, 247, 237),
                TextColor = UiTheme.Amber,
                Text = "手动升级模式"
            };
            hero.Controls.Add(versionPill);
            hero.Controls.Add(drivePill);
            hero.Controls.Add(policyPill);

            var metricCaption = new Label
            {
                Text = "运行概览",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold),
                Location = new Point(30, 331)
            };
            page.Controls.Add(metricCaption);

            PageControls metrics = CreateMetric(page, 28, 361, "运行位置", "\uEDA2");
            rootValue = metrics.Value;
            metrics = CreateMetric(page, 207, 361, "当前版本", "\uE835");
            versionValue = metrics.Value;
            metrics = CreateMetric(page, 386, 361, "自动更新", "\uE7BA");
            updateValue = metrics.Value;
            metrics = CreateMetric(page, 565, 361, "退出清理", "\uE73E");
            cleanupValue = metrics.Value;

            var quickCaption = new Label
            {
                Text = "快捷入口",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold),
                Location = new Point(30, 492)
            };
            page.Controls.Add(quickCaption);
            workspace = new ModernButton
            {
                Text = "打开工作区",
                IconGlyph = "\uE838",
                Location = new Point(28, 522),
                Size = new Size(168, 38)
            };
            logs = new ModernButton
            {
                Text = "查看日志",
                IconGlyph = "\uE8A5",
                Location = new Point(208, 522),
                Size = new Size(144, 38)
            };
            workspace.Click += delegate { OpenFolder(Path.Combine(env.Root, "workspace")); };
            logs.Click += delegate { OpenFolder(Path.Combine(env.Root, "logs")); };
            page.Controls.Add(workspace);
            page.Controls.Add(logs);

            var note = new Label
            {
                Text = "关闭应用后，本机目录联接会自动清理。",
                AutoSize = false,
                Size = new Size(354, 38),
                ForeColor = UiTheme.Muted,
                Font = new Font("Microsoft YaHei UI", 7.5F),
                Location = new Point(366, 526)
            };
            page.Controls.Add(note);
        }

        internal sealed class PageControls
        {
            public Label Value;
        }

        private PageControls CreateMetric(Panel parent, int x, int y, string caption, string icon)
        {
            var tile = new RoundedPanel
            {
                Location = new Point(x, y),
                Size = new Size(165, 100),
                Radius = 10,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(226, 232, 240),
                BorderWidth = 1
            };
            parent.Controls.Add(tile);
            var iconBox = new Label
            {
                Text = icon,
                AutoSize = true,
                ForeColor = UiTheme.Blue,
                Font = new Font("Segoe MDL2 Assets", 12F),
                Location = new Point(16, 14)
            };
            var captionLabel = new Label
            {
                Text = caption,
                AutoSize = true,
                ForeColor = UiTheme.Muted,
                Font = new Font("Microsoft YaHei UI", 7.5F),
                Location = new Point(46, 15)
            };
            var value = new Label
            {
                AutoSize = false,
                Size = new Size(139, 42),
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold),
                Location = new Point(16, 50)
            };
            tile.Controls.Add(iconBox);
            tile.Controls.Add(captionLabel);
            tile.Controls.Add(value);
            return new PageControls { Value = value };
        }

        private void BuildMaintenancePage(
            Panel page,
            out ModernButton check,
            out ModernButton repair,
            out ModernButton upgrade,
            out ModernButton clean,
            out TextBox output,
            out Label caption)
        {
            var heading = new Label
            {
                Text = "维护与升级",
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold),
                Location = new Point(28, 20)
            };
            var sub = new Label
            {
                Text = "运行环境、版本和更新缓存由同一套流程统一管理",
                AutoSize = true,
                ForeColor = UiTheme.Muted,
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Location = new Point(30, 57)
            };
            page.Controls.Add(heading);
            page.Controls.Add(sub);

            check = CreateActionCard(
                page, 28, 94, "布局自检", "检查程序、运行时、身份与启动器", "\uE73E", "开始自检");
            check.Click += delegate { RunSelfCheck(); };

            repair = CreateActionCard(
                page, 382, 94, "环境修复", "修复联接、旧盘符与运行时会话", "\uE90F", "修复环境");
            repair.Click += delegate { RunRepair(); };

            upgrade = CreateActionCard(
                page, 28, 216, "版本升级", "从本机官方版安全搬运新版本", "\uE896", "检查升级");
            upgrade.Click += delegate { RunUpgrade(); };

            clean = CreateActionCard(
                page, 382, 216, "更新隔离", "拉黑失败版本并清理下载缓存", "\uE74D", "清理缓存");
            clean.Click += delegate { RunCleanup(); };

            var outputPanel = new RoundedPanel
            {
                Location = new Point(28, 350),
                Size = new Size(708, 240),
                Radius = 10,
                FillColor = Color.FromArgb(15, 23, 42),
                BorderColor = Color.FromArgb(30, 41, 59),
                BorderWidth = 1
            };
            page.Controls.Add(outputPanel);
            caption = new Label
            {
                Text = "运行输出",
                AutoSize = true,
                ForeColor = Color.FromArgb(226, 232, 240),
                BackColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                Location = new Point(18, 13)
            };
            var indicator = new Panel
            {
                Location = new Point(102, 20),
                Size = new Size(7, 7),
                BackColor = Color.FromArgb(52, 211, 153)
            };
            output = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.5F),
                Location = new Point(18, 44),
                Size = new Size(672, 178)
            };
            outputPanel.Controls.Add(caption);
            outputPanel.Controls.Add(indicator);
            outputPanel.Controls.Add(output);
        }

        private ModernButton CreateActionCard(
            Panel page,
            int x,
            int y,
            string title,
            string description,
            string icon,
            string buttonText)
        {
            var card = new RoundedPanel
            {
                Location = new Point(x, y),
                Size = new Size(338, 108),
                Radius = 10,
                FillColor = Color.White,
                BorderColor = Color.FromArgb(226, 232, 240),
                BorderWidth = 1
            };
            page.Controls.Add(card);
            var iconPanel = new RoundedPanel
            {
                Location = new Point(16, 17),
                Size = new Size(40, 40),
                Radius = 8,
                FillColor = Color.FromArgb(239, 246, 255),
                BorderWidth = 0
            };
            var iconLabel = new Label
            {
                Text = icon,
                AutoSize = true,
                ForeColor = UiTheme.Blue,
                Font = new Font("Segoe MDL2 Assets", 13F),
                Location = new Point(10, 10),
                BackColor = iconPanel.FillColor
            };
            iconPanel.Controls.Add(iconLabel);
            var titleLabel = new Label
            {
                Text = title,
                AutoSize = true,
                ForeColor = UiTheme.Ink,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Location = new Point(68, 18)
            };
            var desc = new Label
            {
                AutoSize = false,
                Size = new Size(178, 44),
                ForeColor = UiTheme.Muted,
                Font = new Font("Microsoft YaHei UI", 7.5F),
                Text = description,
                Location = new Point(68, 46)
            };
            var button = new ModernButton
            {
                Text = buttonText,
                Compact = true,
                AccentOutline = true,
                Location = new Point(244, 57),
                Size = new Size(82, 34),
                Font = new Font("Microsoft YaHei UI", 8F)
            };
            card.Controls.Add(iconPanel);
            card.Controls.Add(titleLabel);
            card.Controls.Add(desc);
            card.Controls.Add(button);
            return button;
        }

        private void ApplyWindowRegion()
        {
            using (GraphicsPath path = GraphicsTools.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 26))
            {
                Region = new Region(path);
            }
        }

        private void Navigate(bool maintenance)
        {
            Size target = new Size(1384, 844);
            if (ClientSize != target)
            {
                MinimumSize = new Size(100, 100);
                MaximumSize = new Size(4096, 4096);
                ClientSize = target;
                MinimumSize = target;
                MaximumSize = target;
            }
            maintenanceMode = maintenance;
            fidelity.Visible = true;
            fidelity.BringToFront();
            startPage.Visible = false;
            maintainPage.Visible = false;
            navStart.Selected = !maintenance;
            navMaintain.Selected = maintenance;
            navStart.Invalidate();
            navMaintain.Invalidate();
            pageTitle.Text = maintenance ? "维护中心" : "启动中心";
            fidelity.SetMaintenance(
                maintenance,
                busy,
                outputCaption.Text,
                logBox.Text);
            fidelity.Invalidate();
        }

        private void RefreshState()
        {
            Version version = env.ResolveCurrentVersion();
            string versionText = version == null ? "未安装" : version.ToString();
            appRunning = ProcessTools.AnyMainRunning(env.Root);
            sidebarDevice.Text = env.ReadDeviceName();
            sidebarVersion.Text = "版本 " + versionText;
            heroVersion.Text = "版本 " + versionText;
            heroDrive.Text = Path.GetPathRoot(env.Root) + "盘 · 已连接";
            metricRoot.Text = env.Root;
            metricVersion.Text = versionText;
            metricUpdate.Text = "手动升级";
            metricCleanup.Text = "已启用";
            restartButton.Visible = false;
            fidelity.SetEnvironment(env.ReadDeviceName(), versionText, env.Root);

            if (appRunning)
            {
                statusVisual.State = StatusVisual.VisualState.Success;
                statusLabel.Text = "WorkBuddy 正在运行";
                detailLabel.Text = "";
                mainButton.Text = "运行中";
                mainButton.HoverText = "结束程序";
                mainButton.IconGlyph = "\uE7E8";
                mainButton.HoverIconGlyph = "\uE711";
                mainButton.Enabled = !busy;
                fidelity.SetState(true, busy, StatusVisual.VisualState.Success, "WorkBuddy 正在运行");
                if (!runningTimer.Enabled) runningTimer.Start();
            }
            else
            {
                statusVisual.State = StatusVisual.VisualState.Idle;
                statusLabel.Text = "准备就绪";
                detailLabel.Text = "";
                mainButton.Text = "启动 WorkBuddy";
                mainButton.HoverText = null;
                mainButton.HoverIconGlyph = null;
                mainButton.IconGlyph = "\uE768";
                mainButton.Enabled = !busy;
                fidelity.SetState(false, busy, StatusVisual.VisualState.Idle, "准备就绪");
            }
        }

        private void MainAction()
        {
            if (busy) return;
            if (appRunning)
            {
                StopWorkBuddy();
                return;
            }
            StartWorkBuddy(false);
        }

        private void StopWorkBuddy()
        {
            if (busy) return;
            SetBusy(true, "正在结束 WorkBuddy");
            statusVisual.State = StatusVisual.VisualState.Busy;
            statusLabel.Text = "正在结束 WorkBuddy";
            detailLabel.Text = "";
            mainButton.Text = "正在结束";
            mainButton.HoverText = null;
            mainButton.HoverIconGlyph = null;
            mainButton.IconGlyph = "\uE711";
            fidelity.SetState(true, true, StatusVisual.VisualState.Busy, "正在结束 WorkBuddy");

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessTools.StopPortableProcesses(env.Root);
                    Guardian.CleanupAfterExit(env);
                    Ui(delegate
                    {
                        appRunning = false;
                        statusVisual.State = StatusVisual.VisualState.Idle;
                        statusLabel.Text = "已结束";
                        detailLabel.Text = "";
                        mainButton.Text = "启动 WorkBuddy";
                        mainButton.HoverText = null;
                        mainButton.HoverIconGlyph = null;
                        mainButton.IconGlyph = "\uE768";
                        SetBusy(false, null);
                        fidelity.SetState(false, false, StatusVisual.VisualState.Idle, "已结束");
                        AppendLog("WorkBuddy 已结束，本机运行联接已清理。");
                    });
                }
                catch (Exception ex)
                {
                    Ui(delegate
                    {
                        appRunning = ProcessTools.AnyMainRunning(env.Root);
                        statusVisual.State = StatusVisual.VisualState.Error;
                        statusLabel.Text = "结束未完成";
                        mainButton.Text = appRunning ? "运行中" : "启动 WorkBuddy";
                        mainButton.HoverText = appRunning ? "结束程序" : null;
                        mainButton.IconGlyph = appRunning ? "\uE7E8" : "\uE768";
                        SetBusy(false, null);
                        fidelity.SetState(
                            appRunning,
                            false,
                            StatusVisual.VisualState.Error,
                            "结束未完成");
                        AppendLog("结束失败：" + ex.Message);
                    });
                }
            });
        }

        private void MonitorRunningState()
        {
            if (busy || monitorBusy || IsDisposed || !Visible)
            {
                return;
            }
            monitorBusy = true;
            try
            {
                bool running = ProcessTools.AnyMainRunning(env.Root);
                if (running == appRunning)
                {
                    return;
                }
                appRunning = running;
                if (running)
                {
                    statusVisual.State = StatusVisual.VisualState.Success;
                    statusLabel.Text = "WorkBuddy 正在运行";
                    detailLabel.Text = "";
                    mainButton.Text = "运行中";
                    mainButton.HoverText = "结束程序";
                    mainButton.HoverIconGlyph = "\uE711";
                    mainButton.IconGlyph = "\uE7E8";
                    fidelity.SetState(true, false, StatusVisual.VisualState.Success, "WorkBuddy 正在运行");
                }
                else
                {
                    statusVisual.State = StatusVisual.VisualState.Idle;
                    statusLabel.Text = "已停止";
                    detailLabel.Text = "";
                    mainButton.Text = "启动 WorkBuddy";
                    mainButton.HoverText = null;
                    mainButton.HoverIconGlyph = null;
                    mainButton.IconGlyph = "\uE768";
                    fidelity.SetState(false, false, StatusVisual.VisualState.Idle, "已停止");
                }
            }
            finally
            {
                monitorBusy = false;
            }
        }

        private void RestartWithConfirmation()
        {
            if (busy) return;
            DialogResult result = MessageBox.Show(
                "重启会结束当前便携版 WorkBuddy，正在发送的消息或文件操作可能中断。\r\n\r\n确定继续吗？",
                "重启 WorkBuddy",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
            if (result == DialogResult.Yes)
            {
                StartWorkBuddy(true);
            }
        }

        private void StartWorkBuddy(bool restart)
        {
            SetBusy(true, restart ? "正在重启 WorkBuddy" : "正在启动 WorkBuddy");
            statusVisual.State = StatusVisual.VisualState.Busy;
            statusLabel.Text = "正在启动";
            detailLabel.Text = "";
            mainButton.Text = "正在启动";
            mainButton.HoverText = null;
            mainButton.HoverIconGlyph = null;
            mainButton.IconGlyph = "\uE7E8";
            fidelity.SetState(appRunning, true, StatusVisual.VisualState.Busy, "正在启动");
            AppendLog(restart ? "用户确认重启，将结束当前便携版实例。" : "开始准备便携运行环境。");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (restart)
                    {
                        ProcessTools.StopPortableProcesses(env.Root);
                    }
                    string performanceNote = PortablePerformance.Prepare(env);
                    if (!string.IsNullOrEmpty(performanceNote))
                    {
                        Ui(delegate { AppendLog("性能优化：" + performanceNote); });
                    }
                    env.EnsureLayout();
                    string updateNote = UpdateGuard.Apply(env, true);
                    if (!string.IsNullOrEmpty(updateNote))
                    {
                        Ui(delegate { AppendLog(updateNote); });
                    }
                    if (env.ResolveAppPath() == null)
                    {
                        throw new FileNotFoundException("没有找到可启动的 WorkBuddy 版本。");
                    }
                    string trayNote = PortableTrayIdentity.Apply(env);
                    if (!string.IsNullOrEmpty(trayNote))
                    {
                        Ui(delegate { AppendLog(trayNote); });
                    }

                    Ui(delegate
                    {
                        statusLabel.Text = "正在启动";
                        detailLabel.Text = "";
                    });
                    Maintenance.Result launch = Maintenance.LaunchEngine(env);
                    env.EnsureLayout();
                    if (launch.ExitCode != 0 || !ProcessTools.AnyMainRunning(env.Root))
                    {
                        throw new InvalidOperationException("底层启动引擎未能拉起主程序。");
                    }

                    int startedPid = 0;
                    foreach (Process process in ProcessTools.GetPortableProcesses(env.Root, false))
                    {
                        if (startedPid == 0 && string.Equals(
                            process.ProcessName, "WorkBuddy-app", StringComparison.OrdinalIgnoreCase))
                        {
                            startedPid = process.Id;
                        }
                        process.Dispose();
                    }
                    ProcessTools.StartGuardian(env, startedPid);

                    DateTime deadline = DateTime.UtcNow.AddSeconds(90);
                    bool windowSeen = false;
                    while (DateTime.UtcNow < deadline)
                    {
                        if (ProcessTools.HasVisibleWindow(env.Root))
                        {
                            windowSeen = true;
                            break;
                        }
                        if (!ProcessTools.AnyMainRunning(env.Root))
                        {
                            throw new InvalidOperationException("WorkBuddy 启动后提前退出。");
                        }
                        Thread.Sleep(500);
                    }
                    if (!windowSeen)
                    {
                        throw new InvalidOperationException("WorkBuddy 进程已运行，但主窗口未在预期时间内出现。");
                    }

                    Ui(delegate
                    {
                        appRunning = true;
                        restartButton.Visible = false;
                        mainButton.Text = "运行中";
                        mainButton.HoverText = "结束程序";
                        mainButton.HoverIconGlyph = "\uE711";
                        mainButton.IconGlyph = "\uE7E8";
                        statusVisual.State = StatusVisual.VisualState.Success;
                        statusLabel.Text = "WorkBuddy 正在运行";
                        detailLabel.Text = "";
                        AppendLog("WorkBuddy 已就绪。");
                        SetBusy(false, null);
                        fidelity.SetState(true, false, StatusVisual.VisualState.Success, "WorkBuddy 正在运行");
                        if (!runningTimer.Enabled) runningTimer.Start();
                    });
                }
                catch (Exception ex)
                {
                    try { env.EnsureLayout(); } catch { }
                    Ui(delegate
                    {
                        appRunning = ProcessTools.AnyMainRunning(env.Root);
                        statusVisual.State = StatusVisual.VisualState.Error;
                        statusLabel.Text = "启动未完成";
                        detailLabel.Text = "";
                        mainButton.Text = "启动 WorkBuddy";
                        mainButton.HoverText = null;
                        mainButton.HoverIconGlyph = null;
                        mainButton.IconGlyph = "\uE768";
                        SetBusy(false, null);
                        fidelity.SetState(
                            appRunning,
                            false,
                            StatusVisual.VisualState.Error,
                            "启动未完成");
                        AppendLog("错误：" + ex.Message);
                    });
                }
            });
        }

        private void RunSelfCheck()
        {
            if (busy) return;
            SetBusy(true, "正在自检");
            AppendLog("开始布局自检。");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Maintenance.Result result = Maintenance.SelfCheck(env);
                Ui(delegate
                {
                    AppendLog(result.Output);
                    outputCaption.Text = result.ExitCode == 0 ? "自检通过" : "自检发现问题";
                    SetBusy(false, null);
                    if (result.ExitCode == 0)
                    {
                        statusLabel.Text = "自检通过";
                        statusVisual.State = StatusVisual.VisualState.Success;
                    }
                });
            });
        }

        private void RunRepair()
        {
            if (busy) return;
            if (ProcessTools.AnyMainRunning(env.Root))
            {
                MessageBox.Show("请先正常关闭 WorkBuddy，再运行环境修复。", "修复环境");
                return;
            }
            SetBusy(true, "正在修复运行环境");
            AppendLog("开始修复运行时、联接、旧盘符和设备身份。");
            ThreadPool.QueueUserWorkItem(delegate
            {
                Maintenance.Result result = Maintenance.Repair(env);
                Ui(delegate
                {
                    AppendLog(result.Output);
                    outputCaption.Text = result.ExitCode == 0 ? "环境修复完成" : "修复需要继续处理";
                    SetBusy(false, null);
                    RefreshState();
                });
            });
        }

        private void RunUpgrade()
        {
            if (busy) return;
            bool running = ProcessTools.AnyMainRunning(env.Root);
            if (running)
            {
                DialogResult stop = MessageBox.Show(
                    this,
                    "升级前需要结束便携版 WorkBuddy。\r\n\r\n是否现在结束并继续检查升级？",
                    "从本机升级",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                if (stop != DialogResult.Yes)
                {
                    return;
                }
            }

            SetBusy(true, "正在检查本机版本");
            SetMainOperationState(StatusVisual.VisualState.Busy, "正在检查本机版本");
            AppendLog("开始检查本机已安装的 WorkBuddy 版本。");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (running)
                    {
                        ProcessTools.StopPortableProcesses(env.Root);
                        Guardian.CleanupAfterExit(env);
                        Ui(delegate { appRunning = false; });
                    }

                    Maintenance.Result plan = Maintenance.UpgradeDryRun(env);
                    Ui(delegate
                    {
                        AppendLog(plan.Output);
                        if (plan.ExitCode != 0)
                        {
                            string title = plan.ExitCode == 2 ? "没有可用升级" : "无法检查升级";
                            outputCaption.Text = title;
                            SetBusy(false, null);
                            SetMainOperationState(StatusVisual.VisualState.Error, title);
                            MessageBox.Show(
                                this,
                                (plan.ExitCode == 2
                                    ? "没有发现可用的本机 WorkBuddy 版本。\r\n\r\n"
                                    : "升级检查未完成。\r\n\r\n") + CompactOutput(plan.Output, 1200),
                                title,
                                MessageBoxButtons.OK,
                                plan.ExitCode == 2
                                    ? MessageBoxIcon.Information
                                    : MessageBoxIcon.Warning);
                            return;
                        }

                        bool hasUpdate = plan.Output.IndexOf(
                            "-DryRun",
                            StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!hasUpdate)
                        {
                            outputCaption.Text = "当前已是最新版本";
                            SetBusy(false, null);
                            SetMainOperationState(
                                StatusVisual.VisualState.Success,
                                "当前已是最新版本");
                            MessageBox.Show(
                                this,
                                "当前便携版已经是最新版本，不需要升级。",
                                "版本升级",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                            return;
                        }

                        DialogResult answer = MessageBox.Show(
                            this,
                            "已找到可用的本机版本。以下为升级计划：\r\n\r\n"
                                + CompactOutput(plan.Output, 1200)
                                + "\r\n\r\nU 盘写入可能需要 10 到 25 分钟，期间不要拔盘。现在开始吗？",
                            "确认升级",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question,
                            MessageBoxDefaultButton.Button2);
                        if (answer != DialogResult.Yes)
                        {
                            outputCaption.Text = "已取消升级";
                            SetBusy(false, null);
                            SetMainOperationState(
                                StatusVisual.VisualState.Success,
                                "已取消升级");
                            return;
                        }

                        StartUpgradeCopy(plan.Output);
                    });
                }
                catch (Exception ex)
                {
                    Ui(delegate
                    {
                        AppendLog("升级检查失败：" + ex.Message);
                        outputCaption.Text = "升级检查失败";
                        SetBusy(false, null);
                        SetMainOperationState(StatusVisual.VisualState.Error, "升级检查失败");
                    });
                }
            });
        }

        private void StartUpgradeCopy(string planOutput)
        {
            outputCaption.Text = "正在复制新版本";
            SetMainOperationState(StatusVisual.VisualState.Busy, "正在复制新版本");
            AppendLog("用户已确认升级，开始向 U 盘复制新版本。");
            ThreadPool.QueueUserWorkItem(delegate
            {
                using (var stopProgress = new ManualResetEvent(false))
                {
                    var progressThread = new Thread(delegate()
                    {
                        TrackUpgradeProgress(planOutput, stopProgress);
                    })
                    {
                        IsBackground = true,
                        Name = "WorkBuddy upgrade progress"
                    };
                    progressThread.Start();

                    Maintenance.Result result = Maintenance.Upgrade(env, false);
                    stopProgress.Set();
                    progressThread.Join(1500);

                    Ui(delegate
                    {
                        AppendLog(result.Output);
                        SetBusy(false, null);
                        RefreshState();
                        string title = result.ExitCode == 0 ? "升级完成" : "升级未完成";
                        outputCaption.Text = title;
                        SetMainOperationState(
                            result.ExitCode == 0
                                ? StatusVisual.VisualState.Success
                                : StatusVisual.VisualState.Error,
                            title);
                    });
                }
            });
        }

        private void TrackUpgradeProgress(string planOutput, ManualResetEvent stop)
        {
            string source;
            string destination;
            if (!TryResolveUpgradePaths(planOutput, out source, out destination))
            {
                return;
            }

            long total = GetDirectoryBytes(source);
            if (total <= 0)
            {
                return;
            }

            int lastPercent = -1;
            while (!stop.WaitOne(350))
            {
                long copied = GetDirectoryBytes(destination);
                int percent = (int)Math.Max(
                    0,
                    Math.Min(100, copied * 100L / total));
                if (percent == lastPercent)
                {
                    continue;
                }
                lastPercent = percent;
                int shownPercent = percent;
                long shownCopied = copied;
                Ui(delegate
                {
                    if (!busy)
                    {
                        return;
                    }
                    string title = shownPercent >= 100
                        ? "正在校验并完成升级"
                        : "正在复制新版本 · " + shownPercent + "%";
                    outputCaption.Text = shownPercent >= 100
                        ? "正在校验新版本"
                        : "已复制 " + Math.Round(shownCopied / 1048576D, 1) + " / "
                            + Math.Round(total / 1048576D, 1) + " MB";
                    SetMainOperationState(StatusVisual.VisualState.Busy, title);
                    fidelity.SetProgress(shownPercent);
                });
            }
        }

        private bool TryResolveUpgradePaths(
            string planOutput,
            out string source,
            out string destination)
        {
            source = null;
            destination = null;
            string versionsRoot = Path.GetFullPath(env.VersionsDir).TrimEnd('\\');
            string portableRoot = Path.GetFullPath(env.Root).TrimEnd('\\');

            foreach (Match match in Regex.Matches(planOutput ?? "", @"[A-Za-z]:\\[^\r\n]+"))
            {
                string candidate = match.Value.Trim();
                int annotation = candidate.IndexOf("  (", StringComparison.Ordinal);
                if (annotation >= 0)
                {
                    candidate = candidate.Substring(0, annotation).TrimEnd();
                }
                try
                {
                    string full = Path.GetFullPath(candidate).TrimEnd('\\');
                    if (!Directory.Exists(full))
                    {
                        continue;
                    }
                    if (full.StartsWith(
                        versionsRoot + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        destination = full;
                        continue;
                    }
                    if (!full.StartsWith(
                            portableRoot + Path.DirectorySeparatorChar,
                            StringComparison.OrdinalIgnoreCase)
                        && full.IndexOf("\\versions\\", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        source = full;
                    }
                }
                catch
                {
                }
            }

            if (source != null && destination != null)
            {
                return string.Equals(
                    Path.GetFileName(source),
                    Path.GetFileName(destination),
                    StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        private static long GetDirectoryBytes(string path)
        {
            long total = 0;
            try
            {
                foreach (string file in Directory.EnumerateFiles(
                    path,
                    "*",
                    SearchOption.AllDirectories))
                {
                    try
                    {
                        total += new FileInfo(file).Length;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return total;
        }

        private void SetMainOperationState(StatusVisual.VisualState state, string title)
        {
            if (state != StatusVisual.VisualState.Busy)
            {
                fidelity.SetProgress(null);
            }
            statusVisual.State = state;
            statusLabel.Text = title;
            detailLabel.Text = "";
            fidelity.SetState(
                appRunning,
                state == StatusVisual.VisualState.Busy,
                state,
                title);
        }

        private static string CompactOutput(string output, int maxLength)
        {
            string text = string.IsNullOrWhiteSpace(output)
                ? "没有返回更多信息。"
                : output.Trim();
            if (text.Length <= maxLength)
            {
                return text;
            }
            return text.Substring(0, maxLength - 1).TrimEnd() + "…";
        }

        private void RunCleanup()
        {
            if (busy) return;
            SetBusy(true, "正在处理更新缓存");
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool running = ProcessTools.AnyMainRunning(env.Root);
                string note = UpdateGuard.Apply(env, !running);
                Ui(delegate
                {
                    outputCaption.Text = "更新策略已更新";
                    AppendLog(string.IsNullOrEmpty(note) ? "没有发现待处理的更新缓存。" : note);
                    SetBusy(false, null);
                });
            });
        }

        private void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppendLog("无法打开目录：" + ex.Message);
            }
        }

        private void SetBusy(bool value, string status)
        {
            busy = value;
            mainButton.Enabled = !value;
            restartButton.Enabled = !value;
            checkButton.Enabled = !value;
            repairButton.Enabled = !value;
            upgradeButton.Enabled = !value;
            cleanButton.Enabled = !value;
            workspaceButton.Enabled = !value;
            logsButton.Enabled = !value;
            if (!string.IsNullOrEmpty(status))
            {
                outputCaption.Text = status;
            }
            fidelity.SetMaintenance(
                maintenanceMode,
                value,
                outputCaption.Text,
                logBox.Text);
        }

        private void ShowMaintenanceState(StatusVisual.VisualState state, string title, string detail)
        {
            statusVisual.State = state;
            statusLabel.Text = title;
            detailLabel.Text = detail;
        }

        private void AppendLog(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (logBox.TextLength > 0)
            {
                logBox.AppendText(Environment.NewLine + Environment.NewLine);
            }
            logBox.AppendText(text.Trim());
            logBox.SelectionStart = logBox.TextLength;
            logBox.ScrollToCaret();
            fidelity.SetMaintenanceData(outputCaption.Text, logBox.Text);
        }

        private void Ui(Action action)
        {
            if (IsDisposed) return;
            try { BeginInvoke(action); } catch { }
        }

        private sealed class WindowButton : Button
        {
            public bool Danger { get; set; }
            private bool hovered;

            public WindowButton()
            {
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer, true);
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                BackColor = UiTheme.Canvas;
                TabStop = false;
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                hovered = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                hovered = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color background = hovered
                    ? (Danger ? Color.FromArgb(254, 226, 226) : Color.FromArgb(226, 232, 240))
                    : UiTheme.Canvas;
                e.Graphics.Clear(background);
                Color color = hovered && Danger ? UiTheme.Red : Color.FromArgb(71, 85, 105);
                using (var font = new Font("Segoe MDL2 Assets", 9F))
                using (var brush = new SolidBrush(color))
                {
                    SizeF size = e.Graphics.MeasureString(Text, font);
                    e.Graphics.DrawString(Text, font, brush, (Width - size.Width) / 2F, (Height - size.Height) / 2F);
                }
            }
        }
    }
}
