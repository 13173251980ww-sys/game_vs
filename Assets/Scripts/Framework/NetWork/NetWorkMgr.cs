using UnityEngine;

public static class NetWorkMgr
{
    public static HTTPMgr.BackendAPI _httpAPI;
    public static WebSocketMgr.BackendAPI _wsAPI;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        _httpAPI = HTTPMgr.Instance.ForBackend("http://localhost:5094");
        
        _wsAPI = WebSocketMgr.Instance.ForBackend("ws://localhost:5094/ws");
    }
}