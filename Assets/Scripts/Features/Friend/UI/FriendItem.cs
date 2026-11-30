using UnityEngine.UI;

public class FriendItem: BasePanel
{
    private int _accountId;

    public void SetFriendInfo(FriendListItem friend)
    {
        _accountId = friend.accountId;

        GetControl<Text>("AccountName").text = friend.username;
        GetControl<Text>("WinCount").text = friend.winCount.ToString();
        GetControl<Text>("LossCount").text = friend.lossCount.ToString();
    }
}
