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
    private static readonly int FireballChargeRatioId = Shader.PropertyToID("_ChargeRatio");
    private GameObject _chargeBall;
    private Vector3 _chargeBallBaseScale;
    private MeshRenderer _chargeBallVisual;
    private MaterialPropertyBlock _fireballProperties;
    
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
            _chargeBallVisual.transform.SetParent(source.parent, false);
            _chargeBallVisual.transform.localPosition = source.localPosition;
        }

        Transform visual = _chargeBallVisual.transform;
        visual.rotation = GetFireballRotation(-transform.forward);
        visual.localScale = _chargeBallBaseScale * GetFireballScale(chargeRatio);
        ApplyFireballCharge(_chargeBallVisual, chargeRatio);
        _chargeBallVisual.gameObject.SetActive(true);
    }

    public Transform CreateFireballVisual(Vector3 position, Vector3 direction, float chargeRatio)
    {
        MeshRenderer renderer = CreateFireballRenderer("FireballVisual");
        if (renderer == null)
            return null;

        Transform visual = renderer.transform;
        visual.SetPositionAndRotation(position, GetFireballRotation(direction));
        visual.localScale = _chargeBall.transform.lossyScale * GetFireballScale(chargeRatio);
        ApplyFireballCharge(renderer, chargeRatio);
        return visual;
    }

    private MeshRenderer CreateFireballRenderer(string name)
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
        var renderer = visual.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = sourceRenderer.sharedMaterials;
        return renderer;
    }

    private void ApplyFireballCharge(MeshRenderer renderer, float chargeRatio)
    {
        _fireballProperties ??= new MaterialPropertyBlock();
        _fireballProperties.SetFloat(FireballChargeRatioId, Mathf.Clamp01(chargeRatio));
        renderer.SetPropertyBlock(_fireballProperties);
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
