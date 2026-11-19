using UnityEngine.UI;

public class FriendSearchEntry : BasePanel
{
    private int _accountId;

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