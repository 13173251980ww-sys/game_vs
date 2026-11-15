using UnityEngine;

[CreateAssetMenu(
    fileName = "CharacterCatalog",
    menuName = "Game/角色目录")]
public class CharacterCatalog : ScriptableObject
{
    [SerializeField] private CharacterConfig[] characters;
    
    public CharacterConfig FindById(int characterId)
    {
        foreach (var character in characters)
        {
            if(character.characterId == characterId)
            {
                return character;
            }
        }

        return null;
    }
}
