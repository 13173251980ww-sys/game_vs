using UnityEngine;

/// <summary>
/// 继承MonoBehaviour的单例模式基类
/// 自动添加无需手动挂载
/// </summary>
/// <typeparam name="T">Mgr</typeparam>
public class SingletonMono<T> : MonoBehaviour where T : SingletonMono<T>
{
    private static T _instance;
    
    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject obj = new GameObject(typeof(T).Name);
                _instance = obj.AddComponent<T>();
                DontDestroyOnLoad(obj);
            }
            return _instance;
        }
    }
}
