using UnityEngine;

public class LoginPanel : BasePanel
{
    protected sealed override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "LoginButton":
                UIMgr.Instance.ShowPanel<LoginPopup>(E_UILayer.Middle,null,true);
                break;
            case "ExitButton":
                Debug.Log("ExitPanel Click");
                break;
            case "SettingsButton":
                UIMgr.Instance.ShowPanel<SettingsPopup>(E_UILayer.Top);
                break;
        }
    }
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);

        MusicMgr.Instance.PlayBKMusic("Main");
    }
}
