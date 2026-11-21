using UnityEngine;

public class LogoutConfirmPopup : BasePanel
{
    private bool _isLoggingOut;

    protected override void ClickButton(string controlName)
    {
        if (_isLoggingOut)
            return;

        switch (controlName)
        {
            case "CancelButton":
                UIMgr.Instance.HidePanel<LogoutConfirmPopup>();
                break;

            case "ConfirmButton":
                Logout();
                break;
        }
    }

    private async void Logout()
    {
        _isLoggingOut = true;

        try
        {
            // 停止心跳、重连，并关闭连接。
            if (NetWorkMgr._wsAPI != null)
                await NetWorkMgr._wsAPI.DisconnectAsync();

            AuthSession.Clear();
            
            UIMgr.Instance.HidePanel<ToastPopup>();
            UIMgr.Instance.HidePanel<SettingsPopup>();
            UIMgr.Instance.HidePanel<MainPanel>();
            UIMgr.Instance.HidePanel<LogoutConfirmPopup>();

            SceneMgr.Instance.LoadSceneAsync("LoginScene");
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);

            if (this != null)
                _isLoggingOut = false;
        }
    }
}