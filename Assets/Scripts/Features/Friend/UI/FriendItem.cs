using UnityEngine.UI;

public class FriendItem: BasePanel
{
    private int _accountId;

    /// <summary>
    /// 根据好友数据更新当前条目。
    /// </summary>
    public void SetFriendInfo(FriendListItem friend)
    {
        _accountId = friend.accountId;

        GetControl<Text>("AccountName").text = friend.username;
        GetControl<Text>("WinCount").text = friend.winCount.ToString();
        GetControl<Text>("LossCount").text = friend.lossCount.ToString();
    }
}
