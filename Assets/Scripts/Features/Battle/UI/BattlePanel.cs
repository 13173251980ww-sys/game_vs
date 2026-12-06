using UnityEngine.UI;

public class BattlePanel : BasePanel
{
    private BattleCharacter _player;
    private BattleCharacter _opponent;
    
    public void SetBattleInfo(
        BattleCharacter player, CharacterConfig playerConfig,
        BattleCharacter opponent, CharacterConfig opponentConfig)
    {
        UnbindHealth();
        _player = player;
        _opponent = opponent;
        
        _player.HealthChanged += OnHealthChanged;
        _opponent.HealthChanged += OnHealthChanged;
        
        ShowFighter("PlayerStatus", player, playerConfig);
        ShowFighter("OpponentStatus", opponent, opponentConfig);
    }
    
    private void ShowFighter(string statusName, BattleCharacter character, CharacterConfig config)
    {
        var status = transform.Find($"Header/{statusName}");
        status.Find("RoleName").GetComponent<Text>().text = config.displayName;

        var portrait = status.Find("AvatarBadge/Mask/Portrait").GetComponent<Image>();
        portrait.sprite = config.portrait;
        portrait.enabled = config.portrait != null;

        ShowHealth(statusName, character);
    }
    
    private void ShowHealth(string statusName, BattleCharacter character)
    {
        var status = transform.Find($"Header/{statusName}");
        var fill = status.Find("HealthFillTrack/HealthFill").GetComponent<Image>();
        var value = status.Find("HealthValue").GetComponent<Text>();
        
        fill.fillAmount = (float)character.CurrentHp / character.MaxHp;
        value.text = $"{character.CurrentHp} / {character.MaxHp}";
    }
    
    private void OnHealthChanged(BattleCharacter character)
    {
        if (character == _player)
            ShowHealth("PlayerStatus", character);
        else if (character == _opponent)
            ShowHealth("OpponentStatus", character);
    }
    
    private void UnbindHealth()
    {
        if (_player != null)
            _player.HealthChanged -= OnHealthChanged;

        if (_opponent != null)
            _opponent.HealthChanged -= OnHealthChanged;
    }
    
    private void OnDestroy()
    {
        UnbindHealth();
    }
}
