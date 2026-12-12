using UnityEngine;

/// <summary>
/// 网络接口入口。
/// 游戏启动时创建 HTTP、WebSocket 和战斗 KCP 接口对象。
/// </summary>
public static class NetWorkMgr
{
    // HTTP 接口，用于登录、背包、房间等业务请求
    public static HTTPMgr.BackendAPI _httpAPI;
    // WebSocket 接口，用于好友通知、房间消息等实时通信
    public static WebSocketMgr.BackendAPI _wsAPI;
    // KCP 接口，用于战斗消息和帧输入的收发
    public static BattleKcpMgr.BackendAPI _kcpAPI;
    
    /// <summary>
    /// 在首个场景加载前初始化网络接口对象。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // _httpAPI = HTTPMgr.Instance.ForBackend("http://localhost:5094");
        // _wsAPI = WebSocketMgr.Instance.ForBackend("ws://localhost:5094/ws");
        // _kcpAPI = BattleKcpMgr.Instance.ForBackend("127.0.0.1", 7777);
        
        _httpAPI = HTTPMgr.Instance.ForBackend("https://api.amadeuscristina.site");
        _wsAPI = WebSocketMgr.Instance.ForBackend("wss://api.amadeuscristina.site/ws");
        _kcpAPI = BattleKcpMgr.Instance.ForBackend("api.amadeuscristina.site", 7777);
    }
}
