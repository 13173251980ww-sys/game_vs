using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using Object = UnityEngine.GameObject;

/// <summary>
/// UI 层级，面板会根据传入的层级挂载到对应父节点下。
/// </summary>
public enum E_UILayer
{
    Bottom, // 底层，如背景和主界面
    Middle, // 中间层，如普通界面和 HUD
    Top,    // 上层，如设置弹窗
    System  // 系统层，如通用提示
}

/// <summary>
/// UI 管理器。
/// 负责初始化 UI 根节点、管理面板层级与生命周期，
/// 并提供自定义 UI 事件的注册入口。
/// </summary>
public class UIMgr:BaseMgr<UIMgr>
{
    private Canvas _uiCanvas;
    private Camera _uiCamera;
    private EventSystem _eventSystem;
    
    public Camera UICamera => _uiCamera;

    internal void SetScreenSpaceOverlay(bool enabled)
    {
        _uiCanvas.renderMode = enabled ? RenderMode.ScreenSpaceOverlay : RenderMode.ScreenSpaceCamera;
        _uiCanvas.worldCamera = enabled ? null : _uiCamera;
        if (_uiCamera != null)
            _uiCamera.enabled = !enabled;
    }

    // Canvas 下的各个 UI 层级父节点
    private Transform _bottomLayer;
    private Transform _middleLayer;
    private Transform _topLayer;
    private Transform _systemLayer;
    
    // 以面板类名为键，保存已创建的面板实例
    private Dictionary<string,BasePanel> _panelDic = new Dictionary<string, BasePanel>();
    
    private UIMgr()
    {
        // 从 Resources 加载 UI 基础设施，并在场景切换时保留
        GameObject canvasObj = Object.Instantiate(Resources.Load<GameObject>("UI/Canvas"));
        _uiCanvas = canvasObj.GetComponent<Canvas>();
        Object.DontDestroyOnLoad(canvasObj);
        
        GameObject cameraObj = Object.Instantiate(Resources.Load<GameObject>("UI/uiCamera"));
        _uiCamera = cameraObj.GetComponent<Camera>();
        Object.DontDestroyOnLoad(cameraObj);
        
        GameObject eventSystemObj = Object.Instantiate(Resources.Load<GameObject>("UI/EventSystem"));
        _eventSystem = eventSystemObj.GetComponent<EventSystem>();
        Object.DontDestroyOnLoad(eventSystemObj);
        
        // 将 UI 相机绑定到 Canvas
        _uiCanvas.worldCamera = _uiCamera;
        
        // 查找各层级父节点，后续面板挂载到对应节点
        Transform canvasTrans = canvasObj.transform;
        _bottomLayer = canvasTrans.Find("Bottom");
        _middleLayer = canvasTrans.Find("Middle");
        _topLayer = canvasTrans.Find("Top");
        _systemLayer = canvasTrans.Find("System");
    }

    /// <summary>
    /// 显示指定类型的面板。
    /// 已创建时复用缓存，否则通过 ABMgr 异步实例化。
    /// </summary>
    /// <param name="layer">面板所属的 UI 层级</param>
    /// <param name="callback">面板显示后执行的回调</param>
    public void ShowPanel<T>(E_UILayer layer,UnityAction<T> callback=null) where T : BasePanel
    {
        // 使用面板类型名作为缓存键和资源地址
        string panelName = typeof(T).Name;
        T panel=null;
        
        // 已有实例时直接显示并执行回调
        if (_panelDic.ContainsKey(panelName))
        {
            panel = _panelDic[panelName] as T;
            panel.ShowMe();
            callback?.Invoke(panel);
            return;
        }

        // 尚无实例时，通过 Addressables 异步创建面板
        ABMgr.Instance.InstantiateAsync(panelName, (panelObj) =>
        {
            panel = panelObj.GetComponent<T>();
            
            // 异步加载期间可能有另一请求先创建了同名面板。
            // 此时释放当前重复实例，显示已缓存的面板。
            if (_panelDic.TryGetValue(panelName, out var existingPanel))
            {
                ABMgr.Instance.RealeaseInstanceAsync(panelObj);
                
                var panel = (T)existingPanel;
                panel.ShowMe();
                callback?.Invoke(panel);
                return;
            }
            
            // 缓存新面板，挂载到指定层级并显示
            _panelDic.Add(panelName, panel);
            
            panelObj.transform.SetParent(GetLayerFather(layer), false);
            panel.ShowMe();
            
            // 将面板交给调用方，便于设置数据
            callback?.Invoke(panel);
        });
    }

    /// <summary>
    /// 隐藏指定面板。
    /// isDelete 为 true 时，隐藏后释放实例并移除缓存；
    /// 为 false 时保留实例，供下次打开复用。
    /// </summary>
    public void HidePanel<T>(bool isDelete =true) where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (!_panelDic.ContainsKey(panelName)) return;
        
        if(!isDelete)
            _panelDic[panelName].HideMe();
        else
        {
            _panelDic[panelName].HideMe(() =>
            {
                // 通过 ABMgr 释放 Addressables 创建的面板实例
                ABMgr.Instance.RealeaseInstanceAsync(_panelDic[panelName].gameObject);
                _panelDic.Remove(panelName);
            });
        }
    }

    /// <summary>
    /// 获取已创建的面板实例；缓存中不存在时返回 null。
    /// </summary>
    public T GetPanel<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (!_panelDic.ContainsKey(panelName)) return null;
        
        return _panelDic[panelName] as T;
    }

    /// <summary>
    /// 根据 UI 层级获取面板应挂载的父节点。
    /// </summary>
    public Transform GetLayerFather(E_UILayer layer)
    { 
        switch (layer)
        {
            case E_UILayer.Bottom:
                return _bottomLayer;
            case E_UILayer.Middle:
                return _middleLayer;
            case E_UILayer.Top:
                return _topLayer;
            case E_UILayer.System:
                return _systemLayer;
            default:
                return null;
        }
    }

    /// <summary>
    /// 为控件添加指定类型的 EventTrigger 事件。
    /// 如果控件上没有 EventTrigger，则先添加组件。
    /// </summary>
    public void AddCustomEventListener(UIBehaviour control,EventTriggerType eventType,UnityAction<BaseEventData> callback)
    {
        // 创建事件条目，记录事件类型和回调
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = eventType;
        entry.callback.AddListener(callback);
        
        EventTrigger trigger = control.GetComponent<EventTrigger>();
        if (trigger == null) trigger = control.gameObject.AddComponent<EventTrigger>();
        
        // 将事件条目加入控件的 EventTrigger
        trigger.triggers.Add(entry);
    }
}
