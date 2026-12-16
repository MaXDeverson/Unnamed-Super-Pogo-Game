using System;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// The pogo stick, the thing that really moves: it leans and turns with the joystick and never stops jumping. The
/// skeleton only rides it (<see cref="PogoRider"/>).
/// </summary>
/// <remarks>
/// The root of the object is the tip of the stick with the spring at rest. In the air the body flies on its own and the
/// lean only nudges it; when the tip meets the ground it is pinned there for <see cref="PogoConfig.ContactDuration"/>
/// while the body sinks into the spring and comes back, and then the stick jumps off along its own axis. So the lean at
/// the moment of the jump is what aims it, and it can still be changed while the spring is pressed.
/// The rotation is driven through the angular velocity rather than set: this way the rigidbody interpolates it.
/// </remarks>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[DefaultExecutionOrder(-20)]
public class PogoController : MonoBehaviour
{
    // The ground is looked for from this far up the stick, so that a tip already inside it still finds its surface.
    private const float ProbeLength = 0.5f;
    private const float ProbeRadius = 0.03f;
    // How far under a surface the tip may be, on top of the way of one step, and still land on it.
    private const float LandingTolerance = 0.12f;

    // The body caught on an edge with the tip in the air would hang there forever: it jumps after this long.
    private const float StuckSpeed = 0.3f;
    private const float StuckDuration = 0.4f;

    // The drawn body lags behind the physics by up to a step, so the spring is drawn a little longer than it is pressed.
    private const float ContactAfterglow = 0.06f;

    // How the stick drops after a crash: a short hop, m/s, and a push to the side, radians per second.
    private const float CrashHopSpeed = 2f;
    private const float CrashSpin = 2f;

    [SerializeField, Required, InlineEditor] private PogoConfig _config;
    [SerializeField, Required] private PogoInput _input;

    private readonly RaycastHit[] _hits = new RaycastHit[8];

    private Rigidbody _body;
    private Vector2 _lean;
    private Vector2 _leanVelocity;

    private bool _isGrounded;
    private float _contactTime;
    private float _contactEndTime = float.NegativeInfinity;
    private float _contactDepth;
    private float _landingSpeed;
    private Vector3 _contactPoint;
    private Vector3 _keptVelocity;
    private float _stuckTime;

    /// <summary>
    /// The tip has met the ground, with the speed it came down at: straight down, whatever the slope of the ground and
    /// the speed along it.
    /// </summary>
    public event Action<float> Landed;

    /// <summary>The stick has jumped off, with the speed along its axis.</summary>
    public event Action<float> Jumped;

    public PogoConfig Config => _config;

    /// <summary>Where the character faces, degrees around the vertical.</summary>
    public float Heading { get; private set; }

    /// <summary>The smoothed lean. X: right, Y: forward. The length is the part of the maximum angle.</summary>
    public Vector2 Lean => _lean;

    public bool IsGrounded => _isGrounded;

    public Vector3 Velocity => _body.linearVelocity;

    /// <summary>How deep the stick is pressed into itself as it is drawn this frame, metres.</summary>
    public float DrawnCompression
    {
        get
        {
            if (!_isGrounded && Time.time > _contactEndTime + ContactAfterglow)
                return 0f;

            float depth = Vector3.Dot(_contactPoint - transform.position, transform.up);
            return Mathf.Clamp(depth, 0f, _config.MaxCompression);
        }
    }

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _body.useGravity = false;
        _body.linearDamping = 0f;
        _body.angularDamping = 0f;
        _body.constraints = RigidbodyConstraints.None;
        _body.interpolation = RigidbodyInterpolation.Interpolate;
        _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        _body.maxAngularVelocity = 100f;
        // The rotation belongs to the joystick: a heavy tensor keeps the hits from turning the body.
        _body.inertiaTensor = Vector3.one * (_body.mass * 100f);
        _body.inertiaTensorRotation = Quaternion.identity;

        Heading = transform.eulerAngles.y;
    }

    /// <summary>
    /// Turns the character around the vertical, degrees to the right. The joystick and the lean turn along: forward is
    /// always where the character faces.
    /// </summary>
    public void Turn(float angle)
    {
        Heading = Mathf.Repeat(Heading + angle, 360f);
    }

    private void FixedUpdate()
    {
        float deltaTime = Time.fixedDeltaTime;

        Quaternion rotation = UpdateRotation(deltaTime);

        if (!_isGrounded)
            Fly(rotation, deltaTime);

        if (_isGrounded)
            PressSpring(rotation, deltaTime);
    }

    private Quaternion UpdateRotation(float deltaTime)
    {
        _lean = Vector2.SmoothDamp(_lean, _input.Lean, ref _leanVelocity, _config.TiltSmoothTime, float.PositiveInfinity, deltaTime);
        Turn(_lean.x * _config.TurnSpeed * deltaTime);

        // Leaning forward is a turn around the right axis, leaning right a turn back around the forward one.
        Quaternion lean = Quaternion.AngleAxis(_lean.magnitude * _config.MaxTiltAngle, new Vector3(_lean.y, 0f, -_lean.x));
        Quaternion rotation = Quaternion.Euler(0f, Heading, 0f) * lean;

        (rotation * Quaternion.Inverse(_body.rotation)).ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
            angle -= 360f;
        _body.angularVelocity = Mathf.Approximately(angle, 0f) ? Vector3.zero : axis * (angle * Mathf.Deg2Rad / deltaTime);

        return rotation;
    }

    private void Fly(Quaternion rotation, float deltaTime)
    {
        _stuckTime = _body.linearVelocity.sqrMagnitude < StuckSpeed * StuckSpeed ? _stuckTime + deltaTime : 0f;
        if (_stuckTime > StuckDuration)
        {
            _keptVelocity = Vector3.zero;
            Jump(rotation, 0f);
            return;
        }

        Vector3 velocity = Steer(_body.linearVelocity, deltaTime) + Vector3.down * (_config.Gravity * deltaTime);
        if (TryFindGround(rotation, velocity, deltaTime, out Vector3 point, out Vector3 normal))
            Land(point, normal, velocity);
        else
            _body.linearVelocity = velocity;
    }

    /// <summary>Nudges the flight towards the lean. A jump faster than the limit can be turned or slowed, not sped up.</summary>
    private Vector3 Steer(Vector3 velocity, float deltaTime)
    {
        Vector3 push = Quaternion.Euler(0f, Heading, 0f) * new Vector3(_lean.x, 0f, _lean.y);
        Vector3 along = new Vector3(velocity.x, 0f, velocity.z);

        float limit = Mathf.Max(along.magnitude, _config.MaxAirSpeed);
        along = Vector3.ClampMagnitude(along + push * (_config.AirAcceleration * deltaTime), limit);

        return new Vector3(along.x, velocity.y, along.z);
    }

    private void Land(Vector3 point, Vector3 normal, Vector3 velocity)
    {
        _landingSpeed = -Vector3.Dot(velocity, normal);
        _keptVelocity = (velocity + normal * _landingSpeed) * _config.MomentumKeep;

        _isGrounded = true;
        _contactTime = 0f;
        _contactPoint = point;
        // A light landing presses the spring half way, the hardest one all the way.
        _contactDepth = _config.MaxCompression * Mathf.Lerp(0.5f, 1f, _landingSpeed / _config.MaxBounceSpeed);

        Landed?.Invoke(-velocity.y);
    }

    /// <summary>
    /// Ends the ride where the tip has just landed: the stick stops jumping and drops on its side like any other thing.
    /// </summary>
    public void Crash()
    {
        // The landing is found a step ahead: the stick is still above the ground by the way of that step.
        if (_isGrounded)
            transform.position = _contactPoint;

        _isGrounded = false;
        _lean = Vector2.zero;
        enabled = false;

        _body.useGravity = true;
        _body.ResetCenterOfMass();
        _body.ResetInertiaTensor();
        _body.linearVelocity = Vector3.up * CrashHopSpeed;
        _body.angularVelocity = transform.forward * (UnityEngine.Random.value < 0.5f ? -CrashSpin : CrashSpin);
    }

    private void PressSpring(Quaternion rotation, float deltaTime)
    {
        _contactTime += deltaTime;
        if (_contactTime >= _config.ContactDuration)
        {
            Jump(rotation, _landingSpeed);
            return;
        }

        Vector3 root = _contactPoint - rotation * Vector3.up * GetCompression(_contactTime / _config.ContactDuration);
        _body.linearVelocity = (root + rotation * _body.centerOfMass - _body.worldCenterOfMass) / deltaTime;
    }

    private void Jump(Quaternion rotation, float landingSpeed)
    {
        float speed = _config.GetBounceSpeed(landingSpeed, _input.IsForceHeld);
        _body.linearVelocity = rotation * Vector3.up * speed + _keptVelocity;

        if (_isGrounded)
            _contactEndTime = Time.time;
        _isGrounded = false;
        _stuckTime = 0f;

        Jumped?.Invoke(speed);
    }

    /// <summary>Sinks fast and comes back faster and faster, so the jump goes on from the speed the spring ends with.</summary>
    private float GetCompression(float progress)
    {
        if (progress < 0.5f)
            return _contactDepth * Mathf.Sin(progress * Mathf.PI);

        float release = progress * 2f - 1f;
        return _contactDepth * (1f - release * release * release);
    }

    /// <summary>Whether the tip gets to the ground by the end of this step, and where.</summary>
    private bool TryFindGround(Quaternion rotation, Vector3 velocity, float deltaTime, out Vector3 point, out Vector3 normal)
    {
        point = default;
        normal = default;

        Vector3 axis = rotation * Vector3.up;
        Vector3 tip = _body.worldCenterOfMass + velocity * deltaTime - rotation * _body.centerOfMass;
        float step = velocity.magnitude * deltaTime;
        float length = ProbeLength + step;

        int count = Physics.SphereCastNonAlloc(tip + axis * length, ProbeRadius, -axis, _hits, length - ProbeRadius,
            _config.GroundMask, QueryTriggerInteraction.Ignore);

        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            // Zero distance: the probe starts inside this collider, so there is no surface to speak of.
            if (hit.distance <= 0f || hit.distance >= nearest || hit.rigidbody == _body)
                continue;

            nearest = hit.distance;
            normal = hit.normal;
        }

        if (float.IsPositiveInfinity(nearest))
            return false;

        float depth = length - ProbeRadius - nearest;
        point = tip + axis * depth;

        // Deeper than that the tip came in from the side of a ledge, not from above it.
        return depth <= step + LandingTolerance
               && Vector3.Angle(normal, Vector3.up) <= _config.MaxGroundAngle
               && Vector3.Dot(velocity, normal) < 0f;
    }
}
