using UnityEngine;

/// <summary>
/// Everything that tunes the pogo stick: how far it leans, how it turns, bounces and steers in the air.
/// </summary>
/// <remarks>
/// Bounce strength is set as a height in metres, reached with the stick upright; the speed that gives it follows from
/// the gravity. A leaning stick turns a part of that speed into the way forward, so it jumps lower.
/// </remarks>
[CreateAssetMenu(fileName = "PogoConfig", menuName = "Game/Configs/Pogo Config")]
public class PogoConfig : ScriptableObject
{
    [Header("Lean")]
    [Tooltip("The lean from the vertical with the joystick pushed all the way, degrees. Half the joystick: half the angle.")]
    [SerializeField, Range(0f, 60f)] private float _maxTiltAngle = 30f;

    [Tooltip("How long the stick takes to follow the joystick, seconds. 0: at once.")]
    [SerializeField, Min(0f)] private float _tiltSmoothTime = 0.12f;

    [Header("Turn")]
    [Tooltip("How fast the character turns with the joystick pushed all the way to the side, degrees per second.")]
    [SerializeField, Min(0f)] private float _turnSpeed = 90f;

    [Header("Bounce")]
    [Tooltip("The bounce never gets lower than this, metres.")]
    [SerializeField, Min(0.1f)] private float _minBounceHeight = 1.2f;

    [Tooltip("The bounce never gets higher than this, even after the longest fall, metres.")]
    [SerializeField, Min(0.1f)] private float _maxBounceHeight = 12f;

    [Tooltip("The part of the landing speed the spring gives back. A fall from a height fades out over the next jumps: " +
             "the lower the value, the faster.")]
    [SerializeField, Range(0f, 1f)] private float _bounciness = 0.85f;

    [Header("Force")]
    [Tooltip("The bounce speed is multiplied by it while Force is held. With Bounciness x Force Multiplier above 1 " +
             "every next jump is higher, up to Max Force Height.")]
    [SerializeField, Min(1f)] private float _forceMultiplier = 1.5f;

    [Tooltip("The highest jump Force can build up, metres. A bounce that is already higher, after a long fall, gets " +
             "nothing from Force and fades out as usual.")]
    [SerializeField, Min(0.1f)] private float _maxForceHeight = 6f;

    [Header("Loose")]
    [Tooltip("A fall from higher than this loses the game, metres. What counts is the speed of the fall at the landing.")]
    [SerializeField, Min(0.1f)] private float _deadlyFallHeight = 30f;

    [Header("Air")]
    [Tooltip("How hard the lean pushes the stick along the ground while it flies, m/s2 at the full lean. 0: the jump " +
             "cannot be changed in the air.")]
    [SerializeField, Min(0f)] private float _airAcceleration = 4f;

    [Tooltip("The speed along the ground the push can build up, m/s. A jump that is already faster can be turned and " +
             "slowed down in the air, but not sped up.")]
    [SerializeField, Min(0f)] private float _maxAirSpeed = 3f;

    [Header("Spring")]
    [Tooltip("How deep the stick slides into itself on the hardest landing, metres. The model has room for 0.14.")]
    [SerializeField, Range(0f, 0.14f)] private float _maxCompression = 0.13f;

    [Tooltip("How long the tip stays on the ground between the landing and the jump, seconds.")]
    [SerializeField, Range(0.04f, 0.6f)] private float _contactDuration = 0.18f;

    [Header("Physics")]
    [Tooltip("The fall acceleration, m/s2. The real 9.81 feels floaty at this scale.")]
    [SerializeField, Min(0.1f)] private float _gravity = 18f;

    [Tooltip("The part of the speed along the ground kept through a landing. 0: every jump goes exactly where the stick " +
             "points; 1: the stick slides on as if on ice.")]
    [SerializeField, Range(0f, 1f)] private float _momentumKeep = 0.3f;

    [Tooltip("The stick pushes off from anything flatter than this, degrees; steeper is a wall.")]
    [SerializeField, Range(0f, 89f)] private float _maxGroundAngle = 50f;

    [Tooltip("What the stick can jump on. The character itself is always left out.")]
    [SerializeField] private LayerMask _groundMask = ~0;

    public float MaxTiltAngle => _maxTiltAngle;
    public float TiltSmoothTime => _tiltSmoothTime;
    public float TurnSpeed => _turnSpeed;
    public float AirAcceleration => _airAcceleration;
    public float MaxAirSpeed => _maxAirSpeed;
    public float MaxCompression => _maxCompression;
    public float ContactDuration => _contactDuration;
    public float Gravity => _gravity;
    public float MomentumKeep => _momentumKeep;
    public float MaxGroundAngle => _maxGroundAngle;
    public LayerMask GroundMask => _groundMask;

    public float MinBounceSpeed => SpeedForHeight(_minBounceHeight);
    public float MaxBounceSpeed => SpeedForHeight(_maxBounceHeight);
    public float MaxForceSpeed => SpeedForHeight(_maxForceHeight);

    /// <summary>Coming down faster than this loses the game.</summary>
    public float DeadlyFallSpeed => SpeedForHeight(_deadlyFallHeight);

    /// <summary>The speed the stick jumps off with after it landed at <paramref name="landingSpeed"/>.</summary>
    public float GetBounceSpeed(float landingSpeed, bool force)
    {
        float speed = Mathf.Max(MinBounceSpeed, landingSpeed * _bounciness);

        // Force only lifts the bounce up to its own limit: it never adds to a stronger one, nor holds it back.
        float forceLimit = MaxForceSpeed;
        if (force && speed < forceLimit)
            speed = Mathf.Min(speed * _forceMultiplier, forceLimit);

        return Mathf.Min(speed, MaxBounceSpeed);
    }

    private float SpeedForHeight(float height)
    {
        return Mathf.Sqrt(2f * _gravity * height);
    }

    private void OnValidate()
    {
        _maxBounceHeight = Mathf.Max(_maxBounceHeight, _minBounceHeight);
        _maxForceHeight = Mathf.Clamp(_maxForceHeight, _minBounceHeight, _maxBounceHeight);
    }
}
