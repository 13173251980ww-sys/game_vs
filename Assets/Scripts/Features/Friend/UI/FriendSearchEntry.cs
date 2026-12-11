using UnityEngine.UI;

/// <summary>
/// 展示玩家搜索结果并发起好友申请。
/// </summary>
public class FriendSearchEntry : BasePanel
{
    private int _accountId;

    /// <summary>
    /// 绑定搜索结果中的玩家信息。
    /// </summary>
    public void SetPlayerInfo(FriendSearchItem player)
    {
        _accountId = player.accountId;

        GetControl<Text>("PlayerName").text = player.username;
    }

    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "AddButton":
                SendRequest();
                break;
        }
    }
    
    /// <summary>
    /// 向当前搜索结果中的玩家发送好友申请。
    /// </summary>
    private void SendRequest()
    {
        var request = new SendFriendRequest
        {
            receiverId = _accountId
        };

        NetWorkMgr._httpAPI.Post<SendFriendResponse>(
            "/api/friends/requests",
            request);
    }
    
}