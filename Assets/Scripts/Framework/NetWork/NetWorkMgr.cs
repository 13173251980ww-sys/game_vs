
using UnityEngine;

public static class NetWorkMgr
{
    public static HTTPMgr.BackendAPI _httpAPI;
    
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        _httpAPI = HTTPMgr.Instance.ForBackend("http://localhost:5094");
    }
}