<div align="center">

# game_vs · 帧同步格斗手游

[![Windows 双客户端联机实录，点击观看完整演示](docs/demo/preview.webp)](https://media.githubusercontent.com/media/13173251980ww-sys/game_vs/main/docs/demo/lockstep.mp4)

**[▶ 观看完整实机演示](https://media.githubusercontent.com/media/13173251980ww-sys/game_vs/main/docs/demo/lockstep.mp4)** · 1 分 52 秒 · 1080p · [下载 MP4](docs/demo/lockstep.mp4?raw=true)

00:00 资源更新与账号管理 · 00:26 抽卡与背包 · 00:46 好友申请 · 01:03 房间、聊天与选角 · **01:22 帧同步对战** · 01:39 结算与战绩

同一台电脑上的两个 Windows 客户端连接本机部署的 ASP.NET Core 后端和 MySQL。界面操作由脚本驱动，部分菜单已加速，对战按原速播放。

**一款基于 Unity 的 1v1 联机格斗游戏。**

和好友加入同一房间，选好角色后开战，用走位、闪避、三拳连段和火球交锋。

[![Android 测试版](https://img.shields.io/badge/Android-v0.1.2%20测试版-6254CE)](https://github.com/13173251980ww-sys/game_vs/releases/tag/v0.1.2)
![Unity 6.6](https://img.shields.io/badge/Unity-6.6-272B3D?logo=unity&logoColor=white)
![Lockstep 20 Hz](https://img.shields.io/badge/帧同步-20%20Hz-0B80A4)
[![ASP.NET Core 后端](https://img.shields.io/badge/后端-ASP.NET%20Core%208-6553A8?logo=dotnet&logoColor=white)](https://github.com/13173251980ww-sys/game_vs_backend)

[核心功能](#核心功能) · [系统架构](#系统架构)

</div>

---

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

欢迎在 [Issues](https://github.com/13173251980ww-sys/game_vs/issues) 反馈安装、联机和对战体验。
