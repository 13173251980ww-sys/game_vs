using UnityEngine;

[CreateAssetMenu(
    fileName="NewCharacterConfig",
    menuName="Game/角色配置")]
public class CharacterConfig : ScriptableObject
{
    //显示
    public int characterId;
    public string displayName;
    public string modelAddress;
    public string defaultAppearanceAddress;
    public bool canBattle;
    public Sprite portrait;
    
    //战斗
    [Min(1)]public int maxHp = 100;
    [Min(1)]public int attackPower = 10;
}
