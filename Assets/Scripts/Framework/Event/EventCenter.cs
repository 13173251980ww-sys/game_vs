using System.Collections.Generic;
using UnityEngine.Events;

/// <summary>
/// 事件信息基类，通过里氏替换原则在同一个字典中保存不同参数类型的事件。
/// </summary>
public abstract class ActionInfoBase { }

/// <summary>
/// 保存一个带 T 类型参数的事件及其监听回调。
/// </summary>
public class ActionInfo<T> : ActionInfoBase
{
    public UnityAction<T> Action;

    public ActionInfo(UnityAction<T> action)
    {
        Action += action;
    }
}

/// <summary>
/// 事件中心，负责按事件类型注册、移除和触发监听。
/// </summary>
public class EventCenter : BaseMgr<EventCenter>
{
    private EventCenter(){}
    
    // 事件类型对应一组监听回调
    private Dictionary<E_EventType, ActionInfoBase> _eventDic = new Dictionary<E_EventType, ActionInfoBase>();
    
    /// <summary>
    /// 注册事件监听。
    /// 同一事件已有回调时追加，否则创建事件信息并保存。
    /// </summary>
    public void AddListener<T>(E_EventType type,UnityAction<T> fun)
    {
        if(_eventDic.ContainsKey(type))
            (_eventDic[type] as ActionInfo<T>).Action += fun;
        else
            _eventDic.Add(type,new ActionInfo<T>(fun));
    }
    
    /// <summary>
    /// 移除指定事件上的一个监听回调。
    /// </summary>
    public void RemoveListener<T>(E_EventType type,UnityAction<T> fun)
    {
        if(_eventDic.ContainsKey(type))
            (_eventDic[type] as ActionInfo<T>).Action -= fun;
    }

    /// <summary>
    /// 触发指定事件，将 value 传给该事件注册的所有回调。
    /// </summary>
    public void EventTrigger<T>(E_EventType type,T value)
    {
        if (_eventDic.ContainsKey(type))
        {
            (_eventDic[type] as ActionInfo<T>).Action?.Invoke(value);
        }
    }
    
    /// <summary>
    /// 清除事件中心保存的所有事件。
    /// </summary>
    public void Clear()
    {
        _eventDic.Clear();
    }

    /// <summary>
    /// 清除指定类型的事件及其所有回调。
    /// </summary>
    public void Clear(E_EventType type)
    {
        if (_eventDic.ContainsKey(type))
            _eventDic.Remove(type);
    }
}