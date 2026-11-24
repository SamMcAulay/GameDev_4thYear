using UnityEngine;
using UnityEngine.InputSystem;

// Drives the upper-body "Gestures" layer. Its Gesture state is a 1D blend tree of the two
// Blender clips: GestureBlend 0 = Wave, 1 = Clean.
[RequireComponent(typeof(Animator))]
public class GestureController : MonoBehaviour
{
    static readonly int Gesturing = Animator.StringToHash("Gesturing");
    static readonly int GestureBlend = Animator.StringToHash("GestureBlend");

    public float waveDuration = 2.2f; // length of the Wave clip
    public float blendSpeed = 3f;     // GestureBlend units per second, so Wave <-> Clean morphs visibly

    Animator animator;
    float waveTimer;
    bool cleaning;

    void Awake() => animator = GetComponent<Animator>();

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.eKey.wasPressedThisFrame) { waveTimer = waveDuration; cleaning = false; }
        if (keyboard.fKey.wasPressedThisFrame) { cleaning = !cleaning; waveTimer = 0f; }
        waveTimer -= Time.deltaTime;

        animator.SetBool(Gesturing, cleaning || waveTimer > 0f);
        float target = cleaning ? 1f : 0f;
        animator.SetFloat(GestureBlend, Mathf.MoveTowards(animator.GetFloat(GestureBlend), target, blendSpeed * Time.deltaTime));
    }
}
