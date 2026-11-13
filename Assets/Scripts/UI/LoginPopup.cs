
public class LoginPopup : BasePanel
{
    private string _account="";
    private string _password="";
    protected sealed override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "LoginButton":
                UIMgr.Instance.HidePanel<LoginPopup>();
                SceneMgr.Instance.LoadSceneAsync("MainScene", () =>
                {
                    UIMgr.Instance.HidePanel<LoginPanel>();
                    UIMgr.Instance.ShowPanel<MainPanel>(E_UILayer.Bottom);
                });
                break;
            
            case "RegisterButton":
                UIMgr.Instance.HidePanel<LoginPopup>();
                UIMgr.Instance.ShowPanel<RegisterPopup>(E_UILayer.Middle);
                break;
        }
    }

    protected sealed override void InputFieldValueChanged(string controlName, string value)
    {
        switch (controlName)
        {
            case "AccountInput" :
                _account = value;
                break;
            case "PasswordInput" :
                _password = value;
                break;
        }
    }
}
