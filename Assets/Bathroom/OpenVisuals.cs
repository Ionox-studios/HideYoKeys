using UnityEngine;

public class OpenVisuals : MonoBehaviour
{
    //not actually visuals this is the mesh collider too lol
    [SerializeField] private GameObject closedVisual;
    [SerializeField] private GameObject openVisual;

    public void Apply(bool isOpen)
    {
        closedVisual.SetActive(!isOpen);
        openVisual.SetActive(isOpen);
    }
}