# AGENTS.md

本文件记录 `2027Timeline` 这个项目的本地约束。后续修改先读这里，再读 `README.md`、`DESIGN.md` 和当前关卡的设计文档。

## 项目与交付

- Unity 版本：`2022.3.62f3c1`；Unity 工程：`2027TimelineJam/`；当前开发分支：`feat/placeholder-prototype`。
- 小步修改、每次完成一小部分就提交并推送，不要攒一大坨再提交。提交说明要清楚。
- 必须保留并提交 Unity 自动生成的 `.meta`。
- 不提交 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 生成目录（规则见 `.gitignore`）。
- 不要顺手提交与任务无关的 Unity 自动改动，尤其是 `ProjectSettings/ProjectSettings.asset`、`QualitySettings.asset`；除非这次任务明确要改它们。
- 不要改动或删除任务之外的用户文件；覆盖文件前先读当前内容。工作区外/未确认的文件不要碰。
- 临时 Editor 构建脚本不能留在 `Assets/` 里提交：用完备份到系统 Temp 后删除脚本、`.meta` 和空目录。它们只用于离线批量生成 Prefab，不是游戏运行时的一部分。

## UI / UGUI 硬约束

- **UI 必须在 Unity 的 UGUI / Prefab 资产里搭建；运行时代码不能创建 UI 节点。** 禁止在运行时用 `new GameObject`、`AddComponent<...>`、`Instantiate` 等方式拼 UI。
- 运行时视图脚本只做：序列化引用绑定、文本/状态刷新、按钮事件转发、已有节点的显示隐藏和动画参数更新。
- 完整界面必须作为 Prefab 资产存在，场景里只放 Prefab 实例；不要回到运行时拼界面。
- 当前关卡 UI 的 Prefab 结构（`Assets/_Project/UI/Prefabs/`）：
  - `TimelineUI.prefab`：单关 UI 总装，根节点挂 `LevelScreenUI`。
  - `CoverPanel.prefab`：封面屏幕。
  - `RulesDialog.prefab`：玩法弹窗。
  - `GameHudPanel.prefab`：玩法 HUD，根节点挂 `SelectionUI`。
  - `StagePanel.prefab`：中间场景面板，挂 `StagePanelView`。
  - `SlotCard.prefab` / `LockedSlotCard.prefab`：可交换卡片和锁定卡片。
- HUD 的全屏背景放在 `GameHudPanel` 的最底层（`AmbientBackdrop`，核心场景和 UI 在它之上）；背景 Image 挂 `Assets/_Project/UI/Materials/BackdropBlur.mat`，shader 是 `Assets/_Project/UI/Shaders/UIBackdropBlur.shader`（基于 UI/Default 的单 pass 21 抽样高斯模糊，兼容 `RectMask2D`；`_BlurRadius` 是以源贴图像素计的 sigma，默认 6；`_TexelSize` 由 `AmbientBackdropView.Bind` 按当前背景贴图写入）。不要改回相机、RenderTexture 或后处理；原来的颗粒覆盖层 `FrostedGlass` / `FrostedGlassOverlay.png` 已删除。`StageBackground`、`TopPanel`、`BottomPanel`、`BottomPanel/AltRow` 的实底保持透明，只留有用的 UI。直接叠在背景上的 TMP 文字用浅色（`#FCF8ED` / `#E6DCC6` / `#F4CE84`），米黄底卡片/按钮内部仍用深色；`SelectionUI` 里每帧覆盖格数标签颜色和富文本前缀色的地方要同步保持浅色，否则 Prefab 里的 TMP 颜色会被盖回深色。
- 当前总菜单 Prefab（`Assets/_Project/UI/Prefabs/`）：
  - `StartMenuPanel.prefab`：开始菜单，根节点挂 `StartMenuView`；三枚圆形选项 + 左右箭头 + 底部时间轴/游标。
  - `StartMenuOption.prefab`：单个圆形选项按钮；图标由 `StartMenuConfig.options[i].icon` 指定。
- 总菜单和关卡必须是**独立场景**：`Assets/Scenes/StartMenu.unity` 是总菜单场景（Build Settings 第 0 位），`Assets/Scenes/Prototype.unity` 是关卡场景。不要把总菜单挂到关卡 Canvas 里。
- 总菜单 `开始` 加载 `Prototype` 场景；`退出` 结束运行；`设置` 目前只有事件入口，设置面板内容待做。
- 关卡差异必须通过数据资产注入，不要把某一关的标题、规则、图标、场景图写死进 UI 脚本：
  - `LevelConfig`：规则、初始排列、节点时长、flag、风力和结算条件。
  - `LevelPresentation`：封面、规则文案、地点图标、各地点五格场景图（含风夜变体）、读白/失败文案、结算文案。
  - 当前月亮实例：`Assets/_Project/Config/Presentations/MoonPresentation.asset`。
- `LevelScreenUI` 负责封面/HUD/规则弹窗切换；`SelectionUI` 只做玩法 HUD；`CoverView`、`RulesDialogView`、`StagePanelView`、`StartMenuView` 各自只绑定自己的内容。
- 遵循项目既有的 Unity 组织方式和 `TurnJam_26/Assets/HotelUI` 的做法：组件序列化引用放 Prefab/场景里，字体放 `Fonts/`，界面/逻辑分离。
- 字段用 `m_` 前缀；`[SerializeField] private`；中文注释解释“为什么”；模块清晰但不要过度设计。

## 文本与清晰度

- 只用 **TextMeshProUGUI / TMP_Text**，不要使用 legacy `UnityEngine.UI.Text`。
- 字体资源：
  - 标题/封面/读白：`Assets/_Project/UI/Fonts/JournalSerif SDF.asset`（源字体 `JournalSerif.ttf`，OFL）。
  - 正文/卡片/按钮：`Assets/_Project/UI/Fonts/PlaceholderCJK SDF.asset`（源字体 `PlaceholderCJK.ttf`，SimHei，复用自 `TurnJam_26`）。
  - TMP Essential Resources 在 `Assets/TextMesh Pro/`。
- 不要在 UI 里使用 SimHei 没有的箭头/符号（例如 `▶`、`↶`、`▷` 等），会显示方框；按钮用中文文字。
- CanvasScaler 约定：`Scale With Screen Size`，参考分辨率 `1920×1080`，Match `0.5`，`Dynamic Pixels Per Unit = 3`。
- 文字发虚时**先检查 Game 视图的显示设置**：`Low Resolution Aspect Ratios` 必须关闭；否则在高 DPI 的 Scale 下会先以低分辨率渲染再放大。不要为了编辑器缩放去改项目的 TMP/CanvasScaler。
- 当前验证过清晰的 Game 视图状态：`Low Resolution Aspect Ratios = false`，Scale `1.5x` 时实际以 `1464×833` 渲染（此前低分辨率模式是 `976×555` 再放大）。

## 当前月亮关卡（《月亮落下之前》）

- 当前关卡按根目录 `月亮落下之前.html` 和 `时间轴游戏机制与玩家体验.md` 实现；当前原型里不再使用旧的《你怎么没长高》内容。
- 五个地点/时间线 id：`seed`（花园）、`well`（古井）、`stone`（巨人）、`fire`（祭坛）、`gate`（荆棘门）。
- 初始排列：`seed, well, stone, fire, gate`。五个时空共 120 种排列。
- 静夜（风=2）火种撑接下来的 2 格，有 3 解：
  1. `seed, well, fire, stone, gate`
  2. `seed, well, fire, gate, stone`
  3. `seed, fire, well, gate, stone`
- 风夜（风=1）火种只撑接下来的 1 格，只有 1 解：`seed, well, fire, gate, stone`。
- 古井浇水后要再走完一整格，下一格月花才盛开（浇水格之后的第 2 格起才可唤醒巨人）。
- 每次正式运行都会清空上一轮的 flag、物品和结果；排列保留。两轮不能合并通关。
- 失败后按 HTML 停在结算页，不再 2 秒自动回编辑；这是当前行为。旧需求里的自动返回已被当前 HTML 流程替代。
- 观察/预览时旅人缺席，只有自然变化；正式运行才会发生旅人交互、物品变化和通关判定。
- 关卡内拖拽是实时交换：拖动开始时抓住的时间线留在手上（ghost），指针进入另一格就立刻交换数据；被换走的卡片平滑滑入刚空出的格子，空位跟随指针移动，松手后手里的时间线平滑落回空位。不要在松手后才 swap。拖动期间暂时关闭 HorizontalLayoutGroup 并记录各格静止位置，结束后恢复布局；不要为此在运行时创建 UI。

## Flag 持续时间规则

- 每个 flag 可以带持续时间；用户要求“加个持续时间然后每次行动 -1”。当前实现：
  - `duration < 0` 表示永久 flag。
  - `duration > 0` 表示还能撑过多少次后续行动。
  - 在第 `N` 格获得的定时 flag 不在当格结束时扣减；之后每结束一格行动剩余时间减 1；减到 0 自动移除并触发到期规则。
- 当前月亮关卡：
  - `Bud` 到期转为 `Bloom`（`Bud` 持续 1 个后续行动，所以浇水后 2 格月花盛开）。
  - `Fire` 的持续时间取当前风力：静夜 2，风夜 1；在荆棘门成功烧门时消耗移除；到期则自然消失。
  - `Seed / Well / Bloom / Stone / FireTaken / Gate` 为永久进度 flag。
  - 通关要求当前轮的 `Seed / Well / Stone / FireTaken / Gate`；`Bloom` 由 `Stone` 间接要求。
- 到期联动规则在 `LevelConfig.flagExpiryRules` 里配置。

## 总菜单（开始菜单）

- 总菜单是独立场景；选项（当前“开始 / 设置 / 退出”）来自 `StartMenuConfig.asset`，每个选项用 `icon` 指定圆形图标；Prefab 里预留 5 个 `StartMenuOption` 实例，目前启用 3 个，其余隐藏。当前映射：开始 = `MainMenuItems_5`（双竖条圆钮）、设置 = `MainMenuItems_1`（齿轮）、退出 = `MainMenuItems_0`（电源）。素材源 `Assets/_Project/Art/MainMenu/MainMenuItems.png` 已经是切好的 Sprite Multiple（子精灵 `_0`~`_6`，`maxTextureSize 8192`），直接用，不要重复切图。
- 交互：拖拽轮盘已去掉；点击 `Carousel/PreviousButton` / `NextButton`（`MainMenuItems_4` / `_6`）左右循环切换，只有停在中间且吸附完成的选项能点击进入，两侧选项只展示不响应。`StartMenuView` 在 Awake 里绑定这两个 Button。
- 三枚圆形选项紧挨成一组：单枚 `63×63`、`m_optionSpacing = 71`；整排 `Carousel` 默认 `localScale = 1.3`、`anchoredPosition = (0,-360)`（美术要求调大，当前 1.3 倍）。左右箭头 `30×39` 贴在组的两侧（±110，略压进两侧选项的渐隐区）。中间选项 1.08 倍、两侧 0.92 倍；CanvasGroup alpha 都是 1（不再叠加整体变暗，`blocksRaycasts` 始终可挡射线）。不要改回整屏分散排布。注意按钮和箭头的可点区域会随整排一起缩放；如果要更好点又不改外观，需要另加透明命中区。
- 开始菜单场景 `StartMenu.unity` 的 `StartMenuCanvas` 上挂了 `StartMenuLayoutTuner`（`[ExecuteAlways]`，只操作已有 `Carousel`，不创建 UI）：Inspector 暴露 `Row Scale`（Range 0.5–2.5，默认 1.3）、`Row Offset X`（-300–300）、`Row Offset Y`（-520–-180，默认 -360）三个滑杆，用来人工调节这排的大小/位置。`OnValidate` 在 Edit/Play 都立即应用；Edit 模式的改动会记录为场景里的 Prefab 实例覆盖，需要保存场景（Ctrl+S）才会落盘；调好后可以把最终值写回 `StartMenuPanel.prefab`。没有在游戏画面上加可见的 UI 滑条。
- 两侧圆钮的“外半侧逐渐消失”用 `Assets/_Project/UI/Shaders/UIOptionEdgeFade.shader` + `Assets/_Project/UI/Materials/StartMenuOptionFade.mat`：`StartMenuOptionView` 运行时复制材质实例，按选项 offset 设置 `_FadeSide`（左=-1 / 右=1）和 `_FadeStrength`（|offset|，中心 0 不渐隐），`Bind` 时把当前子精灵的 UV 矩形写入 `_UVRect`。左钮左半侧、右钮右半侧从中心到外缘平滑变透明。不要用 `Mask` 或整块遮罩替代；横向进度必须按 sprite 的 UV 矩形算，不能假设 `v.vertex.x` 是按钮本地居中坐标（UGUI 批处理下会让整枚按钮淡没）。
- 人工调侧钮虚实：选中 `StartMenuOptionFade.mat`，调材质面板上的 `Fade Ratio`（`_FadeRatio`，Range 0–1）。标准：**0 = 完全实心（不虚化），1 = 完全透明**；中间值让外侧该比例的宽度做从透明到 `1-ratio` 的过渡，内侧保持 `1-ratio`。当前已调到 `0.8`。`_FadeSide` / `_FadeStrength` / `_UVRect` 已用 `[HideInInspector]` 由脚本内部控制。`StartMenuOptionView.Update` 每帧把源材质的 `_FadeRatio` 抄到运行时材质实例，所以 Play 中拖动也立即生效。旧的 `_FadeWidth` / `_HalfWidth` 字段是历史遗留，不再使用。
- 旧的 `SelectionFrame`（方形轮廓）和 `SelectionPointer`（向下三角）已隐藏，不要再启用；底部操作提示（`Hint` 节点、`StartMenuConfig.hint`、`StartMenuView.m_hint`）已删除，不要恢复。
- 底部 `Timeline`（`MainMenuItems_3`）贴屏幕底、全屏宽，参考高度 82；`Marker`（`MainMenuItems_2`）挂在其下，起始 `anchoredPosition=(0,116)` 相对时间轴左下角，即**中心对齐画面左缘、只露右半边**。背景循环接入后，游标要和背景/前景（同速）用同一个循环进度向右移动，到头瞬间回到最左；目前背景/玩家/前景未接入，游标静止在起点。
- 开始菜单没有关卡 Canvas 或 LevelController；`StartMenuFlow` 只负责选项事件、加载 `Prototype` 场景或退出；设置面板内容待做。
- 当前旧的封面背景、`2027 TIMELINE` 小字和标题“时间轴”仍是占位；新背景/前景/玩家素材到位后再替换。画面结构按策划示意图：标题居中，中间一排 `← 退出 开始 设置 →`，底部时间轴。

## 已确认的缺项（不要误以为已完成）

- 设置面板内容还没做，`设置` 选项只发事件/日志。
- HTML 里的“保存旅照”未接入。
- 正式运行中的旅人逐帧行走/交互动画未接入；当前是地点五格定格场景图 + 读白/物品状态更新。
- HTML 提到的键盘快捷键（Tab/方向键/Space/Esc）未接入 Unity。
- 规则事件仍是月亮关卡专用（`seed/well/stone/fire/gate` 事件和对应 flag）；关卡表现层已数据化，但关卡机制若要换成别的谜题，需要再做通用规则配置或按关卡规则组件。
- 多关卡选择/继续游戏/进度保存还没做；开始菜单的 `开始` 现在只加载 `Prototype`，后续可替换为选关流程。
- HUD 固定 5 张卡片和 5 个槽位标签；若未来关卡不是 5 格，需要准备 Prefab 变体或对应扩展。
- 开始菜单的滚动背景/前景、玩家占位和游标随背景循环同步尚未接入；当前游标静止在起点，旧封面背景/标题仍作占位。

## 工作方式与验证

- 改 UI/PreFab 后，先用 Unity 编辑器/UGUI 资产验证，再进 Play 看实际画面；必要时用 CUA 看用户当前 Unity 窗口，不要只凭截图或记忆猜。
- 改逻辑或构建 Prefab 前先退出 Play，避免在 Play 中删除/重编译脚本造成 domain reload、missing script 和误判；先编译到 0 error，再运行。
- 运行/退出 Play 时如果 MCP 断线，等待几秒重试；不要重新开始替换服务器。用户窗口可能正在操作，不要抢焦点；需要改编辑器视图设置优先查 Unity 内部属性或用 CUA 的只读方式确认。
- 每次改完至少检查 Unity Console 的 error/warning；关键流程（开始菜单箭头切换/仅中间项进入/切场景、封面、规则弹窗、预览、正式运行成功/失败）要实际跑过。
- 用矩阵验证月亮规则：静夜 3 解、风夜 1 解、种子/浇水不可颠倒、火种到期、跨轮清空。
- 保持轻量：不要为了“以后可能用得上”加复杂抽象；但涉及多关卡复用时优先数据驱动和 Prefab 化。
