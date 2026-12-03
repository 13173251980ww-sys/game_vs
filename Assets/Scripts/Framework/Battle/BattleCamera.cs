using UnityEngine;

public class BattleCamera : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(1.1f, 2.2f, 4.5f);
    [SerializeField] private float lookHeight = 1.2f;
    [SerializeField] private float lookAheadDistance = 1.5f;
    
    private Transform _target;
    
    public void Follow(Transform character)
    {
        _target = character;
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        transform.position = _target.position + _target.rotation * offset;

        // Character models face along their local negative Z axis.
        Vector3 lookPoint = _target.position + Vector3.up * lookHeight
            - _target.forward * lookAheadDistance;

        transform.LookAt(lookPoint);
    }
}
