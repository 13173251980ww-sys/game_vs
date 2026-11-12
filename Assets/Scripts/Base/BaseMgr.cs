using System;
using System.Reflection;
using UnityEngine;

/// <summary>
/// 不继承MonoBehaviour的单例模式基类
/// 需要考虑唯一性问题和线程安全问题
/// </summary>
/// <typeparam name="T">Mgr</typeparam>
public abstract class BaseMgr<T> where T : BaseMgr<T>
{
    private static T _instance;
    
    //锁对象,用来保证线程安全
    private static object _lockObj = new object();

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lockObj){
                    Type type = typeof(T);
                    ConstructorInfo info = type.GetConstructor(
                        BindingFlags.Instance | BindingFlags.NonPublic,
                        null,
                        Type.EmptyTypes,
                        null
                    );
                    if(info !=null)
                        _instance = (T)info.Invoke(null);
                    else
                        Debug.LogError("Error:未找到构造函数");
                }
            }
            
            return _instance;
        }
    }
}
