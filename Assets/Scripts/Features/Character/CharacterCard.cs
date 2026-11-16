using UnityEngine.UI;

namespace Features.Character
{
    public class CharacterCard : BasePanel
    {
        public void SetCardInfo(CharacterConfig character)
        {
            GetControl<Text>("CharacterName").text = character.displayName;

            var portrait = GetControl<Image>("Portrait");
            portrait.sprite = character.portrait;
            portrait.enabled = character.portrait != null;
        }
    }
}