using UnityEngine.UI;

public class MainPanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "RoleButton":
                
                break;
            case "FriendButton":
                
                break;
            case "RoomButton":
                UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
                break;
            case "GachaButton":
                
                break;
        }
    }

    public void SetContent(string content)
    {
        var name = GetControl<Text>("AccountName");
        if(name != null)
            name.text =content;
    }
}
