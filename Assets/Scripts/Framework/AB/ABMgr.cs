using System.Collections;                                 
using UnityEngine;                                        
using UnityEngine.AddressableAssets;                       
using UnityEngine.Events;                                 
using UnityEngine.ResourceManagement.AsyncOperations;      

/// <summary>
/// 通过 Addressables 异步加载资源和实例，并提供对应的释放入口。
/// </summary>
public class ABMgr : BaseMgr<ABMgr>
{
    private ABMgr() {}
    
    /// <summary>
    /// 异步实例化指定地址的 Addressables 资源。
    /// </summary>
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
    
    /// <summary>
    /// 释放由 Addressables 创建的实例。
    /// </summary>
    public void RealeaseInstanceAsync(GameObject obj)
    {
        MonoMgr.Instance.StartCoroutine(ReallyReleaseInstanceAsync(obj));
    }

    IEnumerator ReallyReleaseInstanceAsync(GameObject obj)
    {
        var handle=Addressables.ReleaseInstance(obj);
        yield return handle;
    }
    
    /// <summary>
    /// 异步加载指定地址的资源。
    /// </summary>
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
    
    /// <summary>
    /// 释放通过 Addressables 加载的资源引用。
    /// </summary>
    public void Release(Object obj)
    {
        Addressables.Release(obj);
    }
}