using UnityEngine;

public class MeleeAttackRange : MonoBehaviour
{
    [SerializeField] private Vector3 centerOffset = new Vector3(0f, 1.22f, -0.39f);
    [SerializeField] private Vector3 size = new Vector3(0.6f, 0.32f, 0.50f);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.matrix = Matrix4x4.TRS(
            transform.position,
            transform.rotation,
            Vector3.one
        );

        Gizmos.DrawWireCube(centerOffset, size);
    }
}