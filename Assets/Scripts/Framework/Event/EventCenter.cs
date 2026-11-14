using System.Collections.Generic;
using UnityEngine.Events;

public abstract class ActionInfoBase { }

public class ActionInfo<T> : ActionInfoBase
{
    public UnityAction<T> Action;

    public ActionInfo(UnityAction<T> action)
    {
        Action += action;
    }
}

public class EventCenter : BaseMgr<EventCenter>
{
    private EventCenter(){}
    
    private Dictionary<E_EventType, ActionInfoBase> _eventDic = new Dictionary<E_EventType, ActionInfoBase>();
    
    public void AddListener<T>(E_EventType type,UnityAction<T> fun)
    {
        if(_eventDic.ContainsKey(type))
            (_eventDic[type] as ActionInfo<T>).Action += fun;
        else
            _eventDic.Add(type,new ActionInfo<T>(fun));
    }
    
    public void RemoveListener<T>(E_EventType type,UnityAction<T> fun)
    {
        if(_eventDic.ContainsKey(type))
            (_eventDic[type] as ActionInfo<T>).Action -= fun;
    }

    public void EventTrigger<T>(E_EventType type,T value)
    {
        if (_eventDic.ContainsKey(type))
        {
            (_eventDic[type] as ActionInfo<T>).Action?.Invoke(value);
        }
    }
    
    public void Clear()
    {
        _eventDic.Clear();
    }

    public void Clear(E_EventType type)
    {
        if (_eventDic.ContainsKey(type))
            _eventDic.Remove(type);
    }
}