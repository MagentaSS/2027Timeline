# 2027Timeline

Unity 项目工程位于 [`2027TimelineJam/`](2027TimelineJam/)。

- Unity 版本：2022.3.62f3c1
- 主场景：`Assets/Scenes/SampleScene.unity`
- 原型场景：`2027TimelineJam/Assets/Scenes/Prototype.unity`

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 生成目录已通过 `.gitignore` 排除，首次打开工程时由 Unity 自动重建。

## 原型测试

当前占位关卡按设计说明中的“五把钥匙”例子搭建：

1. 用 Unity 打开 `2027TimelineJam/Assets/Scenes/Prototype.unity` 并点 Play。
2. 单击任意中间卡片查看该时空在当前格时刻的画面；拖动一张卡片到另一张卡片上松开即可交换。两端的 `START` / `END` 锁定，不能交换。
3. 底部 `From Start Preview` 从该时空第 1 刻预览到第 5 刻，`Continue Preview` 从选中格对应的时刻预览到第 5 刻；预览没有主角、flag 和结算。
4. 顶部 `Run Timeline` 正式运行：固定开场 → 按排列经历 5 个时空 → 固定终点 → 成功/失败。运行中可 `Stop`；失败结算显示 2 秒后会自动返回编辑界面。两种情况都会保留排列、清空本轮 flag 和物品。成功后可手动点 `Return to Edit`。
5. 占位关卡初始排列为 `B C A E D`，正确排列为 `B C E A D`（把第 3 格的 A 与第 4 格的 E 交换）。每次运行只计算本轮拿到的钥匙，不会跨轮累计。

界面是运行时生成的临时原型（英文标签便于占位字体显示）；场景里已有 `TimelineCanvas`，CanvasScaler 设为 **Scale With Screen Size**，参考分辨率 `1920×1080`，项目默认分辨率为 1920×1080。正式 UI 和美术待策划/美术确定后替换。

## 文档

- [设计说明](DESIGN.md)：玩法逻辑、轻量 MVC 架构、配置结构与运行时流程。
