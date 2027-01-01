# 2027Timeline

Unity 项目工程位于 [`2027TimelineJam/`](2027TimelineJam/)。

- Unity 版本：2022.3.62f3c1
- 主场景：`Assets/Scenes/SampleScene.unity`

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 生成目录已通过 `.gitignore` 排除，首次打开工程时由 Unity 自动重建。

## 原型测试

当前有一个占位关卡：`2027TimelineJam/Assets/Scenes/Prototype.unity`。

1. 用 Unity 打开该场景并点 Play。
2. 为每个节点选一条时间线，然后点 `Confirm`；也可以勾选 `Debug Auto-Solve` 让它自动选正确答案。`Restart` 重置。
3. 占位关卡的正确解是 `A → B → A`；任意选错仍会播完，但最终显示 `RESULT: FAILURE`。

调试面板只是临时 View，正式 UI 等策划方案确定后再做。

## 文档

- [设计说明](DESIGN.md)：玩法逻辑、轻量 MVC 架构、配置结构与运行时流程。
