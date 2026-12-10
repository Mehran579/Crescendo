using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerControllerMouse : MonoBehaviour
{
    Animator anim;
    Rigidbody rb;
    public InputActionReference Click;
    public Camera cam;
    public float MoveSpeed;
    public float turningSpeed;
    public float stopDistance = 0.1f;

    [Header("HYPED UP Dash")]
    public DanceFloor floor;
    public HypedUpManager hyped;
    public float dashDuration = 0.12f;    // time for the dash to reach the clicked tile

    Vector3 target;
    bool hasTarget;
    bool iswalking;
    Vector3 lastlookindir;
    DashTrail trail;

    bool dashing;
    public bool IsDashing => dashing;
    Vector3 dashFrom, dashTo;
    float dashT;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        trail = GetComponent<DashTrail>();
        if (cam == null) cam = Camera.main;
        lastlookindir = transform.forward;
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
        if (hyped == null) hyped = FindAnyObjectByType<HypedUpManager>();
    }

    private void OnEnable() => Click.action.Enable();
    private void OnDisable() => Click.action.Disable();

    bool IsHyped => hyped != null && hyped.IsHyped && floor != null;
    // Walk speed grows with the floor's level (capped on DanceFloor). Dashes are not affected.
    float LevelSpeed => floor != null ? floor.PlayerSpeedFactor : 1f;

    private void Update()
    {
        TempRightClickDash();

        if (!Click.action.WasPressedThisFrame()) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane ground = new Plane(Vector3.up, transform.position);
        if (!ground.Raycast(ray, out float dist)) return;
        Vector3 point = ray.GetPoint(dist);

        if (IsHyped)
        {
            // Dash to the middle of the clicked tile; clicks off the floor do nothing.
            Vector2Int cell = floor.GetCell(point);
            if (!floor.IsInside(cell)) return;
            StartDash(floor.CellCenter(cell));
        }
        else
        {
            target = point;
            hasTarget = true;
        }
    }

    // TEMP (testing): right-click dashes to the clicked tile at any time, HYPED UP or not.
    // Remove this method and its call in Update when no longer needed.
    void TempRightClickDash()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || floor == null || !mouse.rightButton.wasPressedThisFrame) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        Plane ground = new Plane(Vector3.up, transform.position);
        if (!ground.Raycast(ray, out float dist)) return;

        Vector2Int cell = floor.GetCell(ray.GetPoint(dist));
        if (!floor.IsInside(cell)) return;
        StartDash(floor.CellCenter(cell));
    }

    void StartDash(Vector3 center)
    {
        dashFrom = rb.position;
        dashTo = new Vector3(center.x, rb.position.y, center.z);
        dashT = 0f;
        dashing = true;
        hasTarget = false;

        Vector3 look = dashTo - dashFrom;
        look.y = 0f;
        if (look.sqrMagnitude > 0.0001f) lastlookindir = look.normalized;

        anim.SetTrigger("dash");
        if (trail != null) trail.Play(dashFrom, dashTo, dashDuration);
    }

    private void FixedUpdate()
    {
        if (dashing)
        {
            rb.linearVelocity = Vector3.zero;
            hasTarget = false;
            anim.SetBool("isWalking", false);
            dashT += Time.fixedDeltaTime / Mathf.Max(0.01f, dashDuration);
            rb.MovePosition(Vector3.Lerp(dashFrom, dashTo, Mathf.Clamp01(dashT)));
            if (dashT >= 1f) dashing = false;
        }
        else if (IsHyped)
        {
            // While HYPED UP the mouse player only moves by dashing.
            hasTarget = false;
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            anim.SetBool("isWalking", false);
        }
        else
        {
            Vector3 toTarget = target - rb.position;
            toTarget.y = 0;

            Vector3 movement = Vector3.zero;
            float arriveDistance = Mathf.Max(stopDistance, MoveSpeed * LevelSpeed * Time.fixedDeltaTime);

            if (hasTarget && toTarget.magnitude > arriveDistance)
            {
                movement = toTarget.normalized;
                lastlookindir = movement;
                iswalking = true;
            }
            else
            {
                hasTarget = false;
                iswalking = false;
            }
            anim.SetBool("isWalking", iswalking);
            float speed = MoveSpeed * LevelSpeed;
            rb.linearVelocity = new Vector3(movement.x * speed, rb.linearVelocity.y, movement.z * speed);
        }

        if (lastlookindir.sqrMagnitude > 0.0001f)
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(lastlookindir), turningSpeed * Time.fixedDeltaTime));
    }
}
