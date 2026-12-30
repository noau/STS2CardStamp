# Card Stamp · 卡牌贴标

**Steam 创意工坊**：[Card Stamp · 卡牌贴标（ID 3866293940）](https://steamcommunity.com/sharedfiles/filedetails/?id=3866293940)　·　**前置依赖**：[BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)（≥ 3.4.10）

<img src="workshop/upload/image.png" width="360" alt="Card Stamp cover">

《杀戮尖塔 2》Mod：**用某张卡在标准单人模式赢下一局，这张卡就永久获得对应进阶的贴标**（A0–A10），像 Balatro 的小丑贴纸一样记录你的通关历程。纯外观，不改玩法、不写原生存档。

- 适用版本：Slay the Spire 2 **public-beta v0.115.0**
- 许可：[MIT](LICENSE) © 2026 Dexter Chen

## 截图

| 检视大图（贴标在右上角） | 战斗奖励选牌 |
|---|---|
| <img src="workshop/upload/previews/01_inspect_card.jpg" width="420" alt="Inspect card with A2 stamp"> | <img src="workshop/upload/previews/02_card_reward.jpg" width="420" alt="Card reward with A0 / A1 / A2 stamps"> |
| **卡牌图鉴（每张卡右上角显示贴标）** | **百科大全 → 卡牌贴标** |
| <img src="workshop/upload/previews/03_card_library.jpg" width="420" alt="Card library with stamps"> | <img src="workshop/upload/previews/04_compendium_page.jpg" width="420" alt="Card Stamps compendium page"> |

## 功能

- **贴标**：A0–A10 共 11 档；卡面右上角显示该卡达到的最高档贴标，未获得贴标的卡显示“黑铁空位章”。
- **到处可见**：牌组、卡牌奖励、商店、事件选牌、卡牌图鉴、检视大图以及战斗手牌/出牌队列（自然显示）。
- **百科大全 → 卡牌贴标**：角色 / 无色页签；每个卡池的收集进度（各档数量）；“只看已有贴标”筛选；卡牌列表（运行历史同款小卡图标 + 名字，悬停放大，点击打开原版检视并可左右翻看）。
- **历史回填**：首次启用自动扫描当前档案的通关历史（官方 `ModHelper` 历史 API），旧通关立即生效；设置页可手动重新扫描。
- **设置页**：主菜单 → Mod Configuration → Card Stamp：贴标显示开关、重新扫描、重置当前档案贴标、当前统计。
- **本地化**：简体中文 + 英文（PCK 本地化表，其余语言回退英文）。

## 规则

| 项目 | 规则 |
|---|---|
| 对局 | 仅**标准单人**胜利；每日、自定义/种子（`is_custom_game`）、Blitz、Dread、联机、失败/放弃不算 |
| 获得 | 胜利时最终牌组里每张符合条件的卡各得一枚“该局进阶”的标；同卡多张只算一枚 |
| 卡牌归一 | 以基础卡 ID 为键，升级/附魔归并到同一张卡 |
| 可贴标的卡 | 正式卡池卡（Type ∈ Attack/Skill/Power 且 Rarity ∈ Basic/Common/Uncommon/Rare/Ancient/Event）；排除诅咒、状态牌、任务牌与 Token（如 Shiv） |
| 档位 | A0–A10 一一对应（上限读自游戏 `AscensionManager.maxAscensionAllowed`）；在更高进阶获胜视为同时达成所有更低档；默认只显示最高档 |
| 数据 | 每 profile 一份，通过官方 `ModStorage` 存于账号目录下的 `mod_data`，不写入游戏存档 |

## 安装

- **Steam 创意工坊**（推荐）：订阅 [Card Stamp · 卡牌贴标](https://steamcommunity.com/sharedfiles/filedetails/?id=3866293940) 与 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)，启动游戏时同意加载 Mod 即可。
- **手动**：把 `STS2CardStamp/` 文件夹（含 `STS2CardStamp.dll`、`.json`、`.pck` 和 `assets/`）放进 `Slay the Spire 2/mods/`。

> 加载 Mod 后游戏使用独立的 modded 存档档案，Steam 成就也会被禁用；这是游戏自身对 Mod 的处理方式。

## 从源码构建

环境：.NET SDK 9+（开发时用 10.0.103）、Godot 4.5.1（放在 `Godot/Godot_v4.5.1-stable_win64_console.exe`，仅用于导出 PCK）、Windows PowerShell 5.1（仅重新生成图片素材时需要）。`packages/` 目录里自带两个本地 NuGet 包（`Alchyr.Sts2.BaseLib` 3.4.10、`Godot.NET.Sdk` 4.5.1），离线环境也能还原。

```powershell
# 构建 DLL → 复制到 <游戏>/mods/STS2CardStamp/ → 用 Godot 4.5.1 导出 STS2CardStamp.pck
# → 同步一份到 workshop/upload/content/（不含 .pdb）
dotnet build -c Debug
```

游戏路径默认 `D:\Game\Steam\steamapps\common\Slay the Spire 2`，可用 `-p:Sts2Path=...` 覆盖。若修改了 PCK 内资源（`STS2CardStamp/mod_image.png`），先让 Godot 导入一次：

```powershell
.\Godot\Godot_v4.5.1-stable_win64_console.exe --headless --path . --import
```

### 目录结构

```
STS2CardStamp/
├── STS2CardStamp.csproj        # Godot.NET.Sdk/4.5.1 + BaseLib 3.4.10；构建后复制到 mods/ 并导出 pck、同步工坊 content
├── STS2CardStamp.json          # Mod manifest（name "Card Stamp · 卡牌贴标"、v1.0.0、依赖 BaseLib、affects_gameplay=false）
├── project.godot / export_presets.cfg   # PCK 导出工程（资源目录 STS2CardStamp/）
├── nuget.config / packages/    # 本地 NuGet 源（BaseLib、Godot.NET.Sdk）+ nuget.org
├── Code/
│   ├── ModEntry.cs             # [ModInitializer]：注册设置页 + Harmony PatchAll
│   ├── StampRules.cs           # 资格规则（对局/卡牌/进阶位掩码；MaxAscension 取 AscensionManager.maxAscensionAllowed）
│   ├── StampStore.cs           # ModStorage 存 stamps.json（按 profile id 分区）
│   ├── HistoryScanner.cs       # 回填/实时共用的历史扫描（幂等）
│   ├── StampOverlay.cs         # NCard 右上角贴标/空位章叠加层
│   ├── StampTextures.cs        # 读取 assets/stamps/*.png 并缓存为纹理
│   ├── StampConfig.cs          # BaseLib 设置页
│   ├── CardStampSubmenu.cs     # 百科“卡牌贴标”页（代码构建的 NSubmenu）
│   ├── CompendiumPatches.cs    # 百科入口按钮（复制 RunHistoryButton + 改色改图标）
│   ├── Loc.cs                  # LocString 查表封装（带回退）
│   └── Patches.cs              # NCard.Reload / RunManager.OnEnded 补丁
├── STS2CardStamp/              # 打进 PCK 的资源：localization/{eng,zhs}/*.json、mod_image.png
├── assets/                     # 松散资源（运行时经 ModStorage.ReadModFolderBytes 读取）
│   ├── stamps/a0..a10.png、empty.png
│   └── ui/card_stamp_icon.png
├── tools/
│   ├── gen_stamps.ps1          # 生成 11 档贴标 + 黑铁空位章
│   ├── gen_button_icon.ps1     # 生成百科按钮图标（手绘风 A10）
│   ├── gen_branding.ps1        # 生成 mod_image.png（Mod 列表图标）与工坊封面 image.png
│   └── prep_workshop_previews.ps1  # 原始截图 → 压缩后的 4 张工坊预览 JPG
├── workshop/
│   ├── upload/                 # Steam 工坊上传工作区（见下）
│   ├── design/card_crop.png    # 工坊封面下半部分用的卡牌裁切图
│   └── screenshots_src/        # 原始 2880×1800 截图（仅本地留存，已 gitignore）
├── docs/                       # requirements.md（需求与规则）、tech-notes.md（逆向/技术笔记）
├── README.md / CHANGELOG.md / LICENSE
```

### 图片素材

- `tools/gen_stamps.ps1` → `assets/stamps/a0..a10.png`（11 档金属贴标）与 `empty.png`（黑铁空位章）
- `tools/gen_button_icon.ps1` → `assets/ui/card_stamp_icon.png`（百科按钮图标：手绘风 A10）
- `tools/gen_branding.ps1` → `STS2CardStamp/mod_image.png`（Mod 列表图标）、`workshop/upload/image.png`（工坊封面：黑底、A10 + 标题 + 卡牌裁切图）
- `tools/prep_workshop_previews.ps1` → `workshop/upload/previews/01..04_*.jpg`（1920×1200，JPEG q90，均 < 1 MB）

## 发布到 Steam 工坊

工坊物品已创建：**`3866293940`**（`workshop/upload/mod_id.txt` 已提交到仓库，后续更新会沿用同一物品）。

1. 下载官方上传工具 [sts2-mod-uploader](https://github.com/megacrit/sts2-mod-uploader)（`ModUploader.exe` v0.4.0），解压到 `tools/ModUploader/`。
2. `dotnet build -c Debug` 会自动把成品同步到 `workshop/upload/content/`（不含 `.pdb`）。
3. 确认 Steam 客户端已登录；若直连 Steam UGC 上传卡住/失败，开启 TUN/全局代理或加速器后重试。然后：

```powershell
tools\ModUploader\ModUploader.exe upload -w workshop\upload
tools\ModUploader\ModUploader.exe status -w workshop\upload
```

工作区文件说明：
- `workshop.json`：标题（`Card Stamp · 卡牌贴标`）、可见性（`public`）、标签 `Cosmetics`、依赖 `[3737335127]`（数字形式的 BaseLib 工坊 ID）、`changeNote`。
- `description.txt`：顶部中英双语简述 + 英文详情 + 中文详情（Steam BBCode）。
- `image.png`：工坊封面（512×512，黑底不透明）。
- `previews/01_inspect_card.jpg`、`02_card_reward.jpg`、`03_card_library.jpg`、`04_compendium_page.jpg`：详情页预览图，编号即显示顺序（Steam 按文件名排序；删掉某个文件再上传会移除对应预览图）。
- `content/`：由构建同步、已 gitignore 的上传内容。

## 已知限制 / 路线

- 仅支持 public-beta v0.115.0；游戏大更新后可能需要适配。
- 未包含（推迟）：导入外部 `.run` / 历史目录、贴标数据导出/导入（v3）；联机合作贴标、结算/历史界面的贴标展示（v2）。
- 与修改卡面渲染的 Mod 可能产生视觉叠加，如有冲突请反馈。

## English (short)

**Card Stamp** adds Balatro-style Ascension stickers to Slay the Spire 2: win a standard solo run and every eligible card in your final deck earns a permanent stamp (A0–A10) shown on the card's top-right corner. Includes a "Card Stamps" compendium page (pool tabs, per-pool progress, filter, clickable card list), history backfill, a BaseLib settings page and English / Simplified Chinese localization. Cosmetic only (`affects_gameplay: false`); uses the official `ModStorage` API. Requires Slay the Spire 2 public-beta `v0.115.0` and [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127). Available on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866293940). Build with `dotnet build -c Debug` (Godot 4.5.1 in `Godot/`); see the Chinese sections above for structure and Workshop upload steps.

## Credits

- Game & original UI assets: Mega Crit
- [BaseLib](https://github.com/Alchyr/BaseLib-StS2) by Alchyr (settings page framework, `NNativeScrollableContainer`, mod config UI)
- Inspiration: Balatro by LocalThunk, StS1 mod "Card Mastery" by Erasels
- License: MIT © 2026 Dexter Chen
