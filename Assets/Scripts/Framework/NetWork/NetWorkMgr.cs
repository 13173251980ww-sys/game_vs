using UnityEngine;

public static class NetWorkMgr
{
    public static HTTPMgr.BackendAPI _httpAPI;
    public static WebSocketMgr.BackendAPI _wsAPI;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // _httpAPI = HTTPMgr.Instance.ForBackend("http://localhost:5094");
        _httpAPI = HTTPMgr.Instance.ForBackend("http://192.168.10.12:5094");
        
        // _wsAPI = WebSocketMgr.Instance.ForBackend("ws://localhost:5094/ws");
        _wsAPI = WebSocketMgr.Instance.ForBackend("ws://192.168.10.12:5094/ws");
    }
}