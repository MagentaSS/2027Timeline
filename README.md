# 2027Timeline

Unity 项目工程位于 [`2027TimelineJam/`](2027TimelineJam/)。

- Unity 版本：2022.3.62f3c1
- 主场景：`Assets/Scenes/SampleScene.unity`
- 原型场景：`2027TimelineJam/Assets/Scenes/Prototype.unity`
- UI 参考：根目录 `月亮落下之前.html`

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 生成目录已通过 `.gitignore` 排除，首次打开工程时由 Unity 自动重建。

## 原型测试

原型场景目前是《月亮落下之前》：界面和场景图按 `月亮落下之前.html` 重做（山谷封面、五格时间线、地点图标、观察徽标/对白、月花/火种栏、风力切换、预览与运行工具栏）。封面、地点图标和 5×5 场景图都存放在 `Assets/_Project/UI/Art/Moon/`。

1. 用 Unity 打开 `2027TimelineJam/Assets/Scenes/Prototype.unity` 并点 Play。
2. 封面点「开始游戏」进入主界面；「怎么玩」打开规则弹窗；主界面右上角「玩法」「封面」可再次打开弹窗或返回封面。
3. 单击任意中间卡片查看该地点在当前格时刻的画面。拖动卡片时时间线留在手上跟随指针；拖到另一格上会立刻交换两格，被换走的卡片滑入刚空出的格子，空位跟着指针走，松手后手里的时间线平滑落入当前空位。两端的「出发」/「归途」锁定，不能交换。
4. 底部「从头预览」从该时空第 1 刻预览到第 5 刻，「继续预览」从选中格对应的时刻预览到第 5 刻；预览没有主角、flag 和结算。
5. 底部可切换「静夜 · 火燃两格 / 风夜 · 火燃一格」。顶部「运行时间轴」正式运行：固定开场 → 按排列经历 5 个地点 → 固定归途 → 成功/失败。运行中可用 1x/2x、暂停、拖动进度条回看或返回排列；每次出发都会清空上一轮的物品、flag 和进度，不会跨轮合并。
6. 初始排列为 `花园 / 古井 / 巨人 / 祭坛 / 荆棘门`。静夜有 3 种通关排法：`花园-古井-祭坛-巨人-荆棘门`、`花园-古井-祭坛-荆棘门-巨人`、`花园-祭坛-古井-荆棘门-巨人`；风夜只有 `花园-古井-祭坛-荆棘门-巨人`。
7. 规则中的时间都按格数计算：古井浇水格之后要再走完一整格，下一格月花才盛开；静夜取到的火能撑后续两格，风夜只能撑一格。古井、祭坛、荆棘门和巨人的判定都由本轮已经拿到的种子/月花/火种决定。
8. flag 带持续时间：每次进入下一格行动结束后剩余时间减 1，减到 0 自动移除；`Bud` 到期会转为 `Bloom`，`Fire` 在荆棘门被消耗或到期消失，其他进度 flag 为永久。`Seed / Well / Stone / FireTaken / Gate` 全部存在才算通关。

当前场景里有 `TimelineCanvas`，CanvasScaler 设为 **Scale With Screen Size**，参考分辨率 `1920×1080`，Match 0.5，Dynamic Pixels Per Unit 3；项目默认分辨率为 1920×1080。界面是 `Assets/_Project/UI/Prefabs/TimelineUI.prefab` 的实例，其下嵌套独立面板。文字统一使用 TextMeshProUGUI 和动态 SDF 字体资产：标题为 `Assets/_Project/UI/Fonts/JournalSerif SDF.asset`（源字体 JournalSerif，OFL），正文/卡片/按钮等小字为 `Assets/_Project/UI/Fonts/PlaceholderCJK SDF.asset`（源字体 SimHei，复用自 TurnJam_26）。TMP Essential Resources 已导入 `Assets/TextMesh Pro/`。`SelectionUI` 只保留序列化引用、刷新与输入转发；进度条由 `ProgressBarView` 负责把点击/拖动换算成时间；场景图由 `LevelController` 的规则状态驱动，不在运行时创建 UI。HTML 的「保存旅照」暂未接入。

## UI 预制件

- `TimelineUI.prefab`：单个关卡的 UI 总装，根节点挂 `LevelScreenUI`，负责封面、HUD、玩法弹窗之间的切换。
- `CoverPanel.prefab`：封面屏幕，`CoverView` 绑定 `LevelPresentation` 的封面图和标题文案。
- `RulesDialog.prefab`：玩法弹窗，`RulesDialogView` 绑定规则标题和正文。
- `GameHudPanel.prefab`：玩法 HUD，根节点挂 `SelectionUI`，只处理时间线、状态文本、按钮和拖拽。
- `StagePanel.prefab`：中央场景面板，`StagePanelView` 负责场景图、观察徽标和读白。
- `SlotCard.prefab` / `LockedSlotCard.prefab`：时间线里的可交换卡片和锁定卡片。
- `Assets/_Project/Config/Presentations/MoonPresentation.asset`：月亮关卡的封面、规则、地点图标、5×5 场景图和对白/结果文案。规则仍放在 `LevelConfig`。
- `StartMenuPanel.prefab`：独立总菜单场景；`StartMenuView` 处理三枚圆形选项按钮的循环切换、只有中间项可点击进入，以及左右箭头和时间轴/游标的绑定。
- `StartMenuOption.prefab`：菜单里的单个圆形选项按钮（当前：开始 / 设置 / 退出；图标由 `StartMenuConfig.options[i].icon` 指定）。
- `Assets/_Project/Config/Menus/StartMenuConfig.asset`：菜单标题、背景和选项文案。

关卡 HUD 的最底部是 `AmbientBackdrop`：用固定的全屏场景图（`LevelPresentation.ambientBackgroundSprite`，当前先用月亮关的 `opening` 图兜底）通过 `RectMask2D` + `AspectRatioFitter` 铺满屏幕并裁切，Image 挂 `Assets/_Project/UI/Materials/BackdropBlur.mat`（`Assets/_Project/UI/Shaders/UIBackdropBlur.shader`，基于 UI/Default 的单 pass 21 抽样高斯模糊，`_BlurRadius` 是以源贴图像素计的 sigma，默认 6）做真正的虚化。它只在核心场景和 UI 之下，不影响场景和 UI；原来的 `FrostedGlass` 覆盖层和 `FrostedGlassOverlay.png` 已删除。`StageBackground`、`TopPanel`、`BottomPanel` 以及 `BottomPanel/AltRow` 原来的实底都已改为透明，只保留标题、按钮、时间格、读数和提示等有用的 UI；直接叠在背景上的 TMP 文字（标题、格数标签、月花/火种状态、意图/提示、时间）改用浅色，米黄底卡片和按钮内部仍是原来的深色字。

## 开始菜单场景

总菜单是独立场景 `Assets/Scenes/StartMenu.unity`，Build Settings 中排在第 0 位，进入 Play 或打包后先看到它。开始菜单场景只挂 `StartMenuPanel` Prefab 实例和 `StartMenuFlow`，不包含关卡 Canvas。`开始` 会加载 `Assets/Scenes/Prototype.unity`，`退出` 会结束运行；`设置` 目前只留了事件入口，设置面板内容待定。选项已换成三枚紧挨在一起的圆形图标按钮（素材来自 `Assets/_Project/Art/MainMenu/MainMenuItems.png` 已切好的子精灵），整排默认放大到 1.3 倍，左右各一个箭头按钮（±110，向中间收了一点并略压进渐隐区）循环切换，只有停在中间的选项能点击进入。`StartMenuCanvas` 上挂有 `StartMenuLayoutTuner`，在 Inspector 的 `Row Scale` / `Row Offset X` / `Row Offset Y` 滑杆里可以手动调这排的大小和位置（Edit 模式改动会存入场景，Play 中也能实时预览）。两侧选项的虚实由 `UIOptionEdgeFade.shader` 控制，CanvasGroup 不再额外变暗；在 `Assets/_Project/UI/Materials/StartMenuOptionFade.mat` 的 `Fade Ratio` 里直接调：0 = 完全实心（不虚化），1 = 完全透明，当前为 0.8；Play 中改也实时生效。底部加了铺满屏幕宽度的时间轴和游标，游标起点中心对齐画面左缘（只露右半边）；背景/前景滚动、玩家和游标随滚动同步尚未接入，旧的封面背景和标题暂作占位。

如果 Game 视图文字发虚，先检查 Game 视图菜单里的 **Low Resolution Aspect Ratios** 是否关闭，以及 Scale 是否过大；项目内的 CanvasScaler 和 TMP 字体不需要为了编辑器缩放而改。

## 文档

- [设计说明](DESIGN.md)：玩法逻辑、轻量 MVC 架构、配置结构与运行时流程。
- [时间轴游戏机制与玩家体验](时间轴游戏机制与玩家体验.md)：月亮落下之前的故事、风夜/静夜规则与玩家体验目标。
- [AGENTS.md](AGENTS.md)：本地协作约束、UGUI/Prefab 规范、关卡与开始菜单约定。
