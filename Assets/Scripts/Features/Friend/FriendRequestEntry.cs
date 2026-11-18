
using UnityEngine.UI;

public class FriendRequestEntry : BasePanel
{
    private int _requestId;

    public void SetRequestInfo(FriendRequestItem request)
    {
        _requestId = request.requestId;

        GetControl<Text>("SenderName").text = request.senderUsername;
    }
}
