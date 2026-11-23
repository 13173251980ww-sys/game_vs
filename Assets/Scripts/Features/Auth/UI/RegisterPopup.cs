using UnityEngine.UI;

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
            _ => LoginAfterRegistration(request),
            _ => _isRegistering = false);
    }

    private void LoginAfterRegistration(RegisterRequest registration)
    {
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

    private void ReturnToLogin()
    {
        UIMgr.Instance.HidePanel<RegisterPopup>();
        UIMgr.Instance.ShowPanel<LoginPopup>(E_UILayer.Middle);
    }
}