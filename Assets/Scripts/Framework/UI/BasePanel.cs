using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 面板基类
/// 自动查找组件
/// 自动添加事件
/// 淡入淡出显隐
/// </summary>
public class BasePanel: MonoBehaviour
{
    private bool _isShow;
    private UnityAction _hideCallback;
    private CanvasGroup _canvasGroup;
    public float alaphSpeed = 8f;
    
    private Dictionary<string,UIBehaviour> _controlDic = new Dictionary<string, UIBehaviour>();
    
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
        _canvasGroup = GetComponent<CanvasGroup>();
        if(_canvasGroup == null)
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        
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
    
    public virtual void ShowMe(bool isFade=false)
    {
        if (isFade) _canvasGroup.alpha = 0;
        else _canvasGroup.alpha = 1;
        
        _isShow = true;
    }
    
    public virtual void HideMe(bool isFade=false,UnityAction callback =null)
    {
        _isShow = false;
        _hideCallback = null;
        
        if (isFade && _canvasGroup.alpha > 0f)
        {
            _hideCallback = callback;
            return;
        }
        
        _canvasGroup.alpha = 0;
        callback?.Invoke();
    }
    
    protected virtual void Update()
    {
        if (_isShow && _canvasGroup.alpha < 1)
        {
            _canvasGroup.alpha += Time.deltaTime * alaphSpeed;
            if (_canvasGroup.alpha >= 1)
                _canvasGroup.alpha = 1;
        }

        if (!_isShow && _canvasGroup.alpha > 0)
        {
            _canvasGroup.alpha -= Time.deltaTime * alaphSpeed;
            if (_canvasGroup.alpha <= 0)
            {
                _canvasGroup.alpha = 0;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
                _hideCallback?.Invoke();
            }
        }
    }
    
    private void FindChildrenControl<T>() where T : UIBehaviour
    {
        T[] controls = this.GetComponentsInChildren<T>(true);

        for (int i = 0; i < controls.Length; i++)
        {
            string controlName = controls[i].gameObject.name;
            if (!_controlDic.ContainsKey(controlName))
            {
                if (!defaultNameList.Contains(controlName))
                {
                    _controlDic.Add(controlName, controls[i]);
                    
                    if (controls[i] is Button)
                    {
                        (controls[i] as Button).onClick.AddListener(() =>
                        {
                            ClickButton(controlName);
                        });
                    }
                    else if (controls[i] is Slider)
                    {
                        (controls[i] as Slider).onValueChanged.AddListener((value) =>
                        {
                            SliderValueChanged(controlName,value);
                        });
                    }
                    else if (controls[i] is Toggle)
                    {
                        (controls[i] as Toggle).onValueChanged.AddListener((value) =>
                        {
                            ToggleValueChanged(controlName,value);
                        });
                    }
                    else if (controls[i] is InputField)
                    {
                        (controls[i] as InputField).onEndEdit.AddListener((value) =>
                        {
                            InputFieldValueChanged(controlName,value);
                        });
                    }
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

    protected virtual void ClickButton(string controlName) {}
    
    protected virtual void DropdownValueChanged(string controlName,int value) {}
    
    protected virtual void SliderValueChanged(string controlName,float value){}
    
    protected virtual void ToggleValueChanged(string controlName,bool value){}
    
    protected virtual void InputFieldValueChanged(string controlName,string value){}
    
    

    public T GetControl<T>(string controlName) where T : UIBehaviour
    {
        if (_controlDic.TryGetValue(controlName, out var control))
            return control as T;

        return null;
    }
    
    public void PrintControls()
    {
        foreach(KeyValuePair<string, UIBehaviour> control in _controlDic)
            Debug.Log(control.Key + " : " + control.Value);
    }
}