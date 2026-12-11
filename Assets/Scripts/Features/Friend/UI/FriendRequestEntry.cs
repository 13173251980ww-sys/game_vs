using UnityEngine.UI;

/// <summary>
/// 展示并处理单条好友申请。
/// </summary>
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

    /// <summary>
    /// 为申请条目绑定对应的申请数据。
    /// </summary>
    public void SetRequestInfo(FriendRequestItem request)
    {
        _requestId = request.requestId;

        GetControl<Text>("SenderName").text = request.senderUsername;
    }
    
    /// <summary>
    /// 请求同意当前好友申请。
    /// </summary>
    private void AcceptRequest()
    {
        string accessToken = AuthSession.AccessToken;
        NetWorkMgr._httpAPI.Post<AcceptFriendResponse>(
            $"/api/friends/requests/{_requestId}/accept",
            null,
            response =>
            {
                if (response != null && AuthSession.AccessToken == accessToken)
                    EventCenter.Instance.EventTrigger<int>(E_EventType.E_FriendRequestAccepted, response.requestId);
            });
    }
    
    /// <summary>
    /// 请求拒绝当前好友申请。
    /// </summary>
    private void RejectRequest()
    {
        NetWorkMgr._httpAPI.Post<RejectFriendResponse>(
            $"/api/friends/requests/{_requestId}/reject",
            null,
            OnRequestRejected);
    }
    
    /// <summary>
    /// 拒绝成功后刷新申请列表。
    /// </summary>
    private void OnRequestRejected(RejectFriendResponse response)
    {
        if (response == null)
            return;
        
        UIMgr.Instance.GetPanel<FriendRequestPopup>()?.Refresh();
    }
}
