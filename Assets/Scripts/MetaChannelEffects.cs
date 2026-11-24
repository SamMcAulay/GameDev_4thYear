using UnityEngine;

// Turns the meta channels authored on the animation clips into effects:
//   events  OnFootstep (Walk/Run), OnLand (JumpLand) -> dust puff
//           OnWave (Wave), OnWipe (Clean)            -> sparkles + chime, soap burst + squeak
//   curve   BubbleRate (Clean)                       -> continuous soap-bubble emission
// In the playground the Starter Assets ThirdPersonController plays footstep/landing audio from the
// same events; the showcase has no controller, so it assigns footstepClips/landClip here instead.
[RequireComponent(typeof(Animator))]
public class MetaChannelEffects : MonoBehaviour
{
    static readonly int BubbleRate = Animator.StringToHash("BubbleRate");

    public ParticleSystem dust, bubbles, sparkles;
    public AudioClip[] footstepClips;
    public AudioClip landClip;

    Animator animator;
    AudioSource audioSource;
    AudioClip squeak, chime;
    Transform leftFoot, rightFoot, rightHand;

    void Awake()
    {
        animator = GetComponent<Animator>();
        leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        squeak = Sweep("Squeak", 1800f, 2600f, 0.12f);
        chime = Sweep("Chime", 880f, 1320f, 0.35f);
    }

    void Update()
    {
        var emission = bubbles.emission;
        emission.rateOverTime = animator.enabled ? animator.GetFloat(BubbleRate) : 0f;
        bubbles.transform.position = rightHand.position;
    }

    // In a blend tree every clip fires its events, so only react to the dominant one.
    static bool Dominant(AnimationEvent e) => e.animatorClipInfo.weight > 0.5f;

    void OnFootstep(AnimationEvent e)
    {
        if (!Dominant(e)) return;
        var foot = leftFoot.position.y < rightFoot.position.y ? leftFoot : rightFoot;
        Burst(dust, foot.position, 10);
        if (footstepClips != null && footstepClips.Length > 0) audioSource.PlayOneShot(footstepClips[Random.Range(0, footstepClips.Length)], 0.5f);
    }

    void OnLand(AnimationEvent e)
    {
        if (!Dominant(e)) return;
        Burst(dust, transform.position, 40);
        if (landClip != null) audioSource.PlayOneShot(landClip, 0.6f);
    }

    void OnWave(AnimationEvent e)
    {
        if (!Dominant(e)) return;
        Burst(sparkles, rightHand.position, 25);
        audioSource.PlayOneShot(chime, 0.6f);
    }

    void OnWipe(AnimationEvent e)
    {
        if (!Dominant(e)) return;
        Burst(bubbles, rightHand.position, 12);
        audioSource.PlayOneShot(squeak, 0.4f);
    }

    static void Burst(ParticleSystem ps, Vector3 position, int count)
    {
        ps.transform.position = position;
        ps.Emit(count);
    }

    // A decaying sine sweep, so the demo needs no extra audio assets.
    static AudioClip Sweep(string name, float fromHz, float toHz, float seconds)
    {
        const int rate = 44100;
        int n = (int)(rate * seconds);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase += 2f * Mathf.PI * Mathf.Lerp(fromHz, toHz, t) / rate;
            data[i] = Mathf.Sin(phase) * (1f - t) * 0.5f;
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
