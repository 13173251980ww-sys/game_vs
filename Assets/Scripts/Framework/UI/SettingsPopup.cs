public class SettingsPopup : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CloseButton":
                UIMgr.Instance.HidePanel<SettingsPopup>();
                break;
            case "LogoutButton":
                UIMgr.Instance.ShowPanel<LogoutConfirmPopup>(E_UILayer.System);
                break;
        }
    }
}