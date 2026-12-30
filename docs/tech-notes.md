# 技术调研笔记

- 更新日期：2026-12-30
- 目标版本：Slay the Spire 2 `v0.115.0`（public-beta）

## 1. 环境

| 项 | 值 |
|---|---|
| 游戏目录 | `D:\Game\Steam\steamapps\common\Slay the Spire 2` |
| 版本 | `v0.115.0`，commit `5b7e59a8`，2026-12-10，分支 `v0.115.0`（`release_info.json`） |
| 运行时 | `data_sts2_windows_x86_64/`：.NET 9、自带的 `0Harmony.dll`、`sts2.dll`（约 9.7 MB）、`sts2.xml`（约 5.65 MB，官方 API XML 文档） |
| 本机 .NET SDK | 10.0.103 |
| Mod 列表（workshop `2868840`） | QuickRestart v2.0.0（依赖 BaseLib）、BaseLib v3.4.10、MintySpire2 v1.4.1（依赖 BaseLib）、More Ironclad Animations（id `ShieldOnly`）v1.9.62-stone.7、More Defect Animations 0.17.7、More Necrobinder Animations 0.1.29、More Silent Animations 0.1.38 —— 全部 `affects_gameplay: false` |
| Steam 数据目录 | `%APPDATA%\SlayTheSpire2\steam\76561199381270465\` |
| Mod 配置文件 | `%APPDATA%\SlayTheSpire2\mod_configs\<ModId>.cfg` |

> 注意：已装的 `More Ironclad Animations` 的 manifest id 是 `ShieldOnly`、`More Defect Animations` 等是动画类 Mod，可能改卡牌/角色贴图，做卡面叠加时要注意兼容。

## 2. 存档目录

| 目录 | 内容 |
|---|---|
| `...\profile1\saves\`（纯净） | `history\` 为空；`current_run.save`、`progress.save`、`prefs.save` |
| `...\modded\profile1\saves\`（Mod） | `history\` 有 **44 个 `.run`**；`progress.save`（约 176 KB）、`prefs.save` |
| `...\modded\profile1\replays\latest.mcr` | 最近一局回放 |

- 用户的历史记录（云存档同步回来的）全部在 **modded profile** 下；纯净 profile 的 history 是空的。
- Mod 的回填对象就是“当前 profile 的历史”（modded）。

## 3. `.run` 文件结构（实测，schema_version 12，build_id `v0.115.0`）

每个 `.run` 是一个 JSON，44 个文件里出现过的全部顶层字段：

```
acts, ascension, build_id, dread_streak, game_mode, is_custom_game,
killed_by_encounter, killed_by_event, map_point_history, modifiers,
platform_type, players, run_time, schema_version, seed, start_time,
was_abandoned, win
```

| 字段 | 观测 | 备注 |
|---|---|---|
| `win` / `was_abandoned` | bool | 胜利 / 放弃 |
| `game_mode` | `standard` / `daily` / `blitz` | 未见其他取值；普通冒险为 `standard` |
| `is_custom_game` | bool（样本全 false） | 自定义模式标识 |
| `ascension` | int，0–10 | 该局进阶 |
| `seed` | 12 位字符串，如 `03UKQNZ43G9Y` | 每局都有；种子局/自定义局由 `is_custom_game` 标记，见 §6 |
| `build_id` | `v0.115.0` | 游戏版本 |
| `players[]` | 数组，单人 1 个 | 字段：`badges, character, deck, id, max_potion_slot_count, potions, relics` |

`players[i]` 细节：
- `character`：`CHARACTER.IRONCLAD` / `SILENT` / `DEFECT` / `REGENT` / `NECROBINDER` / `FOOL`
- `id`：样本中为 `1`（不是 SteamID）
- `badges`：`[{ "id": "ELITE", "rarity": "silver" }, ...]`
- `deck[]`：每个元素形如

```json
{ "id": "CARD.STRIKE_IRONCLAD", "floor_added_to_deck": 1 }
{ "id": "CARD.UPPERCUT", "floor_added_to_deck": 5, "current_upgrade_level": 1 }
{ "id": "CARD.BLIGHT_STRIKE", "floor_added_to_deck": 14,
  "enchantment": { "id": "ENCHANTMENT.VIGOROUS", "amount": 8 } }
{ "id": "CARD.MAD_SCIENCE", "floor_added_to_deck": 37,
  "props": { "ints": [ { "name": "TinkerTimeType", "value": 2 }, ... ] } }
```

- 卡牌基础 ID = `id` 去掉 `CARD.` 前缀（如 `STRIKE_IRONCLAD`）。
- 升级 = `current_upgrade_level`；附魔 = `enchantment`；都不影响基础卡 ID，正好符合 R2“归并到基础卡”。
- 牌组里会出现**不是正式卡池卡**的条目，规则必须过滤：
  - `CARD.NOT_YET`（某事件/占位卡，样本出现在胜利局里）
  - `CARD.INJURY`（诅咒）
  - `CARD.APPARITION`（特殊牌，样本出现 3 张）
- 同一基础卡多张只算一枚（如 5 张 `STRIKE_IRONCLAD`）。

## 4. 现有 44 局历史概览（回填测试样本）

- 胜利 6 局：
  - `standard` · A2 · IRONCLAD · 21 张 · `1798556244.run`
  - `standard` · A0 · NECROBINDER · 28 张 · `1798455036.run`
  - `standard` · A0 · REGENT · 34 张 · `1798436306.run`
  - `standard` · A1 · IRONCLAD · 23 张 · `1798373257.run`
  - `standard` · A0 · IRONCLAD · 19 张 · `1798343742.run`
  - `daily` · A0 · SILENT · 42 张 · `1798459187.run` → **按规则排除**
- 其余 38 局为失败/放弃。最新一局 `1798601665.run`：`standard` · A3 · IRONCLAD · `win=false` · `was_abandoned=true`（打一个小怪后放弃）。
- 按规则回填的预期结果：Ironclad 卡最高 A2 标；Regent、Necrobinder 卡 A0 标；Silent 无标（daily 不算）。

## 5. v0.115 官方 API 关键发现（来自 `sts2.xml`）

- **`MegaCrit.Sts2.Core.Modding.ModStorage`**（56 个成员，v0.111 时没有）：官方 Mod 数据存储，按账号 + 本地分目录；`ModStorage.For(modId)`、`ReadText/WriteText/ReadBytes/WriteBytes/Exists/List/Delete/Move/Copy/CreateFolder/...`、`Scratch`（临时目录，每次启动清空）、`ModRoot`、`ReadModFolderText`、`ReadPackText` 等。→ 贴标数据存这里。
- **`ModHelper.GetRunHistoryNames()`**：返回当前 profile 的 run history 条目名（如 `"1733000000.run"`）。
- **`ModHelper.LoadRunHistory(string name)`**：读取一条 run history。→ 回填的官方入口，不用自己拼路径、自动跟随当前 profile。
- `ModHelper.GetGameVersion()`、`GetProgress()`、`GetLoadedMods()`、`GetLogText()`、`ReadGameText/ReadGameBytes` 等。
- `ModHelper.SubscribeForRunStateHooks` / `SubscribeForCombatStateHooks`（第二参数是委托类型，0.111 文档里叫 `RunHookSubscriptionDelegate`）。
- `ModManifest` 字段（参考 0.114 社区核对，待用 0.115 反编译再确认）：`id, name, author, description, version, has_pck, has_dll, dependencies[], affects_gameplay, min_game_version`。
- 官方 Workshop 规则（megacrit.com/sts2-mod-rules）：只允许 C# / GDScript；禁止启动外部程序；禁止运行时加载 DLL / PCK；应使用 `ModStorage`；上传走 `ModUploader.exe`（`github.com/megacrit/sts2-mod-uploader`）。

## 6. 模式与“种子局”判定（反编译 `sts2.dll` 确认）

- `GameMode` 枚举只有：`None, Standard, Daily, Dread, Blitz`。**没有单独的 Custom 模式**——自定义是独立布尔标志 `IsCustomGame`。
- 种子输入只存在于自定义局界面：`NCustomRunScreen` 的 `_seedInput` → `Lobby.SetSeed(...)`；标准局 `NCharacterSelectScreen.SeedChanged()` 直接 `throw new NotImplementedException("Seed should not be changed in standard mode!")`。
- 自定义局启动调用：`NGame.StartNewSingleplayerRun(..., seed, _lobby.GameMode, isCustomGame: true, ascensionLevel)` → 所以“种子局 / 自定义局”在 `.run` 中记录为 `game_mode: standard`（或所选模式）+ **`is_custom_game: true`**。
- 每日局：`GameMode.Daily` + `isCustomGame: false`。Blitz / Dread 是独立的 `GameMode`。
- 游戏自身对“不算数”的定义（`GameModeHelper`）：

```csharp
AreAchievementsAndEpochsLocked(gameMode, isCustomGame)
    => (gameMode == GameMode.Daily) | isCustomGame;
```

  用于锁成就 / Epoch / 徽章保存 / 进阶解锁提示 / 最高进阶统计（`ProgressSaveManager`、`NGameOverScreen`、`NRunHistoryPlayerIcon`、`NTopBar` 多处）。
- ⇒ **贴标资格只需一个条件**：`game_mode == Standard && !is_custom_game && win && !was_abandoned`。种子局自动被 `is_custom_game` 过滤，不需要单独识别；这与游戏的立场完全一致。

## 7. 其他已确认的代码事实（v0.115.0）

- **对局结束入口**：`RunManager.OnEnded(bool isVictory)`（public）——更新进度、存徽章、调用 `RunHistoryUtilities.CreateRunHistoryEntry(serializableRun, isVictory, IsAbandoned, ...)`、删除 `current_run`。另有两处写 history：`NMainMenu`（放弃未完成局）、`NMultiplayerSubmenu`（联机放弃）。
  → 实时记标的候选挂钩点：postfix `RunManager.OnEnded`；或干脆等 `.run` 落盘后读历史。
- **`ModHelper.GetRunHistoryNames()`**：profile 尚未加载时（含 Mod initializer 运行期间）返回空数组；必须在主菜单/档案加载之后再调用。`ModHelper.LoadRunHistory(name)` 返回 `RunHistory?`。
- **`RunHistory`** 字段与 JSON 一一对应：`SchemaVersion, PlatformType, GameMode, IsCustomGame, Win, Seed, StartTime, RunTime, Ascension, DreadStreak, BuildId, WasAbandoned, KilledByEncounter, KilledByEvent, Players, Acts, Modifiers, MapPointHistory`。
- **`RunHistoryPlayer`**：`Id`（ulong，即 NetId）、`Character`（ModelId）、`Deck`（`IEnumerable<SerializableCard>`）、`Relics`、`Potions`、`Badges`、`MaxPotionSlotCount`。
- **`SerializableCard`**：`Id`（ModelId?）、`CurrentUpgradeLevel`、`Enchantment`、`Props`、`FloorAddedToDeck`。
- **`CardModel`**：`Type`（`CardType`: None / Attack / Skill / Power / Status / Curse / Quest）、`Rarity`、`Pool`、`ShouldShowInCardLibrary`、`Keywords`、`Tags`、`IsUpgradable`、`IsRemovable` 等 —— 用来实现 R2 的“正式卡池卡”过滤。
- 反编译工具：`ilspycmd`（`dotnet tool install --global ilspycmd`），整包反编译约 21 秒，产出约 3934 个 `.cs`，放在 `C:\Users\noau_\AppData\Local\Temp\opencode\sts2-decomp`（临时目录，不入库）。

## 8. “可贴标的卡”判据（反编译确认）

- `CardModel.Type`（`CardType`）：None / Attack / Skill / Power / Status / Curse / Quest。
- `CardModel.Rarity`（`CardRarity`）：None / Basic / Common / Uncommon / Rare / Ancient / Event / Token / Status / Curse / Quest。
- 卡池（`CardPoolModel`）：角色池 ×6 + `ColorlessCardPool`(66) + `EventCardPool`(32) + `CurseCardPool`(18) + `StatusCardPool`(13) + `TokenCardPool`(39) + `QuestCardPool`(4)，另有 `DeprecatedCardPool` / `DeprivedCardPool` / `MockCardPool`。`CardModel.Pool` 对不在任何卡池的卡会抛 `InvalidProgramException`，不要随便对任意卡取 `.Pool`。
- 样本里出现的特殊卡实测：

| 卡 | 实际模型 | 是否可贴标 |
|---|---|---|
| `NOT_YET` | Ironclad 卡池正式卡（2 费 Skill，Rare，治疗 10，消耗） | ✅ |
| `APPARITION` | `EventCardPool`，Skill，Rarity **Ancient** | ✅ |
| `MAD_SCIENCE` | `EventCardPool`，Attack，Rarity **Event**，`ShouldShowInCardLibrary=false`（图鉴不显示但确实能拿到） | ✅ |
| `INJURY` / `ASCENDERS_BANE` 等 | Type Curse / Rarity Curse | ❌ |
| `WOUND` 等状态牌 | Type Status / Rarity Status | ❌ |
| `SHIV`、`THE_FOOL`、`SOVEREIGN_BLADE` 等 Token 卡（Type 仍可能是 Attack/Skill） | Rarity **Token** | ❌ |
| `BYRDONIS_EGG` 等任务牌 | Type Quest / Rarity Quest | ❌ |

- **判据（建议，写入实现）**：`Type ∈ {Attack, Skill, Power}` 且 `Rarity ∈ {Basic, Common, Uncommon, Rare, Ancient, Event}`（排除 `Token / Status / Curse / Quest / None`）。`ShouldShowInCardLibrary` **不能**当判据（MadScience 为 false 但合法；NotYet 为 true）。
- 回填时：`SerializableCard.Id` 是 `ModelId?`（Category=`CARD`，Entry 如 `STRIKE_IRONCLAD`），用 `ModelDb.GetByIdOrNull<CardModel>(id)` 解析后按上面判据过滤；解析不到（例如来源 Mod 已卸载）则跳过。贴标键用 `ModelId.Entry`。
- 数量参考（0.115.0，`Models.Cards` 中按单行 `base(...)` 统计到 718 张）：Common 120 / Uncommon 268 / Rare 189 / Basic 22 / Ancient 21 / Event 23 / Token 34 / Status 19 / Curse 18 / Quest 4；按类型 Attack 239 / Skill 305 / Power 133 / Status 19 / Curse 18 / Quest 4（少量多行构造函数未计入）。

## 9. 卡面渲染与贴标挂载点（反编译）

- 所有卡面统一用 `NCard`（`MegaCrit.Sts2.Core.Nodes.Cards.NCard`，场景 `res://scenes/cards/card.tscn`），经 `NCard.Create(card, visibility)` 从对象池 `NodePool` 取出**复用**。
- 用到 `NCard` 的界面（`NCard.Create` 调用方 + `NCardGrid`）：
  - 战斗：`NPlayerHand`（手牌）、`NCardPlayQueue`（出牌队列）
  - 静态：`NInspectCardScreen`（检视大图）、`NCardGrid`（`NDeckViewScreen` / `NCardsViewScreen` / `NCardPileScreen`）、`NCardLibraryGrid`（百科图鉴）
  - 选牌：`NCardRewardSelectionScreen`（奖励选牌）、`NMerchantCard`（商店卡牌）、`NChooseACardSelectionScreen`、`NCardGridSelectionScreen`、`NDeckCardSelectScreen` / `NDeckUpgradeSelectScreen` / `NDeckEnchantSelectScreen` 等
  - 其他：`NUpgradePreview` / `NTransformPreview` / `NEnchantPreview`、`NCardBundle`、时间线解锁 `NUnlockCardsScreen`、若干 VFX
- `NCard` 关键成员：
  - `public CardModel? Model { get; set; }`：setter 里 `Reload()` → `ReloadOverlay()`，并触发 `public event Action<CardModel?>? ModelChanged`
  - `public Node OverlayContainer` → 场景节点 `%OverlayContainer`
  - `private Control? _cardOverlay` + `ReloadOverlay()`：官方已有叠加层机制——`AfflictionModel.CreateOverlay()` 或卡片 `HasBuiltInOverlay`（目前只有 `Infection`）提供的 Control 会加到 `OverlayContainer` 下。**我们不加到 `_cardOverlay`，而是自己挂一个独立 Control 到 `OverlayContainer`**，避免互相覆盖。
  - 场景节点名（`%xxx`）：`CardContainer`(Body)、`TitleLabel`、`DescriptionLabel`、`Frame`、`Portrait`、`PortraitBorder`、`AncientBorder`、`TitleBanner`、`EnergyIcon`、`TypePlaque`、`Enchantment`、`OverlayContainer`、`CardVfxContainer`、`Highlight` 等。
- 检视大图：`NInspectCardScreen` 持有单个 `GetNode<NCard>("Card")`（缩放 1.75 → 2.0），切换卡时 `_card.Model = mutableClone` + `UpdateVisuals(PileType.None, CardPreviewMode.Normal)` → 走 `Model` setter 触发 `ModelChanged`。
- **候选实现**：Harmony postfix `NCard._Ready`（或 `NCard.Create`）时给 `NCard` 挂上贴标 Control 到 `OverlayContainer`，订阅 `ModelChanged`（以及 `Visibility`/`Reload` 造成的刷新）按 `Model.Id.Entry` 查表刷新贴标。因为 `NCard` 会被池化复用，**必须跟随 `Model` 变化刷新**，不能只在初始化时设置。
- 运行历史界面（`NDeckHistoryEntry`）用的是 `_cardImage` TextureRect，不是 `NCard` → 历史里的贴标天然不在 v1 范围（正好留给 v2）。
- 手牌 / 出牌队列同样是 `NCard`；按需求（v1 不故意过滤）自然显示即可。
- **实测补充**：`OverlayContainer` 的矩形不是整张卡（锚点挂在它上面会把贴标算到类型牌/插画下沿附近）。贴标应直接挂到 `NCard` 根节点（`Control`，布局尺寸 `NCard.defaultSize = 300×422`，随卡片缩放），锚点按左上/右上计算。
- 实测日志：mod 正常加载；首次扫描 `profile 1: 44 runs, 5 eligible, 85 stamps`（71 张卡：A0 45、A1 10、A2 16，部分卡在多局里被逐级抬高）。
- `ModStorage` 实测落盘路径（ModStorage 按 mod id 生成小写哈希目录）：
  `%APPDATA%\SlayTheSpire2\steam\<SteamID>\mod_data\sts2cardstamp-919202d014a6353a\data\stamps.json`（按账号、本地，不在 Steam 云同步范围内；文件内再按 profile id 分区）。

## 9.1 外观与设置项实现（v0.2.0）

- **贴标外观**：`tools/gen_stamps.ps1`（Windows PowerShell 5.1 + System.Drawing）生成 11 张 128×128 透明 PNG：`assets/stamps/a0.png`–`a10.png`。样式 = 金属外圈 + 彩色珐琅盘 + 白色描边编号（A0–A10）；外圈金属：A0 珍珠银、A1–3 青铜、A4–6 银、A7–9 金、A10 赤金。运行时用 `ModStorage.ReadModFolderBytes("assets/stamps/aN.png")` + `Image.LoadPngFromBuffer` → `ImageTexture` 加载并缓存（免 PCK）。
- **设置项**：依赖 BaseLib（`Alchyr.Sts2.BaseLib` 3.4.10，本地包放 `packages/`，项目根 `nuget.config` 只指向本地源）。`StampConfig : SimpleModConfig`，在 `ModEntry.Initialize` 里 `ModConfigRegistry.Register(ModId, new StampConfig())`。BaseLib 在主菜单注入 “Mod Configuration” 入口（`BaseLibConfig.ShowModConfigInMainMenu` 开启时），里面有 Card Stamp 页面。
  - 配置落盘：`%APPDATA%\SlayTheSpire2\mod_configs\STS2CardStamp.cfg`（BaseLib `ModConfig` 约定）。
  - BaseLib 的 `ModConfig.GetLabelText` 走 `settings_ui` 本地化表（来自 PCK），当前没有 PCK → 所以 `SetupConfigUI` 手写行（`CreateRawTickboxControl` / `CreateRawButtonControl` / `NConfigOptionRow`），文案按 `LocManager.Instance.Language` 内联中/英。
  - `ShowStamps` 切换时触发 `ConfigChanged` → `StampOverlay.RefreshAll()` 遍历场景树刷新所有 `NCard`。
- **manifest**：`version: v0.2.0`，`dependencies: [{ id: BaseLib, min_version: 3.4.10 }]`。

## 9.2 百科页 + PCK 本地化（v0.3.0）

- **工程切换为 `Godot.NET.Sdk/4.5.1`**：为了能写继承游戏 `NSubmenu` 的自定义界面类（需要 Godot 源生成器生成脚本胶水）。`Godot.NET.Sdk` 4.5.1 / `Godot.SourceGenerators` / `GodotSharp` / `GodotSharpEditor` 走 nuget.org（`nuget.config` 里同时保留本地 `packages/` 源；csproj 设 `RestoreConfigFile`）。输出改到 `.godot/mono/temp/...`（已 gitignore）。`project.godot` / `export_presets.cfg` 位于仓库根，非资源目录都放了 `.gdignore`。
- **PCK**：`Godot/Godot_v4.5.1-stable_win64_console.exe --headless --path <repo> --export-pack "BasicExport" <mods>/STS2CardStamp/STS2CardStamp.pck`（已挂进 MSBuild 的 `ExportPck` target，每次 build 自动导出）。内容：`res://STS2CardStamp/localization/{eng,zhs}/{settings_ui,main_menu_ui}.json`。manifest 改为 `has_pck: true`。
- **本地化 key**：
  - `settings_ui`：`STS2CARDSTAMP.mod_title`（BaseLib 配置页标题，消除 `No ...mod_title` 警告）、`STS2CARDSTAMP-SHOW_STAMPS.title`、`STS2CARDSTAMP-RESCAN_HISTORY.title`、`STS2CARDSTAMP-RESCAN.title`、`STS2CARDSTAMP-RESET_PROFILE.title`、`STS2CARDSTAMP-RESET.title`、`STS2CARDSTAMP-SUMMARY.title`、`STS2CARDSTAMP-SCAN_RESULT.title`、`STS2CARDSTAMP-RESET_RESULT.title`、`STS2CARDSTAMP-NO_PROFILE.title`。
  - `main_menu_ui`：`CARD_STAMP.title`（百科底部按钮，`NCompendiumBottomButton.SetLocalization("CARD_STAMP")` 查 `CARD_STAMP.title`）、`STS2CARDSTAMP-PAGE_TITLE.title`、`STS2CARDSTAMP-COLORLESS.title`、`STS2CARDSTAMP-PROGRESS.title`、`STS2CARDSTAMP-ONLY_STAMPED.title`、`STS2CARDSTAMP-EMPTY.title`、`STS2CARDSTAMP-TIERS.title`、`STS2CARDSTAMP-TIERS_NONE.title`。
  - 角色名直接用游戏 `characters` 表：`{POOL_TITLE 大写}.title`（如 `IRONCLAD.title`）；中文等 locale 字体用 `FontManager.GetSubstituteFont(language, FontType)`（`MegaRichTextLabel` 会自动替换字体）。
- **百科入口**：`NCompendiumSubmenu._Ready` postfix 里复制 `%RunHistoryButton`（`NCompendiumBottomButton`，父节点 `BottomRow` 是 HBoxContainer），改名为 `CardStampButton`，`SetLocalization("CARD_STAMP")`，移到 RunHistory 后面，点击时取 `NSubmenu._stack`（反射）→ `stack.GetSubmenuType<CardStampSubmenu>()` → `stack.Push`。
- **自定义子菜单**：`NMainMenuSubmenuStack.GetSubmenuType(Type)` prefix 拦截 `typeof(CardStampSubmenu)`，返回缓存的 `new CardStampSubmenu()`（`Visible=false`，挂在 stack 下；与 BaseLib 注入 NModConfigSubmenu 的方式一致）。
- **卡牌贴标页 `CardStampSubmenu : NSubmenu`**（纯代码构建）：
  - 背景 `ColorRect` → `MarginContainer` → `VBoxContainer`：标题；角色页签（`ModelDb.AllCharacterCardPools` + `ColorlessCardPool`，各自 `AllCards` 过滤 `StampRules.IsEligibleCard`、按卡名排序）；“只看已有贴标”勾选 + 进度行；`ScrollContainer` + 卡片行列表（贴标图标 42px + 卡名 + 已达成档位/提示）。
  - `_Ready` 里先加 `BackButton`（`ui/back_button` 场景的 `NBackButton`）再调 `ConnectSignals()`；`OnSubmenuOpened` 时 `HistoryScanner.EnsureCurrentProfileScanned()` 并重建列表。
  - 卡名用 `CardModel.Title`（本地化）。

## 9.3 百科页最终形态与发布准备（v1.0.0）

- **百科“卡牌贴标”页 `CardStampSubmenu`**：
  - 透明根节点（主菜单背景透出）；顶部 7 个原版 `NSettingsTab` 页签（200×70）；中部 1120px 内容列：半透明面板（`#1E2B30` 50%）+ 底部行（原版 `NLibraryStatTickbox` 勾选框 + 进度）。
  - 滚动：BaseLib `NNativeScrollableContainer`（原版 `NScrollableContainer` + `ui/scrollbar.tscn` 滚动条/渐隐遮罩）。面板是滚动层背后的独立背景，只覆盖内容区：`ScrollTopInset=44 / ScrollBottomInset=52 / ScrollbarGutter=60 + ExtraGap=16`，因此上下留白和滚动条都在面板外。
  - 渐隐遮罩：容器 `Resized` 后改写 `Mask` 的 `GradientTexture2D` 色标（底部 0→1 结束在裁剪边，顶部 24px 渐入；保持 5 个色标供 BaseLib 滚动时改末段 alpha）。
  - 行：`assets/stamps` 贴标图标或空位章（`empty.png`，黑铁金属章无文字）+ `NDeckHistoryEntry`（运行历史同款小卡图标+卡名，悬停放大、点击 `NInspectCardScreen.Open(卡池列表, index)`）+ 已达成档位/提示文字。
  - 图标资源全部走 `ModStorage.ReadModFolderBytes("assets/...")` 读松散 PNG。
- **百科底部按钮**：复制 `RunHistoryButton`，`SetLocalization("CARD_STAMP")`（`main_menu_ui.json` 的 `CARD_STAMP.title`）；独立 `ShaderMaterial`（`hsv.gdshader`：`h=0.30, s=3.0, v=1.1` → 砖红石板）并同步 `_hsv` 字段；图标 `assets/ui/card_stamp_icon.png`（手绘风 “A10” 字标，黑 α≈132 半透明描边，金/珊瑚低饱和配色，`tools/gen_button_icon.ps1` 生成）。
- **原版图标取样**：`submenu_history/stats/trophy_icon.png` 的描边是纯黑 alpha≈128（50%），不是实心黑；配色是低饱和手绘风。
- **数值来源**：`StampRules.MaxAscension` 改为运行时读 `AscensionManager.maxAscensionAllowed`（当前 10）；美术最多到 A10，`StampTextures.Get` 对更高档回退到 A10 图。
- **发布**：manifest `v1.0.0`；`STS2CardStamp/mod_image.png`（256×256）进 PCK（`res://STS2CardStamp/mod_image.png`）；`workshop/upload/` 为 `ModUploader` 工作区（`workshop.json`、`description.txt`、`image.png`、`content/` 由构建 target `StageWorkshopContent` 同步）。

## 10. 待验证清单

1. 手牌 / 出牌队列 `NCard` 的父链识别（v1 是否要在战斗中隐藏贴标）。
2. `ModStorage` 实际落盘路径与按 profile 行为（以及 StS2 多 profile 切换时的表现）。
3. （v2 才需要）联机 `.run`：`players[]` 里本机玩家定位、`ascension` 归属、co-op 进阶。
4. 贴标美术：11 档各档图标/配色（待定）。
