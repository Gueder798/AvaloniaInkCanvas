# 发布与构建对照清单

> 本文档记录仓库当前的构建/发布配置，供发布时逐项对照。最后核对：2026-12-18。

## 一、当前身份信息（改造后）

| 项目 | 当前值 |
| --- | --- |
| PackageId | `Gueder798.AvaloniaInkCanvas` |
| AssemblyName / DLL | `Gueder798.AvaloniaInkCanvas.dll` |
| RootNamespace | `Gueder798.Inking` |
| 仓库地址 | `https://github.com/Gueder798/AvaloniaInkCanvas` |
| 本地占位版本 | `0.0.1`（`build/Version.props`，正式版本由 tag 覆盖） |
| 目标框架 | `net8.0` |
| 许可证 | MIT |

仓库自有部分已无任何 `DotNetCampus` 痕迹——目录名、项目名、程序集名、命名空间、路径都已改为 `Gueder798.*`。

**刻意保留的外部依赖**（不是遗漏，改了会编译/发布失败）：

- NuGet 包 `DotNetCampus.Numerics.Geometry`、`DotNetCampus.Logger` 及其命名空间 `DotNetCampus.Numerics` / `DotNetCampus.Logging`
- 发布工具 `dotnetCampus.TagToVersion`

## 二、单 DLL 构建

主项目 `Gueder798.AvaloniaInkCanvas.csproj` 通过源码 Glob 把 InkCore / SkiaInk 直接编译进主程序集（`<Compile Include="..\Gueder798.InkCanvas.InkCore\**\*.cs" LinkBase="InkCore" />` 等），不再用 `ProjectReference`。

- 默认 `dotnet build` 只输出一个 `Gueder798.AvaloniaInkCanvas.dll`，没有散装 DLL。
- 它是解决方案里唯一 `IsPackable=true` 的项目，NuGet 包 `lib/net8.0` 里只有一个 DLL。
- 原 `AllInOne` 项目已从解决方案和仓库中删除。

## 三、两条流水线

### 1. 构建验证 `.github/workflows/dotnet-build.yml`

- 触发：`on: [push]`（任意分支/标签 push）
- `windows-latest`：`dotnet build -c release` → `dotnet pack -c release --no-build`
- 只验证，不推送任何地方。打 tag 时这条也会跑。

### 2. 发布 `.github/workflows/nuget-tag-publish.yml`（name: publish nuget）

- 触发：`push.tags: ['*']`，只有 tag 推送才发布
- job 权限：`contents: read`、`id-token: write`（OIDC 必需）、`packages: write`
- 步骤（`windows-latest`）：
  1. `actions/checkout@v5`
  2. `dotnet tool install -g dotnetCampus.TagToVersion`
  3. `dotnet TagToVersion -t ${{ github.ref }}` —— 从 tag 名解析版本，覆盖 `build/Version.props`
  4. `dotnet build --configuration Release` → `dotnet pack --configuration Release --no-build`
  5. `dotnet nuget push ".\Gueder798.AvaloniaInkCanvas\bin\Release\*.nupkg"` → GitHub Packages（`GITHUB_TOKEN`，`--skip-duplicate`）
  6. `NuGet/login@v1`（user = `secrets.NUGET_USER`）用 OIDC 换 1 小时临时 API key
  7. 用 `steps.login.outputs.NUGET_API_KEY` 推 nuget.org（`--skip-duplicate`）

nuget.org 发布**不依赖任何长期 API key**，旧 `NugetKey` secret 已从工作流移除。`snupkg` 符号包随 nupkg 一起推送。

## 四、首次发布前的一次性配置

### nuget.org → Trusted Publishing（建策略）

| 字段 | 填写值 |
| --- | --- |
| Package Owner | `Gueder798` |
| CI/CD Provider | GitHub Actions |
| Repository Owner | `Gueder798` |
| Repository | `AvaloniaInkCanvas` |
| Workflow File | `nuget-tag-publish.yml`（只填文件名） |
| Environment | **留空** |
| Scopes | `Push new packages and package versions`（稳定后可收紧为仅新版本） |
| Glob Patterns | `Gueder798.AvaloniaInkCanvas` |

### GitHub 仓库 secret

Settings → Secrets and variables → Actions → **Repository secrets** → New repository secret：

- Name：`NUGET_USER`
- Secret：nuget.org 账户名（profile name，不是邮箱）

> 因为 Trusted Publishing 策略的 Environment 留空、工作流也没声明 `environment:`，所以 secret 必须放 **Repository secrets**，放 Environment secrets 工作流读不到。

## 五、日常发布步骤

```bash
git tag 1.0.0          # tag 名即版本号
git push origin 1.0.0
```

然后到 Actions 页确认 `publish nuget` 跑完即可。

注意事项：

- tag 匹配是 `'*'`，别打无关 tag 误触发发布。
- NuGet.org 不允许覆盖同版本，重发必须升版本号（`--skip-duplicate` 只会跳过，不会覆盖）。
- 命名空间 `Gueder798.Inking.*` 相对旧的 `DotNetCampus.Inking.*` 是破坏性 API 变更，消费者需更新 XAML 里的 `xmlns:inking="using:Gueder798.Inking"`；包尚未真正发布过，当前无兼容负担。

## 六、验证与已知遗留

本地验证命令：

```bash
dotnet build -c Release --no-incremental
dotnet pack -c Release --no-build
```

上次验证结果：全解决方案构建 0 错误，pack 成功，包内 `lib/net8.0` 只有一个 DLL。

遗留（不影响发布）：

- 构建有大量既有警告（XML 注释 / nullable 类问题），非本次引入。
- `NU5104`：稳定版 `0.0.1` 依赖 alpha 版 `DotNetCampus.Logger` / `DotNetCampus.Numerics.Geometry`。想消除可把版本改为预览版或等依赖出稳定版。
- 发布流本身尚未用真实 tag 实跑过（需线上 OIDC 与权限），首次发布建议盯着 Actions 日志。
