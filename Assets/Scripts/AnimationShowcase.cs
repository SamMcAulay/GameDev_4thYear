using UnityEngine;
using UnityEngine.InputSystem;

// Simple animation viewer: every state, both blend-tree parameters and the ragdoll can be
// driven from a small panel or the keyboard.
[RequireComponent(typeof(Animator))]
public class AnimationShowcase : MonoBehaviour
{
    const float WalkSpeed = 2f, RunSpeed = 5.335f;
    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int MotionSpeedId = Animator.StringToHash("MotionSpeed");
    static readonly int GroundedId = Animator.StringToHash("Grounded");
    static readonly int JumpId = Animator.StringToHash("Jump");
    static readonly int FreeFallId = Animator.StringToHash("FreeFall");
    static readonly int GesturingId = Animator.StringToHash("Gesturing");
    static readonly int GestureBlendId = Animator.StringToHash("GestureBlend");

    Animator animator;
    RagdollController ragdoll;
    Rigidbody chest;
    float speed, gestureBlend, playback = 1f, jumpTimer;
    bool holdGesture, airborne, paused;
    Vector3 homePosition;
    Quaternion homeRotation;

    Rect panelRect;

    void Awake()
    {
        animator = GetComponent<Animator>();
        ragdoll = GetComponent<RagdollController>();
        chest = animator.GetBoneTransform(HumanBodyBones.Chest).GetComponent<Rigidbody>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
    }

    void Update()
    {
        var k = Keyboard.current;
        float dt = Time.deltaTime;
        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) speed = 0f;
            if (k.digit2Key.wasPressedThisFrame) speed = WalkSpeed;
            if (k.digit3Key.wasPressedThisFrame) speed = RunSpeed;
            if (k.upArrowKey.isPressed) speed = Mathf.Min(RunSpeed, speed + 3f * dt);
            if (k.downArrowKey.isPressed) speed = Mathf.Max(0f, speed - 3f * dt);
            if (k.leftArrowKey.isPressed) SetBlend(gestureBlend - dt);
            if (k.rightArrowKey.isPressed) SetBlend(gestureBlend + dt);
            if (k.spaceKey.wasPressedThisFrame) Jump();
            if (k.gKey.wasPressedThisFrame) airborne = !airborne;
            if (k.eKey.wasPressedThisFrame) Gesture(0f);
            if (k.fKey.wasPressedThisFrame) Gesture(1f);
            if (k.kKey.wasPressedThisFrame) KnockDown();
            if (k.rKey.wasPressedThisFrame) ResetCharacter();
            if (k.pKey.wasPressedThisFrame) paused = !paused;
            if (k.periodKey.wasPressedThisFrame) Step();
            if (k.minusKey.wasPressedThisFrame) playback = Mathf.Max(0.25f, playback - 0.25f);
            if (k.equalsKey.wasPressedThisFrame) playback = Mathf.Min(2f, playback + 0.25f);
        }

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !OverPanel(mouse.position.ReadValue()))
            ragdoll.ThrowSponge(Camera.main.ScreenPointToRay(mouse.position.ReadValue()));

        if (!animator.enabled) return; // ragdoll owns the bones
        float animDt = dt * (paused ? 0f : playback);
        jumpTimer -= animDt;
        animator.SetFloat(SpeedId, speed);
        animator.SetFloat(MotionSpeedId, 1f);
        animator.SetBool(JumpId, jumpTimer > 0f);
        animator.SetBool(GroundedId, !airborne);
        animator.SetBool(FreeFallId, airborne);
        animator.SetBool(GesturingId, holdGesture);
        animator.SetFloat(GestureBlendId, gestureBlend);
        animator.speed = paused ? 0f : playback;
    }

    void Jump() { if (!airborne) jumpTimer = 0.15f; }

    // E / F switch the looping gesture layer on at the Wave (0) or Clean (1) end of its blend tree;
    // pressing the same one again switches it off. The slider / arrows blend between the two.
    void Gesture(float blend)
    {
        if (holdGesture && gestureBlend == blend) { holdGesture = false; return; }
        holdGesture = true;
        gestureBlend = blend;
    }

    void SetBlend(float blend)
    {
        holdGesture = true;
        gestureBlend = Mathf.Clamp01(blend);
    }

    void KnockDown()
    {
        if (ragdoll.IsRagdoll) return;
        ragdoll.Hit(chest, (-transform.forward + Vector3.up * 0.3f).normalized, chest.worldCenterOfMass);
    }

    void ResetCharacter()
    {
        if (ragdoll.IsRagdoll) ragdoll.Recover();
        transform.SetPositionAndRotation(homePosition, homeRotation);
        airborne = false;
    }

    void Step()
    {
        paused = true;
        if (!animator.enabled) return;
        animator.speed = 1f;
        animator.Update(1f / 30f);
        animator.speed = 0f;
    }

    bool OverPanel(Vector2 screen) =>
        panelRect.Contains(new Vector2(screen.x, Screen.height - screen.y));

    // ---------------------------------------------------------------- panel

    void OnGUI()
    {
        panelRect = new Rect(10f, 10f, 230f, 340f);
        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("MrDirty Animation Viewer");

        GUILayout.Label("Locomotion (Speed)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("1 Idle")) speed = 0f;
        if (GUILayout.Button("2 Walk")) speed = WalkSpeed;
        if (GUILayout.Button("3 Run")) speed = RunSpeed;
        GUILayout.EndHorizontal();
        speed = GUILayout.HorizontalSlider(speed, 0f, RunSpeed);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Space Jump")) Jump();
        airborne = GUILayout.Toggle(airborne, "G Airborne");
        GUILayout.EndHorizontal();

        GUILayout.Label("Gesture (Wave <-> Clean)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("E Wave")) Gesture(0f);
        if (GUILayout.Button("F Clean")) Gesture(1f);
        if (GUILayout.Button("Stop")) holdGesture = false;
        GUILayout.EndHorizontal();
        float blend = GUILayout.HorizontalSlider(gestureBlend, 0f, 1f);
        if (blend != gestureBlend) SetBlend(blend);

        GUILayout.Label("Ragdoll (or click him)");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("K Knock")) KnockDown();
        if (GUILayout.Button("R Reset")) ResetCharacter();
        GUILayout.EndHorizontal();

        GUILayout.Label($"Playback {playback:0.00}x");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(paused ? "P Play" : "P Pause")) paused = !paused;
        if (GUILayout.Button(". Step")) Step();
        GUILayout.EndHorizontal();
        playback = GUILayout.HorizontalSlider(playback, 0.25f, 2f);

        GUILayout.Label("Right-drag orbit, scroll zoom");
        GUILayout.EndArea();
    }
}
