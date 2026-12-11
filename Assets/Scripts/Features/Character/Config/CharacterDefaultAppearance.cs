using System;
using UnityEngine;

/// <summary>
/// 保存角色默认外观所需的资源配置。
/// </summary>
public sealed class CharacterDefaultAppearance : ScriptableObject
{
    [Serializable]
    private struct RendererAppearance
    {
        public Mesh mesh;
        public Material[] materials;
    }

    [SerializeField] private RendererAppearance[] renderers;

    /// <summary>
    /// 将默认外观配置应用到目标渲染器。
    /// </summary>
    internal bool TryApplyTo(SkinnedMeshRenderer[] targets)
    {
        if (renderers == null || targets == null || renderers.Length == 0 ||
            renderers.Length != targets.Length)
        {
            return false;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            if (targets[i] == null || renderers[i].mesh == null || renderers[i].materials == null)
                return false;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            targets[i].sharedMesh = renderers[i].mesh;
            targets[i].sharedMaterials = renderers[i].materials;
        }

        return true;
    }
}
