using UnityEngine.Events;

/// <summary>
/// 公共 Mono 模块。
/// 通过事件转发 Unity 生命周期回调，
/// 并为非 MonoBehaviour 类提供启动协程的入口。
/// </summary>
public class MonoMgr : SingletonMono<MonoMgr>
{
    // 分别保存需要在三个更新阶段执行的回调
    private event UnityAction _updateEvent;
    private event UnityAction _fixedUpdateEvent;
    private event UnityAction _lateUpdateEvent;

    /// <summary>
    /// 注册每帧更新回调。
    /// </summary>
    public void AddUpdateEvent(UnityAction updateEvent)
    {
        _updateEvent += updateEvent;
    }
    
    /// <summary>
    /// 移除每帧更新回调。
    /// </summary>
    public void RemoveUpdateEvent(UnityAction updateEvent)
    {
        _updateEvent -= updateEvent;
    }

    /// <summary>
    /// 注册固定更新回调。
    /// </summary>
    public void AddFixedUpdateEvent(UnityAction fixedUpdateEvent)
    {
        _fixedUpdateEvent += fixedUpdateEvent;
    }

    /// <summary>
    /// 移除固定更新回调。
    /// </summary>
    public void RemoveFixedUpdateEvent(UnityAction fixedUpdateEvent)
    {
        _fixedUpdateEvent -= fixedUpdateEvent;
    }

    /// <summary>
    /// 注册LateUpdate 回调。
    /// </summary>
    public void AddLateUpdateEvent(UnityAction lateUpdateEvent)
    {
        _lateUpdateEvent += lateUpdateEvent;
    }

    /// <summary>
    /// 移除 LateUpdate 回调。
    /// </summary>
    public void RemoveLateUpdateEvent(UnityAction lateUpdateEvent)
    {
        _lateUpdateEvent -= lateUpdateEvent;
    }
    
    // Unity 调用对应生命周期方法时，转发给已注册的回调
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