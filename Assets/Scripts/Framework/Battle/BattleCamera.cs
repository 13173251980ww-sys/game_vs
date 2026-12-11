using UnityEngine;

/// <summary>
/// 根据战斗角色调整相机位置和朝向。
/// </summary>
public class BattleCamera : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(1.1f, 2.2f, 4.5f);
    [SerializeField] private float lookHeight = 1.2f;
    [SerializeField] private float lookAheadDistance = 1.5f;
    
    private Transform _characterRoot;
    private Transform _model;
    
    /// <summary>
    /// 设置相机跟随的战斗角色。
    /// </summary>
    public void Follow(BattleCharacter character)
    {
        _characterRoot = character.transform;
        _model = character.Animator.transform;
    }

    /// <summary>
    /// 在帧末根据目标更新相机表现。
    /// </summary>
    private void LateUpdate()
    {
        if (_model == null)
            return;

        Vector3 followPosition = _model.position;
        transform.position = followPosition + _characterRoot.rotation * offset;
        
        Vector3 lookPoint = followPosition + Vector3.up * lookHeight
            - _characterRoot.forward * lookAheadDistance;

        transform.LookAt(lookPoint);
    }
}
