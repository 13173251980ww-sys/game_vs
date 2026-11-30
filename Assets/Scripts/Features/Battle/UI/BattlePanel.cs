using UnityEngine.UI;

public class BattlePanel : BasePanel
{
    private BattleHealth _playerHealth;
    private BattleHealth _opponentHealth;
    
    public void SetBattleInfo(
        BattleHealth player, CharacterConfig playerConfig,
        BattleHealth opponent, CharacterConfig opponentConfig)
    {
        UnbindHealth();
        _playerHealth = player;
        _opponentHealth = opponent;
        
        _playerHealth.HealthChanged += OnHealthChanged;
        _opponentHealth.HealthChanged += OnHealthChanged;
        
        ShowFighter("PlayerStatus", player, playerConfig);
        ShowFighter("OpponentStatus", opponent, opponentConfig);
    }
    
    private void ShowFighter(string statusName, BattleHealth health, CharacterConfig config)
    {
        var status = transform.Find($"Header/{statusName}");
        status.Find("RoleName").GetComponent<Text>().text = config.displayName;

        var portrait = status.Find("AvatarBadge/Mask/Portrait").GetComponent<Image>();
        portrait.sprite = config.portrait;
        portrait.enabled = config.portrait != null;

        ShowHealth(statusName, health);
    }
    
    private void ShowHealth(string statusName, BattleHealth health)
    {
        var status = transform.Find($"Header/{statusName}");
        var fill = status.Find("HealthFillTrack/HealthFill").GetComponent<Image>();
        var value = status.Find("HealthValue").GetComponent<Text>();
        
        fill.fillAmount = (float)health.CurrentHp / health.MaxHp;
        value.text = $"{health.CurrentHp} / {health.MaxHp}";
    }
    
    private void OnHealthChanged(BattleHealth health)
    {
        if (health == _playerHealth)
            ShowHealth("PlayerStatus", health);
        else if (health == _opponentHealth)
            ShowHealth("OpponentStatus", health);
    }
    
    private void UnbindHealth()
    {
        if (_playerHealth != null)
            _playerHealth.HealthChanged -= OnHealthChanged;

        if (_opponentHealth != null)
            _opponentHealth.HealthChanged -= OnHealthChanged;
    }
    
    private void OnDestroy()
    {
        UnbindHealth();
    }
}
