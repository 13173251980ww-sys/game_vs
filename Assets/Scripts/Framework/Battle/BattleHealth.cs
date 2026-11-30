using System;
using UnityEngine;

public class BattleHealth : MonoBehaviour
{
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public event Action<BattleHealth> HealthChanged;

    public void Initialize(int maxHp)
    {
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
    }
    
    public void TakeDamage(int damage)
    {
        if (damage <= 0 || CurrentHp == 0)
            return;
        
        CurrentHp = Mathf.Max(0, CurrentHp - damage);
        HealthChanged?.Invoke(this);
    }
}