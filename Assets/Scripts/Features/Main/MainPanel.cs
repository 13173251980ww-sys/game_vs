using UnityEngine.UI;

public class MainPanel : BasePanel
{
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "RoleButton":
                
                break;
            case "FriendButton":
                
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
        }
    }

    public void SetContent(string content)
    {
        var name = GetControl<Text>("AccountName");
        if(name != null)
            name.text =content;
    }
    
    private void AddCoins()
    {
        NetWorkMgr._httpAPI.Post<WalletResponse>(
            "/api/wallet", null, UpdateCoinText);
    }

    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);
        RefreshWallet();
    }
    
    public void RefreshWallet()
    {
        NetWorkMgr._httpAPI.Get<WalletResponse>("/api/wallet", UpdateCoinText);
    }
    
    private void UpdateCoinText(WalletResponse response)
    {
        if (this == null || response == null)
            return;
        
        GetControl<Text>("GoldAmount").text = response.coins.ToString();
    }
}
