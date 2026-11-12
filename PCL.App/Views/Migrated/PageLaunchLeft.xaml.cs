using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using MeloongCore;
using PCL.App.Controls;
using PCL.App.Services;
using PCL.Core.Java;
using PCL.Core.Login;
using PCL.Core.Minecraft;

using Brushes = System.Windows.Media.Brushes;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using ProgressBar = System.Windows.Controls.ProgressBar;
using ListBox = System.Windows.Controls.ListBox;
using CheckBox = System.Windows.Controls.CheckBox;
using RadioButton = System.Windows.Controls.RadioButton;
using ComboBox = System.Windows.Controls.ComboBox;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using Size = System.Windows.Size;
using Clipboard = System.Windows.Clipboard;
namespace PCL.App.Views.Migrated;

public partial class PageLaunchLeft : PCL.App.Controls.MyPageLeft {

    private IReadOnlyList<MinecraftInstanceLocation> _instances = Array.Empty<MinecraftInstanceLocation>();
    private MinecraftInstanceLocation? _current;
    private Process? _process;
    private CancellationTokenSource? _launchCts;
    private bool _launching;

    public PageLaunchLeft() {
        InitializeComponent();
        PanTypeOne.Visibility = Visibility.Collapsed;
        PanType.Visibility = Visibility.Collapsed;
        BtnLaunch.Click += BtnLaunch_Click;
        BtnVersion.Click += BtnVersion_Click;
        BtnCancel.Click += BtnCancel_Click;
        PanLogin.Cursor = Cursors.Hand;
        PanLogin.MouseLeftButtonUp += (_, _) => ShowAccountDialog();
        LoginSessionService.Changed += OnLoginChanged;
        Unloaded += (_, _) => LoginSessionService.Changed -= OnLoginChanged;
        Loaded += (_, _) => {
            PageAnimationService.FadeIn(this);
            PCL.App.Controls.SettingService.BindAll(this);
            _ = RefreshAsync();
        };
    }

    private async Task RefreshAsync() {
        SetLoadingState();
        try {
            var instances = await Task.Run(() => AppServices.MinecraftFolders.ScanAll());
            _instances = instances;
            _current = FindCurrent(instances);
            ApplySelection(_current);
            RefreshPageState();
        } catch (Exception ex) {
            Logger.Error(ex, "加载 Minecraft 实例失败", LogBehavior.Toast);
            _instances = Array.Empty<MinecraftInstanceLocation>();
            _current = null;
            ShowLoadFailed(ex);
        }
    }

    private static MinecraftInstanceLocation? FindCurrent(IReadOnlyList<MinecraftInstanceLocation> instances) {
        var selected = AppServices.SelectedInstanceName;
        if (!string.IsNullOrWhiteSpace(selected)) {
            var matched = instances.FirstOrDefault(instance =>
                string.Equals(instance.Version.Folder, selected, StringComparison.OrdinalIgnoreCase)
                || string.Equals(instance.Version.Id, selected, StringComparison.OrdinalIgnoreCase));
            if (matched is not null) return matched;
        }
        return instances.FirstOrDefault(instance => instance.Version.Error is null)
               ?? instances.FirstOrDefault();
    }

    private void ApplySelection(MinecraftInstanceLocation? instance) {
        _current = instance;
        AppServices.SelectedInstanceName = instance?.Version.Folder;
        AppServices.SelectedMinecraftPath = instance?.Folder.Path;
    }

    private void SetLoadingState() {
        BtnLaunch.Text = "正在加载";
        BtnLaunch.IsEnabled = false;
        BtnVersion.IsEnabled = false;
        BtnMore.Visibility = Visibility.Collapsed;
        LabVersion.Text = "正在加载版本列表，请稍候";
        PanLogin.Children.Clear();
        PanLogin.Children.Add(new TextBlock {
            Text = "正在读取 Minecraft 实例",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = System.Windows.Media.Brushes.Gray
        });
    }

    private void RefreshPageState() {
        PanLogin.Children.Clear();
        PanLogin.Children.Add(new TextBlock {
            Text = BuildLoginText(),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(20, 0, 20, 0),
            Foreground = System.Windows.Media.Brushes.Gray
        });

        BtnMore.Visibility = Visibility.Collapsed;
        BtnVersion.IsEnabled = !_launching;
        BtnLaunch.IsEnabled = !_launching && _current is not null && _current.Version.Error is null;

        if (_current is null) {
            BtnLaunch.Text = "无可用实例";
            LabVersion.Text = _instances.Count == 0 ? "未找到可用的游戏版本" : "所选版本不可用";
            return;
        }

        BtnLaunch.Text = "启动游戏";
        var name = GetDisplayName(_current);
        LabVersion.Text = _current.Version.Error is null
            ? $"{name} · {_current.Folder.Name}"
            : $"{name} · {_current.Version.Error}";
    }

    private static string BuildLoginText() {
        var login = AppServices.CurrentLogin;
        return login is null
            ? "离线登录 · " + GetOfflineName()
            : $"{login.Name} · {login.UserType}";
    }

    private static string GetOfflineName() {
        var name = Environment.UserName;
        return string.IsNullOrWhiteSpace(name) ? "Player" : name;
    }

    /// <summary>登录状态变化时刷新登录栏（可能来自其他登录页）。</summary>
    private void OnLoginChanged(LoginProfile? profile) {
        DispatcherService.Invoke(() => {
            if (!_launching) RefreshPageState();
        });
    }

    /// <summary>点击登录栏时弹出账号选择。</summary>
    private void ShowAccountDialog() {
        if (_launching) return;
        var index = DialogService.ShowSelect(
            ["离线登录", "微软登录", "Authlib 登录", "Nide 登录"], "切换账号");
        if (index is null) return;
        if (index == 0) {
            SwitchOfflineAccount();
            return;
        }
        NotificationService.Info("该登录方式请在登录页完成。", "切换账号");
    }

    private void SwitchOfflineAccount() {
        var current = AppServices.CurrentLogin?.Name ?? GetOfflineName();
        var name = DialogService.ShowInput(
            "离线登录",
            "输入玩家名；取消则保持当前账号。",
            current,
            "玩家名",
            validator: LoginNameValidator.Validate);
        if (name is null) return;
        var normalized = LoginNameValidator.Normalize(name);
        try {
            // 必须走 LoginSessionService：它会把账号写入账号库并持久化，
            // 同时触发 Changed 让其它页面刷新。直接赋值 AppServices.CurrentLogin
            // 会导致本次切换的账号重启后丢失、订阅方也不更新。
            LoginSessionService.SetOffline(normalized);
            Logger.Info($"已切换到离线账号：{normalized}");
        } catch (InvalidOperationException ex) {
            NotificationService.Warning(ex.Message, "切换账号");
            return;
        }
        RefreshPageState();
    }

    private static string GetDisplayName(MinecraftInstanceLocation instance) {
        return string.IsNullOrWhiteSpace(instance.Version.Id)
            ? instance.Version.Folder
            : instance.Version.Id;
    }

    private void ShowLoadFailed(Exception exception) {
        BtnLaunch.Text = "加载失败";
        BtnLaunch.IsEnabled = false;
        BtnVersion.IsEnabled = true;
        LabVersion.Text = "加载版本列表失败";
        PanLogin.Children.Clear();
        PanLogin.Children.Add(new TextBlock {
            Text = "无法读取 Minecraft 实例：" + exception.Message,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(20, 0, 20, 0),
            Foreground = System.Windows.Media.Brushes.Firebrick
        });
    }

    private async void BtnLaunch_Click(object sender, RoutedEventArgs e) {
        if (_launching || _current is null) return;
        var instance = _current;
        if (instance.Version.Error is not null) {
            NotificationService.Warning("当前实例不可用：" + instance.Version.Error, "启动");
            return;
        }

        _launching = true;
        var cts = new CancellationTokenSource();
        _launchCts = cts;
        BtnLaunch.IsEnabled = false;
        BtnVersion.IsEnabled = false;
        try {
            PrepareLaunchingUI(instance);
            var requiredMajor = instance.Version.JavaVersionMajor;
            var java = await Task.Run(() => JavaSelectionService.Resolve(instance));
            if (cts.IsCancellationRequested) return;
            if (java is null) {
                ShowLaunchFailed("未找到可用的 Java，请先安装 Java 或在设置中配置。");
                return;
            }

            UpdateLaunchingStage("准备启动", 0.08);
            var login = AppServices.CurrentLogin ?? OfflineLoginService.Create(GetOfflineName());
            var instanceFolder = Path.Combine(instance.Folder.Versions, instance.Version.Folder);
            LaunchLogService.Clear();
            LaunchLogService.WriteLine($"[启动] 版本：{GetDisplayName(instance)}");
            LaunchLogService.WriteLine($"[启动] 目录：{instanceFolder}");
            LaunchLogService.WriteLine($"[启动] Java：{java.JavaExe}");

            UpdateLaunchingStage("构建启动参数", 0.2);
            var ramMb = LaunchParameterService.ResolveRamMb(instance);
            var (windowWidth, windowHeight) = LaunchParameterService.ResolveWindowSize();
            var windowType = LaunchParameterService.ResolveWindowType();
            var windowTitle = LaunchParameterService.ResolveWindowTitle(instance);
            var extraJvm = LaunchParameterService.ResolveExtraJvmArguments(instance);
            var extraGame = LaunchParameterService.ResolveExtraGameArguments(instance);
            var session = await Task.Run(() => LaunchService.Launch(
                instance.Folder.Path,
                instanceFolder,
                instance.Version.Folder,
                instance.Version.JsonPath,
                login,
                java.JavaExe,
                ramMb,
                windowWidth,
                windowHeight,
                windowType,
                null,
                windowTitle,
                extraJvm,
                extraGame,
                LaunchParameterService.ResolvePreLaunchCommand(instance),
                LaunchParameterService.ResolvePreLaunchWait(instance)), cts.Token);
            var process = session.Process;
            if (cts.IsCancellationRequested) {
                TryKill(process);
                session.Dispose();
                return;
            }

            _process = process;
            process.EnableRaisingEvents = true;
            process.Exited += (_, _) => OnProcessExited(process);
            ShowLaunchSucceeded(process);
            await Task.Delay(900);
            if (!cts.IsCancellationRequested && ReferenceEquals(_process, process) && process.HasExited) {
                OnProcessExited(process);
            }
        } catch (OperationCanceledException) {
        } catch (Exception ex) {
            if (cts.IsCancellationRequested) return;
            Logger.Error(ex, "启动 Minecraft 失败", LogBehavior.Toast);
            ShowLaunchFailed(ex.Message);
        } finally {
            if (ReferenceEquals(_launchCts, cts)) {
                _launchCts = null;
                cts.Dispose();
            }
            _launching = false;
            BtnVersion.IsEnabled = true;
            BtnLaunch.IsEnabled = _current is not null && _current.Version.Error is null;
        }
    }

    private readonly PCL.Core.Launch.LaunchStateMachine _state = new();

    private void PrepareLaunchingUI(MinecraftInstanceLocation instance) {
        _state.Reset();
        _state.TryTransition(PCL.Core.Launch.LaunchPhase.Loading, "初始化");
        LabLaunchingTitle.Text = "正在启动游戏";
        LabLaunchingName.Text = GetDisplayName(instance);
        LabLaunchingMethod.Text = BuildLoginText();
        LabLaunchingProgress.Text = "0.00 %";
        LabLaunchingDownload.Text = "0 ms";
        LabLaunchingDownload.Visibility = Visibility.Collapsed;
        LabLaunchingDownloadLeft.Visibility = Visibility.Collapsed;
        LabLaunchingProgress.Visibility = Visibility.Visible;
        LabLaunchingProgressLeft.Visibility = Visibility.Visible;
        PanLaunchingHint.Visibility = Visibility.Collapsed;
        PanLaunchingInfo.Width = double.NaN;
        ProgressLaunchingFinished.Width = new GridLength(0, GridUnitType.Star);
        ProgressLaunchingUnfinished.Width = new GridLength(1, GridUnitType.Star);
        BtnCancel.Text = "取消";
        PanInput.Visibility = Visibility.Collapsed;
        PanInput.IsHitTestVisible = false;
        PanLaunching.Visibility = Visibility.Visible;
        PanLaunching.Opacity = 1;
        PanLaunching.IsHitTestVisible = true;
        if (PanLaunching.RenderTransform is System.Windows.Media.ScaleTransform scale) {
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }
        UpdateLaunchingStage("初始化", 0);
    }

    private void UpdateLaunchingStage(string stage, double progress) {
        // 进度由状态机统一钳制与记录，避免异常值或失败后的回退更新
        _state.ReportProgress(progress, stage);
        var value = _state.Progress;
        LabLaunchingStage.Text = stage;
        LabLaunchingProgress.Text = (value * 100).ToString("0.00") + " %";
        ProgressLaunchingFinished.Width = new GridLength(value, GridUnitType.Star);
        ProgressLaunchingUnfinished.Width = new GridLength(1 - value, GridUnitType.Star);
    }

    private void ShowLaunchSucceeded(Process process) {
        _state.Finish();
        LabLaunchingTitle.Text = "已启动游戏";
        LabLaunchingStage.Text = "启动完成";
        UpdateLaunchingStage("启动完成", 1);
        BtnCancel.Text = "返回";
        // 开始滚动采样，进程退出时生成报告
        PerformanceMonitorService.Start(process);
        LaunchLogService.WriteLine($"[启动] 游戏进程已启动，PID {process.Id}");
        WindowVisibilityService.ApplyAfterLaunch();
    }

    private void ShowLaunchFailed(string message) {
        _process = null;
        _state.Fail(message);
        LabLaunchingTitle.Text = "启动失败";
        LabLaunchingStage.Text = "启动失败";
        LabLaunchingProgress.Text = "—";
        ProgressLaunchingFinished.Width = new GridLength(0, GridUnitType.Star);
        ProgressLaunchingUnfinished.Width = new GridLength(1, GridUnitType.Star);
        BtnCancel.Text = "返回";
        PanInput.Visibility = Visibility.Collapsed;
        PanLaunching.Visibility = Visibility.Visible;
        PanLaunching.IsHitTestVisible = true;
        LaunchLogService.WriteLine("[启动] 失败：" + message);
        // 自动分析日志，把可能原因与建议直接写在失败界面上
        var instancePath = _current is null
            ? null
            : System.IO.Path.Combine(_current.Folder.Versions, _current.Version.Folder);
        var hint = PCL.Core.Minecraft.CrashAnalysisService.BuildFailureHint(instancePath);
        if (!string.IsNullOrWhiteSpace(hint)) {
            LabLaunchingStage.Text = hint;
            LaunchLogService.WriteLine("[启动] 分析结果：" + hint);
        }
        // 附上最近改动，帮助定位是不是刚装的 Mod / 刚改的设置引入的问题
        try {
            var recent = RecentChangeService.DescribeRecent();
            if (!string.IsNullOrWhiteSpace(recent)) {
                LaunchLogService.WriteLine("[启动] 最近改动：" + Environment.NewLine + recent);
                NotificationService.Info("最近改动（可能相关）：" + Environment.NewLine + recent, "启动失败");
            }
        } catch (Exception ex) when (ex is not OutOfMemoryException) {
            Logger.Warn(ex, "读取最近改动失败");
        }
        TryOfferAutoFix(instancePath);
        NotificationService.Error("启动失败：" + message, "启动");
    }

    /// <summary>启动失败后：分析日志，遇到可自动修复的问题时询问是否应用。</summary>
    private void TryOfferAutoFix(string? instancePath) {
        if (string.IsNullOrWhiteSpace(instancePath)) return;
        try {
            var report = PCL.Core.Minecraft.CrashAnalysisService.AnalyzeFiles(
                PCL.Core.Minecraft.CrashAnalysisService.LocateCrashLogs(instancePath));
            var actions = PCL.Core.Minecraft.CrashAutoFixPlanner.Plan(report);
            if (!PCL.Core.Minecraft.CrashAutoFixPlanner.HasAutoApplicable(actions)) return;
            var detail = string.Join("\r\n", actions
                .Where(action => action.Kind == PCL.Core.Minecraft.CrashFixKind.AutoApplicable)
                .Select(action => "· " + action.Description));
            var confirm = System.Windows.MessageBox.Show(
                $"检测到可以自动修复的问题：\r\n{detail}\r\n\r\n是否立即应用到当前实例？（可在百宝箱中撤销）",
                "一键修复", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;
            var existing = AppServices.Settings.Get<string>(
                PCL.Core.Settings.InstanceSettingKeys.JvmArguments, instancePath);
            var merged = PCL.Core.Minecraft.CrashAutoFixPlanner.MergeArguments(existing, actions);
            if (string.Equals(existing, merged, StringComparison.Ordinal)) {
                NotificationService.Info("当前参数已包含所需修复，无需修改。", "一键修复");
                return;
            }
            AppServices.Settings.Set(PCL.Core.Settings.InstanceSettingKeys.JvmArguments, merged, instancePath);
            PCL.Core.Minecraft.CrashFixUndoStore.Save(instancePath, existing ?? "", AppServices.Paths.Pcl);
            LaunchLogService.WriteLine($"[启动] 已应用一键修复：{merged}");
            NotificationService.Info($"已应用修复，实例 JVM 参数已更新：{merged}", "一键修复");
        } catch (Exception ex) when (ex is not OutOfMemoryException) {
            Logger.Warn(ex, "应用一键修复失败");
        }
    }

    private void OnProcessExited(Process process) {
        _ = DispatcherService.InvokeAsync(() => {
            if (!ReferenceEquals(_process, process)) return;
            _process = null;
            WindowVisibilityService.RestoreAfterExit();
            LabLaunchingTitle.Text = process.ExitCode == 0 ? "游戏已退出" : "游戏异常退出";
            LabLaunchingStage.Text = "退出码 " + process.ExitCode;
            LabLaunchingProgress.Text = "100.00 %";
            ProgressLaunchingFinished.Width = new GridLength(1, GridUnitType.Star);
            ProgressLaunchingUnfinished.Width = new GridLength(0, GridUnitType.Star);
            BtnCancel.Text = "返回";
            // 停止采样并生成启动性能报告
            var report = PerformanceMonitorService.Stop();
            if (!string.IsNullOrWhiteSpace(report)) {
                LaunchLogService.WriteLine("[性能报告]" + Environment.NewLine + report);
                NotificationService.Info(report, "启动性能报告");
            }
        });
    }

    private static void TryKill(Process process) {
        try {
            if (!process.HasExited) process.Kill(true);
        } catch (Exception ex) {
            Logger.Warn(ex, "结束 Minecraft 进程失败");
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) {
        if (string.Equals(BtnCancel.Text, "取消", StringComparison.Ordinal)) {
            _launchCts?.Cancel();
            if (_process is not null) {
                TryKill(_process);
                _process = null;
            }
            LaunchLogService.WriteLine("[启动] 已取消启动");
        }
        ShowInput();
    }

    private void ShowInput() {
        PanLaunching.Visibility = Visibility.Collapsed;
        PanLaunching.IsHitTestVisible = false;
        PanInput.Visibility = Visibility.Visible;
        PanInput.IsHitTestVisible = true;
        BtnCancel.Text = "取消";
        RefreshPageState();
    }

    private void BtnVersion_Click(object sender, RoutedEventArgs e) {
        if (_launching) return;
        try {
            var instance = ShowInstancePicker();
            if (instance is null) return;
            ApplySelection(instance);
            RefreshPageState();
        } catch (Exception ex) {
            Logger.Error(ex, "打开版本选择窗口失败", LogBehavior.Toast);
            NotificationService.Error("打开版本选择窗口失败：" + ex.Message, "版本选择");
        }
    }

    private MinecraftInstanceLocation? ShowInstancePicker() {
        if (_instances.Count == 0) {
            NotificationService.Info("未找到可用的 Minecraft 实例。", "版本选择");
            return null;
        }

        var window = new Window {
            Title = "选择 Minecraft 版本",
            Width = 460,
            Height = 360,
            Owner = System.Windows.Application.Current?.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize
        };
        var root = new Grid { Margin = new Thickness(16) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var label = new TextBlock {
            Text = "请选择要启动的 Minecraft 版本",
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        Grid.SetRow(label, 0);
        root.Children.Add(label);

        var list = new ListBox { Margin = new Thickness(0, 0, 0, 12) };
        foreach (var instance in _instances) {
            var type = string.IsNullOrWhiteSpace(instance.Version.Type) ? "未知类型" : instance.Version.Type;
            var error = instance.Version.Error is null ? "" : " · " + instance.Version.Error;
            list.Items.Add(new ListBoxItem {
                Content = $"{GetDisplayName(instance)}    {type}    {instance.Folder.Name}{error}",
                Tag = instance,
                Padding = new Thickness(8, 6, 8, 6),
                ToolTip = Path.Combine(instance.Folder.Versions, instance.Version.Folder)
            });
        }
        list.SelectedIndex = _current is null
            ? (_instances.Count > 0 ? 0 : -1)
            : Math.Max(0, _instances.ToList().FindIndex(instance => ReferenceEquals(instance, _current)));
        list.MouseDoubleClick += (_, _) => {
            if (list.SelectedItem is not null) window.DialogResult = true;
        };
        Grid.SetRow(list, 1);
        root.Children.Add(list);

        var buttons = new StackPanel {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var cancel = new MyButton {
            Text = "取消",
            Width = 80,
            Height = 32,
            Margin = new Thickness(0, 0, 8, 0)
        };
        cancel.Click += (_, _) => window.DialogResult = false;
        var ok = new MyButton {
            Text = "选择",
            Width = 80,
            Height = 32,
            IsDefault = true,
            ColorType = "Highlight"
        };
        ok.Click += (_, _) => {
            if (list.SelectedItem is not null) window.DialogResult = true;
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);

        window.Content = root;
        return window.ShowDialog() == true && list.SelectedItem is ListBoxItem item
            ? item.Tag as MinecraftInstanceLocation
            : null;
    }

}
