public class FriendRequestPopup : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CancelButton":
                UIMgr.Instance.HidePanel<FriendRequestPopup>();
                break;
        }
    }
}
