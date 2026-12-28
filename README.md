# Make, Hide and Seek

Unity 第三人称物理躲藏原型。当前可玩内容为单人测试场，包含姿势摆放、双手交互、道具搬运、地形和承重实验。多人对局与完整胜负流程尚未实现。

## 第一次运行

1. 克隆完整仓库。在 Unity Hub 中添加 [02-Unity工程/Depot](02-Unity工程/Depot)，选择 **Unity 2022.3.62f3c1**。需要选中包含 Assets、Packages 和 ProjectSettings 的这一层。
2. 等待资源导入，在 Project 窗口打开 [Assets/Depot.unity](02-Unity工程/Depot/Assets/Depot.unity)。也可以从 Warehouse 菜单选择 Open validation scene。
3. 点 Play，再单击 Game 窗口。出生点前方有箱子和推车，向前越过双色线进入运动区，向左经过材质板可到运输区。
4. 试着短按 F 抓住小箱，站稳后再按 F 举起，走到车板前短按 F 放下。按 R 可以重置人物，重新进入 Play 可以复原整个场地。

Windows 也可双击 [OpenUnity.cmd](02-Unity工程/Depot/OpenUnity.cmd)。若编辑器装在自定义位置，可将环境变量 UNITY_EDITOR 指向 Unity.exe。现有场景已保存角色碰撞盒及动画采样，运行无需 Tripo 账号、原始动作包或 Easy Collider。

## 常用操作

| 按键 | 功能 |
| --- | --- |
| WASD、鼠标、F4 | 移动、环视、切换视角 |
| Shift、Ctrl、空格 | 冲刺、切换姿态、起跳。空中再按空格抓沿 |
| 短按 F | 抓握、举起、放下 |
| 空手长按 F | 第一人称手部交互。左键选点和拖动，按住 F 环视 |
| 举物长按 F | 往返蓄力，松开投掷。G 尝试放回 |
| P、I | 姿势摆放、切换 FK 和 IK |
| E、W/S | 进入梯子、上下攀爬 |

[完整操作和测试场说明](02-Unity工程/Depot/README.txt) · [协作与测试](CONTRIBUTING.md) · [模块地图与依赖](Docs/工程说明.md)

## 项目资料

| 目录 | 内容 |
| --- | --- |
| [01 建模三视图](01-建模三视图/) | 人物、单门柜、运输箱、推车及[正面图](01-建模三视图/正面图/) |
| [02 Unity 工程](02-Unity工程/Depot/) | 场景、脚本、模型、材质与项目配置 |
| [03 美术与玩法概念](03-美术与玩法概念/) | 摄影抓捕、冰箱、姿势与搬运参考图 |
| [04 策划与开发日志](04-游戏策划与开发日志/) | [策划案 V0.2](04-游戏策划与开发日志/Make-Hide-and-Seek_Tripo_v0.2.pdf) 与 [开发日志模板](04-游戏策划与开发日志/Devlog-Template.md) |
| [05 参赛资料](05-参赛指南与规则/) | [规则](05-参赛指南与规则/Tripothon-Rules.pdf)、[团队指南](05-参赛指南与规则/Tripothon-Team-Guide.pdf)、[团队资料](05-参赛指南与规则/Tripothon-Team.pdf) |

建议使用私有仓库。团队共享及公开发布前请核对素材许可、动画采样的使用范围和参赛资料中的个人信息。
