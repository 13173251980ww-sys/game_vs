using System.Collections;                                 
using UnityEngine;                                        
using UnityEngine.AddressableAssets;                       
using UnityEngine.Events;                                 
using UnityEngine.ResourceManagement.AsyncOperations;      

public class ABMgr : BaseMgr<ABMgr>
{
    private ABMgr() {}
    
    public void InstantiateAsync(string name,UnityAction<GameObject> callback) 
    {
        MonoMgr.Instance.StartCoroutine(ReallyInstantiateAsync(name,callback));
    }
    
    IEnumerator ReallyInstantiateAsync(string name,UnityAction<GameObject> callback)
    {
        var handle=Addressables.InstantiateAsync(name);
        yield return handle;
        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            callback?.Invoke(handle.Result);
        }
    }

    public void RealeaseInstanceAsync(GameObject obj)
    {
        MonoMgr.Instance.StartCoroutine(ReallyReleaseInstanceAsync(obj));
    }

    IEnumerator ReallyReleaseInstanceAsync(GameObject obj)
    {
        var handle=Addressables.ReleaseInstance(obj);
        yield return handle;
    }
    
    public void LoadAsync<T>(string path,UnityAction<T> callback=null) where T : Object
    {
        MonoMgr.Instance.StartCoroutine(ReallyLoadAsync<T>(path, callback));
    }
    
    IEnumerator ReallyLoadAsync<T>(string path,UnityAction<T> callback) where T : Object
    {
        AsyncOperationHandle<T> handle=Addressables.LoadAssetAsync<T>(path);
        yield return handle;

        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            callback?.Invoke(handle.Result);
        }
        else
        {
            Addressables.Release(handle);
            callback?.Invoke(null);
        }
    }
    
    public void Release(Object obj)
    {
        Addressables.Release(obj);
    }
}