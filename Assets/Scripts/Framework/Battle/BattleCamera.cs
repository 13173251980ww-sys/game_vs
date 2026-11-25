using UnityEngine;

public class BattleCamera : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(3.7f, 2.2f, -3.5f);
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

        transform.position = _target.position + _target.rotation *offset+ _target.forward * lookAheadDistance;
        
        Vector3 lookPoint = _target.position + Vector3.up * lookHeight;
        
        transform.LookAt(lookPoint);
    }
}
