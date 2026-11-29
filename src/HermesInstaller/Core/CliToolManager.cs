using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace HermesInstaller.Core
{
    /// <summary>
    /// 一次「检测」的结果：npm 可用性、工具本地版本、registry 上的最新版本。
    /// </summary>
    public sealed class CliDetectResult
    {
        public string NpmVersion { get; set; }
        public string LocalVersion { get; set; }
        public string LatestVersion { get; set; }
    }

    /// <summary>
    /// npm 全局包（Claude Code CLI / Codex CLI）的检测与安装/更新。
    /// 独立于 InstallerEngine 的 Hermes 管线：不走 install.ps1 / hermes.cmd，
    /// 只通过 cmd.exe 调 npm，镜像取 Settings.NpmRegistry（空则内置 npmmirror）。
    /// SSH 代理经 ProxyRuntime（E20 起引用计数）：并发操作共享同一条隧道，
    /// 先起者建、最后收摊者拆，不会重复起也不会中途被别人拆掉。
    /// E20：不再串行化 npm 操作——两个 CLI 与 Hermes 更新允许同时跑。
    /// </summary>
    public sealed class CliToolManager
    {
        private readonly Func<Settings> _settingsProvider;
        private readonly Logger _logger;
        private readonly string _packageName;
        private readonly string _commandName;
        private readonly ProcessRunner _runner = new ProcessRunner();

        public CliToolManager(Func<Settings> settingsProvider, Logger logger, string packageName, string commandName)
        {
            _settingsProvider = settingsProvider;
            _logger = logger;
            _packageName = packageName;
            _commandName = commandName;
        }

        /// <summary>npm registry 取值：Settings 显式非空优先，否则内置 npmmirror。UI 信息行与子进程 env 共用同一解析。</summary>
        public static string ResolveNpmRegistry(Settings settings)
        {
            return settings != null && !string.IsNullOrWhiteSpace(settings.NpmRegistry)
                ? settings.NpmRegistry
                : Mirrors.NpmRegistry;
        }

        /// <summary>
        /// 三连检测：npm 是否可用、工具是否已装（cmd --version）、registry 最新版本（npm view）。
        /// npm 不可用时后两项为 null，不再空跑。
        /// </summary>
        public async Task<CliDetectResult> DetectAsync(CancellationToken cancellationToken)
        {
            var result = new CliDetectResult();
            Settings settings = CurrentSettings();

            result.NpmVersion = await ProbeVersionAsync("npm --version", cancellationToken);
            if (result.NpmVersion == null)
            {
                return result;
            }

            result.LocalVersion = await ProbeVersionAsync(_commandName + " --version", cancellationToken);

            bool proxyStarted = await EnsureProxyAsync(settings, cancellationToken);
            try
            {
                var viewOptions = new ProcessRunOptions
                {
                    Class = OperationClass.EndpointProbe,
                    TotalTimeout = TimeSpan.FromSeconds(30)
                };
                ProcessResult view = await _runner.RunProcessAsync(
                    "cmd.exe",
                    "/d /c npm view " + ProcessRunner.QuoteArg(_packageName) + " version",
                    null, BuildEnvironment(settings), null, cancellationToken, null, viewOptions);
                if (view.ExitCode == 0)
                {
                    result.LatestVersion = FirstNonEmptyLine(view.StandardOutput);
                }
                else
                {
                    _logger.Warn("查询 " + _packageName + " 最新版本失败（退出码 " + view.ExitCode + "）："
                        + FirstNonEmptyLine(view.StandardError));
                }
            }
            finally
            {
                if (proxyStarted)
                {
                    ProxyRuntime.Stop();
                }
            }
            return result;
        }

        /// <summary>
        /// npm install -g 包名[@latest]。先探 npm 可用性再动手；失败时返回非零 ProcessResult。
        /// </summary>
        public async Task<ProcessResult> InstallOrUpdateAsync(
            bool latest, Action<string, LogLevel> onLine, CancellationToken cancellationToken)
        {
            Settings settings = CurrentSettings();
            string npm = ResolveNpmRegistry(settings);
            _logger.Stage(string.Format(
                "npm install -g {0}{1}（registry: {2}）",
                _packageName, latest ? "@latest" : string.Empty, npm));

            string npmVersion = await ProbeVersionAsync("npm --version", cancellationToken);
            if (npmVersion == null)
            {
                _logger.Error("未检测到 Node.js/npm。请先安装 Node.js（https://nodejs.org 或镜像），"
                    + "安装后重新启动本工具再试（运行中的进程拿不到新 PATH）。");
                return new ProcessResult { ExitCode = 9009 };
            }

            bool proxyStarted = await EnsureProxyAsync(settings, cancellationToken);
            if (settings != null && settings.SshProxyEnabled && !proxyStarted)
            {
                _logger.Warn("SSH 代理启动失败，npm 将尝试直连/系统代理。");
            }
            try
            {
                string args = string.Format(
                    "/d /c npm install -g {0}{1}",
                    ProcessRunner.QuoteArg(_packageName), latest ? "@latest" : string.Empty);
                return await _runner.RunProcessAsync(
                    "cmd.exe", args, null, BuildEnvironment(settings), onLine,
                    cancellationToken, null, RetryPolicy.For(OperationClass.NpmCi));
            }
            finally
            {
                if (proxyStarted)
                {
                    ProxyRuntime.Stop();
                }
            }
        }

        /// <summary>
        /// 成功安装/更新后重启 Hermes gateway：gateway 是长驻进程，环境里可能残留
        /// 上一轮操作注入的代理变量（E17 链路），重启让它回到默认网络。
        /// 刻意不走代理——env 传 null（继承本进程的干净环境），不给子进程灌任何代理变量。
        /// Hermes 未安装时跳过；失败只 Warn，不影响本次安装/更新的结论。
        /// </summary>
        public async Task<ProcessResult> RestartHermesGatewayAsync(
            Action<string, LogLevel> onLine, CancellationToken cancellationToken)
        {
            if (!HermesPaths.CliLauncherPresent)
            {
                _logger.Info("未检测到 Hermes CLI，跳过 gateway restart。");
                return null;
            }

            _logger.Stage("重启 Hermes gateway（清掉长驻进程里的代理环境残留）…");
            var options = new ProcessRunOptions
            {
                Class = OperationClass.Generic,
                NoProgressTimeout = TimeSpan.FromSeconds(60),
                TotalTimeout = TimeSpan.FromSeconds(180)
            };
            ProcessResult result = await _runner.RunProcessAsync(
                "cmd.exe", "/d /c hermes gateway restart", null, null, onLine,
                cancellationToken, null, options);

            if (result == null)
            {
                return null;
            }
            if (result.Cancelled)
            {
                _logger.Warn("gateway restart 已取消。");
            }
            else if (result.TimedOut)
            {
                _logger.Error("gateway restart 超时（退出码 " + result.ExitCode + "）。");
            }
            else if (result.ExitCode == 0)
            {
                _logger.Success("gateway restart 完成，长驻进程已回到默认网络环境。");
            }
            else
            {
                _logger.Warn("gateway restart 退出码 " + result.ExitCode + "（Hermes 侧问题，不影响本次安装/更新结果）。");
            }
            return result;
        }

        // ------------------------------------------------------------ internals

        private Settings CurrentSettings()
        {
            return _settingsProvider != null ? _settingsProvider() : null;
        }

        /// <summary>SSH 代理启用时起桥（引用计数，幂等）；未启用直接 false。返回是否计了一次使用者。</summary>
        private async Task<bool> EnsureProxyAsync(Settings settings, CancellationToken cancellationToken)
        {
            if (settings == null || !settings.SshProxyEnabled)
            {
                return false;
            }
            return await ProxyRuntime.EnsureStartedAsync(settings, _logger, cancellationToken).ConfigureAwait(true);
        }

        private Dictionary<string, string> BuildEnvironment(Settings settings)
        {
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string npm = ResolveNpmRegistry(settings);
            env["npm_config_registry"] = npm;
            env["NPM_CONFIG_REGISTRY"] = npm;
            // 未启用代理时什么也不做；启用时把 HTTP(S)_PROXY 等 11 个变量灌进 npm 子进程。
            ProxyRuntime.ApplyToEnvironment(env);
            return env;
        }

        /// <summary>静默探测 `cmd /c &lt;命令&gt;`，退出码 0 返回 stdout 首个非空行，否则 null。</summary>
        private async Task<string> ProbeVersionAsync(string commandLine, CancellationToken cancellationToken)
        {
            var options = new ProcessRunOptions
            {
                Class = OperationClass.EndpointProbe,
                TotalTimeout = TimeSpan.FromSeconds(15)
            };
            ProcessResult result = await _runner.RunProcessAsync(
                "cmd.exe", "/d /c " + commandLine, null, null, null, cancellationToken, null, options);
            if (result == null || result.ExitCode != 0)
            {
                return null;
            }
            return FirstNonEmptyLine(result.StandardOutput);
        }

        private static string FirstNonEmptyLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0)
                {
                    return trimmed;
                }
            }
            return null;
        }
    }
}
