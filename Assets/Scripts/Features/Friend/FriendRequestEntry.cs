using UnityEngine.UI;

public class FriendRequestEntry : BasePanel
{
    private int _requestId;
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "AcceptButton":
                AcceptRequest();
                break;

            case "RejectButton":
                RejectRequest();
                break;
        }
    }

    public void SetRequestInfo(FriendRequestItem request)
    {
        _requestId = request.requestId;

        GetControl<Text>("SenderName").text = request.senderUsername;
    }
    
    private void AcceptRequest()
    {
        NetWorkMgr._httpAPI.Post<AcceptFriendResponse>(
            $"/api/friends/requests/{_requestId}/accept",
            null,
            OnRequestAccepted);
    }
    
    private void RejectRequest()
    {
        NetWorkMgr._httpAPI.Post<RejectFriendResponse>(
            $"/api/friends/requests/{_requestId}/reject",
            null,
            OnRequestRejected);
    }
    
    private void OnRequestAccepted(AcceptFriendResponse response)
    {
        if (response == null)
            return;
        
        //刷新好友列表
        UIMgr.Instance.GetPanel<FriendPanel>()?.Refresh();
        
        //刷新好友申请列表
        UIMgr.Instance.GetPanel<FriendRequestPopup>()?.Refresh();
    }
    
    private void OnRequestRejected(RejectFriendResponse response)
    {
        if (response == null)
            return;

        //刷新好友申请列表
        UIMgr.Instance.GetPanel<FriendRequestPopup>()?.Refresh();
    }
}
