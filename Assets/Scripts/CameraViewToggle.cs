using UnityEngine;
using UnityEngine.InputSystem;

// Press Q to switch smoothly between the side view and a top-down view.
[RequireComponent(typeof(Camera))]
public class CameraViewToggle : MonoBehaviour
{
    [Header("Top-Down View")]
    public Transform focus;                 // e.g. the DanceFloor; centre of the top-down view
    public Vector3 focusOffset = new Vector3(-0.63f, 0f, -3.14f);   // used when focus is empty
    public float topDownHeight = 11f;

    [Header("Switching")]
    public Key toggleKey = Key.Q;
    public float switchDuration = 0.5f;

    Vector3 sidePos;
    Quaternion sideRot;
    bool topDown;
    float t;   // 0 = side, 1 = top-down

    void Awake()
    {
        sidePos = transform.position;
        sideRot = transform.rotation;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb[toggleKey].wasPressedThisFrame)
            topDown = !topDown;

        float target = topDown ? 1f : 0f;
        float step = switchDuration > 0f ? Time.deltaTime / switchDuration : 1f;
        t = Mathf.MoveTowards(t, target, step);

        float k = Mathf.SmoothStep(0f, 1f, t);
        Vector3 centre = focus != null ? focus.position : focusOffset;
        Vector3 topPos = new Vector3(centre.x, centre.y + topDownHeight, centre.z);
        Quaternion topRot = Quaternion.Euler(90f, 0f, 0f);

        transform.SetPositionAndRotation(
            Vector3.Lerp(sidePos, topPos, k),
            Quaternion.Slerp(sideRot, topRot, k));
    }
}
