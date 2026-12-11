using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI 面板基类。
/// 初始化时查找子控件、缓存控件并绑定常用交互事件，
/// 同时通过 CanvasGroup 控制面板显示和交互。
/// </summary>
public class BasePanel: MonoBehaviour
{
    // 控制整个面板的透明度、交互和射线响应
    private CanvasGroup _canvasGroup;
    
    // 以控件所在 GameObject 的名称为键，缓存已查找到的控件
    private Dictionary<string,UIBehaviour> _controlDic = new Dictionary<string, UIBehaviour>();
    
    // UGUI 控件中常见的默认子物体名称，不加入控件字典
    private static List<string> defaultNameList = new List<string>() { "Image",
        "Text (TMP)",
        "RawImage",
        "Background",
        "Checkmark",
        "Label",
        "Text (Legacy)",
        "Arrow",
        "Placeholder",
        "Fill",
        "Handle",
        "Viewport",
        "Scrollbar Horizontal",
        "Scrollbar Vertical",
        "Icon"
    };
    
    void Awake()
    {
        // 获取 CanvasGroup；预制体未挂载时自动添加
        _canvasGroup = GetComponent<CanvasGroup>();
        if(_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        
        // 按类型查找子控件，并为支持的交互控件绑定事件
        FindChildrenControl<Button>();
        FindChildrenControl<Toggle>();
        FindChildrenControl<Slider>();
        FindChildrenControl<InputField>();
        FindChildrenControl<ScrollRect>();
        FindChildrenControl<Dropdown>();
        FindChildrenControl<Text>();
        FindChildrenControl<TextMeshPro>();
        FindChildrenControl<Image>();
    }
    
    /// <summary>
    /// 显示面板，并允许交互和接收射线。
    /// 子类可以重写此方法，补充打开时的数据刷新逻辑。
    /// </summary>
    public virtual void ShowMe()
    {
        _canvasGroup.alpha = 1f;
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
    }

    /// <summary>
    /// 隐藏面板，关闭交互和射线响应，然后执行回调。
    /// 调用方可以在回调中继续释放面板。
    /// </summary>
    public virtual void HideMe(
        UnityAction callback = null)
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;

        callback?.Invoke();
    }
    
    /// <summary>
    /// 查找指定类型的子控件，缓存符合条件的控件，
    /// 并将交互事件转发给对应的虚方法。
    /// </summary>
    private void FindChildrenControl<T>() where T : UIBehaviour
    {
        // true 表示同时查找未激活的子物体
        T[] controls = this.GetComponentsInChildren<T>(true);

        for (int i = 0; i < controls.Length; i++)
        {
            string controlName = controls[i].gameObject.name;
            
            // 同名控件只缓存第一个，默认名称的控件不缓存
            if (!_controlDic.ContainsKey(controlName))
            {
                if (!defaultNameList.Contains(controlName))
                {
                    _controlDic.Add(controlName, controls[i]);
                    
                    // 将按钮点击转发给子类的 ClickButton
                    if (controls[i] is Button)
                    {
                        (controls[i] as Button).onClick.AddListener(() =>
                        {
                            ClickButton(controlName);
                        });
                    }
                    // 将滑动条变化转发给子类
                    else if (controls[i] is Slider)
                    {
                        (controls[i] as Slider).onValueChanged.AddListener((value) =>
                        {
                            SliderValueChanged(controlName,value);
                        });
                    }
                    // 将开关状态变化转发给子类
                    else if (controls[i] is Toggle)
                    {
                        (controls[i] as Toggle).onValueChanged.AddListener((value) =>
                        {
                            ToggleValueChanged(controlName,value);
                        });
                    }
                    // 将输入结束事件转发给子类
                    else if (controls[i] is InputField)
                    {
                        (controls[i] as InputField).onEndEdit.AddListener((value) =>
                        {
                            InputFieldValueChanged(controlName,value);
                        });
                    }
                    // 将下拉框选项变化转发给子类
                    else if (controls[i] is Dropdown)
                    {
                        (controls[i] as Dropdown).onValueChanged.AddListener((value) =>
                        {
                            DropdownValueChanged(controlName,value);
                        });
                    }
                }
            }
        }
    }

    // 子类根据控件名称和事件参数实现具体业务逻辑
    protected virtual void ClickButton(string controlName) {}
    
    protected virtual void DropdownValueChanged(string controlName,int value) {}
    
    protected virtual void SliderValueChanged(string controlName,float value){}
    
    protected virtual void ToggleValueChanged(string controlName,bool value){}
    
    protected virtual void InputFieldValueChanged(string controlName,string value){}
    
    /// <summary>
    /// 根据名称和控件类型获取缓存的控件。
    /// 未找到控件或类型不匹配时返回 null。
    /// </summary>
    public T GetControl<T>(string controlName) where T : UIBehaviour
    {
        if (_controlDic.TryGetValue(controlName, out var control))
            return control as T;

        return null;
    }
    
    /// <summary>
    /// 输出当前面板缓存的控件，供调试使用。
    /// </summary>
    public void PrintControls()
    {
        foreach(KeyValuePair<string, UIBehaviour> control in _controlDic)
            Debug.Log(control.Key + " : " + control.Value);
    }
}