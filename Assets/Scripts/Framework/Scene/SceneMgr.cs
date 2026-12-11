using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景管理器。
/// 封装同步和异步场景加载，并通过事件中心广播异步加载进度。
/// </summary>
public class SceneMgr:BaseMgr<SceneMgr>
{
    private SceneMgr(){}
    
    /// <summary>
    /// 同步加载指定场景，加载完成后执行回调。
    /// </summary>
    /// <param name="name">场景名称</param>
    /// <param name="callback">加载完成后的回调</param>
    public void LoadScene(string name, UnityAction callback = null)
    {
        SceneManager.LoadScene(name);
        callback?.Invoke();
        callback = null;
    }
    
    /// <summary>
    /// 异步加载指定场景。
    /// 通过 MonoMgr 启动协程，等待加载完成。
    /// </summary>
    /// <param name="name">场景名称</param>
    /// <param name="callBack">加载完成后的回调</param>
    public void LoadSceneAsync(string name, UnityAction callBack = null)
    {
        MonoMgr.Instance.StartCoroutine(ReallyLoadSceneAsync(name, callBack));
    }
    
    /// <summary>
    /// 执行异步场景加载，并在加载期间广播进度。
    /// </summary>
    private IEnumerator ReallyLoadSceneAsync(string name, UnityAction callBack = null)
    {
        AsyncOperation ao = SceneManager.LoadSceneAsync(name);
        
        while (!ao.isDone)
        {
            // 通知监听方当前加载进度，例如更新进度条
            EventCenter.Instance.EventTrigger<float>(E_EventType.E_SceneLoadChange, ao.progress);
            
            // 等待下一帧后继续检查加载状态
            yield return 0;
        }
        
        // 加载完成后广播 100% 进度
        EventCenter.Instance.EventTrigger<float>(E_EventType.E_SceneLoadChange, 1);

        // 通知调用方继续执行场景加载后的逻辑
        callBack?.Invoke();
        callBack = null;
    }
}