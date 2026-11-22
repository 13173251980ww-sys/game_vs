using System.Collections.Generic;
using UnityEngine;

public class PoolData
{
    private string Name;
    
    private GameObject _rootObj;
    
    private Stack<GameObject> _dataStack = new Stack<GameObject>();
    
    public PoolData(string name)
    {
        Name = name;
    }
    
    public void Push(GameObject obj,GameObject _poolObj)
    {
        if (_rootObj == null)
        {
            _rootObj = new GameObject(Name);
            _rootObj.transform.SetParent(_poolObj.transform);
        }
        
        _dataStack.Push(obj);
        obj.transform.SetParent(_rootObj.transform);
    }
    
    public GameObject Pop()
    {
        GameObject obj = _dataStack.Pop();
        return obj;
    }
    
    public int Count()
    {
        return _dataStack.Count;
    }
}

public class PoolMgr : BaseMgr<PoolMgr>
{
    private PoolMgr(){}
    
    private GameObject _poolObj;
    
    private Dictionary<string,PoolData> _poolDic = new Dictionary<string,PoolData>();
    
    public void PushObj(GameObject obj)
    {
        if (_poolObj == null)
        {
            _poolObj = new GameObject("Pool");
            GameObject.DontDestroyOnLoad(_poolObj);
        }
        
        string name =obj.name;
        
        if (!_poolDic.ContainsKey(name))
        {
            _poolDic.Add(name,new PoolData(name));
        }
        
        _poolDic[name].Push(obj,_poolObj);
        obj.SetActive(false);
    }
    
    public GameObject GetObj(string name)
    {
        GameObject obj;
        if (!_poolDic.ContainsKey(name) || _poolDic[name].Count() == 0)
        {
            obj = GameObject.Instantiate(Resources.Load<GameObject>(name));
            obj.name = name;
        }
        else
        {
             obj = _poolDic[name].Pop();
             obj.transform.SetParent(null);
             obj.SetActive(true);
        }
        
        return obj;
    }
    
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
