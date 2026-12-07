# MVP 验证记录

## P0 工程与放置
用 Unity Hub 打开仓库根目录，版本见 ProjectSettings/ProjectVersion.txt。桌面内置模块由 manifest 固定。打开 Living Room MR → Open Desktop Build Demo 后按 Play。检查桌沿、重复放置和失焦后松手。MRUK 重建后检查 PlacedBuilding.RepositionReason，失去支撑的实例保留在层级中并停用。

## P1 三波回合
在桌面演示摆塔并点击 Start waves。观察漏怪扣血、命中、胜负和点击 Restart 后清场。

## P2 路线与清场
README 的三个固定位置对应格网回归案例。在 Play Mode 中分别测试原路、绕行和覆盖入口，并在第一波有敌人和弹体时点击 Restart。层级中应只剩新回合的基地，HUD 波次归零。再开战观察从第一波重新计数。

## 已执行
Roslyn C# 9 语法解析覆盖默认、Meta、Meta + AI Navigation + Input System。独立几何检查覆盖桌沿旋转、凹形边界和多边形三角化。Tools/RouteChecks.cs 联同实际 GridRoute.cs 编译运行，得到原路 48、绕行 58、封路 0。坐标和算法与 README 示例对应。

## 编辑器及设备验收
本环境只有 Unity Hub，未发现固定版本编辑器。Unity 播放、真实 NavMesh 烘焙、回合胜负与清场、Meta SDK 编译、Quest 追踪与房间重扫均待执行。Play Mode 菜单 Living Room MR → Run Placement Checks 会在临时碰撞场景内断言追踪恢复、重叠拒绝、桌沿旋转与支撑丢失。房间失效建筑以停用和原因标记保留，目前可在 Inspector 检查，待补专用重摆 UI。

轨道联动的后续验收为小车每次越过站点只触发一次范围效果，切换乘坐保持波次进度，重新开始清除所有效果。

Play Mode 下 Run Round Restart Checks 在当前桌面关卡验证真实 NavMesh 开战、重复开战拒绝、中途重置后旧敌人与飞行弹体销毁、旧定时器停止以及第二次开战。该菜单等待 Unity 环境执行。

在带 Roslyn csc 的开发者命令行，从仓库根目录复现纯 C# 测试。GeometryChecks 使用单位变换替身，Unity 碰撞查询由 Play Mode 菜单覆盖。

```powershell
csc /nologo /out:$env:TEMP/RouteChecks.exe Tools/RouteChecks.cs Assets/LivingRoomMR/Runtime/Demo/GridRoute.cs
& "$env:TEMP/RouteChecks.exe"
csc /nologo /out:$env:TEMP/GeometryChecks.exe Tools/GeometryChecks.cs Assets/LivingRoomMR/Runtime/Room/BuildSurface.cs Assets/LivingRoomMR/Runtime/Room/RoomPolygonMesh.cs
& "$env:TEMP/GeometryChecks.exe"
```
