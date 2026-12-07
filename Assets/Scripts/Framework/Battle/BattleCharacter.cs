using UnityEngine;
using System;
using GameVs.Battle.Protocol;

public class BattleCharacter : MonoBehaviour
{
    private void Awake()
    {
        Animator = GetComponentInChildren<Animator>();

        foreach (var node in GetComponentsInChildren<Transform>(true))
        {
            if (node.name != "FirePoint")
                continue;

            _chargeBall = (node.Find("Fireball") ?? node.Find("Sphere"))?.gameObject;

            if (_chargeBall != null)
                _chargeBallBaseScale = _chargeBall.transform.localScale;

            break;
        }
    }
    
    //动画
    public Animator Animator { get; private set; }
    
    #region 攻击力
    public int AttackPower { get; private set; }
    
    public void InitializeAttackPower(int attackPower)
    {
        AttackPower = Mathf.Max(1, attackPower);
    }
    #endregion
    
    #region 血量
    public int MaxHp { get; private set; }
    public int CurrentHp { get; private set; }
    public event Action<BattleCharacter> HealthChanged;

    private PlayerState _healthState;

    public void InitializeHealth(int maxHp)
    {
        _healthState = null;
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
    }

    public void BindState(PlayerState state)
    {
        _healthState = state;
        SyncHpFromState();
    }

    public void SyncHpFromState()
    {
        if (_healthState == null || CurrentHp == _healthState.Hp)
            return;
        
        CurrentHp = _healthState.Hp;
        HealthChanged?.Invoke(this);
    }
    #endregion

    #region 技能
    private GameObject _chargeBall;
    private Vector3 _chargeBallBaseScale;
    private Transform _chargeBallVisual;
    
    public void PresentChargeBall(bool visible, float chargeRatio)
    {
        if (!visible)
        {
            if (_chargeBallVisual != null)
                _chargeBallVisual.gameObject.SetActive(false);

            return;
        }

        if (_chargeBallVisual == null)
        {
            _chargeBallVisual = CreateFireballRenderer("ChargeBallVisual");
            if (_chargeBallVisual == null)
                return;

            Transform source = _chargeBall.transform;
            _chargeBallVisual.SetParent(source.parent, false);
            _chargeBallVisual.localPosition = source.localPosition;
        }

        _chargeBallVisual.rotation = GetFireballRotation(-transform.forward);
        _chargeBallVisual.localScale = _chargeBallBaseScale * GetFireballScale(chargeRatio);
        _chargeBallVisual.gameObject.SetActive(true);
    }

    public Transform CreateFireballVisual(Vector3 position, Vector3 direction, float chargeRatio)
    {
        Transform visual = CreateFireballRenderer("FireballVisual");
        if (visual == null)
            return null;

        visual.SetPositionAndRotation(position, GetFireballRotation(direction));
        visual.localScale = _chargeBall.transform.lossyScale * GetFireballScale(chargeRatio);
        return visual;
    }

    private Transform CreateFireballRenderer(string name)
    {
        if (_chargeBall == null ||
            !_chargeBall.TryGetComponent<MeshFilter>(out var sourceMesh) ||
            sourceMesh.sharedMesh == null ||
            !_chargeBall.TryGetComponent<MeshRenderer>(out var sourceRenderer))
        {
            return null;
        }

        var visual = new GameObject(name);
        visual.layer = _chargeBall.layer;
        visual.AddComponent<MeshFilter>().sharedMesh = sourceMesh.sharedMesh;
        visual.AddComponent<MeshRenderer>().sharedMaterials = sourceRenderer.sharedMaterials;
        return visual.transform;
    }

    private Quaternion GetFireballRotation(Vector3 direction)
    {
        return Quaternion.LookRotation(direction) * _chargeBall.transform.localRotation;
    }

    private static float GetFireballScale(float chargeRatio)
    {
        return Mathf.Lerp(1f, 2f, chargeRatio);
    }
    #endregion
}
