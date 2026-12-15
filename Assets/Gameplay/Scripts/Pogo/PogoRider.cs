using UnityEngine;

/// <summary>
/// Brings the skeleton on the stick to life: its body hangs on a spring that every landing, jump and turn of the stick
/// tugs at. The spring picks the pose between stretched and crouched (the Animator) and sways the hips, the back and the
/// head over it.
/// </summary>
/// <remarks>
/// Hands and feet are not its business: FastIK puts them on the stick afterwards, in its own LateUpdate.
/// </remarks>
[DefaultExecutionOrder(-10)]
public class PogoRider : MonoBehaviour
{
    private static readonly int CrouchParameter = Animator.StringToHash("Crouch");

    [SerializeField] private PogoController _controller;
    [SerializeField] private Animator _animator;

    [Header("Spring of the body")]
    [Tooltip("Swings per second.")]
    [SerializeField, Min(0.1f)] private float _frequency = 2.4f;

    [Tooltip("How fast the swinging dies out. 1: no swinging at all.")]
    [SerializeField, Range(0f, 1.5f)] private float _damping = 0.35f;

    [Tooltip("How much of the stick's jolts the body feels.")]
    [SerializeField, Min(0f)] private float _inertia = 0.6f;

    [Tooltip("The spring's offset that takes the body most of the way to the stretched or the crouched pose, metres.")]
    [SerializeField, Min(0.01f)] private float _crouchRange = 0.28f;

    [Header("Sway")]
    [Tooltip("How far the hips may be carried to the sides, forward and back, metres.")]
    [SerializeField, Min(0f)] private float _hipsSway = 0.06f;

    [Tooltip("How far the back bends with the sway, degrees.")]
    [SerializeField, Min(0f)] private float _spineSway = 14f;

    [Tooltip("How far the back goes along with the lean of the stick, degrees at the full lean.")]
    [SerializeField, Min(0f)] private float _spineLean = 10f;

    [Header("Head")]
    [Tooltip("How much the head stays upright while the stick leans.")]
    [SerializeField, Range(0f, 1f)] private float _headUpright = 0.6f;

    [Tooltip("How far the head looks into the turn, degrees at the full turn.")]
    [SerializeField, Range(0f, 80f)] private float _headTurn = 28f;

    private Transform _root;
    private Transform _hips;
    private Transform _spine;
    private Transform _chest;
    private Transform _head;

    private Vector3 _offset;
    private Vector3 _offsetVelocity;
    private Vector3 _lastVelocity;

    private bool _isPosed;
    private Vector3 _hipsPosition;
    private Quaternion _spineRotation;
    private Quaternion _chestRotation;
    private Quaternion _headRotation;

    private void Awake()
    {
        _root = _controller.transform;
        _hips = _animator.GetBoneTransform(HumanBodyBones.Hips);
        _spine = _animator.GetBoneTransform(HumanBodyBones.Spine);
        _chest = _animator.GetBoneTransform(HumanBodyBones.Chest);
        _head = _animator.GetBoneTransform(HumanBodyBones.Head);
    }

    private void FixedUpdate()
    {
        // The rider falls as freely as the stick does: only what the stick does besides falling pulls them apart.
        Vector3 velocity = _controller.Velocity;
        Vector3 jolt = velocity - _lastVelocity + Vector3.up * (_controller.Config.Gravity * Time.fixedDeltaTime);
        _lastVelocity = velocity;

        _offsetVelocity -= _root.InverseTransformDirection(jolt) * _inertia;
    }

    private void Update()
    {
        // The Animator writes the bones anew, but not when it is paused or culled: without this the sway would pile up.
        RestorePose();

        Swing(Mathf.Min(Time.deltaTime, 1f / 30f));
        _animator.SetFloat(CrouchParameter, -Soften(_offset.y / _crouchRange));
    }

    private void LateUpdate()
    {
        StorePose();

        float swayX = Soften(_offset.x / _crouchRange);
        float swayZ = Soften(_offset.z / _crouchRange);
        Vector2 lean = _controller.Lean;

        _hips.position += _root.TransformDirection(new Vector3(swayX, 0f, swayZ) * _hipsSway);

        float bendForward = swayZ * _spineSway + lean.y * _spineLean;
        float bendRight = swayX * _spineSway + lean.x * _spineLean;
        Quaternion bend = Quaternion.AngleAxis(bendForward * 0.5f, _root.right) *
                          Quaternion.AngleAxis(-bendRight * 0.5f, _root.forward);
        _spine.rotation = bend * _spine.rotation;
        _chest.rotation = bend * _chest.rotation;

        Quaternion upright = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(_root.up, Vector3.up), _headUpright);
        _head.rotation = Quaternion.AngleAxis(lean.x * _headTurn, Vector3.up) * upright * _head.rotation;
    }

    private void Swing(float deltaTime)
    {
        float angular = _frequency * 2f * Mathf.PI;
        _offsetVelocity -= (_offset * (angular * angular) + _offsetVelocity * (2f * _damping * angular)) * deltaTime;
        _offset += _offsetVelocity * deltaTime;
    }

    /// <summary>-1 to 1, flatter towards the ends: a harder jolt always shows, but never breaks the body.</summary>
    private static float Soften(float value)
    {
        return (float)System.Math.Tanh(value);
    }

    private void StorePose()
    {
        _hipsPosition = _hips.localPosition;
        _spineRotation = _spine.localRotation;
        _chestRotation = _chest.localRotation;
        _headRotation = _head.localRotation;
        _isPosed = true;
    }

    private void RestorePose()
    {
        if (!_isPosed)
            return;

        _hips.localPosition = _hipsPosition;
        _spine.localRotation = _spineRotation;
        _chest.localRotation = _chestRotation;
        _head.localRotation = _headRotation;
    }
}
