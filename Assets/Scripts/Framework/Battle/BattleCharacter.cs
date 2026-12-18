using UnityEngine;
using System;
using GameVs.Battle.Protocol;

/// <summary>
/// 管理场景中角色的战斗属性与表现。
/// </summary>
public class BattleCharacter : MonoBehaviour
{
    private static readonly int HitReactState = Animator.StringToHash("HitReaction.HitReact");
    private static readonly int EmptyHitReactionState = Animator.StringToHash("HitReaction.Empty");

    [SerializeField] private SkinnedMeshRenderer[] appearanceRenderers;
    private int _hitReactionLayer;

    private void Awake()
    {
        Animator = GetComponentInChildren<Animator>();
        _hitReactionLayer = Animator.GetLayerIndex("HitReaction");
        if (_hitReactionLayer >= 0)
            Animator.SetLayerWeight(_hitReactionLayer, 0f);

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
    
    /// <summary>
    /// 将角色默认外观配置应用到模型。
    /// </summary>
    internal bool ApplyDefaultAppearance(CharacterDefaultAppearance appearance)
    {
        if (!appearance.TryApplyTo(appearanceRenderers))
            return false;

        Animator.Rebind();
        return true;
    }

    //动画
    public Animator Animator { get; private set; }

    internal void PlayHitReaction()
    {
        if (_hitReactionLayer < 0)
            return;

        Animator.SetLayerWeight(_hitReactionLayer, 1f);
        Animator.CrossFadeInFixedTime(HitReactState, 0.03f, _hitReactionLayer, 0f);
    }

    private void LateUpdate()
    {
        // 受击退出过渡结束后，关闭覆盖层，把上半身交回基础动画层。
        if (_hitReactionLayer >= 0 &&
            Animator.GetLayerWeight(_hitReactionLayer) > 0f &&
            !Animator.IsInTransition(_hitReactionLayer) &&
            Animator.GetCurrentAnimatorStateInfo(_hitReactionLayer).fullPathHash == EmptyHitReactionState)
        {
            Animator.SetLayerWeight(_hitReactionLayer, 0f);
        }
    }
    
    #region 攻击力
    public int AttackPower { get; private set; }
    
    /// <summary>
    /// 根据角色配置初始化攻击力。
    /// </summary>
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

    /// <summary>
    /// 根据角色配置初始化生命值。
    /// </summary>
    public void InitializeHealth(int maxHp)
    {
        _healthState = null;
        MaxHp = Mathf.Max(1, maxHp);
        CurrentHp = MaxHp;
    }

    /// <summary>
    /// 绑定用于战斗的逻辑状态。
    /// </summary>
    public void BindState(PlayerState state)
    {
        _healthState = state;
        SyncHpFromState();
    }

    /// <summary>
    /// 将逻辑状态中的血量同步到角色显示数据。
    /// </summary>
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
    [SerializeField] private ParticleSystem chargeSparksPrefab;
    [SerializeField] private TrailRenderer flightTrailPrefab;
    [SerializeField] private ParticleSystem fireballImpactPrefab;
    private ParticleSystem _chargeSparks;
    private GameObject _chargeBall;
    private Vector3 _chargeBallBaseScale;
    private MeshRenderer _chargeBallVisual;
    private MaterialPropertyBlock _fireballProperties;
    
    /// <summary>
    /// 更新角色手中蓄力火球的显示。
    /// </summary>
    public void PresentChargeBall(bool visible, float chargeRatio)
    {
        if (!visible)
        {
            if (_chargeBallVisual != null && _chargeBallVisual.gameObject.activeSelf)
            {
                if (_chargeSparks != null)
                    _chargeSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _chargeBallVisual.gameObject.SetActive(false);
            }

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
            _chargeBallVisual.transform.localScale = _chargeBallBaseScale;
            if (chargeSparksPrefab != null)
            {
                // 先按世界尺寸创建，抵消手部骨骼的缩放，再随球体一同蓄力放大。
                _chargeSparks = Instantiate(chargeSparksPrefab, source.position, source.rotation);
                _chargeSparks.transform.SetParent(_chargeBallVisual.transform, true);
                _chargeSparks.transform.localScale *= 0.55f;
            }
        }

        Transform visual = _chargeBallVisual.transform;
        visual.rotation = GetFireballRotation(-transform.forward);
        visual.localScale = _chargeBallBaseScale * GetFireballScale(chargeRatio);
        ApplyFireballCharge(_chargeBallVisual, chargeRatio);
        if (_chargeSparks != null)
        {
            var emission = _chargeSparks.emission;
            emission.rateOverTime = Mathf.Lerp(16f, 33f, chargeRatio);
        }
        _chargeBallVisual.gameObject.SetActive(true);
    }

    /// <summary>
    /// 创建并初始化飞行火球表现对象。
    /// </summary>
    public Transform CreateFireballVisual(Vector3 position, Vector3 direction, float chargeRatio)
    {
        MeshRenderer renderer = CreateFireballRenderer("FireballVisual");
        if (renderer == null)
            return null;

        Transform visual = renderer.transform;
        visual.SetPositionAndRotation(position, GetFireballRotation(direction));
        visual.localScale = _chargeBall.transform.lossyScale * GetFireballScale(chargeRatio);
        ApplyFireballCharge(renderer, chargeRatio);
        if (flightTrailPrefab != null)
        {
            var trail = Instantiate(flightTrailPrefab, position, visual.rotation);
            trail.transform.SetParent(visual, true);
            trail.time *= Mathf.Lerp(0.56f, 1f, chargeRatio);
            trail.widthMultiplier *= Mathf.Lerp(0.5f, 1f, chargeRatio);
            trail.Clear();
        }
        return visual;
    }

    /// <summary>
    /// 在命中位置播放火球反馈效果。
    /// </summary>
    public void PlayFireballImpact(Vector3 position, float chargeRatio)
    {
        if (fireballImpactPrefab == null)
            return;

        var impact = Instantiate(fireballImpactPrefab, position, Quaternion.identity);
        impact.transform.localScale *= Mathf.Lerp(0.8f, 1.24f, chargeRatio);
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
