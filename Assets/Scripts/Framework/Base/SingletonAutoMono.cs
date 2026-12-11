using UnityEngine;

/// <summary>
/// MonoBehaviour 管理器的单例基类。
/// 首次访问 Instance 时自动创建 GameObject 并挂载对应组件，
/// 使管理器能够使用 Unity 生命周期方法和协程。
/// </summary>
/// <typeparam name="T">继承该基类的管理器类型</typeparam>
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
                // 挂载具体管理器组件，并保存实例
                _instance = obj.AddComponent<T>();
                // 场景切换时保留该对象
                DontDestroyOnLoad(obj);
            }
            return _instance;
        }
    }
}
