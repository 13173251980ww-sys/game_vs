using UnityEngine.Events;

/// <summary>
/// 公共Mono模块
/// 让不继承MonoBehaviour的类也使用帧更新，协程功能
/// </summary>
public class MonoMgr : SingletonMono<MonoMgr>
{
    private event UnityAction _updateEvent;
    private event UnityAction _fixedUpdateEvent;
    private event UnityAction _lateUpdateEvent;

    public void AddUpdateEvent(UnityAction updateEvent)
    {
        _updateEvent += updateEvent;
    }

    public void RemoveUpdateEvent(UnityAction updateEvent)
    {
        _updateEvent -= updateEvent;
    }

    public void AddFixedUpdateEvent(UnityAction fixedUpdateEvent)
    {
        _fixedUpdateEvent += fixedUpdateEvent;
    }

    public void RemoveFixedUpdateEvent(UnityAction fixedUpdateEvent)
    {
        _fixedUpdateEvent -= fixedUpdateEvent;
    }

    public void AddLateUpdateEvent(UnityAction lateUpdateEvent)
    {
        _lateUpdateEvent += lateUpdateEvent;
    }

    public void RemoveLateUpdateEvent(UnityAction lateUpdateEvent)
    {
        _lateUpdateEvent -= lateUpdateEvent;
    }
    
    void Update()
    {
        _updateEvent?.Invoke();
    }

    void FixedUpdate()
    {
        _fixedUpdateEvent?.Invoke();
    }

    void LateUpdate()
    {
        _lateUpdateEvent?.Invoke();
    }
}