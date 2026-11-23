using UnityEngine.UI;

public class ToastPopup : SlideToastPanel
{
    public void SetContent(string title, string message)
    {
        GetControl<Text>("Title").text = title;
        GetControl<Text>("Message").text = message;

        MusicMgr.Instance.PlaySound("confirmation_001");
    }

    protected override void CloseSelf()
    {
        UIMgr.Instance.HidePanel<ToastPopup>();
    }
}