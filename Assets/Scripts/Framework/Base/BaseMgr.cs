using System;
using System.Reflection;
using UnityEngine;

/// <summary>
/// 非 MonoBehaviour 管理器的单例基类。
/// 通过 Instance 延迟创建实例，使用反射调用子类的非公开无参构造函数。
/// </summary>
/// <typeparam name="T">继承该基类的管理器类型</typeparam>
public abstract class BaseMgr<T> where T : BaseMgr<T>
{
    private static T _instance;
    
    //锁对象,用来保证线程安全
    private static readonly object _lockObj = new object();
    
    public static T Instance
    {
        get
        {
            lock (_lockObj)
            {
                if (_instance == null)
                {
                    //获取管理器类型，查找其非公开的无参构造函数
                    Type type = typeof(T);
                    ConstructorInfo info = type.GetConstructor(
                        BindingFlags.Instance | BindingFlags.NonPublic,
                        null,
                        Type.EmptyTypes,
                        null
                    );
                    if(info !=null)
                        //通过反射调用构造函数，创建管理器实例
                        _instance = (T)info.Invoke(null);
                    else
                        Debug.LogError("Error:未找到构造函数");
                }
                return _instance;
            }
        }
    }
}
