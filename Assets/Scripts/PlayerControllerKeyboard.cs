using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerControllerKeyboard : MonoBehaviour
{
    Animator anim;
    Rigidbody rb;
    public InputActionReference Move;
    public float MoveSpeed;
    public float turningSpeed;

    [Header("HYPED UP Dash")]
    public DanceFloor floor;
    public HypedUpManager hyped;
    public float dashDuration = 0.1f;     // time to travel one tile
    public float repeatDelay = 0.08f;     // pause between dashes while a key is held
    public float diagonalGrace = 0.04f;   // time allowed to press the second key of a diagonal
    float graceTimer = -1f;

    bool iswalking;
    Vector3 lastlookindir;
    DashTrail trail;

    // Dash state
    bool dashing;
    public bool IsDashing => dashing;
    Vector3 dashFrom, dashTo;
    float dashT, repeatTimer;
    Vector2Int lastDir;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        trail = GetComponent<DashTrail>();
        lastlookindir = transform.forward;
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
    }
    private void OnEnable() => Move.action.Enable();
    private void OnDisable() => Move.action.Disable();

    bool IsHyped => hyped != null && hyped.IsHyped && floor != null;
    // Walk speed grows with the floor's level (capped on DanceFloor). Dashes are not affected.
    float LevelSpeed => floor != null ? floor.PlayerSpeedFactor : 1f;

    private void FixedUpdate()
    {
        Vector2 inputVector = Move.action.ReadValue<Vector2>();

        if (IsHyped || dashing)
        {
            HypedMove(inputVector);
        }
        else
        {
            lastDir = Vector2Int.zero;
            NormalMove(inputVector);
        }

        if (lastlookindir.sqrMagnitude > 0.0001f)
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(lastlookindir), turningSpeed * Time.fixedDeltaTime));
    }

    void NormalMove(Vector2 inputVector)
    {
        Vector3 movement = new Vector3(inputVector.x, 0, inputVector.y);
        iswalking = movement != Vector3.zero;
        if (iswalking) lastlookindir = movement;
        anim.SetBool("isWalking", iswalking);
        rb.linearVelocity = movement * MoveSpeed * LevelSpeed;
    }

    void HypedMove(Vector2 inputVector)
    {
        rb.linearVelocity = Vector3.zero;
        anim.SetBool("isWalking", false);

        if (dashing)
        {
            dashT += Time.fixedDeltaTime / Mathf.Max(0.01f, dashDuration);
            Vector3 p = Vector3.Lerp(dashFrom, dashTo, Mathf.Clamp01(dashT));
            rb.MovePosition(p);
            if (dashT >= 1f)
            {
                dashing = false;
                repeatTimer = repeatDelay;
            }
            return;
        }

        if (!IsHyped) return;

        // 8 directions: each axis counts on its own, so W+D dashes diagonally.
        Vector2Int dir = new Vector2Int(
            inputVector.x > 0.3f ? 1 : inputVector.x < -0.3f ? -1 : 0,
            inputVector.y > 0.3f ? 1 : inputVector.y < -0.3f ? -1 : 0);

        if (dir == Vector2Int.zero) { lastDir = Vector2Int.zero; graceTimer = -1f; return; }

        bool freshTap = dir != lastDir;
        if (freshTap)
        {
            // Wait a moment so two keys pressed together count as one diagonal tap.
            if (graceTimer < 0f) graceTimer = diagonalGrace;
            graceTimer -= Time.fixedDeltaTime;
            if (graceTimer > 0f) return;
            graceTimer = -1f;
        }
        else
        {
            // A held key repeats after the short delay.
            repeatTimer -= Time.fixedDeltaTime;
            if (repeatTimer > 0f) return;
        }
        lastDir = dir;

        Vector2Int target = floor.GetCell(rb.position) + dir;
        if (!floor.IsInside(target)) return;   // floor edge: no dash

        StartDash(floor.CellCenter(target));
    }

    void StartDash(Vector3 center)
    {
        dashFrom = rb.position;
        dashTo = new Vector3(center.x, rb.position.y, center.z);
        dashT = 0f;
        dashing = true;

        Vector3 look = dashTo - dashFrom;
        look.y = 0f;
        if (look.sqrMagnitude > 0.0001f) lastlookindir = look.normalized;

        anim.SetTrigger("dash");
        if (trail != null) trail.Play(dashFrom, dashTo, dashDuration);
    }
}
