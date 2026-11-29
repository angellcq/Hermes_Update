# Hermes Update — 项目技术地图

> 面向 agent 的项目速览。用户文档见 `README.md`。
> 本文所有数字取自 **2026-11-29 `codegraph` 增量同步复核**（`index_state=complete`）：**E20-2（11-29 CLI Tab 四项迭代）交付后 33 个 C# 文件 / 14,277 行（`find -exec cat + | wc -l` 口径，排除 bin/obj）/ 1,277 节点 / 3,536 边 / DB 4.47MB**。改代码后先 `codegraph sync`，再用 `codegraph status` 复核，最后回来改这里被影响的数字。
> **口径互斥时以本节为准**：规模看 `codegraph status`（或 `select count(*) from files`），不看 `project_metadata.index_files_discovered`（`sync` 不写回该字段，会停在最后一次全量索引的值）。行数口径是 `splitlines`（`HostsFixer.cs` 结尾无换行，`wc -l` 会少算 1 行）。符号数口径是 `codegraph files` 输出的 `node_count`（含该文件的 file/namespace/import 节点）。

## 1. 项目定位

Windows 平台的 **Hermes Agent / Hermes 桌面端** 安装与升级工具（非官方，社区维护）。
单文件 WinForms，目标框架 **.NET Framework 4.8**（Win10/11 自带，无需额外运行时）。

## 2. 技术栈

| 项 | 值 |
|---|---|
| 语言 | C#（csproj 为 `LangVersion=latest`，但现有代码实测全是 C# 5/6/7 风格：`$"..."` 插值 **0 处**、`?.` **0 处**、`nameof(` **0 处**、无 record / switch 表达式；字符串一律 `string.Format` + 拼接——新代码照此风格写） |
| 目标框架 | `net48`（`src/HermesInstaller/HermesInstaller.csproj`） |
| UI | WinForms 单窗体（`MainForm.cs`，`UseWindowsForms=true`） |
| 编译期引用 | 仅 3 个 BCL 程序集：`System.Web.Extensions`（`JavaScriptSerializer` 解 install.ps1 的 JSON）、`System.Runtime.Serialization`（`DataContractJsonSerializer` 存配置/安装戳）、`System.Net.Http` |
| 平台 | `AnyCPU`、`Prefer32Bit=false`、`CodePage=65001`、`Nullable=disable` |
| 项目风格 | **SDK 风格、无 `<Compile Include>` 清单**（csproj 31 行）：新增 `.cs` 自动参与编译，不需要登记；资源靠 `Resources/` 下的 `ApplicationManifest` / `ApplicationIcon` 属性挂 |
| 构建 | `pwsh -File .\build\build.ps1`（`dotnet build -c Release` → 拷 exe/exe.config/README/LICENSE/NOTICE 到 `dist/HermesInstaller` → `Compress-Archive` 打 zip） |
| 产物 | `dist/HermesInstaller/HermesInstaller.exe`、`dist/HermesInstaller-win-x64.zip` |
| 依赖 | 无第三方 NuGet；仅 BCL + PowerShell 子进程 |

## 3. 目录结构（括号内为 行数 / 符号数 / 被依赖文件数）

行数按 `splitlines`，符号数按 `codegraph files`（含 file/namespace/import 节点）；**当前（E14 交付后）30 个文件合计 12,672 行 / 1,163 节点**。扣掉 file/namespace/import 后的真实声明：method 383、property 189、field 213、class 61、constant 45、enum 8、enum_member 44。

**M1（2026-10-24）新增的 7 个 Core 文件（共 2,060 行 / 214 符号）**——下列目录树为 M1 前的结构，新文件已并入 `Core/`：

| 文件 | 行数 | 符号 | 职责 |
|---|---|---|---|
| `Core/RetryPolicy.cs` | 169 | 25 | 九类操作超时/重试/退避参数表 + `ProcessRunOptions` |
| `Core/ResultVerifier.cs` | 657 | 58 | A1–A5 五项断言、`VerificationReport`、三态合成；另含 `ServiceEntry`/`ServiceSnapshot`/`ServiceRestoreResult`。E9-1：A1 CLI 版本断言由 `^v?\d+\.\d+` 整串锚定改为非锚定语义版本段搜索。E9-2：三态 Summary 去掉自嵌的前缀「失败：/降级完成：」，前缀统一由 `UiTextBuilder.OutcomeTitle` 提供（修复「降级完成：降级完成：」重复文案；Success Summary 去硬编码「升级完成」）。E10-②：A2 改级联探测（tools → installs venv，CollectVenvPythons 定向三层枚举）+ 解释器锁定 `_lockedPython`（操作前后同一核探体）。E10-①：新增 A5 升级欠账断言（VerifyAsync 新参数 owedMarkers）。E11：A3 判据从「本轮操作是否碰过产物」改为「产物是否晚于当前代码同步时刻（HEAD 提交时间，`_engine.GetHeadCommitTimeAsync`）」，git 时间不可用时退回本轮 mtime——修复「版本未变 + G3 跳过重建 → A3 必然误报失败」的 13:01 事故 |
| `Core/VersionFingerprint.cs` | 228 | 30 | gitHead + lockSha256 + cliVersion 三元组采集/判等/落盘 |
| `Core/HomeRegistry.cs` | 272 | 27 | 三个候选数据根枚举 + 去重 + 进程按根归属 |
| `Core/ServiceStateGuard.cs` | 343 | 21 | 网关状态快照与 `ensure → start → 降级` 复原（含双起防护） |
| `Core/RunStateStore.cs` | 379 | 40 | `state\run.json` 生命周期，供第二实例读取进度 |
| `Core/UiTextBuilder.cs` | 145 | 14 | 结论/断言行/多根摘要等文案生成（不引 WinForms） |

**既有文件符号数变化**（M1 后）：`InstallerEngine` 42→52、`ProcessRunner` 25→38、`Models` 89→97、`HermesPaths` 26→30、`MainForm` 102→103。`MainForm.cs` 行数 1,310→**1,345**（NFR-09 预算 ≤1,355）；E14 后该文件被设计器化重构拆成 `MainForm.cs`（892 行）+ `MainForm.Designer.cs`（1,285 行）。

**E7（2026-10-25）新增的 1 个 Core 文件（升级预热）**：

| 文件 | 行数 | 符号 | 职责 |
|---|---|---|---|
| `Core/DependencyPrefetcher.cs` | 942 | 46 | E7 依赖预热：按「升级子进程将使用的 ELECTRON_MIRROR」解析缓存键 sha256(base+"v"+版本)，把 Electron 运行时 zip 预下载进 `%LOCALAPPDATA%\electron\Cache`（`@electron/get` 2.x 与本机实测键 0a74c7b0…/902aaaf9… 对齐）；版本候选 = git show upstream/main:package-lock.json（失败回退 origin）→ 本机 package-lock.json → node_modules\electron\package.json；校验源 = 本机 electron 包 checksums.json（版本一致时）→ npmmirror SHASUMS256.txt，拿不到按「未校验」落位。下载 15 分钟预算，best-effort 只 Warn 不阻塞升级。**E8 追加 fork 预同步（`PreflightForkSyncAsync`）**：把 upstream/main 预先 push 到 origin（命令与 hermes `update_cmd_git.py _sync_fork_with_upstream` 逐字一致 + 同口径 merge-base 祖先护栏），显式注入 `GIT_ASKPASS=echo`/`GCM_INTERACTIVE=never`/`GIT_HTTP_LOW_SPEED_*` 防凭证等待挂死；成功后 update 的 Syncing fork 步骤直接跳过。**E10-③ 三件套**：① 修复 `ResolveCacheRoot` 盘根 bug（HermesPaths.LocalAppDataRoot=GetPathRoot → C:\electron\Cache，预热一直写到平行宇宙从未被命中；改用 SpecialFolder.LocalApplicationData 真根）；② 双键种子 `SeedAlternateBaseKey`：主键之外再种 GitHub 官方基址键，同卷 `CreateHardLink`（P/Invoke）0 冗余、失败复制回退（11:15 实测 env 流转断掉时 install.js 走 GitHub 直连，需两种键都在真根）；③ builder 工具集预热 `WarmBuilderToolsetsAsync`：依据 npm tarball 考古（app-builder-lib 26.18.0 electronGet.js）实锤 downloadBuilderToolset 的 archive cache 公式 `<cacheRoot)\<releaseName>\<filenameWithExt>`、winCodeSign 走 legacy `.7z`（极效官方 sha256 cdaec715…）、.7z 解压需 `7zip@1.0.0/7zip-win-x64.tar.gz`（sha256 be071f15…），npmmirror 实测 200 OK；双根落位（ELECTRON_BUILDER_CACHE env 目标 + `%LOCALAPPDATA%\electron-builder\Cache` 默认根）。**E12-③/④**：`DownloadAndPlaceAsync` 的 body 改分块读 + `CopyWithWatchdogAsync`（60s 无进展判僵死、总预算、15s 进度日志），返回实测速率供 planner 判降级；新增 `TryAdoptFromAlternateKey` 跨键复用（任一基址键已有且校验通过即硬链接，零重下） |

**既有文件相关变化（E8 后）**：`NetworkPreparer.cs` 79→190 行、12→18 符号（E7 新增 `ResolveElectronBase()` 公开方法，与 `BuildEnvironment` 同路解析 `EndpointGroup.Electron`；E8-4 `BuildEnvironment` 又追加 5 个 git 防挂死变量 `GIT_TERMINAL_PROMPT=0` / `GCM_INTERACTIVE=never` / `GIT_ASKPASS=echo` / `GIT_HTTP_LOW_SPEED_LIMIT=1000` / `GIT_HTTP_LOW_SPEED_TIME=30`——本机 credential.helper=manager 下 fork 推送会静默等 GUI 凭证，注入后 git 子进程禁止交互并把卡死连接 30 秒自弃）；`Mirrors.cs` 119→171 行、22→24 符号（E8-2 把 electron-0 / builder-0 两个 L0 端点补全 `releases/download/` 尾缀：`@electron/get` 与 electron-builder 对 base URL 均为零修正拼接，L0 直连缺尾缀必 404）；`InstallerEngine.cs` 580→914 行（E7 在 CLI 检查之后、停进程之前插入预热调用；E8 update 阶段改用专用放宽预算 `NoProgressTimeout=15min / TotalTimeout=45min`（D-15：原 OperationBudget 180s 无进展预算会误杀 fork 同步推送与 desktop 打包的合法静默段），退出非零但指纹 `gitHead` 已推进时补偿复跑一次 update（D-16：hermes 把未完收尾记为 owed、下次 update 自动补完，故"退出非零 ≠ 升级失败"），并新增 `ShortSha()` 小助手）。

**既有文件相关变化（E9 后）**：`ResultVerifier.cs` 524→510 行（此前行数记录为陈旧值；E9-1 A1 版本断言锚定放宽 + E9-2 三态 Summary 前缀收口，见 M1 表该行）；`UiTextBuilder.OutcomeTitle` Degraded 分支改为 `"{操作名}降级完成"`；`DependencyPrefetcher.cs` `GitStdOutAsync` 修复"引号路径与参数粘连少空格" bug（E9-0：`-C "路径"rev-parse` 必然失败 → 曾把已存在的 upstream/main 误报为"无引用"而跳过预同步；11:15 冒烟验证修复后预同步真实执行——push 以"无凭证 Repository Not Found"3 秒快速失败并继续，符合设计）。

**既有文件相关变化（E10 后，2026-10-25 12:37 构建）**：`ResultVerifier.cs` 510→627 行（E10-② 级联探测 + `_lockedPython` 锁定；E10-① A5 `AssertOwedMarkers`，VerifyAsync 增 owedMarkers 参数）；`InstallerEngine.cs` 914→950 行（`_owedMarkers` 聚合 + `IsOwedMarker` 判据：update 输出行同时含 "Update follow-up '" 与 "did not finish"；两轮 update 均捕获后传入 VerifyAsync）；`DependencyPrefetcher.cs` 703→907 行（E10-③ 三件套见 M1 表该行）；`NetworkPreparer.cs` 190→205 行（新增 `ResolveBuilderBase()` 与第 50 行 env 注入同路；**重大结论修正**：此前"安装版 builder 代码无 ELECTRON_BUILDER_BINARIES_MIRROR 引用"系安装位 node_modules 残缺导致的伪结论，26.18.0 `electronGet.js getBinariesMirrorUrl` 确实读取该 env——镜像注入一直有效，11:20 真败因是 node-deps 阶段 electron install.js 的下载超时且缓存根错误，`C:\electron\Cache` 盘根死缓存 317MB 已清除）。工具集形状更正：winCodeSign official asset 是 `.7z`（5.6MB）不是 `.zip`（29MB，旧日实测对象）。

**既有文件相关变化（E11 后，2026-10-25 13:28 构建）**：13:01 桌面端升级误报修复。`InstallerEngine.cs` 950→1045 行：重建门 `includeDesktop && !versionUnchanged && ...` 改为 `includeDesktop && desktopStale`，`desktopStale = !DesktopBuilt || mtime < HEAD 提交时间`——代码未变则产物天然「已覆盖当前代码」不重建（G3 防重复仍成立），代码更新而产物落后则必重建（用户点「桌面端升级」的真实意图）；新增 `GetHeadCommitTimeAsync`（git log -1 --format=%ct，Generic 短化 15s，带缓存）与 `IsDesktopArtifactFreshRelativeTo`（2 分钟时钟容差）。`ResultVerifier.cs` 627→657 行：A3 改异步并按同一代码时点判据，git 时间不可用时退回本轮 mtime。`DependencyPrefetcher.cs` 907→942 行：工具集预热改多源（npmmirror → env 基址 → GitHub 官方，sha256 校验与来源无关）+ 单源 3 分钟预算（13:01 实测官方源 5.6MB 走了 6.5 分钟）。

**既有文件相关变化（E12 后，2026-10-25 15:20 构建）**：14:10 那轮 CLI 升级在「依赖预热」静默卡死 40 分钟（GitHub 直连 151MB 只走了 65MB，日志 593 字节后无输出，RST 后靠人工杀进程）。四件套修复：

| # | 改动 | 位置 |
|---|---|---|
| ① | `Resolve()` 取值优先级重排：**planner 级 > 0 先用该级端点 → Settings 非空值直接采纳 → 空值才问 planner → 兜底内置默认**。旧判据是「异于内置默认才算用户手填」，而探针 AutoPick 选出的最佳镜像恰好**等于**内置默认（npmmirror），于是被判定为"没设置"并回落到 planner 的 L0＝GitHub 直连——探针结论被自己丢掉，这是本次事故的直接原因 | `NetworkPreparer.cs:138` |
| ② | **操作前网络探针**：`InstallerEngine.RefreshNetworkPlanAsync()` 在安装/升级开工前跑 `NetworkProbe`（17 端点，4 并发），结果交 `NetworkPlanner.ApplyProbeResults()` 折算各组当前级并落 `network-cooldown.json`。planner 由引擎持有（`new NetworkPreparer(_settings, logger, _planner)`），prefetch 与 `BuildEnvironment` 读同一实例。规则：组内全灭→记失败并降级；当前级可用且 ≤2s→保持；当前级不可用或 >2s **且高级端点确实更快**→直接落到该级（首版没比较延迟，实测出现 repo-0 2116ms 切到 repo-2 4278ms 的倒挂，已修）。预热下载的真实失败/速率也回灌 planner（`RecordFailure` + `ShouldDowngrade` → `Downgrade`），所以「预热发现 GitHub 慢」会让紧接着的 `hermes update` 改用镜像 | `InstallerEngine.cs:75`、`NetworkPlanner.cs:161` |
| ③ | 下载改「分块读 + **无进展看门狗** 60s + 总预算 + 15s 进度日志」。`HttpClient.Timeout` 配 `ResponseHeadersRead` 在 .NET Framework 下只覆盖到响应头，body 读 0 字节也无限等——这是卡死 40 分钟的技术根因。现在僵死连接 60s 内被判失败并换源，日志每 15s 输出 `下载中 x/y MB（n%）平均 k KB/s` | `DependencyPrefetcher.cs:582`（`DownloadAndPlaceAsync` / `CopyWithWatchdogAsync`） |
| ④ | **跨键复用**：目标缓存键没有该 zip 时，检查同版本在其它基址键（本次 base / npmmirror / GitHub 官方）下是否已有成品，sha256 通过就硬链接过去（失败退化为复制）。实测：npmmirror 键 `0a74c7b0…` 已有 151MB 成品 → 4 秒校验通过 → 硬链接进原本为空的 GitHub 键 `902aaaf9…`，零重下；整轮预热 47 秒（原 40 分钟未完成） | `DependencyPrefetcher.cs:184`（`TryAdoptFromAlternateKey`） |

配套：删掉 `Settings.PreferDirectL0` / `Settings.EnableL1` 两个**全仓零引用**的死开关（旧 settings.json 里残留同名键由 DataContract 忽略）。当前基线：23 文件 / 9,157 行 / 902 节点 / 2,653 边；`DependencyPrefetcher` 942→1,215 行、`InstallerEngine` 1,045→1,117 行、`NetworkPlanner` 598→725 行、`NetworkPreparer` 205→217 行、`Settings` 89→92 行、`Mirrors` 171→177 行、`Models` 223→230 行、`NetworkProbe` 183→185 行（splitlines 实测）。

**E14（2026-10-25，SSH 代理）新增的 4 个文件（共 1,709 行 / 146 符号，含后续 Designer 拆分）**：镜像与直连同时不可用时的最后一条出网通道。已用真实跳板机（`root@154.219.111.142`）全链路冒烟：自动装公钥 → 密钥登录 → SOCKS5 → HTTP 桥 → 出口 IP 回显 / google 204 / `curl -x` 明文 200 / `git ls-remote` / `npm view` 全部通过。

| 文件 | 行数 | 符号 | 职责 |
|---|---|---|---|
| `Core/SshProxyTunnel.cs` | 712 | 54 | 起 `ssh -N -D 127.0.0.1:<socksPort>` 隧道（Win10 自带 OpenSSH；PATH → `%WINDIR%\System32\OpenSSH\ssh.exe`）。密钥引导：`ssh-keygen -t ed25519 -N ""` 生成一次性私钥到 `%LOCALAPPDATA%\HermesInstaller\ssh\hermes_proxy_ed25519`；先用 `BatchMode=yes` 试密钥，失败且有密码则用 askpass 登录并把公钥幂等追加进 `~/.ssh/authorized_keys`（`grep -qF … || echo … >>`），再复测密钥。**askpass 用 `.cmd` 实测可行**（Win32-OpenSSH 9.5 能直接执行 batch，不需要额外 exe），脚本内容 `type <密码文件>`——用 `type` 而非 `echo`，避免密码里的 `& | < > ^ %` 被 batch 解释；密码文件用完即删。密码本身不进 ssh 命令行、不进日志。健康检查 = SOCKS5 握手（05 01 00 → 05 ??），20s 就绪窗口；`Exited` 事件自动重连最多 3 次（3s×次数退避，计数只在 `StartAsync` 归零）；端口已有可用 SOCKS 时直接复用（防上次崩溃残留导致二次绑定失败） |
| `Core/LocalSocksHttpProxy.cs` | 473 | 39 | 最小 HTTP→SOCKS5 桥。**原因**：.NET Framework 的 HttpClient/HttpWebRequest 只认 HTTP 代理（SOCKS 支持是 .NET 6+），而 in-process 探针/install.ps1 下载/Electron 预热全是 HttpClient。CONNECT（HTTPS）与绝对 URI 的 GET（明文 HTTP）两条分支；后者的头块结尾空行是**必须**的（漏掉时源站一直等，curl 实测「Empty reply from server」，已修）。SOCKS5 握手一律用域名寻址（atype=0x03 = socks5h 语义，DNS 也在对端解析）；只监听 127.0.0.1，无鉴权 |
| `Core/ProxyRuntime.cs` | 322 | 27 | 进程级单例（一次操作 = 一个生命周期）：`EnsureStartedAsync` 起隧道 + 桥 → 设 `WebRequest.DefaultWebProxy`（.NET Framework 的 HttpClientHandler 在 Proxy 为 null 时读它，一处覆盖全部 in-process HttpClient）→ `ApplyToEnvironment` 把 `HTTP_PROXY`/`HTTPS_PROXY`（大小写各一份）/`NO_PROXY`/`npm_config_proxy`/`npm_config_https_proxy`/`ELECTRON_GET_USE_PROXY=1`/`GLOBAL_AGENT_HTTP(S)_PROXY` 灌进子进程环境，并写 `HERMES_UPDATE_SYSTEM_PROXY` 标记（E17，让 update 重启的长驻后端在启动时丢弃这批一次性变量）。**E19-P0-2 起不再注入 `ALL_PROXY`/`all_proxy`**——它不在官方 `_ADDED_KEYS` 内、永远不会被丢弃，长驻 gateway 会拿着已死的 SOCKS 端口报 `Missing dependencies for SOCKS support.`（键集必须与官方清理集对齐，只能少不能多）→ `Stop()` 停桥停隧道并**恢复原默认代理**（E19-P2-6：收摊落一条 `[PROXY] 代理已收摊…`，Logger 由 `EnsureStartedAsync` 存进静态字段、`Stop` 里清空）。`TestExitIp()` 经桥取 `https://api.ipify.org` 供 UI/CLI 冒烟 |
| `Ui/ProxyForm.cs` + `Ui/ProxyForm.Designer.cs` | 147 + 265 | 16 + 23 | 独立对话框（不往 MainForm 继续堆控件）：启用开关、主机/SSH 端口/用户名/密码/SOCKS 端口、测试连接（真起隧道取出口 IP 后立即收摊）、保存（写回 Settings，密码走 DPAPI）。Designer 由后续 WinForms 设计器化重构拆出，`ProxyForm.resx` 非本功能引入 |

**既有文件相关变化（E14 后）**：`Settings.cs` 92→167 行（6 个 `[DataMember]`：`sshProxyEnabled`（默认 false）、`sshHost`、`sshPort`（22）、`sshUser`（root）、`sshSocksPort`（1080）、`sshHttpPort`（1081）、`sshPasswordProtected`；密码用 `ProtectedData.Protect(…, CurrentUser)` 存 Base64，`GetSshPassword()` 解不开返回空串不抛异常）；`HermesPaths.cs` 106→114 行（`SshDir`/`SshKeyPath`/`SshAskPassPath`/`SshPasswordFile`/`SshTunnelLog`，`EnsureAppData` 建 `ssh` 目录）；`NetworkPreparer.cs` 257→285 行（`BuildEnvironment` 末尾调 `ProxyRuntime.ApplyToEnvironment`，未启用时零副作用）；`InstallerEngine.cs` 1,199→1,235 行（新增 `EnsureSshProxyAsync`，在 `RefreshNetworkPlanAsync` **之前**调用——探针本身就该走代理，否则「探针全灭」的结论会把可用出口浪费掉；`RunInstallAsync`/`RunUpgradeAsync` 的 `finally` 各加 `ProxyRuntime.Stop()`）；`Program.cs` 201→309 行（`--ssh-proxy-test` 无 GUI 自检：打印配置/密钥/隧道/出口 IP，支持 `HERMES_SSH_PASSWORD` 临时注入密码、`HERMES_SSH_PROXY_HOLD_SECONDS` 保持隧道供并行验证 curl/git/npm）；`MainForm.cs` 1,345→**892** 行 + `MainForm.Designer.cs` **1,285** 行（代理入口 `btnProxy` + `EditProxySettings()` 已随 Wave-1 设计器化重构迁出构建代码；MainForm.cs 本身回到预算内，但「窗体总量」仍是 2,177 行，新 UI 继续放独立窗体）；`HermesInstaller.csproj` 增加 `<Reference Include="System.Security" />`（DPAPI）。

**E16（2026-10-25 晚升级事故）git 传输劣化感知 + SSH 代理自动兜底**：当晚升级两轮全倒在同一堵墙——`uv.lock` 里 2 个 `git+https` 直连依赖（psutil/misaki）必须现场 clone github.com，而 GitHub 直连分钟级波动（19:20 探针全绿 → 19:21 upstream fetch <1000B/s → 19:52 起 21s 连接超时）；E13 的 git 实测用一次「成功但 10.6s」的 ls-remote 把 GitDeps **钉死在 L0**，`ApplyGitDepsRewrite` 的 insteadOf 镜像改写因 `level>=1` 不成立而不注入（改写机制本身 E16 前就有，见 `NetworkPreparer.ApplyGitDepsRewrite`）。四件套：

| # | 改动 | 位置 |
|---|---|---|
| ① | **劣化感知**：`GitTransportResult` 新增 `Degraded`（成功且 ls-remote 耗时 > `DegradedMs`=5000 判劣化，Warn 日志「通过但劣化」）。原因：GFW 式干扰的形状是「小包通、大流量死」，HTTP 探针的 2s 阈值对「一次性小请求」永远探不出大流量传输已死 | `GitTransportProbe.cs` |
| ② | **阶梯不因劣化收窄**：`ProbeGitTransportAsync` 拆出 `ProbeRepoLadderAsync`（第一个「健康可用」端点即停；只有「成功但劣化」时记为保底继续找更快的镜像；全失败/全劣化返回保底或 null）+ `ApplyRepoChoice`（ForceLevel Repo/GitDeps + 劣化/健康分档日志）。E16 前首个成功端点直接钉级，10.6s 的劣化信号被无视 | `InstallerEngine.cs` |
| ③ | **SSH 代理自动兜底**：直连与镜像全部「失败或仅劣化」时，若已配置跳板机（`SshHost` 非空）且代理未显式启用 → `TryAutoSshProxyFallbackAsync` 用克隆 Settings（enabled=true）起一次代理（**只作用于本次操作，不改 settings**；显式启用失败过的不重试），复测一轮阶梯。起代理后 `RunLsRemoteAsync` 经 `ProxyRuntime.ApplyToEnvironment` 走桥复测——子进程（git/uv）靠 `BuildEnvironment` 的 env 合并继承代理变量 | `InstallerEngine.cs`、`GitTransportProbe.cs` |
| ④ | **跳板机预置默认值**：`Settings.DefaultSshHost/DefaultSshPort/DefaultSshUser` 常量（**密码绝不预置**——DPAPI 按机加密，写源码无效且泄密）；`Load()` 后 `NormalizeSshDefaults` 把存量 settings.json 里的 `null`/0 归一到默认值（DataContract 反序列化时 JSON null 会覆盖构造默认值，不归一预置就对老配置无效）。在「代理设置」里保存过的值仍优先 | `Settings.cs` 167→**206** 行 |

**E16-3（2026-10-25 23:40 部署）跳板机预置落地**：`Settings.DefaultSshHost` 填入用户私人跳板机 `154.219.111.142`，且 `NormalizeSshDefaults` 把 `SshHost` 的归一范围从「仅 null」扩到「null + 空串」（E15/E16 早期版本把「代理设置」里空文本框存成 `""`，只认 null 归一不了这批存量配置）。`--ssh-proxy-test` 实测：存量 settings.json（sshHost:""）加载后 `host=154.219.111.142` 生效，ssh 密钥已生成在 `%LOCALAPPDATA%\HermesInstaller\ssh\`，仅差首次密码装公钥。`Settings.cs` 206→**209** 行；E16-2+E16-3 新 exe 已部署 `D:\HermesUpdater\net48\`（覆盖 19:17 的 E16 头版）。

既有文件相关变化（E16 后）：`InstallerEngine.cs` 1,235→**1,415** 行；`GitTransportProbe.cs` 313→**404** 行；`Settings.cs` 167→**206** 行；`NetworkPreparer.cs` 285→**314** 行。构建基线不变判据：`dotnet build` 0 警告 0 错误。GitDeps 组探测不另设「真实依赖 URL」探针——psutil/misaki 与 repo-0 同为 github.com 主机，同主机重复探测无增量信号，劣化感知 + 代理兜底覆盖同一故障域。

**E16-2（2026-10-25 21:18 复跑事故）GitDeps 镜像错位修复**：E16 头版遗留真窟窿被 21:18 那轮（仍是 E15 旧 exe）实锤——阶梯实测可用的是 repo-2（gh-proxy.com，4420ms 健康），但 `ForceLevel(GitDeps, 1)` 把 GitDeps 钉到**它自己组里的 L1 = ghproxy.net**（两组镜像集合不同：GitDeps 只有 gitdeps-0 github.com + gitdeps-1 ghproxy.net，没有 gh-proxy.com），insteadOf 于是把 psutil 改写到一个正在死的镜像 →「Operation too slow」两段式死亡。三件套：

| # | 改动 | 位置 |
|---|---|---|
| ⑤ | **实测前缀改写**：`NetworkPreparer.ApplyProvenGitDepsMirror(url)` 登记阶梯获胜端点的 Url；`GetGitDepsRewriteEntries()`（`ApplyGitDepsRewrite` 重构而来）优先用它做 insteadOf 前缀，不再按级取组内第一条——「探测过谁，uv 的 git 依赖就走谁」。L0 健康时传 null 清掉 | `NetworkPreparer.cs` |
| ⑥ | **真实依赖端到端验证**：`GitTransportProbe.ProbeDependencyAsync(url, entries, ct)` 用与 `BuildEnvironment` 完全一致的 GIT_CONFIG 条目 ls-remote **psutil.git**（`InstallerEngine.GitDepsVerifyUrl` 常量，与 misaki 同为 uv.lock 的 github.com 直连依赖）——测的就是 uv 稍后要跑的整条链路（改写+代理+传输配置）。健康 → Info；仅劣化 → Warn；不可用 → 触发 ③ 的代理兜底并复测一次，仍不可用 Warn 给结论不阻塞（欠账机制兜底） | `GitTransportProbe.cs`、`InstallerEngine.cs` |
| ⑦ | ls-remote 核心抽出 `RunLsRemoteCoreAsync`（代理注入收敛到这一处：`ProxyRuntime.ApplyToEnvironment(env)`），阶梯与依赖验证共用 | `GitTransportProbe.cs` |

E16-2 后基线：**30 文件 / 13,011 行 / 1,184 节点 / 3,259 边 / DB 3.88MB**。部署提醒：新 exe 在 `dist/HermesInstaller/`，必须覆盖 `D:\HermesUpdater\net48\`（E16/E16-2 均未部署过就会被旧 exe 重演）。

**E17（2026-11-04，升级后 Nous 订阅登录失效）一次性代理环境变量标记**：事故链——09:16 `HermesInstaller` 跑 DesktopUpgrade 时检测到用户自建 `D:\tools\app\SshTunnel.exe` 的 1080 SOCKS5（`-D 127.0.0.1:1080`），复用并起 1081 HTTP 桥，把 `HTTPS_PROXY=http://127.0.0.1:1081` 等灌进 `hermes update` 子进程；`hermes update` 重启的长驻 gateway 继承整套环境；09:24 升级结束 `ProxyRuntime.Stop()` 停掉 1081 桥，gateway 仍指向死端口；09:47 用户点 Nous 订阅登录，gateway 的 httpx 走 `HTTPS_PROXY` → `httpcore.ConnectError [Errno 10061]`，桌面端报「The Nous service couldn't be reached to finish signing you in」（`desktop.log` 4 次，09:47:30–09:50:40）。修复：`ProxyRuntime.ApplyToEnvironment` 注入代理时同步写 `HERMES_UPDATE_SYSTEM_PROXY=HTTPS_PROXY,https_proxy,HTTP_PROXY,http_proxy,NO_PROXY,no_proxy`（与官方 Desktop `apps/desktop/electron/updater/system-proxy-env.ts` 同机制），Hermes 后端启动时 `hermes_cli/update_proxy_env.py:restore_user_proxy_env()`（`web_server.py:1433` 调用）按标记丢弃这批一次性变量。`ALL_PROXY` 不在官方 `_ADDED_KEYS` 内，残留指向用户常开的 SOCKS 端口，当时判为「暂不处理」——**该判断在 E19-P0-2 被推翻并修掉**（实测它就是 Lark 通道 `Missing dependencies for SOCKS support.` 的根因，正解是不注入而非塞进标记）。验证：重启桌面端后新 gateway（PID 30220）环境无任何 proxy 变量，直连 `portal.nousresearch.com` 200。`ProxyRuntime.cs` 282→**295** 行；E17 后基线 **30 文件 / 13,026 行 / 1,184 节点 / 3,259 边 / DB 3.88MB**。

**E18（2026-11-07，本机 GitHub 直连不通时 DesktopUpgrade 失败）git 依赖 insteadOf 前缀截断修复**：事故日志 `DesktopUpgrade-20261107-154510.log`——repo-0/1 失败、**repo-2（gh-proxy）4360ms 获胜**，`ApplyRepoChoice` 把**整个仓库地址** `https://gh-proxy.com/https://github.com/NousResearch/hermes-agent.git` 当 `insteadOf` 前缀登记，git 于是把 `https://github.com/` 替换成「镜像 + 仓库路径」，产出 `https://gh-proxy.com/https://github.com/NousResearch/hermes-agent.gitNousResearch/hermes-agent.git`（psutil 变成 `…hermes-agent.gitgiampaolo/psutil.git`）→ 依赖实测与 `hermes update` 的 `git fetch origin` 全部 `repository not found`，退出码 1。为什么别的机器没事：GitHub 直连可用时 repo-0（L0）获胜 → 传 null、不注入 insteadOf，坏前缀根本没机会产生。修复：新增 `Mirrors.RepoUrlToMirrorPrefix(url)`（以 `/` 结尾原样返回，否则去掉最后两段 owner/repo.git），`NetworkPreparer.ApplyProvenGitDepsMirror` 登记前统一截断，并给 `GetGitDepsRewriteEntries` 加「前缀必须以 `/` 结尾」的防御闸（宁可本轮不改写也不指向必 404 地址）。`Mirrors.cs` 177→**213** 行、`NetworkPreparer.cs` 314→**321** 行、`InstallerEngine.cs` 1,415→**1,416** 行；E18 后基线 **30 文件 / 13,070 行 / 1,185 节点 / 3,261 边 / DB 4.06MB**。

**E19（2026-11-26，本机一次完整 CLI 升级全程监控后的七项修复）**：本轮升级本身**成功**（`v0.23.2+853.gf7e2898` → `v0.23.4+585.gb579fe6`，A1/A2/A4/A5 全绿、A3 按非桌面操作跳过、E18 的截断前缀 `https://gh-proxy.com/https://github.com/` 生效、psutil 实测 1621ms 通过），但监控暴露七处问题，其中 **E18 的修复在本机形态下没有实际收益**——预热在 fork 同步之前就早退了（下条 P0-1）。

| # | 问题与根因 | 修复 |
|---|---|---|
| **P0-1** | `DependencyPrefetcher.WarmAsync` 的「无 Electron 版本 → 早退」挡在 `PreflightForkSyncAsync()` 与 `WarmBuilderToolsetsAsync()` 前面，本机（无根 `package-lock.json`）恒早退 → **fork 预同步与 builder 工具集预热 100% 不执行**；实证：update 自己 `Syncing fork` 静默 5分01秒 后 `⚠ Got updates from upstream but couldn't push to fork (no write access?)`，日志零 `[PREFETCH-FORK]` 行 | 把 fork 预同步与 notes 初始化提到判空**之前**，判空只跳过 Electron 运行时下载本身 |
| **P0-2** | `ProxyRuntime.ApplyToEnvironment` 注入 `ALL_PROXY=socks5h://127.0.0.1:1080`，而官方 `hermes_cli/update_proxy_env.py:25` 的 `_ADDED_KEYS` **只有 HTTP(S)_PROXY/NO_PROXY 六个键**——写进标记也不会被丢弃；桥一停，长驻 gateway 的 httpx 就报 `ERROR Lark: connect failed, err: Missing dependencies for SOCKS support.`（09:43:13/09:43:33） | **不再注入 `ALL_PROXY`/`all_proxy`**（注入键集与官方清理键集对齐，从 13 个降到 11 个）；子进程侧一律 http:// 方案，HTTP(S)_PROXY 已覆盖 git/npm/pip/electron |
| **P1-3** | Electron 版本三重来源全空：`git show upstream/main:package-lock.json` 与 `HEAD:package-lock.json` 都是 `fatal: path 'package-lock.json' does not exist`（**上游仓库根本来就没有**），`node_modules\electron` 未安装 → 预热空转 110s，而 update 自己照样 `Packaging the desktop app` 成功 | 补两个本机可得的来源：`apps\desktop\package.json` 的 `"electron"`（实测 `44.10.2`）与 `apps\desktop\release\win-unpacked\version`（纯文本 `44.10.2`） |
| **P1-4** | `[PREFETCH] git fetch upstream main 失败（退出码 1）` 恰好 61s = `RetryPolicy.GitFetch` 的 60s 无进展预算——`--quiet` 时 git 重定向下 **stderr 0 字节**，被看门狗误杀（实测 `--progress` 同场景 stderr 15416B / 351 行 CR，逐行喂饱 `ProcessRunner.Emit`），且失败日志只印 `FirstLine(stderr)`=`（无输出）` | `ProbeUpcomingElectronVersionAsync` 的 fetch 改 `--progress`、调用点覆盖 `TotalTimeout=10min`（**不动 RetryPolicy 冻结表**）、新增 `TimeoutSuffix`/`ErrorLine` 让日志带上超时类型、耗时和真正的 `fatal:` 行 |
| **P1-5** | `StopHermesProcessesAsync` 直接 KillTree，官方 `gateway.lifecycle_ledger` 于是记 `Previous gateway life (pid=5096) exited UNCLEANLY (no exit path ran — SIGKILL / OOM / VM death, or a process kill issued by the agent…; see #113667)` | 停杀循环前先跑一次 `hermes.cmd gateway stop`（官方 `gateway_windows.py:1907` 会撤销 start attestation=planned death、drain ≤30s、`schtasks /End`、再自兜底）；60s 总预算、仅单根=本 HERMES_HOME 时触发，失败/超时全部 Warn 后回落后原有杀进程 |
| **P2-6** | 三态结论只进 `OperationResult.Message` → UI，`AppendVerification` 的断言明细完全不落盘；`ProxyRuntime.Stop()` 零日志 | `ConcludeResult` 改实例方法并 `_logger.Warn/Success/Error` 落盘；`ProxyRuntime` 持有 Logger，收摊时 Info 一条 `[PROXY] 代理已收摊…`（未启用代理不产噪音）。`MainForm` 尾部只在 `Verification == null` 时补 UI 行，避免与刚落盘的结论重复一行（`MainForm.cs:83` 已把每条日志回显到 UI） |
| **P2-7** | update 的 `⚠ Could not refresh release history (… fetch --quiet --filter=blob:none --no-tags origin refs/tags/v*:refs/tags/v* … non-zero exit status 1)` | **不改本项目代码**（实测归因见 §9）。真因：本地 `v0.23.0` 是轻量标签 `2bd378ed…`，origin/upstream 的是附注标签对象 `df177429…`（剥壳后同为 `2bd378ed…`），不带 `--force` 的 fetch 判 `(would clobber existing tag)` 拒绝；去掉 `--filter=blob:none` 仍失败、加 E8 五变量仍失败（只是被 `--quiet` 吞了原因）⇒ 与 blob:none 和我们的 git 配置**都无关**。用户侧修复：`git fetch origin --tags --force` |

**行数/符号变化（E19 后）**：`Core/DependencyPrefetcher.cs` 1,292→**1,373**、`Core/InstallerEngine.cs` 1,416→**1,561**（新增 `TryGracefulGatewayStopAsync` / `HermesProcessPresent`）、`Core/ProxyRuntime.cs` 294→**322**、`MainForm.cs` 892→**899**。E19 后基线 **30 文件 / 13,331 行 / 1,190 节点 / 3,297 边 / DB 4.16MB**；`build.ps1` 0 警告 0 错误，`dist/HermesInstaller/HermesInstaller.exe` **292.0 KB** + zip **128.0 KB**。P1-5 与 P0-2 的**功能级验证留待下一次真机升级**（观察点：日志应出现 `[STOP] …`、`[PREFETCH-FORK] …`、三态结论行、`[PROXY] 代理已收摊…`）。

**E20（2026-11-28，主窗体三 Tab 改造）**：主窗体外层新增 `appTabs` TabControl（Dock=Fill 作根控件），三个 Tab：「Hermes Agent」（= 原界面整体套入，rootLayout 原样迁入，现有控件与 Hermes 管线零改动）/「Claude Code CLI」/「Codex CLI」。两个新 Tab 走 **npm 全局安装**通道（用户确认选型：npm 而非官方安装脚本/GitHub 二进制，复用 npmmirror 与代理基建），**不扩展 OperationKind、不走 RunOperationAsync**：

| # | 改动 | 位置 |
|---|---|---|
| ① | Designer 六处编辑：字段声明 / new 区 / Suspend 区 / 4 个配置块 / `Controls.Add` / Resume 区。**唯一删旧编辑**：`this.Controls.Add(this.rootLayout)` → `this.Controls.Add(this.appTabs)`，rootLayout 整体迁入 `hermesTab.Controls`（rootLayout 自身配置一字未动）。TabControl/TabPage 不是 ISupportInitialize，无 BeginInit | `MainForm.Designer.cs` 1,285→**1,345** 行 |
| ② | 参数化面板 UserControl（显示名/包名/命令名三参）：检测/安装/更新三按钮 + 状态标签（未安装/已装 vX→可更新 vY/已是最新，四态着色）+ 进度行 + **独立 RichTextBox 日志**（独立 Logger 实例，`<logName>Install/Update/Detect-*.log` 落盘；着色/2MB 清空/`IsHandleCreated` 守卫复制自 MainForm.AppendLog）。busy 禁三按钮；「更新」仅本地已装时可用；安装/更新前确认框；关窗 `Shutdown()` 取消+释放 Logger | `Ui/CliToolPanel.cs` **325** 行/33 符号 + `.Designer.cs` **154** 行/14 符号（新增） |
| ③ | npm 工具管理器：`DetectAsync`（`npm --version` → `<cmd> --version` → `npm view <pkg> version` 三连，npm 缺失即短路）与 `InstallOrUpdateAsync`（`cmd.exe /d /c npm install -g <pkg>[@latest]`——npm/claude/codex 都是 `%APPDATA%\npm` 下 .cmd shim，直启不可靠须 cmd 包裹）。预算用冻结表 `RetryPolicy.For(OperationClass.NpmCi)`（无进展 120s/总 900s），探测类 EndpointProbe 15s/30s。env 只注入 `npm_config_registry`/`NPM_CONFIG_REGISTRY`（Settings.NpmRegistry 非空优先，否则 Mirrors.NpmRegistry）+ SSH 代理启用时 `ProxyRuntime.EnsureStartedAsync`/`ApplyToEnvironment`（finally Stop）。**静态 `SemaphoreSlim(1,1)` 串行化全部操作**：两 Tab 并发 `npm -g` 会争写全局目录，且 ProxyRuntime 是进程级单例不允许一边用一边停 | `Core/CliToolManager.cs` **225** 行/26 符号（新增） |
| ④ | MainForm 接线：ctor 尾 `CreateCliToolPanels()`（面板 Dock=Fill 塞进 claudeTab/codexTab；settingsProvider=`() => { ApplySettingsFromUi(); return _settings; }`，改了 registry 未点「应用」也生效）；`SetBusy` 联动禁用两面板；`RunOperationAsync` 入口加 `CliToolManager.GlobalBusy` 守卫（CLI 任务进行中拒绝 Hermes 操作，防代理被半路收摊）；`OnFormClosing` 面板 busy 并入退出确认 + 逐面板 `Shutdown()` | `MainForm.cs` 892→**933** 行 |

E20 后基线 **33 文件 / 14,128 行（`find … -exec cat + \| wc -l` 口径）/ 1,270 节点 / 3,507 边 / DB 4.47MB**；`build.ps1` 0 警告 0 错误，exe **309.0 KB** + zip **134.8 KB**。已验证：#Strings/#US 双对齐确认新符号与文案入 exe；真机冒烟启动正常。**功能级验证留待真机操作**（观察点：三 Tab 布局与 Hermes 页视觉零变化、检测→安装→更新闭环、双页并发第二个显示等待提示、SSH 代理启用时 npm 走桥、安装中关窗无 node 残留进程）。

**E20-2（2026-11-29，四项迭代：标识 / 代理开关 / 并发共享代理 / gateway 重启）**：头版真机验证后的用户反馈四件套：

| # | 需求 | 实现 |
|---|---|---|
| ① | 两个 CLI 页切过去分不清谁是谁 | 面板新增标题头：工具名（YaHei UI 12F Bold，Claude 橙 `(217,119,6)` / Codex 青绿 `(15,118,110)`，ctor 加 `Color accentColor` 参数）+ 灰色信息行 `npm 包: X · 命令: Y · registry: Z`（`UpdateHeaderInfo`，tab 显示时与操作后刷新） | 
| ② | 两个 CLI 页的代理启用的设置位置 | 按钮行加「SSH 代理」`_chkProxy`：**写的就是全局 `Settings.SshProxyEnabled`**（与 Hermes 页「代理设置」对话框同一字段），Changed 即 `Save()` 并写面板日志；显示同步靠 `VisibleChanged`（tab 切换）+ `UpdateHeaderInfo` 里先摘事件再赋值防回环 |
| ③ | 三个 agent 同时更新时不要重复启停代理 | **`ProxyRuntime` 改引用计数 + 启动闸门**：`EnsureStartedAsync` 每个成功调用 `Interlocked.Increment(_refCount)`（桥已活的复用路径也 +1），配对 `Stop()` 减一——`>0` 只留痕「仍有 N 个操作在共享代理，暂不收摊」、`=0` 才真收摊、`<0`（未配对）归零静默返回；新增 `StartGate`（SemaphoreSlim）串行化起隧道防并发 Ensure 各起一条互相顶掉。同时放开并发：删掉 `CliToolManager` 的静态信号量与 `GlobalBusy`、删掉 MainForm `RunOperationAsync` 的 CLI 守卫与 `SetBusy` 的面板禁用——Hermes 更新与两个 CLI 更新可三人同时跑，共享一条隧道 |
| ④ | 任一 CLI 更新完成后跑 `hermes gateway restart` | `CliToolManager.RestartHermesGatewayAsync`：`HermesPaths.CliLauncherPresent` 才执行；`cmd /d /c hermes gateway restart`，**env 传 null**（继承本进程干净环境，刻意不走代理——gateway 是长驻进程，重启让它丢掉历史操作残留的代理变量回到默认网络）；Generic 类覆盖 NoProgress 60s / 总 180s；失败/超时只 Warn 不影响更新结论。面板在 `RunInstallAsync` 成功分支调用（先 restart 后 detect） |

E20-2 后基线 **33 文件 / 14,277 行 / 1,277 节点 / 3,536 边 / DB 4.47MB**；exe **311.5 KB** + zip **135.7 KB**，0 警告 0 错误。已真机截图验证 ①②（两页彩色标题 + 信息行 + 代理开关回显设置）；③④ 留待真机并发更新观察（日志观察点：第二个操作应出现 `[PROXY] 仍有 1 个操作在共享代理，暂不收摊`、最后收摊者写 `[PROXY] 代理已收摊`；CLI 更新成功后应出现 `重启 Hermes gateway` 段且 gateway 进程环境无 proxy 变量）。


```
HermesInstaller.sln
build/build.ps1                    ← 构建 + 打包脚本（35 行）
src/HermesInstaller/
  Program.cs            (199 行,  12 符号,  无上游)     ← 入口；TLS1.2(+1.3 尽力)、单实例 mutex、全局异常、--fix-hosts/--restore-hosts/--selftest（DPI 由 app.manifest 声明 PerMonitorV2 + longPathAware，非代码设置）
  MainForm.cs           (1310 行, 102 符号, 被 Program)  ← 主窗体：UI 构建 + 事件 + 流程编排（52,606 B；50 field + 39 method，全项目最重）
  HermesInstaller.csproj
  Resources/app.manifest, Resources/icon.ico
  Core/                            ← 业务内核，与 UI 解耦，改逻辑优先动这里（命名空间 HermesInstaller.Core，89 成员）
    InstallerEngine.cs  (580 行, 42 符号, 被 2 文件)     ← 安装/升级/卸载引擎。**只有「安装/修复」跑官方 install.ps1 按阶段推进；升级跑 `hermes.cmd update --yes`，卸载跑 `hermes.cmd uninstall --yes`**
    EnvironmentProbe.cs (475 行, 41 符号, 被 2 文件)     ← 环境探针（24 处 ProbeItem 构造：Win/x64/PS/磁盘/内存/长路径/.NET/既有安装/桌面端/进程/管理员/代理/杀软/时间）
    ProcessRunner.cs    (249 行, 25 符号, 被 1 文件)     ← 子进程封装（超时/取消/流式输出/`Quote`/`QuoteArg`/`KillTree`）
    HostsFixer.cs       (217 行, 20 符号, 被 2 文件)     ← hosts 备份/写入/还原（提权）；对外只有 `ApplyAsync`，同步 `Apply` 是私有的
    Models.cs           (183 行, 89 符号, 被 5 文件)     ← 全部 DTO + 3 个枚举（property 50 个，纯数据层，无逻辑）
    NetworkProbe.cs     (183 行, 18 符号, 被 2 文件)     ← 各镜像可用性与延迟探测 + `GetLatestReleaseAsync`
    Logger.cs           (164 行, 34 符号, 被 8 文件)     ← 日志：内存事件 + 落盘 + 外部日志附录（耦合中心，8 个文件依赖它）
    Mirrors.cs          (119 行, 22 符号, 被 6 文件)     ← 官方端点 + 镜像候选默认值 + `Pick*` 选择器
    HermesPaths.cs      ( 90 行, 26 符号, 被 6 文件)     ← Hermes 安装路径推导（`HERMES_HOME` 可覆盖）
    Settings.cs         ( 89 行, 22 符号, 被 4 文件)     ← 配置持久化（DataContract JSON → `%LOCALAPPDATA%\HermesInstaller\settings.json`，先写 .tmp 再替换）
    NetworkPreparer.cs  ( 79 行, 12 符号, 被 1 文件)     ← 镜像注入成环境变量，喂给子进程
    Redactor.cs         ( 60 行,  8 符号, 被 1 文件)     ← 日志脱敏，只被 Logger 调用（唯一收口点）
```

## 4. 分层与调用链

三层，**依赖单向向下**，Core 不反向依赖 UI（`codegraph` 非 `contains` 边实测：没有任何 Core → `HermesInstaller.MainForm` 的边）：

```mermaid
flowchart TD
    P[Program.cs] --> M[MainForm.cs]
    P --> IE[InstallerEngine]
    P --> EP[EnvironmentProbe]
    P --> NProbe[NetworkProbe]
    P --> HF[HostsFixer]
    P --> ST[Settings]
    P --> MI[Mirrors]
    P --> LG[Logger]

    M --> IE
    M --> EP
    M --> NProbe
    M --> HF
    M --> ST
    M --> MI
    M --> HP[HermesPaths]
    M --> LG
    M --> MD[Models]

    IE --> NP[NetworkPreparer]
    IE --> PR[ProcessRunner]
    IE --> ST
    IE --> MI
    IE --> HP
    IE --> LG
    IE --> MD

    NP --> ST
    NP --> MI
    NP --> HP
    NP --> LG

    EP --> HP
    EP --> MD
    EP --> LG

    NProbe --> MI
    NProbe --> MD
    NProbe --> LG

    HF --> HP
    HF --> LG

    PR --> LG
    ST --> MI
    ST --> HP
    LG --> RD[Redactor]
```

依赖被点数（`codegraph` 实测，与上面连线一致）：`Logger` 8、`HermesPaths` 6、`Mirrors` 6、`Models` 5、`Settings` 4、`InstallerEngine`/`EnvironmentProbe`/`HostsFixer`/`NetworkProbe` 各 2、`ProcessRunner`/`NetworkPreparer`/`Redactor` 各 1、`Program` 0（入口，无人调用）。
`Logger` + `HermesPaths` + `Mirrors` 是改动波及面最大的三个「叶子基建」，改它们等于改全项目。

**E14 新增的代理链路（不改上面三条依赖边，属于可选旁路）**：
`InstallerEngine.EnsureSshProxyAsync` / `NetworkPreparer.BuildEnvironment` / `Program --ssh-proxy-test` / `Ui.ProxyForm` → `ProxyRuntime`（静态门面）→ `SshProxyTunnel`（起 ssh.exe，引 `Logger`/`HermesPaths`/`Settings`/`ProcessRunner`）+ `LocalSocksHttpProxy`（HTTP→SOCKS5 桥，引 `Logger`）。`ProxyRuntime` 是唯一对外入口，别的类不要直接 new 隧道。

关键路径（`codegraph callers/callees` 实测）：

- **一次操作的完整链路**
  `MainForm.RunOperationAsync(kind)` → `ConfirmOperation(kind)`（按 kind 给不同确认语，顺手用 `EnvironmentProbe.FindHermesProcesses()` 判断是否在跑）→ `ApplySettingsFromUi()` → `_settings.Save()` → `_logger.Start()` → `new InstallerEngine(settings, logger)` → `RunInstallAsync / RunUpgradeAsync / RunUninstallAsync`。
- **switch 分发的唯一位置**是 `RunOperationAsync`（`MainForm.cs:852`）：`CliRepair` 与 `CliInstall` 共用 `RunInstallAsync(false, kind, …)`，`DesktopRepair` 与 `DesktopInstall` 共用 `RunInstallAsync(true, …)`，`DesktopLaunch` 走 `engine.LaunchDesktop()`——**没有 `RunRepairAsync`，修复 = 重跑安装**。
- **安装真干活的那两层**
  `RunInstallAsync` → `DownloadInstallerScriptAsync()`（把 `Mirrors.OfficialInstaller` 下到 `HermesPaths.CachedInstallerScript`）→ `GetManifestAsync(-Manifest)` 拿阶段清单 → 逐阶段 `RunStageAsync(stage, …)` → `NetworkPreparer.BuildEnvironment()`（拼镜像环境变量）→ `ProcessRunner.RunPowerShellAsync()`（`install.ps1 -Stage … -NonInteractive -Json -Channel …`）→ `ExtractLastJsonLine(stdout, "\"ok\"")` → `StageResult{Ok, Skipped, Reason}`（私有嵌套类，`InstallerEngine.cs:573`）；取不到 JSON 就退回用 exit code 判成败。
- **升级/卸载不走 install.ps1**
  升级：`StopHermesProcessesAsync()` → `& hermes.cmd update --yes [--backup]`；卸载：`StopHermesProcessesAsync()` → `& hermes.cmd uninstall --yes`；查版本：`& hermes.cmd --version`。所以「官方 install.ps1 的阶段清单」只约束安装/修复路径。
- **失败兜底**
  `RunOperationAsync` 拿到 `result.Success == false` 且 `LooksLikeNetworkFailure(result.Message)` 为真 → `OfferHostsFixAsync(message)` → 用户点「是」→ `FixHostsAsync()` → `HostsFixer.ApplyAsync()`（内部先 `TryBackup()` 备份，失败就放弃写）；两处闸门都过了才会碰系统文件。
- **脱敏收口**
  所有日志最终走 `Logger.Write(level, msg)` → `Redactor.Redact(msg)`（7 条正则：key/value 对 + `sk-`/`ghp_`/`github_pat_`/`xox?`/`AKIA|ASIA` 形态 + `Bearer`）；`Redactor` 只有 `Logger` 这一个调用方。

**零测试**：全仓无测试工程、无 CI（`git ls-files` 只有 25 项，无 `*Test*`），`InstallerEngine`/`MainForm` 三跳内没有测试文件——改动只能靠 `build.ps1` + 真机冒烟验证。

## 5. 关键类型

### 5.1 枚举（3 个在 `Models.cs`，`LogLevel` 在 `Logger.cs`）

| 枚举 | 成员 | 用途 |
|---|---|---|
| `OperationKind` | `CliInstall` `CliRepair` `CliUpgrade` `CliUninstall` `DesktopInstall` `DesktopRepair` `DesktopUpgrade` `DesktopLaunch` | 8 种操作；`switch` 分发的唯一位置是 `MainForm.RunOperationAsync`（`MainForm.cs:852`） |
| `ProbeStatus` | `Ok` `Warn` `Fail` `Info` | 环境探针每项状态，决定 UI 颜色与汇总（`ProbeItem.StatusText` 翻译成中文） |
| `NetworkKind` | `Http` `GitRefs` | 探测方式：HTTP 请求 vs `git ls-remote` |
| `LogLevel` | `Info` `Warn` `Error` `Success` `Stage` | 日志级别（`Stage` 用于阶段标题）；`Logger` 有同名便捷方法 `Info/Warn/Error/Success/Stage` 直接转到 `Write` |

### 5.2 DTO（10 个 `public sealed class` 全在 `Models.cs`，一行 `[DataMember]` 属性即契约名）

| DTO | 实际成员（实测，别照记忆写） | 用途 |
|---|---|---|
| `ProbeItem` | `Category` `Name` `Expected` `Actual` `Status` `Advice` + 只读 `StatusText` | 单条环境探针结果——**没有 `Message` 字段**，是 `Actual` + `Advice` |
| `ProbeReport` | `Items`（`List<ProbeItem>`）+ `GeneratedAt` + `HasFailure` / `HasWarning` | 环境探针汇总，UI 表格数据源——**没有 Ok/Warn/Fail 计数字段**，计数在 `MainForm.UpdateSummary()` 里现算 |
| `NetworkEndpoint` | `Id` `Name` `Category` `Url` `Kind` `Critical` | 待探测端点定义（第三个构造参数组：`Critical` 决定是否必备） |
| `NetworkResult` | `Endpoint` `Ok` `LatencyMs` `HttpStatus`(`int?`) `Detail` + 只读 `StatusText` | 探测结果——错误文本在 `Detail`，**没有 `Error`** |
| `OperationRequest` | `Kind` `Channel` `SkipBrowser` `SkipComputerUse` `BackupBeforeUpdate` | 一次操作的入参（`Channel` 默认 `stable`） |
| `OperationResult` | `Success` `Message` `LogPath` + 静态工厂 `Ok(...)` / `Error(...)` | 操作结果——**不是 `Ok/Skipped/Reason`**（那是私有的 `StageResult`） |
| `ProgressInfo` | `Index` `Total` `StageName` `Message` `IsError` `IsStageChange` | 进度条 + 状态文本 |
| `InstallStamp` | `SchemaVersion` `Commit` `Branch` `BaseVersion` `DisplayVersion` `Source` `UpdateMechanism` | 读 `install-stamp.json` 里的既有安装信息 |
| `ManifestStage` | `Name` `Title` `Category` `NeedsUserInput` | `install.ps1 -Manifest` 返回的阶段定义（`Name` 喂给 `-Stage`，`Title` 上 UI） |
| `InstallManifest` | `ProtocolVersion` `Stages` | 安装清单，`Stages.Count` 决定进度总步数 |

### 5.3 常量与路径

- `Mirrors`：官方端点 `OfficialInstaller`（`hermes-agent.nousresearch.com/install.ps1`）/ `OfficialDownload` / `Github` / `GithubApi` / `RawGithub`；镜像 `ElectronMirror` / `BuilderMirror` / `NpmRegistry`（npmmirror）、`PipIndex`（清华源）；`RepoCandidates` = ghproxy.net → gh-proxy.com → 直连（`repo-0` 标 `Critical`）。`BuildEndpoints()` 拼成 11 条待探测端点；`PickRepoMirror` 取延迟最低，其余 `Pick*` 取首个可用并有默认值兜底。
- `HermesPaths`：`HermesHome`（`HERMES_HOME` 优先，否则 `%LOCALAPPDATA%\hermes`）→ `InstallDir`=`hermes-agent`、`BinDir`=`bin`、`HermesCmd`=`bin\hermes.cmd`、`LogsDir`=`logs`、`InstallLog`、`BootstrapLog`、`InstallStamp`=`install-stamp.json`、`ConfigFile`=`config.yaml`、`DesktopExe`（`apps\desktop\release\win-unpacked\Hermes.exe`）、`DesktopReleaseDir`；**本工具自己的数据**走另一个根 `AppDataDir`=`%LOCALAPPDATA%\HermesInstaller`（`CacheDir`/`CachedInstallerScript`=`cache\install.ps1`/`SettingsPath`/`LogDirectory`/`StateDir`；E14 再挂 `SshDir`=`ssh` → `SshKeyPath`/`SshAskPassPath`/`SshPasswordFile`）；再加三个判断 `InstallLooksPresent` / `CliLauncherPresent` / `DesktopBuilt`。
- `Logger`：日志目录 `%LOCALAPPDATA%\HermesInstaller\logs`（**不是 AppDataDir 根**），文件名 `<操作名>-<yyyyMMdd-HHmmss>.log`，UTF-8 无 BOM、`AutoFlush=true`，暴露 `Logged` 事件给 UI 实时刷；`AppendExternalLog(title, path, maxLines=200)` 追加官方日志尾部（同样过脱敏）。
- `HostsFixer`：备份到 `%LOCALAPPDATA%\HermesInstaller\hosts-backups\hosts.bak-<yyyyMMdd-HHmmss>`（`TryBackup(out path)` 失败即放弃写；`RestoreLatestBackup` 取最新一份还原）；`ApplyAsync` 删掉 hosts 里已有的 `github.com` / `raw.githubusercontent.com` 映射后**写入 3 条硬编码 IP**（`185.199.108.133`、`185.199.111.133` → raw.githubusercontent.com，`20.205.243.166` → github.com），再 `ipconfig /flushdns` + `/registerdns`。这些 IP 会过期——「修了 hosts 还是不通」先怀疑这里。`IsHostsBlocked` 以「有 `0.0.0.0` + `raw.githubusercontent.com`」判被污染。
- 提权方式：app.manifest 是 `asInvoker`（平时不以管理员跑）+ `PerMonitorV2` DPI + `longPathAware`；`MainForm.FixHostsAsync` 检测到非管理员时，用 `Application.ExecutablePath --fix-hosts` + `Verb=runas` 自提权重启一个自身进程，再由 `Program.RunHostsAction(true)` 落地（`--restore-hosts` 走同一个方法，参数 false）。
- `Settings` 的 18 个字段：`channel`（默认 `stable`）、`skipBrowser`、`skipComputerUse`、`autoDetectMirrors`（默认 `true`）、`repoMirror`、`electronMirror`、`builderMirror`、`npmRegistry`、`pipIndex`、`allowHostsFix`（默认 `false`）、`backupBeforeUpdate`（默认 `false`）、`lastOperation`，以及 E14 的 6 个 SSH 代理字段 `sshProxyEnabled`（默认 `false`）、`sshHost`、`sshPort`、`sshUser`、`sshSocksPort`、`sshHttpPort` + `sshPasswordProtected`（DPAPI Base64）。`Load()` 任何异常都静默返回默认值，`Save()` 任何异常都静默吞掉——**配置丢了不会报错**，排查只能看 `%LOCALAPPDATA%\HermesInstaller\settings.json` 是否存在。
- `NetworkPreparer.BuildEnvironment()` 注入 18 个环境变量：`HERMES_REPO_URL`、`ELECTRON_MIRROR`、`ELECTRON_BUILDER_BINARIES_MIRROR`、`ELECTRON_BUILDER_CACHE`、`npm_config_registry`+`NPM_CONFIG_REGISTRY`、`PIP_INDEX_URL`+`PIP_TRUSTED_HOST`、`UV_DEFAULT_INDEX`+`UV_INDEX_URL`、`GIT_TERMINAL_PROMPT=0`、`GCM_INTERACTIVE=never`、`GIT_ASKPASS=echo`、`GIT_HTTP_LOW_SPEED_LIMIT=1000`、`GIT_HTTP_LOW_SPEED_TIME=30`、`PYTHONUTF8`+`PYTHONIOENCODING`。加变量时两边大小写都要给（npm 就是这么成对的）。后 5 个 git 变量是 E8 防挂死组（见 §3「既有文件相关变化」）：fork 推送无凭证时快速失败而非静默等待 GUI / 180s 预算击杀。**E14 追加**：SSH 代理启用时再注入 11 个代理变量（`HTTP_PROXY`/`HTTPS_PROXY` 大小写各一份、`NO_PROXY`+`no_proxy`、`npm_config_proxy`/`npm_config_https_proxy`、`ELECTRON_GET_USE_PROXY`、`GLOBAL_AGENT_HTTP(S)_PROXY`），未启用时一个都不加。**E19-P0-2 删掉了 `ALL_PROXY`/`all_proxy`**（原本 13 个）——官方 `hermes_cli/update_proxy_env.py:25` 的 `_ADDED_KEYS` 里没有它，写进标记也不会被丢弃，长驻 gateway 会带着已死的桥地址一直报 `Missing dependencies for SOCKS support.`。

## 6. 改动风险（`codegraph impact` 实测，2026-10-24）

改这些符号前先算清波及面：

| 符号 | affected symbols | 说明 |
|---|---|---|
| `Logger.Write` | 19 | 日志总入口。改签名波及 Logger 自己的 7 个同文件方法（`Info/Warn/Error/Success/Stage/Start/AppendExternalLog`）+ InstallerEngine 全部阶段方法 + `MainForm.RunOperationAsync` + `NetworkPreparer.BuildEnvironment` + `Program.RunHostsAction` |
| `Redactor.Redact` | 12 | 脱敏唯一收口，改正则影响全部日志出口 |
| `NetworkPreparer.BuildEnvironment` | 10 | 镜像环境变量，改错会导致子进程拉不到包 |
| `Settings.Save` | 7 | 配置落盘（`BuildRightPanel`/`BuildUi`/`RunOperationAsync`/`OfferHostsFixAsync`/`OnFormClosing` 都会触发） |
| `EnvironmentProbe.RunAsync` | 7 | 探针入口，影响 UI 首屏 |
| `HostsFixer.ApplyAsync` | 6 | 唯一会改系统文件的方法，波及面小但风险最高（名字别再写成 `Apply`，那是私有实现） |
| `NetworkPlanner.ApplyProbeResults` | （E12 新增） | 探针结论折算各组当前级，**决定本轮所有镜像路径**（ELECTRON_MIRROR / HERMES_REPO_URL / npm / pip）；判错会让 `hermes update` 走错源。改判定规则后必须跑一次探针实测 |

调用扇入最高的符号（`calls` 边计数）——**这些名字和签名等于全项目的公共词汇，改动成本远大于看起来的样子**：
`MainForm.MakeButton` 19、`MainForm.AppendLog` 15、`Logger.Write` 14、`Logger.Start` 12、`MainForm.AddColumn` 12、`InstallerEngine.Report` 9。
扇出最大的编排者：`MainForm.BuildRightPanel` 43、`InstallerEngine.RunUpgradeAsync` 22、`MainForm.RunOperationAsync` 20、`MainForm.BuildLeftPanel` 18、`InstallerEngine.RunInstallAsync` 15。

## 7. 关键约束（改代码前必读）

1. **语法风格保守**：csproj 虽是 `LangVersion=latest`，但 net48 缺少 record/init、`Index`/`Range`、可空引用类型所需运行时类型（`IsExternalInit` 等），且现有代码全是 `string.Format` + 拼接的老写法（插值/`?.`/`nameof` 实测各 0 处）。**照抄现有风格**，别引入插值字符串或新语法糖。
2. **单文件发布**：目标是「解压双击即用」，不要引入需要额外安装的运行时或 NuGet 依赖。
3. **默认不动系统文件**：`HostsFixer` 只在「操作因网络失败 + 用户明确点确认」时触发（`RunOperationAsync` 里 `LooksLikeNetworkFailure` 是第一道闸，`OfferHostsFixAsync` 的对话框是第二道）；`ApplyAsync` 内先 `TryBackup()` 再写，备份失败直接放弃，任何改动必须可还原。
4. **日志脱敏不可绕过**：所有写日志路径必须走 `Logger.Write`，由它调 `Redactor`；别绕开 Logger 直接写文件。
5. **UI 与 Core 分离**：业务逻辑放 `Core/`，`MainForm.cs`（892 行）+ `MainForm.Designer.cs`（1,285 行，设计器化重构后拆出）只做编排与展示；**新 UI 一律建独立窗体**（参考 `Ui/ProxyForm.cs` + `ProxyForm.Designer.cs`），SDK 风格 csproj 不用登记。
6. **进程占用**：升级/卸载前必须停掉 `HERMES_HOME` 下的进程（`InstallerEngine.StopHermesProcessesAsync`，按 `Hermes/hermes/python/pythonw` + 路径前缀匹配），否则文件占用失败。
7. **改完必须过 `build.ps1` 编译**，再真机冒烟。
8. **SSH 代理只做「最后一条通道」**：默认关闭（`sshProxyEnabled=false`），启用后 `InstallerEngine` 在每次安装/升级开头起隧道、`finally` 里 `Stop()`。密码只在首次装公钥时用一次（askpass `.cmd` + 密码文件，用完即删），之后走 `%LOCALAPPDATA%\HermesInstaller\ssh\hermes_proxy_ed25519` 密钥登录。别把密码写进命令行、别把它打进日志（`Redactor` 不认 SSH 密码形态）。`StrictHostKeyChecking=accept-new` 是**刻意**的（无人值守不能停在 yes/no 提示），代价是首次连接不防中间人。

## 8. 构建与验证

```powershell
pwsh -File .\build\build.ps1                     # Release 构建 + 打包（35 行脚本，dotnet build → dist/ + zip）
pwsh -File .\build\build.ps1 -Configuration Debug # 换配置
```

**实测基线（2026-11-29 E20-2 交付后，SDK 10.0.402 / pwsh 可用）**：`dotnet build` **0 警告 0 错误**（~7.6s），产物 `dist/HermesInstaller/HermesInstaller.exe`（**311.5 KB**）+ `dist/HermesInstaller-win-x64.zip`（**135.7 KB**）。历史基线：E20 309.0 KB / 134.8 KB、E19 292.0 KB / 128.0 KB、E17 288.5 KB / 128.5 KB、E14 280.5 KB / 123.7 KB、E14 前 158.5 KB / 76.4 KB。这两个数字就是「改完没破坏构建」的对照基线；出现警告先当成新引入的问题查。

**改完的静态自检手段（不需要真机升级）**：net48 的字符串字面量在 `#US` 堆是 **UTF-16**，验证新文案是否进了 exe 要**两种字节对齐都试**（`Encoding.Unicode.GetString(bytes)` 与 `GetString(bytes, 1, len - 1)`）；方法名在 UTF-8 `#Strings` 堆直接 `ASCII.Contains` 即可。E19 用这条确证了 `TryGracefulGatewayStopAsync`/`HermesProcessPresent`/`TimeoutSuffix`/`ErrorLine` 已编入，且 `ALL_PROXY`/`all_proxy` **全文件不存在**（注入已彻底移除）。

产物验证：exe 能启动、环境探针跑完不崩。

本项目**无单元测试框架**（WinForms 强依赖系统环境），验证以**真机冒烟**为准：
启动 → 环境探针跑完 → 镜像探测有结果 → 选一个「新装/升级」走通 → 看日志无异常。
另一个免 GUI 的探路手段：`HermesInstaller.exe --selftest`（`Program.RunSelfTest`，把探针/镜像/清单结果写到 `%TEMP%\hermes-installer-selftest.txt` 并尝试挂控制台输出），只读、不安装。
SSH 代理单独验证：`HermesInstaller.exe --ssh-proxy-test`（读 settings.json，起隧道 + 桥，打印出口 IP，结果写 `%TEMP%\hermes-ssh-proxy-test.txt`）。密码可用 `HERMES_SSH_PASSWORD` 临时注入（免写盘）；`HERMES_SSH_PROXY_HOLD_SECONDS=90` 可让隧道保持存活，便于并行跑 `curl -x http://127.0.0.1:1081`、`git ls-remote`、`npm view`。

## 9. 常见坑

- `dotnet build` 直构 net48 需要 .NET Framework 参考程序集；`build.ps1` 已处理，别绕过它手工构。
- SDK 与 targeting pack 不匹配会报 `MSB3644`——用 `build.ps1` 走 SDK 的 reference assemblies 路径。
- 杀软误报 `uv.exe`（Hermes 自带），与本项目代码无关，但用户会来问——`README.md:119` 的 FAQ 已有条目，别改。
- `RunStageAsync` 靠「stdout 最后一行含 `"ok"` 的 JSON」判定阶段结果；官方 install.ps1 若改输出格式，会**静默降级**成只看 exit code（不报错、也不提示），阶段失败原因会变成「退出码 N」。
- `Settings.Load/Save` 全 catch 静默——用户报「配置没保存」时不要怀疑序列化代码，先看 `%LOCALAPPDATA%\HermesInstaller\settings.json` 权限与是否存在（保存是先写 `.tmp` 再删旧改名）。
- 升级路径走 `hermes.cmd update --yes`，**不读 install.ps1 的阶段清单**；想改升级行为得改官方 CLI 或这里的命令行拼接，改 `RunStageAsync` 没用。
- `HostsFixer` 里 3 条 IP 是硬编码常量，GitHub 换 IP 就失效；`IsHostsBlocked` 只认 `0.0.0.0` 形态的污染，认不出别的劫持方式。
- **E12 起镜像不是恒定的**：`RefreshNetworkPlanAsync` 每次安装/升级都会重新探针，结论写入 `state\network-cooldown.json`（300s 冷却），并直接改变 `ELECTRON_MIRROR` / `HERMES_REPO_URL` / npm / pip。排查「为什么走了/没走镜像」先看这条文件与日志里的 `[NET] 探测结论:` 行；想强制回到官方直连，删掉该 json 即可。
- 探针探的是**基址 URL**：`electron-0` / `builder-0` 指向 `github.com/.../releases/download/`，该路径对 GET 恒为 404 → 这两组几乎必然被判 L1（镜像），这是预期行为，别当成探测 bug；`repo-0` 探的是真实仓库地址（200），所以仓库仍会优先官方。
- `network-cooldown.json` 的 Level 会在 300s 冷却后由 `Recover` 回收（目前只由 `CanRecover`/`Recover` 接口提供，暂无自动回级调用点）——长期卡在 L1 先看这个文件的时间戳。
- **E14 代理相关**：① `ssh.exe` 是 Windows 可选功能「OpenSSH 客户端」，缺了只会 Warn 并回退直连（`--ssh-proxy-test` 第一行就能看出来）；② 端口已有可用 SOCKS5 时 `StartAsync` 会直接复用而不是再绑一次，排查「为什么日志里没有密钥流程」先看这句；③ 密钥装在 `%LOCALAPPDATA%\HermesInstaller\ssh\`，删掉即回到密码登录（下次启用会重新生成并装公钥）；④ `WebRequest.DefaultWebProxy` 是**进程级全局**，`ProxyRuntime.Stop()` 必须在操作结束时调用（`InstallerEngine` 的两个 `finally` 已兜住），否则 UI 后续请求也会绕道代理；⑤ 代理桥只监听 127.0.0.1、无鉴权，别把 `SshHttpPort` 改到对外地址；⑥ **E19 起不要再往子进程注入 `ALL_PROXY`/`socks5h://`**——官方清理键集（`update_proxy_env.py:25 _ADDED_KEYS`）不认它，升级结束后长驻 gateway 会拿着已死的桥地址持续报 `Missing dependencies for SOCKS support.`（Lark/飞书通道首当其冲）。
- **给 git 加 `--quiet` = 自断看门狗**（E19-P1-4 实测）：`git fetch --quiet` 在输出被重定向（非 tty）时**一个字节都不写**，`ProcessRunner` 的无进展看门狗只能等满预算再杀，失败日志还只剩「（无输出）」。要静默就用 `--progress`——它显式恢复 stderr 进度（本机实测 351 行 CR 进度），且非静默时 git 的进度本来就是 stderr 的 CR 单行、.NET `ReadLine` 收得到。任何「静默长任务」在这个 harness 里都必须自己发心跳。
- **`refs/tags/v*` fetch 失败是 Hermes 侧的，不是我们的**（E19-P2-7 实测归因）：update 报 `Could not refresh release history (… fetch --quiet --filter=blob:none --no-tags origin refs/tags/v*:refs/tags/v* …)` 时，真因通常是**本地存在同名轻量标签**而远端是附注标签对象（本机 `v0.23.0` 本地 `2bd378ed…` vs origin `df177429…`，剥壳 `^{}` 后内容一致），git 无 `--force` 判 `(would clobber existing tag)` 拒绝。与 `--filter=blob:none`（去掉照样失败）和 E8 注入的 `GIT_TERMINAL_PROMPT`/`GCM_INTERACTIVE`/`GIT_ASKPASS`（加上照样失败，只是被 `--quiet` 吞了原因）**都无关**。用户侧修复：`git fetch origin --tags --force`。本工具自己的 git 调用不碰 `refs/tags/v*`，不需要改代码。
- **`StopHermesProcessesAsync` 现在先礼后兵**（E19-P1-5）：单根且 `HermesPaths.CliLauncherPresent` 时先跑 `hermes.cmd gateway stop`（60s 总预算），让官方自己撤销 start attestation——否则它的 `gateway.lifecycle_ledger` 每次升级都会记一条 `Previous gateway life (pid=N) exited UNCLEANLY … a process kill issued by the agent or one of its descendants`。这条 Warn 是**我们的 KillTree 足迹**，不是网关自己有病。多数据根场景仍直接杀进程（`gateway stop` 只停当前 profile 的任务）。

## 10. 代码导航：用 codegraph，别全文搜

索引在 `.codegraph/`（SQLite WAL，当前 4.47MB；自带 `.gitignore` 只保留自身，DB 不入库，但 `git status` 仍会显示 `?? .codegraph/`）。

```bash
codegraph status                # 索引是否最新 + 节点构成（先跑这个）
codegraph sync                  # 改完代码增量同步
codegraph files                 # 每文件 symbol 数（本文 §3 的口径来源）
codegraph query "Installer"     # 按名字找符号
codegraph node <符号|文件路径>   # 源码 + 调用/被调链路（无需 read_file）
codegraph callers <符号>         # 谁调我
codegraph callees <符号>         # 我调谁
codegraph impact <符号>          # 改动影响面（改前必看）
codegraph explore "<自然语言问题>" # 一次性拉相关上下文 + 调用路径
```

索引机制备忘（照此判读，别乱「修索引」）：

- 当前 `33 files / 1,277 nodes / 3,536 edges`，`index_state=complete`（E20-2 后 `codegraph sync` 复核：`Index is up to date`）。
- 节点构成：method 422、field 255、property 194、import 171、class 66、constant 51、enum_member 44、file 33、namespace 33、enum 8。**`import`/`namespace`/`file` 三类共 237 个是结构性噪声**，估工作量时用 1,040 这个「真实声明数」。
- `unresolved_refs` 恒为大量 `status='failed'`——这是 BCL/WinForms 外部符号的常态，不是索引坏了；真正的坏信号是 `project_metadata.index_state <> 'complete'`。
- 短名符号（`Run`、`Start`、`Write`、`ToString`、属性 getter）的边可能是伪造的跨层链接：拿它当分层结论前，先 `grep` 目标命名空间是否真被 import。
- 仓库根的 `IDEA.md` 是本地草稿（已列入 `.gitignore` 的「Local scratch」段），**不提交、不参与索引**；`git status` 应保持干净。

<!-- BEGIN hermes-workflow-kit（由 workflow-kit-deploy 维护，勿手改本段） -->
## 11. Hermes 开发工作流（按需启用）

本项目配套了结构化交付工作流（七阶段：澄清→PRD→HLD/DD→拆卡派发→跟踪→验证→归档），资产在 `.hermes/`：

- **制度层**：`.hermes/Hermes制度层.md`（人格内核、七阶段流程、准入准出、派发规则、协商触发、编码委派规范）
- **模板库**：`.hermes/Hermes模板库/`（00 索引 / 01 PRD / 02 HLD / 03 DD / 04 任务卡 / 05 会议纪要 / 06 进度报告 / 07 交付验证报告 / 08 看板卡片 / 09 移交 / 10 版本记录 / 12 验收卡 / 13 收尾卡 + 编码规范_跨语言，共 14 项）
- **通用角色库**：`.hermes/通用角色库/`（11 个在用角色 + `deprecated/` 5 个已退役；agent-bridge 动态扫描的事实源，装成 Claude Code subagent 后带 `cc-` 前缀）
- **技能与脚本**：`.hermes/skills/`（8 个 SOP 技能：project-workflow / kanban-executor / codegraph-review / autonomous-delivery / agent-bridge / cross-language / hermes-workflow-deploy / hermes-workflow-update）、`.hermes/scripts/`（14 个，含 agent-bridge.sh / pipeline.py / kanban-watchdog.py / install-claude-agents.sh）

**取用路由**：以 `.hermes/Hermes制度层.md` §〇「资产路由表」为准——产文档前先读对应模板全文，按章节填写，定稿删除 `【】` 占位符与 `> 💡` 指引。

**适用判定**：查询、单点修复、改配置等快任务直接执行，不走流程；单模块功能裁剪走（澄清→任务卡→执行→验证）；仅多任务交付、需求有歧义或需合规追溯时才启用完整流程——启用时先读 `.hermes/Hermes制度层.md`，产出结构化文档前先读对应模板全文。用户说"走全流程"时强制启用，说"直接改"时强制跳过。

**脚本调用（项目内定位）**：跑 kit 脚本先 `cd .hermes` 并显式给环境变量——脚本先查 `$HERMES_HOME/config/`、后查同级 `../config/`，本机已做过全局部署，不给会读到 home 的旧清单。例：
`CLAUDE_AGENTS_DIR="$PWD/通用角色库" bash scripts/agent-bridge.sh roles`、
`HERMES_PROJECTS_YAML="$PWD/config/projects.yaml" python scripts/pipeline.py --project Hermes_Update --task "..." --dry-run`。

**项目红线优先**：本文件已有章节的技术事实与本节工作流冲突时，技术事实优先。
<!-- END hermes-workflow-kit -->
