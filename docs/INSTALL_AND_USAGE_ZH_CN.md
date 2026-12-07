# Hallownest Wayfinder 简体中文版安装与使用说明

> 基于上游项目 [srryabouthemess/hallownest-wayfinder](https://github.com/srryabouthemess/hallownest-wayfinder)（v0.12.0）本地化修改，遵循 **GNU General Public License v3.0 (GPL-3.0)** 开源协议。

---

## 1. 重要兼容提醒（必读）

检测到当前电脑 `G:\steam\steamapps\common\Hollow Knight` 已被 Steam 更新至 **Unity 6 版本（`6000.0.61f1` / 游戏修订版 `12620`）**，且尚未安装 Modding API。

- **Modding API（1.5.78.11833-77）、Lumafly 以及 Hallownest Wayfinder 均基于《空洞骑士》`1.5.78.11833`（Unity 2020.2.2f1）构建，无法直接运行在 Unity 6（12620）上。**
- 你的旧存档 `user1_1.5.78.11833.dat` 也正好来自 `1.5.78.11833` 版本，切回 `1.5.78.11833` 后即可继续正常游玩。

### 第一步：在 Steam 将游戏切换回 `1.5.78.11833`

1. 打开 **Steam 客户端** → 进入 **库（Library）**。
2. 右键 **Hollow Knight** → 点击 **属性（Properties）**。
3. 切换到 **测试版（Betas / Game Versions & Betas）**。
4. 在下拉菜单中选择 **`1.5.78.11833 - Previous version`**（旧版稳定分支）。
5. 等待 Steam 完成下载并降级游戏文件。

### 第二步：使用 Lumafly 安装 Modding API

1. 打开 **Lumafly**（如果尚未下载，可前往官方 GitHub Release 获取 `TheMulhima/Lumafly`）。
2. 确认 Lumafly 识别到的游戏路径为 `G:\steam\steamapps\common\Hollow Knight`，版本为 `1.5.78.11833`。
3. 按 Lumafly 提示安装 **Hollow Knight Modding API**（会自动生成 `hollow_knight_Data\Managed\Mods` 目录）。

---

## 2. 安装本模组（DLL 或 ZIP 二选一）

### 方法 A：使用压缩包（推荐）

1. 解压 `HallownestWayfinder-v0.12.0-zh-cn-casual.zip`（如只需纯汉化基础版可使用 `HallownestWayfinder-v0.12.0-zh-cn.zip`）。
2. 将解压后的 `HallownestWayfinder` 文件夹（内含 `HallownestWayfinder.dll`）整个复制到：
   ```text
   G:\steam\steamapps\common\Hollow Knight\hollow_knight_Data\Managed\Mods\
   ```
3. 最终路径应为：
   `...\hollow_knight_Data\Managed\Mods\HallownestWayfinder\HallownestWayfinder.dll`

### 方法 B：直接使用 DLL

1. 在 `G:\steam\steamapps\common\Hollow Knight\hollow_knight_Data\Managed\Mods\` 下新建文件夹 `HallownestWayfinder`。
2. 将 `HallownestWayfinder.dll` 复制到该文件夹中。

---

## 3. 游戏内使用说明

### 3.1 语言设置

- 默认选择 **自动跟随游戏（Automatic）**：当《空洞骑士》游戏语言为简体中文时，模组自动切换为简体中文；也可在模组设置菜单中手动切换 **简体中文 / English / 葡萄牙语（巴西）**。
- 在游戏主菜单进入 **Options → Mods → Hallownest Wayfinder** 即可调整设置。

### 3.2 内置路线模式

1. **112% 全收集路线**：引导全成就 112% 完整流程（共 155 步），自动检测进度。
2. **5小时速通路线**：无漏洞（NMG）5 小时速通成就分段引导（共 49 步）。
3. **幼虫 46/46**：按场景自动跳过已救援幼虫，定位剩余未救援幼虫（共 44 步，覆盖全部 46 只幼虫）。
4. **存档补全向导**：扫描当前存档已完成的永久进度与前置能力，自动推荐当前可执行的目标（推荐中途接管或自由探索玩家使用，可按 F8 推迟当前建议）。
5. **普通主线引导（推荐首次通关玩家）**：面向未通关普通玩家的无剧透主线引导（共 27 步，涵盖从德特茅斯起步、蛾翼披风/螳螂爪/荒芜俯冲/光蝇灯笼/水晶之心/梦之钉/伊思玛的眼泪/帝王之翼、三次骨钉强化建议、三大守梦者直至击败空洞骑士首次通关）。支持存档自动识别与自由探索后重新规划出口，HUD 隐藏了 112% 剧透清单。按 **`F4`** 可在 **普通主线引导** 与 **112% 全收集路线** 间一键切换。

### 3.3 默认快捷键（可在模组菜单自定义）

| 默认按键 | 功能 |
| --- | --- |
| `F4` | 一键切换 **普通主线引导** / **112% 全收集路线** |
| `F5` | 快速折叠 / 展开 112% 进度清单（在原“详细/精简”与“关闭”间切换） |
| `F6` | 显示 / 隐藏导航 HUD 面板 |
| `F7` | 返回上一步（在“存档补全向导”中恢复上一次推迟的目标） |
| `F8` | 手动完成 / 跳过 / 推迟当前目标 |
| `F9` | 记录路径点（仅在菜单开启“路径点记录器”时生效） |
| `F10` | 开启 / 关闭自由导航（前往选定的鹿角虫站或德特茅斯） |

### 3.4 界面与导航设置建议（1920×1080）

- **界面大小**：提供 **小 / 中 / 大** 三档；1920×1080 分辨率推荐默认 **中**。
- **背景透明度**：提供 **半透明（默认 45%）/ 高透明（20%）/ 全透明（0%）/ 深色不透明（92%）** 四档；半透明与全透明会自动启用文字阴影，显著减少对右上角画面与战斗视线的遮挡。
- **导航箭头**：推荐 **智能（Smart）**，可根据当前存档已解锁能力避开未打通通道并指向当前房间的下一出口。
- **112% 进度清单**：仅在“112% 全收集路线”和“存档补全向导”下显示，可选 **详细 / 精简 / 关闭**；游戏中随时按 `F5` 可一键折叠或恢复展开。

---

## 4. 实机人工验收清单

由于自动化测试无法启动 Unity 图形界面，建议你在切换 `1.5.78.11833` 并安装模组后按以下步骤实机验收：

1. **启动与 Mod 列表**：启动游戏，在标题画面左上角确认 Modding API 与 `HallownestWayfinder` 正常加载且无报错。
2. **模组设置菜单**：进入 `Options → Mods → Hallownest Wayfinder`，检查菜单项（当前路线、语言、界面大小、导航箭头、进度清单、自由导航目的地、快捷键等）全部为简体中文、无方框或重叠。
3. **HUD 字体与排版（1920×1080）**：读取存档进入游戏，检查右上角 HUD 中文标题、路线提示、底部快捷键、112% 清单、状态符号（`•`、`→`、`◇`）清晰显示，长文本自动换行无溢出或裁剪。
4. **三档界面缩放**：依次切换菜单中的 **小 / 中 / 大** 三档，返回游戏确认 HUD 缩放与背景框贴合良好。
5. **语言切换与跟随**：分别测试 **自动跟随游戏**、**简体中文**、**English**、**葡萄牙语（巴西）**，确认 HUD 文案与字体随语言立即切换。
6. **热键与自动推进**：测试 `F6` 隐藏/显示、`F7/F8` 切换目标、`F10` 自由导航箭头指向德特茅斯，以及完成某个游戏目标后 HUD 自动推进。

---

## 5. 卸载与回滚方法

### 卸载模组

1. 删除 `G:\steam\steamapps\common\Hollow Knight\hollow_knight_Data\Managed\Mods\HallownestWayfinder` 文件夹即可完全卸载，不会修改原版游戏本体文件。
2. 如需连同全局配置一并清理，可删除存档目录下与模组相关的 `.GlobalSettings.json`（通常位于 `C:\Users\14583\AppData\LocalLow\Team Cherry\Hollow Knight\`）。

### 恢复存档备份

本次操作已在 `E:\projets\hk-backups\` 下为你自动备份了原始存档目录 `C:\Users\14583\AppData\LocalLow\Team Cherry\Hollow Knight`。如需回滚存档：

1. 关闭《空洞骑士》和 Steam 云同步（或在游戏关闭状态下操作）。
2. 将 `E:\projets\hk-backups\<备份文件夹>` 中的存档文件复制回：
   ```text
   C:\Users\14583\AppData\LocalLow\Team Cherry\Hollow Knight\
   ```
3. 如需恢复 Steam 原版最新分支（Unity 6），在 Steam 属性 → 测试版中将分支改回 **无（None）** 即可。
