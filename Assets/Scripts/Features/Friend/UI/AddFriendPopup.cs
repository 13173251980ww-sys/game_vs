using UnityEngine;
using UnityEngine.UI;

public class AddFriendPopup  : PopupPanel
{
    [SerializeField] private FriendSearchEntry _searchEntryPrefab;
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "SearchButton":
                SearchPlayers();
                break;
            
            case "CancelButton":
                UIMgr.Instance.HidePanel<AddFriendPopup>();
                break;
            
            case "Backdrop":
                UIMgr.Instance.HidePanel<AddFriendPopup>();
                break;
        }
    }
    
    private void SetSearchInfo(FriendSearchResponse response)
    {
        if (this == null || response?.players == null)
            return;

        var list = GetControl<ScrollRect>("SearchResultList");
        if (list == null || list.content == null)
            return;

        var content = list.content;
        
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        
        foreach (var player in response.players)
        {
            var entry = Instantiate(_searchEntryPrefab, content, false);
            entry.SetPlayerInfo(player);
            entry.ShowMe();
        }

        var statusText = GetControl<Text>("SearchResultsStatus");
        if (statusText != null)
        {
            statusText.text = "没有找到匹配的玩家";
            statusText.gameObject.SetActive(response.players.Length == 0);
        }

        list.verticalNormalizedPosition = 1f;
    }

    private void SearchPlayers()
    {
        var input = GetControl<InputField>("SearchInput");
        if (input == null)
            return;

        string keyword = input.text.Trim();
        
        //让空格，中文，及特殊字符能正常传输
        string encodedKeyword = System.Uri.EscapeDataString(keyword);

        NetWorkMgr._httpAPI.Get<FriendSearchResponse>(
            $"/api/friends/search?keyword={encodedKeyword}",
            SetSearchInfo);
    }
}
