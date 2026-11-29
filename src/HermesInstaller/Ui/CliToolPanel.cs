using System;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using HermesInstaller.Core;

namespace HermesInstaller.Ui
{
    /// <summary>
    /// CLI 工具（npm 全局包）的安装/更新面板，Claude Code 与 Codex 两个 Tab 共用。
    /// 自带独立 Logger 与日志区，不与 Hermes 主日志混流；重活全部委托 Core.CliToolManager
    /// （静态锁串行化 + 代理生命周期都在管理器里）。
    /// </summary>
    public partial class CliToolPanel : UserControl
    {
        private readonly string _displayName;
        private readonly string _packageName;
        private readonly string _commandName;
        private readonly string _logName;
        private readonly Func<Settings> _settingsProvider;
        private readonly Logger _logger = new Logger();
        private readonly CliToolManager _manager;

        private CancellationTokenSource _cts;
        private bool _busy;
        private string _localVersion;
        private string _latestVersion;

        public CliToolPanel(string displayName, string packageName, string commandName, Color accentColor, Func<Settings> settingsProvider)
        {
            _displayName = displayName;
            _packageName = packageName;
            _commandName = commandName;
            _logName = displayName.Replace(" ", string.Empty);
            _settingsProvider = settingsProvider;
            _manager = new CliToolManager(settingsProvider, _logger, packageName, commandName);

            InitializeComponent();
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            _lblToolTitle.Text = displayName;
            _lblToolTitle.ForeColor = accentColor;
            _btnDetect.Click += async (s, e) => await DetectNowAsync(true);
            _btnInstall.Click += async (s, e) => await RunInstallAsync(false);
            _btnUpdate.Click += async (s, e) => await RunInstallAsync(true);
            _chkProxy.CheckedChanged += OnProxyCheckedChanged;
            VisibleChanged += (s, e) => { if (Visible) { UpdateHeaderInfo(); } };
            _logger.Logged += entry => AppendLog(entry.Level, entry.Message);
            _lblState.Text = "状态: 未检测（点「检测」）";
            UpdateHeaderInfo();
        }

        /// <summary>本面板是否有操作（检测/安装/更新）正在进行。</summary>
        public bool IsBusy
        {
            get { return _busy; }
        }

        /// <summary>主窗体关闭前调用：取消进行中的操作并释放日志器。</summary>
        public void Shutdown()
        {
            if (_cts != null && !_cts.IsCancellationRequested)
            {
                _cts.Cancel();
            }
            _logger.Dispose();
        }

        private Settings CurrentSettings()
        {
            return _settingsProvider != null ? _settingsProvider() : null;
        }

        /// <summary>
        /// 标题头同步：包名/命令/registry 取自当前设置，SSH 代理开关回显全局值。
        /// Tab 切换显示时和操作后都会调，保证两个面板、代理设置对话框三处显示一致。
        /// </summary>
        private void UpdateHeaderInfo()
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(UpdateHeaderInfo)); } catch { }
                return;
            }
            Settings settings = CurrentSettings();
            _lblPkg.Text = string.Format("npm 包: {0} · 命令: {1} · registry: {2}",
                _packageName, _commandName, CliToolManager.ResolveNpmRegistry(settings));
            _chkProxy.CheckedChanged -= OnProxyCheckedChanged;
            _chkProxy.Checked = settings != null && settings.SshProxyEnabled;
            _chkProxy.CheckedChanged += OnProxyCheckedChanged;
        }

        /// <summary>面板上的 SSH 代理开关：写的就是全局 Settings（与 Hermes 页「代理设置」同一字段），立即落盘。</summary>
        private void OnProxyCheckedChanged(object sender, EventArgs e)
        {
            Settings settings = CurrentSettings();
            if (settings == null || settings.SshProxyEnabled == _chkProxy.Checked)
            {
                return;
            }
            settings.SshProxyEnabled = _chkProxy.Checked;
            settings.Save();
            _logger.Info(_chkProxy.Checked
                ? "SSH 代理已启用（设置已保存，下一个检测/安装/更新操作生效）。"
                : "SSH 代理已关闭（设置已保存，下一个操作直连）。");
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _btnDetect.Enabled = !busy;
            _btnInstall.Enabled = !busy;
            _btnUpdate.Enabled = !busy;
        }

        /// <summary>收摊：恢复按钮并按当前版本信息校正「更新」按钮可用性。</summary>
        private void FinishOperation()
        {
            SetBusy(false);
            SetProgress(string.Empty);
            UpdateStateLabel();
        }

        private void SetProgress(string message)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(SetProgress), message); } catch { }
                return;
            }
            _lblProgress.Text = message ?? string.Empty;
        }

        // ---------------------------------------------------------------- detect

        private async Task DetectNowAsync(bool announce)
        {
            if (_busy)
            {
                return;
            }
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                if (announce)
                {
                    SetProgress("正在检测（npm / 本地版本 / 最新版本）…");
                }
                _logger.Start(_logName + "Detect");

                CliDetectResult result = await _manager.DetectAsync(_cts.Token);
                _localVersion = result.LocalVersion;
                _latestVersion = result.LatestVersion;

                if (result.NpmVersion == null)
                {
                    _logger.Warn("未检测到 Node.js/npm。请先安装 Node.js（https://nodejs.org 或国内镜像），"
                        + "安装后重新启动本工具（运行中的进程拿不到新 PATH）。");
                }
                else
                {
                    _logger.Info(string.Format("npm v{0}，{1} 本地版本: {2}，registry 最新版本: {3}",
                        result.NpmVersion, _packageName,
                        _localVersion ?? "未安装", _latestVersion ?? "未知"));
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Warn("检测已取消。");
            }
            catch (Exception ex)
            {
                _logger.Error("检测失败: " + ex.Message);
            }
            finally
            {
                FinishOperation();
            }
        }

        private void UpdateStateLabel()
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(UpdateStateLabel)); } catch { }
                return;
            }

            if (_localVersion == null && _latestVersion == null)
            {
                _lblState.Text = "状态: 未知（npm 或网络不可用）";
                _lblState.ForeColor = Color.Firebrick;
            }
            else if (_localVersion == null)
            {
                _lblState.Text = "状态: 未安装" + (_latestVersion != null ? "（最新 v" + _latestVersion + "）" : string.Empty);
                _lblState.ForeColor = Color.DimGray;
            }
            else if (_latestVersion != null && _localVersion == _latestVersion)
            {
                _lblState.Text = "状态: 已安装 v" + _localVersion + "（已是最新）";
                _lblState.ForeColor = Color.SeaGreen;
            }
            else if (_latestVersion != null)
            {
                _lblState.Text = "状态: 已安装 v" + _localVersion + " → 可更新到 v" + _latestVersion;
                _lblState.ForeColor = Color.FromArgb(191, 96, 0);
            }
            else
            {
                _lblState.Text = "状态: 已安装 v" + _localVersion + "（最新版本未知）";
                _lblState.ForeColor = Color.SeaGreen;
            }

            // 未安装时「更新」没有意义（安装即可拿到最新版）。
            _btnUpdate.Enabled = !_busy && _localVersion != null;
        }

        // ---------------------------------------------------------------- install

        private async Task RunInstallAsync(bool latest)
        {
            if (_busy)
            {
                return;
            }
            string action = latest ? "更新" : "安装";
            string command = "npm install -g " + _packageName + (latest ? "@latest" : string.Empty);
            IWin32Window owner = ParentForm != null ? (IWin32Window)ParentForm : (IWin32Window)this;
            DialogResult answer = MessageBox.Show(owner,
                "确定" + action + _displayName + "？\r\n\r\n" + command,
                _displayName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            bool success = false;
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                SetProgress("正在" + action + " " + _packageName + " …");
                _logger.Start(_logName + (latest ? "Update" : "Install"));
                _rtbLog.Clear();

                ProcessResult result = await _manager.InstallOrUpdateAsync(latest, OnToolOutput, _cts.Token);
                if (result == null)
                {
                    _logger.Error(action + "失败（无结果返回）。");
                }
                else if (result.Cancelled)
                {
                    _logger.Warn(action + "已取消。");
                }
                else if (result.TimedOut)
                {
                    _logger.Error(action + "超时（" + (result.TimeoutKind == "total" ? "总时长" : "无进展")
                        + "预算耗尽，退出码 " + result.ExitCode + "）。可检查网络后重试。");
                }
                else if (result.ExitCode == 0)
                {
                    _logger.Success(action + "完成。");
                    success = true;
                }
                else
                {
                    _logger.Error(action + "失败（退出码 " + result.ExitCode + "）。详见上方 npm 输出。");
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Warn(action + "已取消。");
            }
            catch (Exception ex)
            {
                _logger.Error(action + "异常: " + ex.Message);
            }
            finally
            {
                FinishOperation();
            }

            if (success)
            {
                // E20：任一 CLI 工具安装/更新成功后重启 gateway，
                // 让长驻进程丢掉历史操作残留的代理环境，回到默认网络。
                await _manager.RestartHermesGatewayAsync(OnToolOutput, CancellationToken.None);
                // 此时 _busy 已复位，嵌套检测不会被 early-return 挡掉。
                await DetectNowAsync(false);
            }
        }

        /// <summary>npm 子进程输出：写进面板日志区并刷新进度行（管理器不落日志，避免双份）。</summary>
        private void OnToolOutput(string line, LogLevel level)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }
            _logger.Write(level, line);
            SetProgress(line.Length > 160 ? line.Substring(0, 160) + "…" : line);
        }

        // ---------------------------------------------------------------- log

        private void AppendLog(LogLevel level, string message)
        {
            if (message == null)
            {
                return;
            }
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<LogLevel, string>(AppendLog), level, message); } catch { }
                return;
            }

            Color color;
            switch (level)
            {
                case LogLevel.Warn: color = Color.FromArgb(191, 96, 0); break;
                case LogLevel.Error: color = Color.Firebrick; break;
                case LogLevel.Success: color = Color.SeaGreen; break;
                case LogLevel.Stage: color = Color.RoyalBlue; break;
                default: color = Color.FromArgb(40, 40, 40); break;
            }

            if (_rtbLog.TextLength > 2000000)
            {
                _rtbLog.Clear();
            }

            _rtbLog.SelectionStart = _rtbLog.TextLength;
            _rtbLog.SelectionLength = 0;
            _rtbLog.SelectionColor = color;
            _rtbLog.AppendText(string.Format("[{0:HH:mm:ss}] {1}\r\n", DateTime.Now, message));
            _rtbLog.SelectionColor = _rtbLog.ForeColor;
            _rtbLog.ScrollToCaret();
        }
    }
}
