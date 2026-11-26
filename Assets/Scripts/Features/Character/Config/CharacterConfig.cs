
using UnityEngine;

[CreateAssetMenu(
    fileName="NewCharacterConfig",
    menuName="Game/角色配置")]
public class CharacterConfig : ScriptableObject
{
    public int characterId;
    
    public string displayName;
    
    public string modelAddress;
    
    public bool canBattle;
    
    public Sprite portrait;
}