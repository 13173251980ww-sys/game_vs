using UnityEngine;

public class PoolObj : MonoBehaviour
{
    void OnEnable()
    {
        Invoke("PushDelay",3f);
    }
    
    public void PushDelay()
    {
        PoolMgr.Instance.PushObj(this.gameObject);
    }
}