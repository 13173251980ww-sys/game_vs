<div align="center">

# game_vs · 帧同步格斗手游

**一款基于 Unity 的 1v1 联机格斗游戏。**

和好友加入同一房间，选好角色后开战，用走位、闪避、三拳连段和火球交锋。

[![Android 测试版](https://img.shields.io/badge/Android-v0.1.2%20测试版-6254CE)](https://github.com/13173251980ww-sys/game_vs/releases/tag/v0.1.2)
![Unity 6.6](https://img.shields.io/badge/Unity-6.6-272B3D?logo=unity&logoColor=white)
![Lockstep 20 Hz](https://img.shields.io/badge/帧同步-20%20Hz-0B80A4)
[![ASP.NET Core 后端](https://img.shields.io/badge/后端-ASP.NET%20Core%208-6553A8?logo=dotnet&logoColor=white)](https://github.com/13173251980ww-sys/game_vs_backend)

[快速体验](#快速体验) · [核心功能](#核心功能) · [帧同步战斗](#帧同步战斗) · [系统架构](#系统架构) · [本地开发](#本地开发)

<img src="https://media.githubusercontent.com/media/13173251980ww-sys/game_vs/main/Assets/ArtRes/UI/Components/LoginPoster.png" width="760" alt="game_vs 登录界面原画，格斗角色与夜色城景" />

</div>

---

## 快速体验

1. 打开 [Android 测试版发行页](https://github.com/13173251980ww-sys/game_vs/releases/tag/v0.1.2)，下载并安装 `vs_03.apk`。测试包支持 **ARM64**，最低要求 **Android 8.0（API 26）**。
2. 两台设备分别注册或登录。房主创建房间，另一名玩家加入，双方选好角色后开始对战。
3. 启动时如果有外观资源更新，客户端会检查资源目录并下载缺少的资源。对战中的角色外观会按最新目录加载。

## 核心功能

| 模块 | 实现 |
| :--- | :--- |
| **客户端框架** | 封装单例基类、公共 Mono 生命周期驱动、UI 框架、对象池和事件中心，统一管理音频和场景。 |
| **登录与注册** | 前后端完成账号注册、登录和会话管理。服务端签发 JWT，客户端在后续 HTTP 请求中携带凭证。 |
| **角色系统** | 用 ScriptableObject 配置头像、血量、攻击力及资源地址。角色背包支持显示持有数量、筛选和排序。 |
| **好友系统** | 支持用户名模糊搜索及好友申请、同意和拒绝。好友申请和通过通知由 WebSocket 实时推送。 |
| **抽卡系统** | 优先随机发放未拥有的角色，集齐后发放配置的保底角色。扣金币和发放角色在同一数据库事务中提交。 |
| **房间系统** | 支持创建、加入和退出房间以及选择角色。WebSocket 同步成员变更和房间聊天。 |
| **帧同步战斗** | 用 KCP 和 Protobuf 传输战斗输入、推进固定逻辑帧，通过输入预测、回滚与表现层插值处理网络延迟。 |
| **资源与热更新** | Addressables 按登录、大厅、战斗及公共资源组织分组，角色模型与默认外观独立打包，支持从 OSS 增量更新外观。 |

## 帧同步战斗

逻辑层以 **20 Hz（每帧 50 ms）** 推进对局。角色位移、几何碰撞和火球轨迹采用定点数计算，三拳连段通过输入队列缓存按键。

```mermaid
flowchart LR
    A["采集本地输入"] --> B["KCP + Protobuf 收发帧数据"]
    B --> C["实时推进已确认帧<br/>未确认时预测一帧"]
    C --> D{"确认输入与预测一致？"}
    D -->|一致| E["提交确认帧"]
    D -->|不一致| F["恢复上一帧快照并重算"]
    F --> E
    E --> G["同步动画与命中反馈"]
```

- **预测与回滚**：客户端最多推进一帧待确认的预测帧。服务端输入到达后，如与预测不同，就恢复上一帧快照、重新模拟并校正表现。
- **逻辑与表现**：20 Hz 逻辑状态与画面更新分开处理。角色模型和火球在表现层插值平滑移动，摄像机跟随本地角色。
- **对局流程**：准备、运行、结算、退场由不同的战斗状态管理，状态切换时分别处理加载、帧同步和清理。 [帧同步实现](Assets/Scripts/Framework/LockStep/LockStepMgr.cs) · [战斗状态](Assets/Scripts/Framework/Battle/BattleState/)

## 系统架构

```mermaid
flowchart LR
    Client["Unity Android 客户端"]
    Server["ASP.NET Core 8 后端"]
    MySQL[("MySQL")]
    OSS["阿里云 OSS<br/>Addressables 远程内容"]

    Client -->|HTTPS REST：登录、角色、好友、房间、抽卡| Server
    Server -->|WebSocket：好友通知、房间同步、聊天| Client
    Client <-->|KCP / UDP：战斗输入与确认帧| Server
    Server -->|会话相关业务数据与事务| MySQL
    Client -->|HTTPS：Catalog、Hash、外观 AB 包| OSS
```

HTTP 承载业务请求，WebSocket 承载实时通知，KCP 承载对局帧数据。后端源码单独维护。 [game_vs_backend](https://github.com/13173251980ww-sys/game_vs_backend)

### 角色外观如何热更新

客户端启动时用 Addressables 比较本地与 OSS 的 **Catalog Hash**。目录有变化时应用新版 Catalog，再检查目标外观包的下载大小。缺少的包下载到本地缓存，更新面板按实际下载字节显示进度。

发布外观增量时，使用对应 APK 的 `addressables_content_state.bin` 构建内容更新，依次上传**新 AB 包、同名 Catalog、Hash**。已安装的客户端可以继续用同一个 APK 获取新的外观内容。 [启动更新逻辑](Assets/Scripts/Main.cs) · [外观分组](Assets/Settings/AddressableAssetsData/AssetGroups/CharacterDefaultAppearance.asset)

## 本地开发

需要 **Unity 6000.6.7f1** 和 **Git LFS**。要构建 APK，在 Unity Hub 里为该版本安装 Android Build Support、Android SDK & NDK Tools 和 OpenJDK。

```powershell
git clone https://github.com/13173251980ww-sys/game_vs.git
cd game_vs
git lfs pull
```

在 Unity Hub 打开项目，从 `Assets/Scenes/LoginScene.unity` 进入游戏。搭建独立的本地服务端时，以后端仓库为准。

| 代码位置 | 内容 |
| :--- | :--- |
| [Assets/Scripts/Framework](Assets/Scripts/Framework/) | 客户端基础设施、网络、帧同步、战斗与 Addressables 封装 |
| [Assets/Scripts/Features](Assets/Scripts/Features/) | 登录、好友、角色、抽卡、房间等业务模块 |
| [Assets/Scenes](Assets/Scenes/) | 登录、大厅和战斗场景 |
| [Assets/Settings/AddressableAssetsData](Assets/Settings/AddressableAssetsData/) | Addressables 设置、资源分组与内容更新基线 |

欢迎在 [Issues](https://github.com/13173251980ww-sys/game_vs/issues) 反馈安装、联机和对战体验。
