using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 展示待处理的好友申请。
/// </summary>
public class FriendRequestPopup : PopupPanel
{
    [SerializeField] private FriendRequestEntry requestEntryPrefab;
    private int _refreshVersion;

    private void OnEnable()
    {
        EventCenter.Instance.AddListener<int>(E_EventType.E_FriendRequestAccepted, OnRequestAccepted);
    }

    protected override void OnDisable()
    {
        EventCenter.Instance.RemoveListener<int>(E_EventType.E_FriendRequestAccepted, OnRequestAccepted);
        base.OnDisable();
    }

    private void OnRequestAccepted(int _) => Refresh();
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CancelButton":
                UIMgr.Instance.HidePanel<FriendRequestPopup>();
                break;
            
            case "Backdrop":
                UIMgr.Instance.HidePanel<FriendRequestPopup>();
                break;
        }
    }
    
    /// <summary>
    /// 根据申请数据重建申请列表。
    /// </summary>
    private void SetRequestInfo(GetFriendResponse response)
    {
        if (this == null || response?.requests == null)
            return;
        
        var list = GetControl<ScrollRect>("FriendRequestList");
        if (list == null || list.content == null)
            return;
        
        var content = list.content;
        
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        
        foreach (var request in response.requests)
        {
            var entry = Instantiate(requestEntryPrefab, content, false);
            entry.SetRequestInfo(request);
            entry.ShowMe();
        }
    }
    
    public override void ShowMe()
    {
        base.ShowMe();
        Refresh();
    }
    
    /// <summary>
    /// 请求当前待处理的好友申请。
    /// </summary>
    public void Refresh()
    {
        int version = ++_refreshVersion;
        NetWorkMgr._httpAPI.Get<GetFriendResponse>(
            "/api/friends/requests",
            response =>
            {
                if (version == _refreshVersion)
                    SetRequestInfo(response);
            });
    }
}
