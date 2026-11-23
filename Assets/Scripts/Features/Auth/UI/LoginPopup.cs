using UnityEngine.UI;

public class LoginPopup : PopupPanel
{
    private bool _isLoggingIn;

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