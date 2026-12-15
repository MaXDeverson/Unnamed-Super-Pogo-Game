using UnityEngine;

/// <summary>
/// Slides the lower part of the stick into the body while the spring is pressed, so the tip stays on the ground.
/// </summary>
public class PogoStickView : MonoBehaviour
{
    [SerializeField] private PogoController _controller;

    [Tooltip("The lower part of the stick: the rod with the tip.")]
    [SerializeField] private Transform _rod;

    private Vector3 _restPosition;

    private void Awake()
    {
        _restPosition = _rod.localPosition;
    }

    private void LateUpdate()
    {
        Vector3 offset = _controller.transform.up * _controller.DrawnCompression;
        _rod.localPosition = _restPosition + _rod.parent.InverseTransformVector(offset);
    }
}
