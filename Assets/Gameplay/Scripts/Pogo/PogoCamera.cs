using UnityEngine;

/// <summary>
/// Flies behind the character and turns after it, smoothly. The jumps are softened, so the picture does not bob along.
/// With a wall behind the character the camera rises over it instead of bumping into the character's back.
/// A swipe turns the camera around the character; some time after it the camera comes back behind.
/// </summary>
[DefaultExecutionOrder(100)]
public class PogoCamera : MonoBehaviour
{
    private const float PitchStep = 6f;

    [SerializeField] private PogoController _target;

    [Header("Position")]
    [SerializeField, Min(0.5f)] private float _distance = 5.5f;

    [Tooltip("How far the camera looks down, degrees.")]
    [SerializeField, Range(-20f, 80f)] private float _pitch = 16f;

    [Tooltip("The point the camera looks at, above the tip of the stick, metres.")]
    [SerializeField] private float _lookHeight = 1.5f;

    [Header("Smoothing, seconds")]
    [Tooltip("How long the camera takes to turn after the character.")]
    [SerializeField, Min(0f)] private float _turnTime = 0.4f;

    [SerializeField, Min(0f)] private float _moveTime = 0.1f;

    [Tooltip("The bigger, the less the camera bobs with the jumps.")]
    [SerializeField, Min(0f)] private float _heightTime = 0.35f;

    [Tooltip("However fast the character flies up or falls, the camera is never further behind than this, metres.")]
    [SerializeField, Min(0f)] private float _maxHeightLag = 1.6f;

    [Header("Swipe")]
    [Tooltip("Where the swipes that turn the camera are made. Empty: the camera only follows the character.")]
    [SerializeField] private SwipeArea _swipeArea;

    [Tooltip("How far a swipe across the whole width of the screen turns the camera, degrees.")]
    [SerializeField] private float _swipeAngle = 180f;

    [Tooltip("Whether the camera comes back behind the character after a swipe.")]
    [SerializeField] private bool _returnsAfterSwipe = true;

    [Tooltip("How long after the finger is lifted the camera starts to come back, seconds.")]
    [SerializeField, Min(0f)] private float _swipeReturnDelay = 1f;

    [Tooltip("How long the camera takes to come back, seconds.")]
    [SerializeField, Min(0f)] private float _swipeReturnTime = 0.5f;

    [Header("Obstacles")]
    [SerializeField] private LayerMask _obstacleMask = ~0;
    [SerializeField, Min(0.01f)] private float _radius = 0.25f;

    [Tooltip("The part of the character that must stay in sight, above the tip of the stick, metres: everything higher does too.")]
    [SerializeField, Min(0f)] private float _sightHeight = 0.9f;

    [Tooltip("The steepest the camera may look down to see over a wall behind the character, degrees.")]
    [SerializeField, Range(0f, 85f)] private float _maxPitch = 80f;

    [Tooltip("The camera never comes closer than this, metres: next to a high wall it goes into the wall instead. From the " +
             "inside the wall is not drawn, so the character stays in sight.")]
    [SerializeField, Min(0.5f)] private float _minDistance = 3.5f;

    [Tooltip("How long the camera takes to get around an obstacle, seconds.")]
    [SerializeField, Min(0f)] private float _avoidTime = 0.25f;

    [Tooltip("How long the camera takes to come back after it, seconds. Longer than a jump: otherwise the camera nods " +
             "next to a low wall, which every jump lifts the character over.")]
    [SerializeField, Min(0f)] private float _returnTime = 1.2f;

    private readonly RaycastHit[] _hits = new RaycastHit[8];

    private Vector3 _pivot;
    private Vector3 _pivotVelocity;
    private float _heightVelocity;
    private float _yaw;
    private float _yawVelocity;
    private float _swipeYaw;
    private float _swipeYawVelocity;
    private float _swipeIdleTime;
    private float _currentPitch;
    private float _pitchVelocity;
    private float _currentDistance;
    private float _distanceVelocity;

    private void Start()
    {
        _pivot = _target.transform.position;
        _yaw = _target.Heading;
        FindView(out _currentPitch, out _currentDistance);
        Place();
    }

    private void LateUpdate()
    {
        FollowTarget();
        FollowSwipe();

        FindView(out float pitch, out float distance);
        _currentPitch = Mathf.SmoothDamp(_currentPitch, pitch, ref _pitchVelocity,
            pitch > _currentPitch ? _avoidTime : _returnTime);
        _currentDistance = Mathf.SmoothDamp(_currentDistance, distance, ref _distanceVelocity,
            distance < _currentDistance ? _avoidTime : _returnTime);

        Place();
    }

    private Vector3 Focus => _pivot + Vector3.up * _lookHeight;

    /// <summary>Where the camera looks: after the character, turned aside by the swipes.</summary>
    private float Yaw => _yaw + _swipeYaw;

    private void FollowTarget()
    {
        Vector3 position = _target.transform.position;

        float height = Mathf.SmoothDamp(_pivot.y, position.y, ref _heightVelocity, _heightTime);
        height = Mathf.Clamp(height, position.y - _maxHeightLag, position.y + _maxHeightLag);
        _pivot.y = position.y;
        _pivot = Vector3.SmoothDamp(_pivot, position, ref _pivotVelocity, _moveTime);
        _pivot.y = height;

        _yaw = Mathf.SmoothDampAngle(_yaw, _target.Heading, ref _yawVelocity, _turnTime);
    }

    private void FollowSwipe()
    {
        if (_swipeArea == null)
            return;

        _swipeYaw = Mathf.DeltaAngle(0f, _swipeYaw + _swipeArea.TakeDelta().x * _swipeAngle);

        if (_swipeArea.IsHeld)
        {
            _swipeIdleTime = 0f;
            _swipeYawVelocity = 0f;
            return;
        }

        _swipeIdleTime += Time.deltaTime;
        if (_returnsAfterSwipe && _swipeIdleTime >= _swipeReturnDelay)
            _swipeYaw = Mathf.SmoothDampAngle(_swipeYaw, 0f, ref _swipeYawVelocity, _swipeReturnTime);
    }

    private void Place()
    {
        Quaternion rotation = Quaternion.Euler(_currentPitch, Yaw, 0f);
        transform.SetPositionAndRotation(Focus + rotation * Vector3.back * _currentDistance, rotation);
    }

    /// <summary>The flattest angle the character is seen from at the full distance, or the one with the most room.</summary>
    private void FindView(out float pitch, out float distance)
    {
        pitch = _pitch;
        distance = 0f;

        Vector3 focus = Focus;
        for (float candidate = _pitch; candidate <= Mathf.Max(_pitch, _maxPitch); candidate += PitchStep)
        {
            float free = GetFreeDistance(focus + Quaternion.Euler(candidate, Yaw, 0f) * Vector3.back * _distance);
            if (free <= distance)
                continue;

            pitch = candidate;
            distance = free;
            if (free >= _distance * 0.99f)
                break;
        }

        distance = Mathf.Clamp(distance, Mathf.Min(_minDistance, _distance), _distance);
    }

    /// <summary>How far from the character the camera can go towards this position without losing sight of it.</summary>
    private float GetFreeDistance(Vector3 cameraPosition)
    {
        Vector3 sight = _pivot + Vector3.up * _sightHeight;
        Vector3 way = cameraPosition - sight;
        float length = way.magnitude;
        int count = Physics.SphereCastNonAlloc(sight, _radius, way / length, _hits, length, _obstacleMask, QueryTriggerInteraction.Ignore);

        float free = length;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.distance > 0f && hit.distance < free && hit.transform != _target.transform)
                free = hit.distance;
        }

        return free / length * _distance;
    }
}
