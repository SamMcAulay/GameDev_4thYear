using UnityEngine;
using UnityEngine.InputSystem;

// Turntable camera for the showcase: right-drag to orbit, scroll to zoom, V to reset.
public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    public float height = 0.1f;        // look-at point above the target (the hips)
    public float sideShift = -0.3f;    // slide the view so the character sits clear of the control panel
    public float distance = 4.4f, minDistance = 1.2f, maxDistance = 9f;
    public float yaw = 180f, pitch = 6f; // yaw 180 = in front of a character facing +Z

    float startYaw, startPitch, startDistance;

    void Awake() { startYaw = yaw; startPitch = pitch; startDistance = distance; }

    void LateUpdate()
    {
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * 0.25f;
                pitch = Mathf.Clamp(pitch - d.y * 0.25f, -15f, 75f);
            }
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0f) distance = Mathf.Clamp(distance * (scroll > 0f ? 0.9f : 1.1f), minDistance, maxDistance);
        }
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
        { yaw = startYaw; pitch = startPitch; distance = startDistance; }

        var focus = target.position + Vector3.up * height;
        transform.position = focus + Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -distance);
        transform.LookAt(focus);
        transform.position += transform.right * sideShift;
    }
}
