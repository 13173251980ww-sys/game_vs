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
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                #else
                    Application.Quit();
                #endif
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
