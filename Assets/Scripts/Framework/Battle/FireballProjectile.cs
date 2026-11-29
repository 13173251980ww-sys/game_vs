using UnityEngine;

public class FireballProjectile: MonoBehaviour
{
    private const float Speed = 6f;
    private bool _hasHit;

    public void Launch(Vector3 direction, CharacterController owner)
    {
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
        if (_hasHit || !(other is CharacterController target))
            return;

        _hasHit = true;
        Debug.Log($"火球命中：{target.gameObject.name}");
        Destroy(gameObject);
    }
}
