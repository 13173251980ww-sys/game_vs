using UnityEngine.UI;

public class MainPanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "CharacterButton":
                UIMgr.Instance.ShowPanel<CharacterPanel>(E_UILayer.Middle);
                break;
            case "FriendButton":
                UIMgr.Instance.ShowPanel<FriendPanel>(E_UILayer.Middle);
                break;
            case "RoomButton":
                UIMgr.Instance.ShowPanel<RoomPanel>(E_UILayer.Middle);
                break;
            case "GachaButton":
                UIMgr.Instance.ShowPanel<GachaPanel>(E_UILayer.Middle);
                break;
            case "GoldAddButton":
                AddCoins();
                break;
            case "SettingsButton":
                UIMgr.Instance.ShowPanel<SettingsPopup>(E_UILayer.Top);
                break;
        }
    }
    
    public void SetAccountName(string content)
    {
        var name = GetControl<Text>("AccountName");
        if(name != null)
            name.text =content;
    }
    
    private void SetCoin(WalletResponse response)
    {
        if (this == null || response == null)
            return;
        
        GetControl<Text>("GoldAmount").text = response.coins.ToString();
    }
    
    private void AddCoins()
    {
        NetWorkMgr._httpAPI.Post<WalletResponse>(
            "/api/wallet", null, SetCoin);
    }
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);
        Refresh();
    }
    
    public void Refresh()
    {
        var accountName = GetControl<Text>("AccountName");
        if (accountName != null)
            accountName.text = AuthSession.Username;

        NetWorkMgr._httpAPI.Get<WalletResponse>("/api/wallet", SetCoin);
    }
}
