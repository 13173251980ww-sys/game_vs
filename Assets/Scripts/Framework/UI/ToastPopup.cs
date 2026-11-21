using UnityEngine.UI;

public class ToastPopup : BasePanel
{
    public void SetContent(string title, string message)
    {
        GetControl<Text>("Title").text = title;
        GetControl<Text>("Message").text = message;
    }
}
