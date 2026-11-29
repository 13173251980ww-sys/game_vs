using UnityEngine;

public class FireballProjectile: MonoBehaviour
{
    private const float Speed = 6f;
    private Vector3 _direction;

    public void Launch(Vector3 direction)
    {
        _direction = direction.normalized;
        Destroy(gameObject, 2f);
    }

    private void Update()
    {
        transform.position += _direction * (Speed * Time.deltaTime);
    }
}
