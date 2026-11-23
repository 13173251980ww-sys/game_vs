using UnityEngine;
using UnityEngine.UI;

public class FriendRequestPopup : PopupPanel
{
    [SerializeField] private FriendRequestEntry requestEntryPrefab;
    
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
    
    public void Refresh()
    {
        NetWorkMgr._httpAPI.Get<GetFriendResponse>(
            "/api/friends/requests",
            SetRequestInfo);
    }
}
