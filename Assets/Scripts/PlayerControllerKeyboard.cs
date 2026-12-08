using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerControllerKeyboard : MonoBehaviour
{
    Animator anim;
    Rigidbody rb;
    //public InputAction move;
    public InputActionReference Move;
    public float MoveSpeed;
    public float turningSpeed;
    bool iswalking;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
    }
    private void OnEnable() => Move.action.Enable();
    private void OnDisable() => Move.action.Disable();

    Vector3 lastlookindir;
    private void FixedUpdate()
    {
        Vector2 inputVector = Move.action.ReadValue<Vector2>();
        //anim.SetFloat("MoveX", inputVector.x, 0.1f, Time.fixedDeltaTime);
        //anim.SetFloat("MoveY", inputVector.y, 0.1f, Time.fixedDeltaTime);
        Vector3 movement = new Vector3(inputVector.x, 0, inputVector.y);
        if (movement != Vector3.zero)
        {
            iswalking = true;
            lastlookindir = movement;
        }
        else
        {
            iswalking = false;
        }
        anim.SetBool("isWalking", iswalking);

        rb.linearVelocity = movement * MoveSpeed;
        rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(lastlookindir), turningSpeed * Time.fixedDeltaTime));
        //transform.rotation = Quaternion.LookRotation(lastlookindir);
        //rb.MovePosition(rb.position + movement * Time.fixedDeltaTime);
    }
}
