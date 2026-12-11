using UnityEngine;

/// <summary>
/// 挂载在池化对象上，用于在启用后延迟归还对象池。
/// </summary>
public class PoolObj : MonoBehaviour
{
    void OnEnable()
    {
        // 每次对象被激活时，安排 3 秒后执行归还
        Invoke("PushDelay",3f);
    }
    
    /// <summary>
    /// 将当前对象归还到 PoolMgr 管理的对象池。
    /// </summary>
    public void PushDelay()
    {
        PoolMgr.Instance.PushObj(this.gameObject);
    }
}