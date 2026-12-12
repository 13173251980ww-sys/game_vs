using UnityEngine.UI;

/// <summary>
/// 提交注册请求，并使用注册返回的会话进入游戏。
/// </summary>
public class RegisterPopup : PopupPanel
{
    private bool _isRegistering;

    protected override void ClickButton(string controlName)
    {
        if (_isRegistering)
        {
            return;
        }

        switch (controlName)
        {
            case "Backdrop":
                UIMgr.Instance.HidePanel<RegisterPopup>();
                break;
            case "RegisterButton":
                SendRegister();
                break;
        }
    }

    /// <summary>
    /// 读取注册信息并提交请求。
    /// </summary>
    private void SendRegister()
    {
        var request = new RegisterRequest
        {
            username = GetControl<InputField>("AccountInput").text.Trim(),
            password = GetControl<InputField>("PasswordInput").text
        };

        _isRegistering = true;

        NetWorkMgr._httpAPI.Post<RegisterResponse>(
            "/api/auth/register",
            request,
            response => OnRegisterSucceeded(response, request),
            _ => _isRegistering = false);
    }

    /// <summary>
    /// 使用注册返回的令牌；旧后端未返回令牌时继续发起登录。
    /// </summary>
    private void OnRegisterSucceeded(RegisterResponse response, RegisterRequest registration)
    {
        if (response != null && !string.IsNullOrWhiteSpace(response.accessToken))
        {
            OnLoginSucceeded(new LoginResponse
            {
                id = response.id,
                username = response.username,
                accessToken = response.accessToken
            });
            return;
        }

        var request = new LoginRequest
        {
            username = registration.username,
            password = registration.password
        };

        NetWorkMgr._httpAPI.Post<LoginResponse>(
            "/api/auth/login",
            request,
            OnLoginSucceeded,
            _ => ReturnToLogin());
    }

    /// <summary>
    /// 保存会话并进入大厅。
    /// </summary>
    private void OnLoginSucceeded(LoginResponse response)
    {
        if (response == null || string.IsNullOrWhiteSpace(response.accessToken))
        {
            ReturnToLogin();

            UIMgr.Instance.ShowPanel<TipPopup>(
                E_UILayer.System);

            return;
        }
        
        UIMgr.Instance.HidePanel<RegisterPopup>();
        UIMgr.Instance.HidePanel<LoginPanel>();
        
        AuthSession.Set(response);

        SceneMgr.Instance.LoadSceneAsync("MainScene", () =>
        {
            UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom,(panel) =>
            {
                panel.SetAccountName(response.username);
                
                NetWorkMgr._wsAPI.Connect();
            });
        });
    }

    /// <summary>
    /// 关闭注册面板并返回登录界面。
    /// </summary>
    private void ReturnToLogin()
    {
        UIMgr.Instance.HidePanel<RegisterPopup>();
        UIMgr.Instance.ShowPanel<LoginPopup>(E_UILayer.Middle);
    }
}
