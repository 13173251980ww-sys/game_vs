using UnityEngine.UI;

using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 展示战斗双方的信息与战斗操作界面。
/// </summary>
public class BattlePanel : BasePanel
{
    private BattleCharacter _player;
    private BattleCharacter _opponent;
    private int _playerHp;
    private int _opponentHp;
    private readonly List<Sequence> _damageAnimations = new List<Sequence>();
    
    /// <summary>
    /// 设置战斗双方角色信息并初始化界面。
    /// </summary>
    public void SetBattleInfo(
        BattleCharacter player, CharacterConfig playerConfig,
        BattleCharacter opponent, CharacterConfig opponentConfig)
    {
        UnbindHealth();
        ClearDamageNumbers();
        _player = player;
        _opponent = opponent;
        _playerHp = player.CurrentHp;
        _opponentHp = opponent.CurrentHp;
        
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
            UpdateHealth("PlayerStatus", character, ref _playerHp);
        else if (character == _opponent)
            UpdateHealth("OpponentStatus", character, ref _opponentHp);
    }

    private void UpdateHealth(string statusName, BattleCharacter character, ref int previousHp)
    {
        int damage = previousHp - character.CurrentHp;
        previousHp = character.CurrentHp;
        ShowHealth(statusName, character);
        if (damage > 0 && isActiveAndEnabled && SettingsPopup.ShowDamageNumbers)
            ShowDamageNumber(character, damage);
    }

    private void ShowDamageNumber(BattleCharacter character, int damage)
    {
        var battleCamera = Camera.main;
        if (battleCamera == null) return;

        Vector3 headPosition = character.transform.position + Vector3.up * 1.8f;
        Vector3 screenPoint = battleCamera.WorldToScreenPoint(headPosition);
        var root = (RectTransform)transform;
        if (screenPoint.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                root, screenPoint, UIMgr.Instance.UICamera, out var start))
            return;

        var item = PoolMgr.Instance.GetObj("UI/DamageNumber");
        var label = item.GetComponent<Text>();
        var rect = label.rectTransform;
        rect.SetParent(root, false);
        rect.anchoredPosition3D = start;
        rect.localScale = Vector3.one * 0.8f;
        label.text = damage.ToString();
        label.color = new Color(1f, 0.84f, 0.35f);

        var animation = DOTween.Sequence().SetAutoKill(true);
        _damageAnimations.Add(animation);
        animation.Append(rect.DOAnchorPosY(start.y + 72f, 0.6f).SetEase(Ease.OutQuad));
        animation.Join(rect.DOScale(1f, 0.14f).SetEase(Ease.OutBack));
        animation.Insert(0.32f, label.DOFade(0f, 0.28f));
        animation.OnKill(() =>
        {
            _damageAnimations.Remove(animation);
            if (item != null)
                PoolMgr.Instance.PushObj(item);
        });
    }

    public void ClearDamageNumbers()
    {
        for (int i = _damageAnimations.Count - 1; i >= 0; i--)
            _damageAnimations[i].Kill(false);
    }

    public override void HideMe(UnityAction callback = null)
    {
        ClearDamageNumbers();
        base.HideMe(callback);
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
        ClearDamageNumbers();
        UnbindHealth();
    }
}
