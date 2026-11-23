using UnityEngine.UI;

public class TipPopup : PopupPanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "ConfirmButton":
                UIMgr.Instance.HidePanel<TipPopup>();
                break;
            case "Backdrop":
                UIMgr.Instance.HidePanel<TipPopup>();
                break;
        }
    }
    
    public void SetMessage(string content)
    {
        var message=GetControl<Text>("Message");
        if (message != null)
            message.text = content;
    }
}
