# 2027Timeline 时间轴游戏设计

**Game Jam 首版目标**　先用一个完整关卡验证玩家能否通过观察判断时机，交换两格改变主角的经历，再根据结果修正排列。核心规则已确定，可以开始做原型。首关故事和素材仍待确定，本文不代表功能已经实装。

前四节供策划、美术和程序共同使用。第 5 至 9 节是 Unity 实现建议。第 10 节列出验收场景与待定内容。

## 1 玩法与交互

玩家先观察主角缺席时各个世界的变化，再交换时空的位置，决定主角在什么时刻进入哪个世界。

```
[固定起点] → [格1] → [格2] → [格3] → [格4] → [格5] → [固定终点]
```

### 1.1 排列与观察

- 灰框锁定首尾，不可交换。中间五个时空各占一格，每个时空都有一条贯穿五个时刻的原始时间线。**时空决定看哪个世界，格子位置决定看这个世界的哪个时刻。**
- 单击中间任一格，绿色框标记选中位置，中央场景展示该时空在这个时刻的画面。拖动卡片到另一格松开，两张卡互换，目标卡片平滑移回原位，其余卡片不动。交换后两格都按新位置取画面。
- 拖动时卡片跟随鼠标。建议松在原位、锁定格或空白处时让卡片滑回原位，排列保持不变。

| 操作 | 播放内容 | 主角 |
| --- | --- | --- |
| 底部「↺ 从头预览」 | 从选中时空的第一个时刻播到第五个时刻 | 缺席 |
| 底部「▶ 继续预览」 | 从选中格对应的时刻播到该时空的第五个时刻 | 缺席 |
| 顶部「▶ 运行时间轴」 | 固定起点 → 按玩家排列依次经历五个时空 → 固定终点 | 参与 |

两种预览都只跟随**选中时空自己的时间线**。绿色框随进度移动，卡片顺序不变。预览结束后，绿框和中央画面回到预览前选中的格子。预览中点击另一格可直接切换观察对象。观察期间主角不出现、不触发交互、不获得 flag，也不进行通关判定。

顶部突出「运行时间轴」，右上角预留设置入口。底部预览区用眼睛图标和文字区分用途。预览时在场景角落保留当前时空的图标，让玩家知道绿框移到下一格时仍在看同一个世界。

例如排列为 `[B, C, A, E, D]`，选中第 3 格的 A。继续预览播放 `A3 → A4 → A5`，从头预览播放 `A1 → A2 → A3 → A4 → A5`。两者结束后都回到 A3。正式运行的中段则是 `B1 → C2 → A3 → E4 → D5`。

### 1.2 正式运行与重试

- 每次点击顶部运行按钮，先清空主角的 flag、物品和上次运行状态，再从固定起点出发。保留玩家的排列。
- 每个位置有一个正确时空。进入该位置时若匹配，置位该节点的 flag，影响当前及后续时空。已获得的物品跟随主角跨时空保留，直到本次运行结束。错过机会则不新增 flag，照常往下播。
- 主角抵达固定终点并遇到困难时，检查本次运行的 `requiredFlags`。全部满足才能继续成功故事并通关，否则播放失败演出。多次运行的收获不能合并。
- 玩家可中途停止，也可在失败后返回编辑。两种情况都保留排列，清空运行状态，主角退出画面。

## 2 反馈与美术范围

| 阶段 | 方案 | 制作范围 |
| --- | --- | --- |
| 首版 | 方案一，利用自然时间差 | 让物体的位置或状态说明主角来早了、赶上了还是来晚了。复用同一条场景动画，成功时显示主角获得的物品。无需延长节点或为早到、晚到分别画失败动画。 |
| 核心玩法打磨完成后 | 方案二，强化获得物品的反馈 | 再考虑通用闪光、粒子和获取音效。 |
| 最后优化，可选 | 方案三，时间轴辅助反馈 | 如果试玩表明玩家仍难以复盘，再考虑在对应格上方显示获得的物品图标。 |

为每条时间线设计一个看得见的参照点，保证没有主角时也能判断事件发生的时机。环境、主角、持有物分层播放。普通的错过可以沿用环境动画，特殊动作只为必须表现的交互制作。终点仍需成功、失败两种结果。

## 3 用五把钥匙验证规则

以下是供占位动画和程序联调用的例子，正式首关的故事和答案另定。固定起点展示五道锁，终点要求五把钥匙齐全。每个时空有一条由左向右运动的传送带，一把形状独特的钥匙只在一个时刻经过中央标记。

| 时空 | 第 1 刻 | 第 2 刻 | 第 3 刻 | 第 4 刻 | 第 5 刻 | 成功获得 |
| --- | --- | --- | --- | --- | --- | --- |
| A | 左侧 | 左侧 | 左侧 | **中央** | 右侧 | `KeyA` |
| B | **中央** | 右侧 | 右侧 | 右侧 | 右侧 | `KeyB` |
| C | 左侧 | **中央** | 右侧 | 右侧 | 右侧 | `KeyC` |
| D | 左侧 | 左侧 | 左侧 | 左侧 | **中央** | `KeyD` |
| E | 左侧 | 左侧 | **中央** | 右侧 | 右侧 | `KeyE` |

1. **第一次运行**　排列为 `B C A E D`。第 3 格的 A 还在左边，主角来早了。第 4 格的 E 已到右边，主角来晚了。主角只带着 B、C、D 三把钥匙到终点，余下两道锁打不开。
2. **观察与修正**　回到编辑，选第 3 格继续预览。看到 A4 的钥匙经过中央，但无人接走。再选第 4 格的 E 从头预览，看到它在 E3 经过中央。把 A 拖到 E 上，只有这两格互换。
3. **第二次运行**　排列变成 `B C E A D`。主角从空手开始，依次在 B1、C2、E3、A4、D5 接到钥匙。每把钥匙在接取瞬间从传送带转到主角身上，最终五锁全开。

**跨轮反例**　第一轮用 `B C A E D`，下一轮用 `C B E A D`，分别只能拿到 B、C、D 和 E、A、D。即使两轮合起来见过全部钥匙，两次都应失败。

## 4 首版制作计划

1. 策划从终点困难倒推必要条件，列出每个时空的接取时刻，以及早到、赶上、晚到时玩家分别能看见什么。固定起点应让玩家知道最终要解决什么。
2. 美术先用占位物验证五条等长动画、接取参照点和物品显隐。程序接通互换、两种预览、正式运行、成功与失败、停止与重试。
3. 首次试玩时先不解释答案，观察玩家能否指出是哪一格早了或晚了。看不出方向时先调整运动轨迹和参照点，再决定是否增加提示。

**试排时长**　可先用开场 2 秒、每格 3 秒、终点 3 秒，一次完整运行约 20 秒。交换动画先试 0.2 秒。数值只供排练，试玩后再定。

## 5 Unity 实现建议

沿用轻量 MVC。关卡配置和运行状态存数据，界面和动画负责展示，`LevelController` 统一协调。阶段用 `Choosing → Playing → Settled`，需要通知时用普通 C# 事件或 UnityEvent。先让一个关卡跑通，其他关卡复用代码并替换配置。

### 5.1 模块与目录

```
LevelConfig (ScriptableObject)     ← 关卡配置（Model 的静态部分）
LevelController (MonoBehaviour)    ← 流程总入口（Controller）
  ├─ TimelinePlayer (MonoBehaviour) ← 封装 Animator.Play 节点拼接播放
  ├─ 运行时状态（selections / selectedSlot / currentNode / activeFlags / phase）
  └─ 场景绑定                        ← 轨道 ID 对应 Animator，flag ID 对应物品
SelectionUI (MonoBehaviour)        ← 卡片互换、绿框、预览与正式运行按钮
成功/失败演出                        ← View，由 Controller 在结算时触发
```

```
Assets/_Project/
  Scripts/
    Config/      LevelConfig.cs 及相关可序列化配置类
    Controller/  LevelController.cs, TimelinePlayer.cs
    View/        SelectionUI.cs 等
    Debug/       调试面板等可选内容
  Config/Levels/ 每关的 LevelConfig 资产
  Art/           美术资源（等素材）
```

建议统一命名空间 `TimelineJam`。

### 5.2 配置结构

建议把静态配置与场景实例分开。将 ID 写入 `LevelConfig`，场景里的 `LevelController` 维护 ID 到 Animator 或 GameObject 的对应关系，并引用固定开场、终点与成功失败演出。

```
LevelConfig (ScriptableObject)
├─ levelId                 关卡标识
├─ initialOrder: string[]  五个时空的初始排列
├─ nodes: NodeConfig[]     中间可调整的位置
│   ├─ duration           该节点时长（秒）
│   ├─ correctTimelineId  唯一正确候选的 timelineId
│   └─ flagsToRaise[]     选中正确候选并进入该节点时置位的 flagId
├─ timelines: TimelineConfig[]
│   ├─ id                 时间线 id
│   ├─ displayName        显示名（UI 用）
│   └─ tracks: ElementTrack[]
│       ├─ trackId        查找场景中的 Animator
│       ├─ stateName      要播放的 Animator 状态名
│       └─ layer          Animator 层索引（默认 0）
├─ flagIds: string[]     关卡内可用的 flag ID
└─ requiredFlags[]        通关条件：这些 flag 必须全部为 true（先只支持“全部满足”）
```

### 5.3 配置检查

- `initialOrder` 与各节点的 `correctTimelineId` 都应恰好包含每个时空一次，确保仅靠互换就能排出答案。
- `totalDuration` = 中间五个节点的 `duration` 之和。固定开场和终点故事独立播放，不占原始时间线的五个时刻。
- 每条时间线的完整动画、以及每个元素轨道的动画时长，必须与 `totalDuration` 一致（等长）。
- `duration` 必须为正。`flagIds` 不能重复，`flagsToRaise` 与 `requiredFlags` 只能引用已声明的 ID。必要条件为空、引用缺失或场景绑定缺失时，报告关卡名、节点和对应 ID。
- 若关卡要求唯一解，建议每个节点提供至少一个独有且通关必需的 flag。枚举五个时空的 120 种顺序，按真实通关条件检查解的数量。答案表只用于触发 flag，终点只检查本轮的必要 flag。
- 绑定到 flag 的物体默认应为非激活；关卡开始时由 Controller 统一按“没有 flag”初始化。

## 6 运行时流程

预览属于 `Choosing` 阶段。用 `selectedSlot` 记住玩家选择的格子，用 `currentNode` 表示当前播放进度。仅在载入关卡时从 `initialOrder` 复制出玩家的排列 `selections`。玩家看到的编号从 1 开始，以下伪代码的数组下标从 0 开始。

```
enum Phase { Choosing, Playing, Settled }

SelectSlot(i)                       // 编辑时单击可调整的格子
    if phase != Choosing or i 超出中间五格: return
    停止当前预览
    selectedSlot = i
    绿框移到 i，显示 selections[i] 在时刻 i 的场景

SwapSlots(i, j)                     // 编辑时在另一可调整格子上松开
    if phase != Choosing: return
    if i 或 j 不是可调整格子，或 i == j: 卡片归位并返回
    停止当前预览
    互换 selections[i] 和 selections[j]，按新位置刷新画面

Preview(fromStart)
    if phase != Choosing: return
    if 尚未选中格子: return
    停止之前的预览
    source = selections[selectedSlot]
    start = fromStart ? 0 : selectedSlot
    for i = start .. nodes.Count-1:
        currentNode = i
        绿框移到 i
        播放 source 在时刻 i 的场景片段，不读取其他格子的来源
    仅在本次预览自然结束时恢复 selectedSlot 的绿框和场景画面

ConfirmSelection()
    if phase != Choosing: return
    停止预览，清空本次运行前的角色状态和 activeFlags
    phase = Playing
    StartCoroutine(PlayRoutine())

PlayRoutine()
    显示主角，播放固定起点
    elapsed = 0
    for i = 0 .. nodes.Count-1:
        currentNode = i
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

    // 4) 固定终点
    播放终点故事至主角遇到困难的判定点
    success = requiredFlags 全部在 activeFlags 中
    phase = Settled
    播放成功或失败演出
```

辅助行为：

- `RaiseFlags(ids)` 只把新增的 flag 加入 `activeFlags`。场景里的 `FlagBinding` 按 ID 找到物品。若有接取动作，由动画控制物品图像在本节点内何时出现。
- `ReturnToEditing()`：中途停止或失败后重试时，停止播放并取消待执行的结算，清空 `activeFlags` 和播放进度，隐藏主角与已获得的物品。保留 `selections`，回到 `Choosing`。
- 选错不改变流程节奏，只是缺少对应 flag 带来的后续变化，仍然播到最后一幕再结算。

## 7 动画拼接

- 观察和正式运行使用相同的场景轨道与节点起始时间。第 i 格的起始时间等于它之前所有可调整格子的时长之和。主角、已获得的物品及交互由正式运行单独控制。
- 需要表现接取动作时，逻辑上仍在进入节点时判定 flag，画面上等到物体抵达接取点再切换显隐，避免物品提前出现在主角手中或同时显示两份。
- 每个场景元素一个 Animator（或按需使用 Animator 层），每个元素一条等长动画。
- `TimelinePlayer.PlaySegment(TimelineConfig timeline, float normalizedStart)`：
  - 遍历该时间线的 `tracks`；
  - 跳过未激活/不存在的元素（`activeInHierarchy == false`）；刚因 flag 被激活的物体在本节点调用 `PlaySegment` 时会自然从当前进度开始；
  - 对每个可播放轨道调用 `animator.Play(stateHash, layer, normalizedStart)`；
  - 节点结束时由 `LevelController` 等完 `duration` 后进入下一节点，下一节点会重新用新的 `normalizedStart` 调 `Play`，从而形成节点拼接。
- 元素之间的前后遮挡由场景里的 SpriteRenderer 的 Sorting Layer / Order in Layer 决定，不放在配置逻辑里。
- 建议动画状态之间不要依赖自动过渡；统一由代码 `Play` 指定起始时间，结果更确定。
- 素材约定：各时间线在节点交界处的主角姿势、物体位置要能对齐；如果不对齐会出现跳变，后续可再考虑加过渡策略，目前不预先设计。
- 等美术素材前，可以用占位动画/占位物体先把流程跑通。

## 8 调试与可读性

- `Debug.Log` 关键节点：进入第 i 个节点、所选时间线、是否置位 flag、当前 flag 集合、最终成功/失败。
- 提供只读调试属性：`CurrentNode`、`SelectedTimelines`、`ActiveFlags`。
- 可选 `debugAutoSolve` 勾选框：自动按正确候选选择，便于快速验证全部演出；不要做成复杂工具。
- Inspector 用 `[Header]`、`[Tooltip]` 写清楚字段含义。
- 不用正式的测试框架也可以；若后续逻辑变多，再补纯 C# 的 flag/流程单测。

## 9 协作约定

- 改逻辑前先 `git pull`；每次改动小而集中，commit 信息说清楚。
- Unity 自动生成的 `.meta` 要保留并提交；不要提交 `Library/`、`Temp/`、`Logs/`、`UserSettings/` 等（已在 `.gitignore` 中）。
- 加新关卡优先加配置，不要把节点数量、flag 名、正确时间线写死在 Controller 里。
- 保持结构轻量：新增抽象前先确认它能让代码更好读或更好调试，而不是“以后可能用得上”。

## 10 首版验收与待定内容

| 操作 | 预期结果 |
| --- | --- |
| 选中第五格，从头预览 | 原时空从第一刻播到第五刻。没有主角、交互、flag 或结算。 |
| 选中第三格，分别试两种预览 | 继续预览从第三刻开始，从头预览从第一刻开始。都回到第三格，排列未变。 |
| 预览途中点击另一格或按顶部运行 | 旧预览立即让出控制，不会再覆盖新选择或打断正式运行。 |
| 拖动第三格到第四格，再试拖到锁定格 | 有效交换只改变两格。固定起点与终点保持锁定。 |
| 按第 3 节进行两次失败和一次成功的测试 | 错误不打断流程。前两轮不能合并物品。正确排列只在终点判定一次成功。 |
| 获得物品后中途停止并重播 | 排列保留，物品消失，旧结算取消，主角从固定起点空手出发。 |

**试玩重点**　先不加特效和时间轴物品图标。记录玩家第一次错过接取后调整了哪一格、往哪个方向调，以及从画面中看到了什么依据。

**仍需策划与美术确定**　首关故事、初始排列、各节点时长、正确顺序、flag 列表、终点演出与素材。二倍速、跳过已看开场、跨时空的物品前置条件和更多关卡留到首版验证后再评估。
