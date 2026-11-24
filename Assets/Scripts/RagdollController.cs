using UnityEngine;
using UnityEngine.InputSystem;

// Switches MrDirty between animation and physics. While animated, the ragdoll bodies are
// kinematic and simply follow the Animator. A thrown sponge (left click) that hits a bone
// turns them dynamic and pushes that bone; R stands him back up where he fell.
public class RagdollController : MonoBehaviour
{
    public Behaviour[] disableWhileRagdoll; // movement/gesture scripts that would fight the physics
    public bool throwOnClick = true;        // off in the showcase, which aims with the mouse cursor itself
    public Material spongeMaterial;
    public float throwSpeed = 20f;
    public float hitImpulse = 35f;
    public float aimAssistRadius = 1.2f;    // the third-person camera looks past his shoulder

    public bool IsRagdoll { get; private set; }

    Animator animator;
    CharacterController controller; // optional: only the playground character walks
    Rigidbody[] bodies;
    Transform hips;
    int ragdollMask;

    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
        bodies = GetComponentsInChildren<Rigidbody>();
        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        ragdollMask = LayerMask.GetMask("Ragdoll");
        if (controller != null)
            foreach (var body in bodies)
                Physics.IgnoreCollision(controller, body.GetComponent<Collider>());
        SetRagdoll(false);
    }

    void Update()
    {
        if (throwOnClick && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var cam = Camera.main.transform;
            ThrowSponge(new Ray(cam.position, cam.forward)); // crosshair at the screen centre
        }
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && IsRagdoll) Recover();
    }

    public void ThrowSponge(Ray aim)
    {
        var start = aim.origin + aim.direction * 0.6f;
        var direction = aim.direction;
        if (Physics.Raycast(aim, out var hit, 50f, ragdollMask)) // direct hit on a bone
            direction = (hit.point - start).normalized;
        else if (Physics.SphereCast(aim.origin, aimAssistRadius, aim.direction, out hit, 50f, ragdollMask))
            direction = (hit.collider.bounds.center - start).normalized;

        var sponge = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sponge.name = "Sponge";
        sponge.transform.position = start;
        sponge.transform.localScale = Vector3.one * 0.25f;
        sponge.GetComponent<Renderer>().sharedMaterial = spongeMaterial;
        if (controller != null) Physics.IgnoreCollision(sponge.GetComponent<Collider>(), controller);
        var body = sponge.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.linearVelocity = direction * throwSpeed;
        sponge.AddComponent<Sponge>().owner = this;
        Destroy(sponge, 8f);
    }

    public void Hit(Rigidbody bone, Vector3 direction, Vector3 point)
    {
        if (!IsRagdoll) SetRagdoll(true);
        bone.AddForceAtPosition(direction * hitImpulse, point, ForceMode.Impulse);
    }

    void SetRagdoll(bool on)
    {
        IsRagdoll = on;
        foreach (var body in bodies) body.isKinematic = !on;
        animator.enabled = !on;
        if (controller != null) controller.enabled = !on;
        foreach (var b in disableWhileRagdoll) b.enabled = !on;
    }

    public void Recover()
    {
        // Put the root under the fallen hips (on the ground) so animation resumes where he lies.
        var p = hips.position;
        if (Physics.Raycast(p + Vector3.up, Vector3.down, out var ground, 10f, ~ragdollMask)) p.y = ground.point.y;
        transform.position = p;
        SetRagdoll(false);
    }
}

// Remembers its velocity before impact (contact resolution changes it) and reports bone hits.
public class Sponge : MonoBehaviour
{
    public RagdollController owner;
    Rigidbody body;
    Vector3 lastVelocity;

    void Awake() => body = GetComponent<Rigidbody>();
    void FixedUpdate() => lastVelocity = body.linearVelocity;

    void OnCollisionEnter(Collision c)
    {
        if (c.rigidbody != null && c.rigidbody.transform.IsChildOf(owner.transform))
            owner.Hit(c.rigidbody, lastVelocity.normalized, c.GetContact(0).point);
    }
}
