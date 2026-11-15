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
                UIMgr.Instance.GetPanel<MainPanel>().RefreshWallet();
                break;
            case "DrawButton":
                DrawOnce();
                break;
        }
    }
    
    public override void ShowMe(bool isFade = false)
    {
        base.ShowMe(isFade);

        NetWorkMgr._httpAPI.Get<WalletResponse>(
            "/api/wallet",
            response =>
            {
                if (this != null && response != null)
                    SetGold(response.coins);
            });
    }

    public void SetGold(int gold)
    {
        GetControl<Text>("GoldAmount").text = $"{gold}";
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
        if (this == null)
        {
            Debug.LogError($"角色目录中找不到 ID {response.characterId}");
            return;
        }
        
        var character = _characterCatalog.FindById(response.characterId);
        
        SetGold(response.coins);
    }
}