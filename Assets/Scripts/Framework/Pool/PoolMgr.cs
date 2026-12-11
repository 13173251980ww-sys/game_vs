using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单个对象池的数据。
/// 使用栈保存同一名称的可复用对象。
/// </summary>
public class PoolData
{
    // 该对象池的名称
    private string Name;
    
    // 层级面板中用于存放同类对象的父节点
    private GameObject _rootObj;
    
    // 保存已经归还、等待复用的对象
    private Stack<GameObject> _dataStack = new Stack<GameObject>();
    
    public PoolData(string name)
    {
        Name = name;
    }
    
    /// <summary>
    /// 将对象压入栈，并挂载到该类对象的父节点下。
    /// </summary>
    public void Push(GameObject obj,GameObject _poolObj)
    {
        // 首次归还此类对象时，创建对应的分类节点
        if (_rootObj == null)
        {
            _rootObj = new GameObject(Name);
            _rootObj.transform.SetParent(_poolObj.transform);
        }
        
        _dataStack.Push(obj);
        obj.transform.SetParent(_rootObj.transform);
    }
    
    /// <summary>
    /// 从栈顶取出一个可复用对象。
    /// 调用前需要确保栈中有对象。
    /// </summary>
    public GameObject Pop()
    {
        GameObject obj = _dataStack.Pop();
        return obj;
    }
    
    /// <summary>
    /// 获取当前池中可复用对象的数量。
    /// </summary>
    public int Count()
    {
        return _dataStack.Count;
    }
}

/// <summary>
/// 对象池管理器。
/// 按名称管理不同类型的对象，提供对象的获取、归还和清理。
/// </summary>
public class PoolMgr : BaseMgr<PoolMgr>
{
    private PoolMgr(){}
    
    // 所有分类对象池的根节点
    private GameObject _poolObj;
    
    // 以对象名称为键，保存对应的对象池数据
    private Dictionary<string,PoolData> _poolDic = new Dictionary<string,PoolData>();
    
    /// <summary>
    /// 将对象归还到对应的对象池，并将其设为未激活。
    /// </summary>
    public void PushObj(GameObject obj)
    {
        // 首次归还对象时创建根节点，并在场景切换时保留
        if (_poolObj == null)
        {
            _poolObj = new GameObject("Pool");
            GameObject.DontDestroyOnLoad(_poolObj);
        }
        
        string name =obj.name;
        
        // 首次归还该名称的对象时，创建对应的池数据
        if (!_poolDic.ContainsKey(name))
        {
            _poolDic.Add(name,new PoolData(name));
        }
        
        _poolDic[name].Push(obj,_poolObj);
        obj.SetActive(false);
    }
    
    /// <summary>
    /// 根据名称获取对象。
    /// 池中有对象时复用；没有时从 Resources 加载并实例化。
    /// </summary>
    public GameObject GetObj(string name)
    {
        GameObject obj;
        if (!_poolDic.ContainsKey(name) || _poolDic[name].Count() == 0)
        {
            // 池中没有可用对象，创建新实例
            obj = GameObject.Instantiate(Resources.Load<GameObject>(name));
            // 保持对象名称与获取时使用的名称一致，便于归还
            obj.name = name;
        }
        else
        {
            // 从池中取出对象，脱离池节点并重新激活
             obj = _poolDic[name].Pop();
             obj.transform.SetParent(null);
             obj.SetActive(true);
        }
        
        return obj;
    }
    
    /// <summary>
    /// 销毁对象池根节点，并清除所有池数据。
    /// </summary>
    public void Clear()
    {
        if (_poolObj != null)
        {
            GameObject.Destroy(_poolObj);
            _poolObj = null;
        }
        
        _poolDic.Clear();
    }
}
