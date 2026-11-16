using UnityEngine;
using UnityEngine.UI;

public class GachaPanel : BasePanel
{
    [SerializeField] private CharacterCatalog _characterCatalog;
    
    protected override void ClickButton(string controlName)
    {
        switch (controlName)
        {
            case "ExitButton":
                UIMgr.Instance.HidePanel<GachaPanel>();
                UIMgr.Instance.GetPanel<MainPanel>().Refresh();
                break;
            case "DrawButton":
                DrawOnce();
                break;
        }
    }
    
    private void SetGold(int coins)
    {
        var goldAmount = GetControl<Text>("GoldAmount");
        if (goldAmount != null)
            goldAmount.text = coins.ToString();
    }
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);
        Refresh();
    }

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
    
    private void DrawOnce()
    {
        NetWorkMgr._httpAPI.Post<GachaDrawResponse>(
            "/api/gacha/draw",
            null,
            OnDrawSucceeded);
    }
    
    private void OnDrawSucceeded(GachaDrawResponse response)
    {
        var character = _characterCatalog.FindById(response.characterId);
        
        SetGold(response.coins);
        
        UIMgr.Instance.ShowPanel<TipPopup>(E_UILayer.System, tipPopup =>
        {
            tipPopup.SetMessage($"你抽到了{character.displayName}");
        } );
    }
}