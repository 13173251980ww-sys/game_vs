using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 发起抽卡请求并根据结果通知余额和角色数据变化。
/// </summary>
public class GachaPanel : BasePanel
{
    [SerializeField] private CharacterCatalog _characterCatalog;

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
            case "ExitButton":
                UIMgr.Instance.HidePanel<GachaPanel>();
                break;
            case "DrawButton":
                DrawOnce();
                break;
        }
    }
    
    /// <summary>
    /// 将金币余额显示到抽卡界面。
    /// </summary>
    private void SetGold(int coins)
    {
        var goldAmount = GetControl<Text>("GoldAmount");
        if (goldAmount != null)
            goldAmount.text = coins.ToString();
    }

    public override void ShowMe()
    {
        base.ShowMe();
        Refresh();
    }

    /// <summary>
    /// 请求并刷新当前金币余额。
    /// </summary>
    public void Refresh()
    {
        NetWorkMgr._httpAPI.Get<WalletResponse>(
            "/api/wallet",
            response =>
            {
                if (this != null && response != null)
                    SetGold(response.coins);
            });
    }
    
    /// <summary>
    /// 发送一次抽卡请求。
    /// </summary>
    private void DrawOnce()
    {
        string accessToken = AuthSession.AccessToken;
        NetWorkMgr._httpAPI.Post<GachaDrawResponse>("/api/gacha/draw", null, response =>
        {
            if (response != null && AuthSession.AccessToken == accessToken)
                OnDrawSucceeded(response);
        });
    }

    /// <summary>
    /// 通知余额和角色数据变化，并显示抽卡结果。
    /// </summary>
    private void OnDrawSucceeded(GachaDrawResponse response)
    {
        EventCenter.Instance.EventTrigger<int>(E_EventType.E_CoinsChanged, response.coins);
        EventCenter.Instance.EventTrigger<int>(E_EventType.E_OwnedCharactersChanged, response.characterId);
        if (this == null || !isActiveAndEnabled)
            return;

        var character = _characterCatalog.FindById(response.characterId);
        
        UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, tipPopup =>
        {
            tipPopup.SetMessage($"你抽到了{character.displayName}");
        } );
    }
}
