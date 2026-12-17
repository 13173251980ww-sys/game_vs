using UnityEngine.UI;

/// <summary>
/// 收集登录信息，发起登录请求并进入大厅。
/// </summary>
public class LoginPopup : PopupPanel
{
    private bool _isLoggingIn;

    public override void ShowMe()
    {
        base.ShowMe();

#if UNITY_ANDROID && !UNITY_EDITOR
        // 等手指抬起后再由 OnPointerClick 弹出键盘，避免按下时的原生界面切换打断触摸。
        GetControl<InputField>("AccountInput").shouldActivateOnSelect = false;
        GetControl<InputField>("PasswordInput").shouldActivateOnSelect = false;
#endif
    }

    protected override void ClickButton(string controlName)
    {
        if (_isLoggingIn)
        {
            return;
        }

        switch (controlName)
        {
            case "LoginButton":
                SendLogin();
                break;

            case "RegisterButton":
                UIMgr.Instance.HidePanel<LoginPopup>();
                UIMgr.Instance.ShowPanel<RegisterPopup>(E_UILayer.Middle);
                break;
            
            case "Backdrop":
                UIMgr.Instance.HidePanel<LoginPopup>();
                break;
        }
    }

    /// <summary>
    /// 读取账号密码并发起登录请求。
    /// </summary>
    private void SendLogin()
    {
        var request = new LoginRequest
        {
            username = GetControl<InputField>("AccountInput").text.Trim(),
            password = GetControl<InputField>("PasswordInput").text
        };

        _isLoggingIn = true;

        NetWorkMgr._httpAPI.Post<LoginResponse>(
            "/api/auth/login",
            request,
            OnLoginSucceeded,
            _ => _isLoggingIn = false);
    }

    /// <summary>
    /// 保存登录会话，加载大厅并连接 WebSocket。
    /// </summary>
    private void OnLoginSucceeded(LoginResponse response)
    {
        UIMgr.Instance.HidePanel<LoginPopup>();
        UIMgr.Instance.HidePanel<LoginPanel>();
        
        AuthSession.Set(response);

        SceneMgr.Instance.LoadSceneAsync("MainScene", () =>
        {
            UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom, (panel) =>
            {
                panel.SetAccountName(response.username);
                
                NetWorkMgr._wsAPI.Connect();
            });
        });
    }
}
