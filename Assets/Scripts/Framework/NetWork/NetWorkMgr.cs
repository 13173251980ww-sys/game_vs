using UnityEngine;

public static class NetWorkMgr
{
    public static HTTPMgr.BackendAPI _httpAPI;
    public static WebSocketMgr.BackendAPI _wsAPI;
    public static BattleKcpMgr.BackendAPI _kcpAPI;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        _httpAPI = HTTPMgr.Instance.ForBackend("http://localhost:5094");
        _wsAPI = WebSocketMgr.Instance.ForBackend("ws://localhost:5094/ws");
        _kcpAPI = BattleKcpMgr.Instance.ForBackend("127.0.0.1", 7777);
    }
}
