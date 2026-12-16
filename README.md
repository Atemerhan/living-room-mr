# 客厅战场与游乐园 · Living Room MR

[![License: MIT](https://img.shields.io/badge/License-MIT-10b981.svg)](./LICENSE)
[![Unity 6 LTS](https://img.shields.io/badge/Unity-6000.0.66f2-000000.svg?logo=unity)](https://unity.com/)
[![Meta Quest MR](https://img.shields.io/badge/Meta%20Quest-MRUK%20%2B%20Passthrough-0081FB.svg)](https://developers.meta.com/horizon/)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](./CONTRIBUTING.md)

**[简体中文](./README.md) · [English](./README_EN.md) · [MVP 验证记录](./docs/mvp-validation.md) · [贡献指南](./CONTRIBUTING.md)**

把真实客厅变成一张可以建造的地图。在茶几上摆一座塔，在地板上留出敌人的行进路线，再沿着家具边缘搭一条迷你过山车。项目使用 Unity 和 Meta Quest Passthrough，通过房间扫描、手势建造和塔防模拟，把真实空间变成关卡的一部分。

![玩法概念图。房间内有桌面塔、沿地板移动的虚拟敌人、沙发障碍和规划中的过山车](docs/images/room-overview.svg)

*图 1 · 房间布局与玩法概念。过山车属于开发路线图，桌面模式已接入三波战斗。*

[快速运行](#快速运行) · [项目架构](#项目架构) · [Quest 接线步骤](#quest-接线步骤) · [建造规则](#建造规则) · [塔防与物理](#塔防与物理) · [开发路线图](#开发路线图) · [故障排查](#故障排查)

## 当前进度

| 模块 | 仓库中的内容 | 接下来做什么 |
|---|---|---|
| 房间映射 | MRUK 适配器，地板三角化，墙和家具碰撞体，桌面识别 | Quest 真机调校，补齐权限 UI 和重新扫房恢复流程 |
| 自由建造 | 桌面模拟、主副手输入、贴面与边界校验、房间更新后标记待重新摆放 | 建筑菜单、移动已放建筑、撤销、手柄回退 |
| 塔防 | 桌面三波回合、格网预览、开战 NavMesh 校验、基地扣血、塔自动索敌、直接和范围命中 | Quest 实机回合验证、资源和升级 |
| 游乐园 | 轨道与安全设计在路线图中 | 模块化轨道、支撑柱、小车、坐姿乘坐 |
| 保存 | 已定义构建数据的扩展方向 | Spatial Anchor、本地存档、加载时校验 |

## 快速运行

1. 克隆本仓库，在 Unity Hub 中选择 **Add project from disk**，选中含 `Packages` 和 `ProjectSettings` 的仓库根目录。桌面项目固定 Unity **6000.0.66f2**，使用内置 3D 渲染、AI、物理和 IMGUI 模块。
2. 打开 **Living Room MR → Open Desktop Build Demo**，点击 **Play**。也可以将 `Assets/LivingRoomMR` 导入自己的项目，使用同一菜单。
3. 准备阶段按住左键拖动，**R** 旋转，松手尝试放置，**Esc** 取消。左上角显示失败原因。青色粗线表示现有路线，黄色细线表示候选路线。战斗时点击 **Restart** 可立即回到空房间。
4. 在路线旁摆几座塔，点击 **Start waves**。程序烘焙实际 NavMesh 并验证入口、基地和完整路径，通过后连续生成 3、4、5 只敌人。每只漏怪扣 1 点基地生命，基地初始 10 点。第三波结束后显示 Victory 或 Defeat。
5. 对比两局：第一局空场开战观察漏怪和失败，第二局在必经路线旁密集布塔观察拦截和胜利。桌面专用层 27 为敌人，28–30 为地板、家具和建筑。

### 路线预览的三个例子

![桌面路线预览规则示意图](docs/images/route-preview.svg)

*图为规则示意。坐标为桌面场景世界 X/Z，单位为米。*

| 在准备阶段移动预览 | 预期反馈 |
|---|---|
| 放到左侧桌面中央 | Route unchanged。高处塔不阻挡地面小兵。 |
| 朝向保持初始 0°，移到沙发南侧约 (0.45, −1.30) | 黄色候选线绕开塔，占用格网用例的路径从 48 个格点变为 58 个。 |
| 盖住红色入口中心约 (−1.85, −0.65) | Entry blocked，入口出现黄色竖线，松手不会放置。 |

候选路线按 10 cm 网格做四邻域搜索，将敌人半径计入障碍。占用范围或朝向变化时刷新候选线，已放建筑变化时刷新基准线。格网通过后，开战时仍以实际 NavMesh 的完整路径为准。桌面投影专用于固定房型，Quest 端还需要根据扫描边界构造相应格网。

### 建议版本

| 组件 | 选择 |
|---|---|
| Unity | 新项目用 Unity 6 LTS。Meta XR v203 的 Core SDK 和 MRUK 最低要求是 `6000.0.66f2`。留在 Unity 2022.3 的项目可以先导入通用脚本，Quest 适配需要选择与编辑器兼容的一套旧版 SDK，并重新验证 API。 |
| Meta | Meta XR Core SDK、MR Utility Kit。Quest 平台运行使用 OpenXR 启动配置和 Meta XR 功能组。 |
| Android | 在 Unity Hub 里安装 Android Build Support、SDK、NDK 和 OpenJDK。使用 Meta Project Setup Tool 检查 Android 设置。 |
| 路径 | Unity AI Navigation 中的 `NavMeshSurface`。敌人脚本使用 Unity 的 `NavMeshAgent`。 |
| 输入与物理 | 桌面脚本支持旧 Input Manager 或 Unity Input System。Quest 脚本用 `OVRHand`。XRI 可接菜单和手柄。碰撞、扫掠和动力学使用 Unity 内置 PhysX。 |

[Meta v203 版本说明](https://developers.meta.com/vr/downloads/package/meta-xr-platform-sdk/203.0/) · [Meta Unity 项目设置](https://developers.meta.com/vr/documentation/unity/unity-project-setup/) · [Unity AI Navigation](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/api/Unity.AI.Navigation.NavMeshSurface.html)

## 项目架构

```mermaid
flowchart TD
    A["Bootstrap · XR Rig / Passthrough / 权限"] --> B["MRUK · 加载已扫描房间"]
    B --> C["MetaRoomAdapter · 地板、桌面、家具与墙"]
    D["桌面模拟房间"] --> E["BuildSurface · 支撑面与边界"]
    C --> E
    F["鼠标 / OVRHand"] --> G["BuildController · 预览、吸附、旋转、提交"]
    E --> G
    G --> H["BuildingsRoot · 虚拟建筑"]
    C --> I["NavMeshSurface · 地板导航"]
    I --> J["EnemyEntry / EnemyWalker · 入口与基地"]
    G --> R["DesktopRoutes · 当前路线与候选路线"]
    R --> T["DesktopRound · 准备 / 三波 / 结算 / 重开"]
    T --> I
    H --> K["DefenseTower · 索敌和弹体"]
    J --> K
    H -. "规划" .-> L["轨道节点、支撑结构与乘坐"]
```

| 场景职责 | 管理对象 | 加载与退出 |
|---|---|---|
| `Bootstrap`（建议组装） | 唯一 XR Rig、Passthrough、权限提示、输入路由和暂停 | 启动后常驻。场景权限未获准或当前房间缺少地板时维持等待状态。 |
| `RoomSession`（建议组装） | MRUK 适配器、房间代理、建筑根节点、NavMesh、当前回合 | 房间就绪后开放建造，导航就绪后开放战斗。房间失效时取消预览、暂停波次并移除导航数据。 |
| `BuildSandbox`（菜单生成） | 模拟房间、鼠标输入和建筑预览 | 直接从编辑器菜单进入，适合先排除 SDK 与房间扫描变量。 |

```text
Assets/LivingRoomMR/
├── Editor/               桌面演示菜单
└── Runtime/
    ├── Build/            建筑定义、左右手／鼠标共用的建造控制器
    ├── Room/             支撑面边界检测、凹多边形三角化
    ├── Meta/             MRUK 房间代理和 OVRHand 适配
    ├── Combat/           寻路、索敌、弹体、范围效果与可倒塌道具
    └── Demo/             桌面建造演示和临时图元
docs/images/              可直接在仓库首页查看的原理图
```

### 数据与状态归属

- `BuildDefinition` 是设计数据，保存预制体、稳定 ID、占用尺寸、预览预制体和允许的支撑面。后续的成本和升级配方也可从定义出发。
- 房间几何以 MRUK 当前会话为准。游戏只读扫描数据，并生成自己的碰撞代理。建筑实例挂在缩放为 1 的 `BuildingsRoot`。
- 建造、查看、乘坐属于输入状态。准备、战斗、结算属于回合状态。将这两组状态分开，乘坐时就能继续观察战斗，也可以在房间失效时独立暂停模拟。
- 跨会话保存计划记录房间基准锚点 UUID、建筑定义 ID、相对位姿、等级和样式。读档时先等待锚点定位，再使用当前房间代理重新检查每个建筑。对支撑缺失或被新家具挡住的建筑提供重新摆放入口。 [Meta Spatial Anchors](https://developers.meta.com/vr/documentation/unity/unity-spatial-anchors-persist-content/)

## Quest 接线步骤

1. **安装 Meta 包并配置 Android。** 安装 Core SDK、MRUK 和 Unity OpenXR。打开 Android 平台的 Meta XR 功能组，运行 Meta Project Setup Tool。启用 `LIVING_ROOM_META` 编译符号。若要在当前桌面编辑器目标下挂载并编辑 Meta 组件，也在该目标配置同一个符号。
2. **配置一套 XR Rig。** 放入 `OVRCameraRig`，启用 Passthrough 与手部追踪。添加 MRUK，在设备上把数据源设置为 **Device** 并启用 **Load Scene on Startup**。使用 headset 在系统里完成 **Space Setup**，配置和授予 Scene 权限。可以用 MRUK 的模拟房间做编辑器接线测试。 [MRUK 入门](https://developers.meta.com/vr/documentation/unity/unity-mr-utility-kit-gs/) · [空间数据权限](https://developers.meta.com/vr/documentation/unity/unity-spatial-data-perm/)
3. **配置 Layer。** 在 Tags and Layers 创建 `RoomFloor`、`RoomObstacle`、`Building`、`Enemy`。同一批代理只由一个系统生成，避免射线命中重复碰撞体。
4. **连接房间和建造脚本。** 把 `MRUK`、`BuildController` 和两个房间层索引绑定到 `MetaRoomAdapter`。将 `BuildingsRoot`、射线层、占位层、已放建筑层和初始建筑定义绑定给 `BuildController`。通过 **Create → Living Room MR → Build Definition** 创建定义。
5. **检查建筑预制体。** 根节点比例为 1，Pivot 位于占用盒**底部中心**，`Size` 按米填写，已放建筑使用非 Trigger Collider。预览预制体只需要渲染组件，可用支持 `_BaseColor` 或 `_Color` 的材质。留空时显示尺寸盒。
6. **连接手部输入。** `MetaPinchInput` 绑定主手 `OVRHand`、Builder 和 Room。副手可选，主手持有建筑时，副手食指捏一下旋转 90°。系统手势、指针追踪丢失或应用失焦时取消当前拖拽。恢复后先松手再开始。
7. **接通菜单和房间事件。** 菜单开始独占指针时调用 `SetUiCaptured(true)`，结束时调用 `SetUiCaptured(false)`。给 MetaRoomAdapter.entries 绑定本房间的 EnemyEntry，导航模式下把 NavMeshSurface 拖入 navigation。适配器在更新时停用旧入口和敌人、移除导航并暂存新代理。用 `RoomReady` 开放房间内容。权限拒绝、空扫描和等待期间的提示由启动界面接入，当前包提供代理就绪与失效事件。

| Inspector 字段 | 推荐配置 | 校验方法 |
|---|---|---|
| `MetaRoomAdapter.floorLayer` | `RoomFloor` 索引 | 地板射线能命中，边界跟随已扫描轮廓 |
| `MetaRoomAdapter.obstacleLayer` | `RoomObstacle` 索引 | 桌面能放塔，沙发体积能挡住射线 |
| `BuildController.rayMask`、`occupancyMask` | `RoomFloor` + `RoomObstacle` + `Building` | 既有建筑和家具能阻挡，空地可建 |
| `BuildController.buildingLayer` | `Building` 索引 | 已放建筑碰撞体进入 `Building` 层 |
| `EnemyEntry.baseApproach` | 基地旁边的地板点 | 入口到该点返回 `PathComplete` |
| `DefenseTower.enemyLayers` | `Enemy` | 塔能找到进入范围的虚拟敌人 |

## 建造规则

![建造占位图。左侧建筑底面完整落在桌面内，右侧建筑旋转后跨出桌沿](docs/images/placement-check.svg)

*图 2 · 预览中心落在桌面只是第一步。旋转后的占用盒和边缘余量必须完整落在可建区域内。*

```mermaid
flowchart LR
    A["主手捏住 / 左键按下"] --> B["射线取第一个物理命中"]
    B --> C["检查支撑类型与表面法线"]
    C --> D["局部坐标吸附和 90° 旋转"]
    D --> E["校验占用盒、边界与重叠"]
    E --> F["显示绿色或红色预览"]
    F --> G["松手时重新查询"]
    G -->|校验通过| H["生成建筑并触发 Placed"]
    G -->|校验失败| I["收起预览"]
    F -->|失踪、失焦、菜单或取消| I
```

- **网格**跟随支撑面的局部 XZ 坐标，默认步长为 5 cm。
- **边界**同时检查建筑占用盒四角和房间边界线。凹形房间的缺口可能穿过底面，即使四角都在房间内也会拒绝。
- **落位**重新读取当前射线和物理世界。桌沿、已有建筑和家具采用同一规则处理。资源扣除可挂接到后续建造事务中，成功落位后再提交消耗并记录撤销信息。
- **固定与倒塌**采用两层模型。大多数建筑固定在支撑面，需要倒塌时释放关联的虚拟刚体。悬挑建筑下一阶段根据重心投影和支撑图判定失稳。

## 塔防与物理

```mermaid
flowchart TD
    A["房间代理就绪"] --> B["按地板与障碍生成 NavMesh"]
    B --> C["入口、基地接近点投影到地板"]
    C --> D{"完整路径？"}
    D -->|有| E["生成虚拟敌人并行进"]
    D -->|无| F["跳过入口并记录诊断"]
    E --> G["抵达基地后扣血"]
    E --> H["进入塔的索敌范围"]
    H --> I["发射可视弹体并按物理帧扫掠"]
    I --> J["直接伤害或去重后的范围影响"]
```

1. 安装 AI Navigation。Quest 端启用 `LIVING_ROOM_NAV` 后，适配器可为障碍代理标注 **Not Walkable**。给 `NavMeshSurface` 设置 **Physics Colliders** 和 `RoomFloor`、`RoomObstacle`，Agent Type 与敌人预制体保持一致。
2. 已绑定 navigation 时，适配器自动执行烘焙和移除。自有波次调度器监听 RoomInvalidated 暂停、RoomReady 恢复。先在 Scene 视图确认地板网格能绕过家具，再启用生成入口。
3. 把入口和基地接近点放在房间内侧的地板上。敌人预制体挂 `EnemyWalker`、`NavMeshAgent`、`VirtualHealth` 与非 Trigger Collider。手动调用 `EnemyEntry.Spawn()` 先验证单只敌人的完整路径。
4. 塔上挂 `DefenseTower`，枪口标记放在自身碰撞体外。弹体预制体挂 `VirtualBolt`。附加 `VirtualAreaImpact` 可切换为范围效果，并对一个对象的多个碰撞体去重。
5. 虚拟道具挂 `Rigidbody` 和 `VirtualBreakaway`，受冲量超过阈值后进入动力学模拟。房间墙体、桌面和家具的代理保持静态。

后续接入门窗语义时，将生成点投影到门窗**内侧地板**，检查净空和路径，再交给波次系统。准备阶段可用低分辨率格网预检封路。战斗阶段的塔移动和倒塌应节流更新导航，避免同时触发大量敌人重规划。

## 开发路线图

| 阶段 | 交付 | 验收 |
|---|---|---|
| 1 · 基础建造 | 一个房间、一种建筑、两种表面。补齐 Quest 启动界面、菜单和手柄回退。 | 连续放置 10 次无误提交。桌沿、重叠、追踪丢失和应用失焦均正确处理。 |
| 2 · 三波塔防 | 一座基地、一种塔和一种敌人。波次调度、基础资源和一级升级。 | 敌人绕家具，塔能击杀，到达能扣血，断路有诊断，每回合能结算并重新开始。 |
| 3 · 轨道和游览 | 直轨、弯轨、坡轨、支撑柱。连接点保存方向和切线，车辆按弧长沿样条行驶。 | 轨段能连续连接，净空可校验，断轨禁止发车，能从坐姿乘坐立即退出。 |
| 4 · 策略与联动 | 资源建筑、兵营、不同塔型、外观、摩天轮和跳楼机。用事件把轨道站点与战斗效果连接。 | 切换建造、观战和乘坐时，回合状态及资源一致。重启后能恢复合规建筑。 |

轨道先从观察小车开始。坐姿乘坐作为独立的可退出模式加入，保留头部追踪与系统边界。应用可参考已扫家具补充近距提示，同时按可用空间裁剪路线和内容密度。

## 故障排查

| 现象 | 优先检查 |
|---|---|
| Unity 菜单没有演示入口 | `Assets/LivingRoomMR/Editor` 是否完整导入，Console 是否存在编译错误。 |
| 开启 `LIVING_ROOM_META` 后找不到 MRUK 或 OVRHand | 核对所选目标的编译符号、包是否安装，以及 Core 和 MRUK 版本是否匹配。 |
| 真机看到 Passthrough，地板和桌面不能建造 | 核对 Scene 权限与 Space Setup，检查 `RoomReady` 是否触发，确认地板代理位于射线包含层。 |
| 桌边没有红色预览 | 分辨两个状态。射线仍命中桌面时，越界占用会显示红色。射线先命中桌侧或沙发时，预览隐藏。 |
| 塔能看见敌人但没有命中 | 检查 Enemy Layer、瞄准点的位置、弹体 Blockers、枪口是否在自身碰撞体外。当前示例以直线扫掠处理飞行，移动目标可以避开。 |
| 敌人在入口消失 | 检查 Agent Type、入口和基地点是否位于同一地板，查看路径警告。生成逻辑会跳过无法抵达基地的敌人。 |
| 家具移动后，旧建筑穿进家具 | 当前代理来自房间数据。完成空间更新后重建代理，并在正式版本里重校验旧建筑。适配器重建后逐个重检，失效实例停用，并在 PlacedBuilding.RepositionReason 中记录原因。 |
| 战斗时出现帧时间尖峰 | 从同屏敌人、弹体、活动刚体数量查起，使用 Profiler 定位 NavMesh 烘焙与物理查询。下一步优先上对象池和错帧索敌。 |

### 已验证与待验证

- 本仓库 C# 文件已做三组编译符号的语法解析，包含 Meta、导航和新输入分支。
- 独立几何用例已覆盖贴面吸附、边缘越界、旋转后越界、凹形房间缺口、不同顶点绕序和三角形朝向。
- Unity 播放、安装实际 Meta SDK 后的编译、APK 构建和 Quest 真机交互有待验证。图 1 和图 2 用于讲解玩法和算法。

[分阶段复现与验证记录](docs/mvp-validation.md)
