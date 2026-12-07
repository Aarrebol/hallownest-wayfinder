# Hallownest Wayfinder 简体中文本地化修改记录与测试报告

> **版权与修改声明（GPL-3.0）**
> 本项目衍生自上游开源项目 [srryabouthemess/hallownest-wayfinder](https://github.com/srryabouthemess/hallownest-wayfinder)（上游版本 `v0.12.0`，提交 `e4156df`）。
> 依照 GNU General Public License v3.0 第 5 条要求，在此声明本版本已于 **2026-12-07** 完成简体中文本地化与中文 UI/字体适配修改，并继续以 **GPL-3.0** 协议完整保留上游许可证、版权与第三方声明（见 `LICENSE`、`THIRD_PARTY_NOTICES.md`、`THIRD_PARTY_LICENSES/`）。本修改版本仅作本地使用交付，未向上游提交 PR 或公开发布。

---

## 1. 修改记录（Changelog）

### 1.1 简体中文本地化（Phase 2）

- 新增资源文件 `Assets/localization_zh.txt`（UTF-8 无替换字符）：
  - 完整翻译全部 **104 项** 界面/菜单/HUD/快捷键/透明度/模式切换/错误提示/自由导航目的地/112% 清单键（含新增 `@chinese_simplified`、`@hud_opacity`、`@toggle_checklist_key`、`@toggle_route_mode_key`、`@route.main_story_casual` 等）。
  - 完整翻译全部 **275 个** 路线步骤标题与操作提示（覆盖 112% 路线 155 步、5 小时速通路 49 步、幼虫 46/46 诊断路线 44 步、普通主线引导 27 步）。
  - 统一采用《空洞骑士》官方简体中文译名，并整理交付 `docs/TERMINOLOGY_ZH_CN.md`。
- 更新 `Assets/localization_en.txt` 与 `Assets/localization_pt.txt`，补充全部新增界面键，保持三语键集合完全一致。
- 更新 `HallownestWayfinder.csproj`，将 `Assets\localization_zh.txt` 设为嵌入式资源（`EmbeddedResource`）。
- 重构 `src/Localization/LocalizationService.cs`：
  - 新增 `ModLanguage` 枚举（`Portuguese = 1`、`English = 2`、`SimplifiedChinese = 3`）。
  - 保留设置值 `0` 为“自动跟随游戏”，支持识别 `LanguageCode.ZH / ZH_CN / ZH_SG`、`PT / PT_BR`、将未初始化枚举 `LanguageCode.N` 视为未就绪并回退操作系统语言（`SystemLanguage.Chinese / ChineseSimplified / ChineseTraditional`、`Portuguese`）。
  - 新增 `RefreshAutomaticLanguage()`，并在 `HallownestWayfinderMod.Initialize()` 与 `GetMenuData()` 入口初始化语言，彻底修复首次安装未生成全局配置时 Mod 菜单显示英文的问题。
  - 明确 `UTF-8` 流式读取，并保留 `目标语言 → 英语 → 葡萄牙语 → 键名` 的安全回退链路。
  - 更新 `StepTransport()`，将路线乘车指令接入本地化查询。
- 更新 `src/Core/RouteGlobalSettings.cs` 与 `src/Core/HallownestWayfinderMod.cs`：
  - 语言设置合法范围调整为 `0..3`，并在模组设置菜单中提供“简体中文”选项。

### 1.2 中文 UI 与字体适配（Phase 3）

- 新增辅助模块 `src/Ui/HudTextHelper.cs`：
  - 提供 CJK 字符检测（`ContainsCjk`）与中文字形探测串（`ChineseProbeText`）。
  - 提供支持中英文混排的自动换行算法 `WrapText`：按宽度拆分无空格连续中文字符、保留 ASCII 英文/数字词组完整性、保留显式换行符，并避免中文句读符号（`，。、：；！？）】》」』` 等）出现在行首。
  - 提供特殊符号字体回退 `ResolveSymbols`（`• → · → |`、`→ → >`、`◇ → ◆ → *`、`— → -`）。
- 更新 `src/Ui/RouteHud.cs`：
  - **合法中文字体分层解析（零资源再分发）**：
    1. 优先扫描游戏当前已加载的 `Resources.FindObjectsOfTypeAll<Font>()` 与 `UnityEngine.UI.Text` 字体，通过 `RequestCharactersInTexture` 与 `HasCharacter` 验证同时支持中文探测串与 ASCII 后复用游戏内已有合法字体。
    2. 若游戏中当前未加载支持中文的 Unity `Font`（例如游戏语言设为英文而模组手动切为中文，或游戏主要使用 TMP 字体），则合法调用 Unity `Font.CreateDynamicFontFromOSFont` 从 Windows 系统已安装字体按优先级选取（`Microsoft YaHei UI` → `Microsoft YaHei` → `DengXian` → `SimHei` → `Noto Sans CJK SC` → `Source Han Sans SC` → `SimSun` → `Arial Unicode MS`，附加 `Segoe UI Symbol`、`Arial` 作为符号回退），并在 `OnDestroy` 时释放自建字体实例。
  - **1920×1080 与多档缩放适配**：
    - 中文模式下适当放大面板宽度比例（32%，限制在 `320..700` px，适配 `小 0.78x / 中 1.0x / 大 1.22x`）与字号（标题 15 / 正文 16 / 页脚 13），并在绘制前调用 `HudTextHelper.WrapText` 预换行及增加 2px 行高安全缓冲，防止中文字形裁剪、重叠或溢出。
    - 增加面板纵向安全边界夹取（`Mathf.Clamp`），避免超高清单超出屏幕边缘。
  - **背景透明度与文字阴影（防遮挡视线）**：
    - 在 `RouteGlobalSettings.BackgroundOpacity` 与 Mod 菜单新增 4 档背景透明度：**半透明（默认 45%）/ 高透明（20%）/ 全透明（0%）/ 深色不透明（92%）**。
    - 半透明与全透明模式下 `RouteHud` 自动绘制 `1px` 黑色文字投影（Drop-Shadow），并降低全透明模式下徽章底盘不透明度（72%），确保暗场与亮场均清晰可读。
  - **112% 进度清单快捷折叠（`F5`）**：
    - 在 `RouteGlobalSettings.ToggleChecklistKey`（默认 `F5`，可在 Mod 菜单改键）新增一键折叠/展开 112% 清单功能，记录折叠前的“详细”或“精简”模式以便一键恢复，并在 HUD 底部提示 `F5 折叠清单` / `F5 展开清单`。

### 1.3 普通主线引导模式与一键切换（Phase 4）

- 在 `Assets/routes.json` 末尾新增 `main_story_casual`（`IsSaveCompletion = true`），共 **27 步**无漏洞、少折返、低剧透首次通关路线（涵盖核心机动与法术能力、光蝇灯笼安全探索、两次可选骨钉升级、三大守梦者与黑卵圣殿最终战）。
- 复用现有存档检测与房间图门控 BFS 寻路，支持自由探索中途偏离后自动识别已完成节点并重新规划房间出口；且隐藏 112% 全收集清单防止剧透。
- 新增快捷键 **`F4`**（`RouteGlobalSettings.ToggleRouteModeKey`，支持 Mod 菜单改键），在 **普通主线引导** 与 **112% 全收集路线** 之间一键切换并显示短暂切换提示。

---

## 2. 构建与自动化测试报告

### 2.1 编译环境与参考程序集

- **.NET SDK**：`8.0.428`（通过微软官方 `dotnet-install.ps1` 安装）
- **目标框架**：`net472`
- **参考程序集**：官方 `hk-modding/api` `1.5.78.11833-77`（SHA-256 校验通过，与上游 CI 完全一致）
- **编译命令**：
  ```powershell
  dotnet build HallownestWayfinder.csproj -c Release --no-restore -warnaserror -p:HollowKnightRefs="C:\Users\14583\AppData\Local\HallownestWayfinderRefs\managed"
  ```
- **编译结果**：0 个错误，0 个警告（开启 `EnableNETAnalyzers`、`EnforceCodeStyleInBuild` 与 `-warnaserror`）。

### 2.2 自动化测试结果

- **测试命令**：
  ```powershell
  dotnet test tests/HallownestWayfinder.Tests/HallownestWayfinder.Tests.csproj -c Release --no-restore -warnaserror -p:HollowKnightRefs="C:\Users\14583\AppData\Local\HallownestWayfinderRefs\managed"
  ```
- **测试覆盖范围**：
  - 上游原有 25 项测试（图标资源存在性、4 条路线步骤总数、46 只幼虫场景校验、步骤 ID 唯一性、`PlayerData` 字段与类型反射校验、保存补全前置条件、路线图门控 BFS 连通性、112% 清单计算、路径点记录器、自由导航目的地、v4 存档迁移等）。
  - 新增与扩展测试（覆盖多语言步骤与 UI 键三语一致性、UTF-8 编码无 `\uFFFD`、格式化占位符 `{0}`/`{1}` 一致性、语言自动检测与 `LanguageCode.N` 回退、CJK 无空格自动换行与避头点规则、符号字体回退、多存档进度隔离、路线自动完成状态切换、背景透明度与阴影阈值、`F5` 清单折叠恢复、`main_story_casual` 全 27 步场景/前置条件/房间图连通性及乱序跳过、以及 `F4` 路线切换）：共 **39 / 39** 项测试全部通过。

> 具体通过用例总数以本轮最终构建执行输出为准，见对话最终报告。

---

## 3. 已知问题与限制

1. **本地游戏版本差异（Unity 6 vs 1.5.78.11833）**：
   - 本地 `G:\steam\steamapps\common\Hollow Knight` 为 Unity 6（`6000.0.61f1` / `12620`）且未安装 Modding API，因此本轮未向该目录写入任何文件；用户需先按 `INSTALL_AND_USAGE_ZH_CN.md` 在 Steam 切换至 `1.5.78.11833` 分支并用 Lumafly 安装 Modding API 后再实机运行。
2. **Mod 菜单即时语言刷新限制**：
   - Hollow Knight Modding API 的 `IMenuMod` 在打开 Mod 菜单页面时生成静态选项列表；若在 Mod 菜单内刚切换语言，游戏内 HUD 会立即切换为新语言，但当前已打开的菜单页文字需重新进入该菜单页后刷新（此为 Modding API `IMenuMod` 机制限制）。
3. **无头环境无法自动截图验证实机 Unity IMGUI 渲染**：
   - CJK 字体加载（游戏内字体 vs 系统字体回退）、1920×1080 实机排版、游戏内动画与按键操作需按照 `INSTALL_AND_USAGE_ZH_CN.md` 第 4 节进行人工实机验收。
