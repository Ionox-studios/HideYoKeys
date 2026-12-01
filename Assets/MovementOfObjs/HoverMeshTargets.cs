using UnityEngine;

[DisallowMultipleComponent]
public class HoverMeshTargets : MonoBehaviour
{
    [SerializeField] private MeshRenderer[] renderers;

    internal MeshRenderer[] Renderers => renderers;
}
