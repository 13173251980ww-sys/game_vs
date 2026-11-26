using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using Object = UnityEngine.GameObject;

public enum E_UILayer
{
    Bottom,//背景图，不响应点击的静态UI
    Middle,//HUD，按钮等
    Top,//遮罩(在弹窗之前渲染，层级窗口放到弹窗上面)，设置弹窗
    System//通用提示弹窗
}

/// <summary>
/// 层级规划
/// 显示/关闭/获取面板
/// 添加自定义事件
/// </summary>
public class UIMgr:BaseMgr<UIMgr>
{
    private Canvas _uiCanvas;
    private Camera _uiCamera;
    private EventSystem _eventSystem;
    
    public Camera UICamera => _uiCamera;

    private Transform _bottomLayer;
    private Transform _middleLayer;
    private Transform _topLayer;
    private Transform _systemLayer;
    
    private Dictionary<string,BasePanel> _panelDic = new Dictionary<string, BasePanel>();

    private UIMgr()
    {
        GameObject canvasObj = Object.Instantiate(Resources.Load<GameObject>("UI/Canvas"));
        _uiCanvas = canvasObj.GetComponent<Canvas>();
        Object.DontDestroyOnLoad(canvasObj);
        
        GameObject cameraObj = Object.Instantiate(Resources.Load<GameObject>("UI/uiCamera"));
        _uiCamera = cameraObj.GetComponent<Camera>();
        Object.DontDestroyOnLoad(cameraObj);
        
        GameObject eventSystemObj = Object.Instantiate(Resources.Load<GameObject>("UI/EventSystem"));
        _eventSystem = eventSystemObj.GetComponent<EventSystem>();
        Object.DontDestroyOnLoad(eventSystemObj);
        
        _uiCanvas.worldCamera = _uiCamera;
        
        Transform canvasTrans = canvasObj.transform;
        _bottomLayer = canvasTrans.Find("Bottom");
        _middleLayer = canvasTrans.Find("Middle");
        _topLayer = canvasTrans.Find("Top");
        _systemLayer = canvasTrans.Find("System");
    }

    public void ShowPanel<T>(E_UILayer layer,UnityAction<T> callback=null) where T : BasePanel
    {
        string panelName = typeof(T).Name;
        T panel=null;
        if (_panelDic.ContainsKey(panelName))
        {
            panel = _panelDic[panelName] as T;
            panel.ShowMe();
            callback?.Invoke(panel);
            return;
        }

        ABMgr.Instance.InstantiateAsync(panelName, (panelObj) =>
        {
            panel = panelObj.GetComponent<T>();
            
            if (_panelDic.TryGetValue(panelName, out var existingPanel))
            {
                ABMgr.Instance.RealeaseInstanceAsync(panelObj);

                var panel = (T)existingPanel;
                panel.ShowMe();
                callback?.Invoke(panel);
                return;
            }
            
            _panelDic.Add(panelName, panel);
            
            panelObj.transform.SetParent(GetLayerFather(layer), false);
            panel.ShowMe();
            callback?.Invoke(panel);
        });
    }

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
                ABMgr.Instance.RealeaseInstanceAsync(_panelDic[panelName].gameObject);
                _panelDic.Remove(panelName);
            });
        }
    }

    public T GetPanel<T>() where T : BasePanel
    {
        string panelName = typeof(T).Name;
        if (!_panelDic.ContainsKey(panelName)) return null;
        
        return _panelDic[panelName] as T;
    }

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

    public void AddCustomEventListener(UIBehaviour control,EventTriggerType eventType,UnityAction<BaseEventData> callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = eventType;
        entry.callback.AddListener(callback);
        EventTrigger trigger = control.GetComponent<EventTrigger>();
        if (trigger == null) trigger = control.gameObject.AddComponent<EventTrigger>();
        trigger.triggers.Add(entry);
    }
}