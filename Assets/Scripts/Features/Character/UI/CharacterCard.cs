using UnityEngine.UI;
/// <summary>
/// 根据角色配置展示单张角色卡片。
/// </summary>
public class CharacterCard : BasePanel
{
    /// <summary>
    /// 根据角色配置设置卡片名称和头像。
    /// </summary>
    public void SetCardInfo(CharacterConfig character)
    {
        GetControl<Text>("CharacterName").text = character.displayName;

        var portrait = GetControl<Image>("Portrait");
        portrait.sprite = character.portrait;
        portrait.enabled = character.portrait != null;
    }
}
