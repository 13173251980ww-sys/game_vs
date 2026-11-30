using UnityEngine;

public class FireballProjectile: MonoBehaviour
{
    private const float Speed = 6f;
    private bool _hasHit;
    private int _damage;

    public void Launch(Vector3 direction, CharacterController owner, int damage)
    {
        _damage = damage;
        var sphere = GetComponent<SphereCollider>();
        sphere.isTrigger = true;
        Physics.IgnoreCollision(sphere, owner);

        var body = GetComponent<Rigidbody>();
        body.useGravity = false;
        body.linearVelocity = direction.normalized * Speed;

        Destroy(gameObject, 2f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (BattleMgr.Instance.CurrentState is not BattleRunningState)
            return;
        
        if (_hasHit || !(other is CharacterController target))
            return;
        
        if (!target.TryGetComponent<BattleHealth>(out var health))
            return;

        _hasHit = true;
        
        health.TakeDamage(_damage);

        Debug.Log($"火球命中 {target.name}，剩余血量 {health.CurrentHp}/{health.MaxHp}");
        Destroy(gameObject);
    }
}
