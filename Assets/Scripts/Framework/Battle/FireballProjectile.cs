using UnityEngine;

public class FireballProjectile: MonoBehaviour
{
    private const float Speed = 6f;
    private int _damage;
    private Vector3 _direction;
    private int _framesLeft;
    
    private CharacterController _owner;
    private SphereCollider _sphere;
    
    public void Launch(Vector3 direction, CharacterController owner, int damage)
    {
        _damage = damage;
        _owner = owner;
        _sphere = GetComponent<SphereCollider>();
        _sphere.isTrigger = true;
        
        var body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        _direction = direction.normalized;
        _framesLeft = 40;
    }
    
    public bool AdvanceBattleFrame(float frameInterval, uint frameNumber)
    {
        Vector3 step = _direction * (Speed * frameInterval);

        if (!TryHitAlongStep(step, frameNumber))
        {
            transform.position += step;
            _framesLeft--;

            if (_framesLeft > 0)
                return true;
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
        return false;
    }

    private bool TryHitAlongStep(Vector3 step, uint frameNumber)
    {
        Bounds bounds = _sphere.bounds;
        Collider[] hits = Physics.OverlapCapsule(
            bounds.center,
            bounds.center + step,
            bounds.extents.x,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore);

        foreach (var hit in hits)
        {
            if (hit is not CharacterController target || target == _owner)
                continue;

            if (!target.TryGetComponent<BattleHealth>(out var health))
                continue;

            health.TakeDamage(_damage);
            Debug.Log($"战斗第 {frameNumber} 帧火球命中 {target.name}，剩余血量 {health.CurrentHp}");
            return true;
        }

        return false;
    }
    
    
}
