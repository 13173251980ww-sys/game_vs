using System;
using UnityEngine;
using GameVs.Battle.Protocol;

public class BattleHealth : MonoBehaviour
{
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public event Action<BattleHealth> HealthChanged;
    private PlayerState _state;

    public void Initialize(int maxHp)
    {
        _state = null;
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
    }

    public void BindState(PlayerState state)
    {
        _state = state;
        SyncHpFromState();
    }

    public void SyncHpFromState()
    {
        if (_state == null || CurrentHp == _state.Hp)
            return;

        CurrentHp = _state.Hp;
        HealthChanged?.Invoke(this);
    }
    
    public void TakeDamage(int damage)
    {
        if (damage <= 0)
            return;

        if (_state != null)
        {
            _state.Hp = Mathf.Max(0, _state.Hp - damage);
            SyncHpFromState();
            return;
        }

        if (CurrentHp == 0)
            return;
        
        CurrentHp = Mathf.Max(0, CurrentHp - damage);
        HealthChanged?.Invoke(this);
    }
}
