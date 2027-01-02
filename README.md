# 2027Timeline

Unity 项目工程位于 [`2027TimelineJam/`](2027TimelineJam/)。

- Unity 版本：2022.3.62f3c1
- 主场景：`Assets/Scenes/SampleScene.unity`
- 原型场景：`2027TimelineJam/Assets/Scenes/Prototype.unity`
- UI 参考：根目录 `你怎么没长高.html`

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 生成目录已通过 `.gitignore` 排除，首次打开工程时由 Unity 自动重建。

## 原型测试

原型场景的界面按 `你怎么没长高.html` 的视觉风格重做（米黄纸感、墨绿/金色、中文标题、封面与玩法弹窗、年龄行、七格时间线、观察徽标/对白、月桂/底片栏、预览工具栏）。SVG 图标和封面插画暂用占位色块/文字。

1. 用 Unity 打开 `2027TimelineJam/Assets/Scenes/Prototype.unity` 并点 Play。
2. 封面点「开始游戏」进入主界面；「怎么玩」打开规则弹窗；主界面右上角「玩法」「封面」可再次打开弹窗或返回封面。
3. 单击任意中间卡片查看该时空在当前格时刻的画面；拖动卡片到另一张卡片上松开即可交换。两端的「约定」/「相册」锁定，不能交换。
4. 底部「从头预览」从该时空第 1 刻预览到第 5 刻，「继续预览」从选中格对应的时刻预览到第 5 刻；预览没有主角、flag 和结算。
5. 顶部「运行时间轴」正式运行：固定开场 → 按排列经历 5 个时空 → 固定终点 → 成功/失败。运行中可停止；失败结算显示 2 秒后自动返回编辑界面。两种情况都会保留排列、清空本轮 flag 和物品。
6. 占位关卡按 HTML 里的“你怎么没长高”故事排列：初始为 `取旧照 / 种月桂 / 取底片 / 拍合影 / 装相框`，正确排列为 `种月桂 / 取旧照 / 取底片 / 拍合影 / 装相框`（把第 1 格的取旧照与第 2 格的种月桂交换）。每次运行只计算本轮拿到的钥匙，不会跨轮累计。

当前场景里有 `TimelineCanvas`，CanvasScaler 设为 **Scale With Screen Size**，参考分辨率 `1920×1080`，Match 0.5，Dynamic Pixels Per Unit 3；项目默认分辨率为 1920×1080。界面是 `Assets/_Project/UI/Prefabs/TimelineUI.prefab` 的实例（`SlotCard.prefab` / `LockedSlotCard.prefab` 为重复元素）。文字统一使用 TextMeshProUGUI 和动态 SDF 字体资产：标题为 `Assets/_Project/UI/Fonts/JournalSerif SDF.asset`（源字体 JournalSerif，OFL），正文/卡片/按钮等小字为 `Assets/_Project/UI/Fonts/PlaceholderCJK SDF.asset`（源字体 SimHei，复用自 TurnJam_26）。TMP Essential Resources 已导入 `Assets/TextMesh Pro/`。`SelectionUI` 只保留序列化引用、刷新与输入转发，不再运行时创建 UI。HTML 里的播放速度切换、可拖动时间进度条、暂停和保存合影暂未接入当前控制器。

## 文档

- [设计说明](DESIGN.md)：玩法逻辑、轻量 MVC 架构、配置结构与运行时流程。
