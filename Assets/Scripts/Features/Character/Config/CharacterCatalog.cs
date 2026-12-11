using UnityEngine;

/// <summary>
/// 保存角色配置并提供按角色 ID 查询的入口。
/// </summary>
[CreateAssetMenu(
    fileName = "CharacterCatalog",
    menuName = "Game/角色目录")]
public class CharacterCatalog : ScriptableObject
{
    [SerializeField] private CharacterConfig[] characters;
    
    /// <summary>
    /// 按角色 ID 查找对应的角色配置。
    /// </summary>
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
