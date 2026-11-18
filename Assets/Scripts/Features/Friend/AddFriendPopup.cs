
public class AddFriendPopup : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CancelButton":
                UIMgr.Instance.HidePanel<AddFriendPopup>();
                break;
        }
    }
}
