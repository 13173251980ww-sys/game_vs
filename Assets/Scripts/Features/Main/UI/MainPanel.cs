using UnityEngine.UI;

/// <summary>
/// 展示大厅信息并提供各业务面板入口。
/// </summary>
public class MainPanel : BasePanel
{
    private void OnEnable()
    {
        EventCenter.Instance.AddListener<int>(E_EventType.E_CoinsChanged, SetGold);
    }

    private void OnDisable()
    {
        EventCenter.Instance.RemoveListener<int>(E_EventType.E_CoinsChanged, SetGold);
    }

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
    
    /// <summary>
    /// 设置大厅中展示的账号名称。
    /// </summary>
    public void SetAccountName(string content)
    {
        var name = GetControl<Text>("AccountName");
        if(name != null)
            name.text =content;
    }
    
    /// <summary>
    /// 更新大厅金币余额显示。
    /// </summary>
    private void SetGold(int coins)
    {
        var goldAmount = GetControl<Text>("GoldAmount");
        if (goldAmount != null)
            goldAmount.text = coins.ToString();
    }

    private void AddCoins()
    {
        string accessToken = AuthSession.AccessToken;
        NetWorkMgr._httpAPI.Post<WalletResponse>("/api/wallet", null, response =>
        {
            if (response != null && AuthSession.AccessToken == accessToken)
                EventCenter.Instance.EventTrigger<int>(E_EventType.E_CoinsChanged, response.coins);
        });
    }
    /// <summary>
    /// 更新大厅战绩显示。
    /// </summary>
    private void SetBattleRecord(BattleRecordResponse response)
    {
        if (this == null || response == null)
            return;

        GetControl<Text>("WinCount").text = response.winCount.ToString();
        GetControl<Text>("LossCount").text = response.lossCount.ToString();
    }
    
    public override void ShowMe()
    {
        base.ShowMe();
        Refresh();
    }
    
    public void Refresh()
    {
        var accountName = GetControl<Text>("AccountName");
        if (accountName != null)
            accountName.text = AuthSession.Username;

        NetWorkMgr._httpAPI.Get<WalletResponse>("/api/wallet", response =>
        {
            if (this != null && response != null)
                SetGold(response.coins);
        });
        NetWorkMgr._httpAPI.Get<BattleRecordResponse>("/api/auth/me/battle-record", SetBattleRecord);
    }
}
