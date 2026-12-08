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

    Vector3 target;
    bool hasTarget;
    bool iswalking;
    Vector3 lastlookindir;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        if (cam == null) cam = Camera.main;
        lastlookindir = transform.forward;
    }

    private void OnEnable() => Click.action.Enable();
    private void OnDisable() => Click.action.Disable();

    private void Update()
    {
        if (Click.action.WasPressedThisFrame())
        {
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane ground = new Plane(Vector3.up, transform.position);
            if (ground.Raycast(ray, out float dist))
            {
                target = ray.GetPoint(dist);
                hasTarget = true;
            }
        }
    }

    private void FixedUpdate()
    {
        Vector3 toTarget = target - rb.position;
        toTarget.y = 0;

        Vector3 movement = Vector3.zero;
        float arriveDistance = Mathf.Max(stopDistance, MoveSpeed * Time.fixedDeltaTime);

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

        rb.linearVelocity = new Vector3(movement.x * MoveSpeed, rb.linearVelocity.y, movement.z * MoveSpeed);
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(lastlookindir), turningSpeed * Time.fixedDeltaTime));
    }
}
