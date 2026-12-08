using System;
using UnityEngine;

public sealed class CharacterDefaultAppearance : ScriptableObject
{
    [Serializable]
    private struct RendererAppearance
    {
        public Mesh mesh;
        public Material[] materials;
    }

    [SerializeField] private RendererAppearance[] renderers;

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
