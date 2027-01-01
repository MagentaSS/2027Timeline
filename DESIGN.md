# 2027Timeline 设计说明

> 状态：草案。UI、具体关卡数量、美术资源仍待策划/美术确认。
> 目的：给程序、策划和协作的 AI 一个统一的实现口径。原则是**简单、好读、好调试**，不为架构而架构。

## 1. 玩法概述

- 关卡的时间轴被切分成 N 个**时间节点**（按顺序播放）。
- 每条**时间线**都提供一段贯穿全部节点的完整动画；每个节点位置都可以从不同时间线中选一个候选片段。
- 玩家一次性为所有节点选好来源时间线，然后统一播放，拼成一条故事。
- 每个节点有且只有一个**正确候选**。
- 进入节点 i 时：
  - 如果玩家选的正是该节点的正确候选，就置位该节点配置的 **flag**；
  - 否则不置位任何 flag，但继续往下播，不中断。
- flag 是布尔量，全局生效，从被置位的那一刻起，影响**当前节点及后续节点**的画面/互动，不会追溯改变已播过的节点，并持续到关卡结束。
- flag 为 `true` 表示对应物体存在/显示（例如主角手里多出长矛），为 `false` 表示不存在/不显示。
- 无论中间选对选错，都会走到最后一幕。所有节点播完后，检查通关条件（需要满足的 flag 是否都满足）：
  - 满足 → 主角正常完成最终节点的事件（成功）；
  - 不满足 → 失败演出（例如 BOSS 一巴掌把主角拍死）。
- 游戏有多个关卡，规模可变；每关使用同一套代码，只换配置。

## 2. 设计原则

采用**轻量 MVC + 数据驱动 + enum 状态 + 简单事件**：

- **MVC**
  - **Model**：`LevelConfig` 配置数据 + 运行时状态（各节点选择、已置位 flag、当前节点、当前阶段）。纯数据，不操作 UI 和动画。
  - **View**：`SelectionUI`、场景动画表现（Animator）、成功/失败演出、调试显示。只负责展示和转发玩家操作。
  - **Controller**：`LevelController` 是唯一流程入口，协调 Model 更新与 View 刷新。
- **数据驱动**：节点表、时间线、flag、通关条件都放在 ScriptableObject 配置里，不写死在代码中。
- **state 用 enum**：`Choosing → Playing → Settled`。不写独立状态类。
- **事件/回调**：需要时用普通 C# event / UnityEvent；不搞全局事件总线。
- **有意不做**：接口层、抽象工厂、依赖注入、通用条件树、泛型框架、服务定位器。只有确实需要时才加。
- 核心目标是可读、可调试、Jam 期间能快速改需求。

## 3. 模块划分

```
LevelConfig (ScriptableObject)     ← 关卡数据（Model 的静态部分，只存 id / 时长 / 规则）
LevelController (MonoBehaviour)    ← 流程总入口（Controller）
  ├─ TimelinePlayer (MonoBehaviour) ← 封装 Animator.Play 节点拼接播放；持有元素绑定
  ├─ 运行时状态（selections / activeFlags / phase / currentNode）
  └─ flagBindings (场景侧)          ← flagId → GameObject[]，由 Controller 应用显隐
DebugSelectionPanel (MonoBehaviour) ← 临时调试 View（等策划的真实 UI 再做）
成功/失败演出                        ← View，由 Controller 在结算时触发
```

说明：**ScriptableObject 资产不保存场景物体引用**（Animator / GameObject 引用在资产里无法可靠持久化），
所以 `LevelConfig` 只放 id 和数据；`TimelinePlayer` 上的 `elementBindings` 把 `elementId` 映射到场景 `Animator`，
`LevelController` 上的 `flagBindings` 把 `flagId` 映射到场景物体。这些绑定都挂在关卡场景里，换关卡只换场景和配置。

## 4. 建议目录

```
Assets/_Project/
  Scripts/
    Config/      LevelConfig.cs 及相关可序列化配置类
    Controller/  LevelController.cs, TimelinePlayer.cs
    View/        DebugSelectionPanel.cs（临时）；正式 UI 确定后再加
    Debug/       调试面板等可选内容
  Config/Levels/ 每关的 LevelConfig 资产（如 PrototypeLevel.asset）
  Animations/    每条时间线、每个元素的动画资源（含占位）
  Art/           美术资源（目前只有占位白块）
Scenes/          关卡场景（目前有 SampleScene 和 Prototype）
```

建议统一命名空间 `TimelineJam`。

## 5. 配置结构

```
LevelConfig (ScriptableObject)
├─ levelId                 关卡标识
├─ nodes: NodeConfig[]
│   ├─ duration           该节点时长（秒）
│   ├─ correctTimelineId  唯一正确候选的 timelineId
│   └─ flagsToRaise[]     选中正确候选并进入该节点时置位的 flagId
├─ timelines: TimelineConfig[]
│   ├─ id                 时间线 id
│   ├─ displayName        显示名（UI 用）
│   └─ tracks: ElementTrackConfig[]
│       ├─ elementId      元素 id（对应场景侧绑定）
│       ├─ stateName      要播放的 Animator 状态名
│       └─ layer          Animator 层索引（默认 0）
└─ requiredFlags[]        通关条件：这些 flag 必须全部为 true（先只支持“全部满足”）
```

场景侧绑定（不放进 ScriptableObject 资产）：

```
TimelinePlayer.elementBindings:  ElementBinding[]  { elementId -> Animator }
LevelController.flagBindings:    FlagBinding[]     { flagId -> GameObject[] targets }
```

配置约定：

- `totalDuration` = 所有 `nodes[].duration` 之和。
- 每条时间线的完整动画、以及每个元素轨道的动画时长，必须与 `totalDuration` 一致（等长）。
- `flagId` 在关卡内唯一；`flagsToRaise`、`requiredFlags` 中的 id 应当在 `LevelController.flagBindings` 里有对应绑定（找不到时打 warning 便于排查）。
- 为保证“唯一解”与 flag 判定一致：每个节点的正确选择应当至少贡献一个被 `requiredFlags` 要求、且错误选择不会产生的 flag（通常每个节点给一个独有 flag）。否则可能出现节点选错但最终条件仍被满足的情况。
- 绑定到 flag 的物体默认应为非激活；关卡开始时由 Controller 统一按“没有 flag”初始化。

## 6. 运行时流程

```
enum Phase { Choosing, Playing, Settled }

SelectNode(nodeIndex, timelineId)   // 仅在 Choosing 阶段有效
    selections[nodeIndex] = timelineId

ConfirmSelection()                  // 暂定必须每个节点都选了才能确认
    if phase != Choosing: return
    if 有节点未选择: return
    phase = Playing
    StartCoroutine(PlayRoutine())

PlayRoutine()
    elapsed = 0
    for i = 0 .. nodes.Count-1:
        node = nodes[i]
        chosen = selections[i]

        // 1) 先置 flag，让“当前节点”的画面就能体现变化
        if chosen == node.correctTimelineId:
            RaiseFlags(node.flagsToRaise)

        // 2) 播放该节点片段
        TimelinePlayer.PlaySegment(timeline[chosen], elapsed / totalDuration)

        // 3) 等待该节点时长
        yield WaitForSeconds(node.duration)
        elapsed += node.duration

    // 4) 结算
    success = requiredFlags 全部在 activeFlags 中
    phase = Settled
    播放成功或失败演出
```

辅助行为：

- `RaiseFlags(ids)`：已置位的 flag 不重复处理；新置位的加入 `activeFlags`，并激活对应 `FlagBinding.targets`；打日志/触发可选事件。
- 运行期间不会清除单个 flag；只有 `Restart()` 会清空。
- `Restart()`：停止播放协程；清空选择、`activeFlags`、当前节点；把所有 `FlagBinding.targets` 设为非激活；`phase = Choosing`。
- 选错不改变流程节奏，只是缺少对应 flag 带来的后续变化，仍然播到最后一幕再结算。

## 7. 动画拼接

- 每个场景元素一个 Animator（或按需使用 Animator 层），每个元素一条等长动画。
- `TimelinePlayer.PlaySegment(TimelineConfig timeline, float normalizedStart)`：
  - 遍历该时间线的 `tracks`；
  - 跳过未激活/不存在的元素（`activeInHierarchy == false`）；刚因 flag 被激活的物体在本节点调用 `PlaySegment` 时会自然从当前进度开始；
  - 对每个可播放轨道调用 `animator.Play(stateHash, layer, normalizedStart)`；
  - 节点结束时由 `LevelController` 等完 `duration` 后进入下一节点，下一节点会重新用新的 `normalizedStart` 调 `Play`，从而形成节点拼接。
- 元素之间的前后遮挡由场景里的 SpriteRenderer 的 Sorting Layer / Order in Layer 决定，不放在配置逻辑里。
- 建议动画状态之间不要依赖自动过渡；统一由代码 `Play` 指定起始时间，结果更确定。
- 素材约定：各时间线在节点交界处的主角姿势、物体位置要能对齐；如果不对齐会出现跳变，后续可再考虑加过渡策略，目前不预先设计。
- Spritesheet 切图约定：所有切出来的部件子物体必须使用**一致的画布尺寸和一致的中心/轴心（pivot）**，叠加时才能正确重合；不要按各自包围盒单独紧裁或单独居中。
- 等美术素材前，可以用占位动画/占位物体先把流程跑通。

## 8. 调试与可读性

- `Debug.Log` 关键节点：进入第 i 个节点、所选时间线、是否置位 flag、当前 flag 集合、最终成功/失败。
- 提供只读调试属性：`CurrentPhase`、`CurrentNodeIndex`、`SelectedTimelines`、`ActiveFlags`、`LastSuccess`。
- 可选 `debugAutoSolve` 勾选框：自动按正确候选选择，便于快速验证全部演出；不要做成复杂工具。
- Inspector 用 `[Header]`、`[Tooltip]` 写清楚字段含义。
- 不用正式的测试框架也可以；若后续逻辑变多，再补纯 C# 的 flag/流程单测。

## 9. 协作约定

- 改逻辑前先 `git pull`；每次改动小而集中，commit 信息说清楚。
- Unity 自动生成的 `.meta` 要保留并提交；不要提交 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等（已在 `.gitignore` 中）。
- 加新关卡优先加配置，不要把节点数量、flag 名、正确时间线写死在 Controller 里。
- 保持结构轻量：新增抽象前先确认它能让代码更好读或更好调试，而不是“以后可能用得上”。

## 10. 当前原型（占位）

- 场景：`2027TimelineJam/Assets/Scenes/Prototype.unity`（不动 `SampleScene`）。
- 占位关卡：3 个节点（各 1 秒），时间线 A / B，正确解 `A → B → A`；占位媒体在 `Assets/_Project/Animations/Placeholder` 与 `Art/Placeholder`，正式美术到位后替换即可。
- flag：`flag_0_spear` → 长矛（带动画），`flag_1_shield` → 护盾，`flag_2_crown` → 皇冠；`requiredFlags` 为三者全部。
- 临时 View：`DebugSelectionPanel`（IMGUI 调试面板，仅测试用，不是正式 UI）。
- 已验证：未选完不能确认；`A-B-A` 成功；`B-B-A` 仍走完 3 个节点但结算失败；`Restart()` 清空选择和 flag 并复位物体。

## 11. 待确认 / 待补充

- UI 布局和交互（选择界面、重选/重播按钮等）——等策划。
- 具体关卡数量、每关节点数量与时长、时间线数量、flag 列表、正确候选表——等策划/美术。
- 成功/失败演出的具体形式与资源。
- 是否需要更多通关条件形式（目前只有“requiredFlags 全部满足”）。
- 最终节点事件动画与结算演出的边界（先按“播完最后节点后由 Controller 触发成功/失败演出”实现）。
