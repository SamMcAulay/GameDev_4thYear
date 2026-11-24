using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds the whole animation demo from source assets (menu: MrDirty > Build Animation Demo):
//   1. layers  2. meta channels on the Blender clips  3. animator controller + avatar mask
//   4. scene: Starter Assets Playground with MrDirty swapped into the PlayerArmature rig,
//      ragdoll, particle effects and demo scripts.
public static class DemoBuilder
{
    const string ModelPath = "Assets/Characters/MrDirty/MrDirty_Rigged.fbx";
    const string AnimPath = "Assets/Characters/MrDirty/MrDirty_Animations.fbx";
    const string StarterAnims = "Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/";
    const string Playground = "Assets/Starter Assets/Sample/ThirdPersonController/Playground.unity";
    const string OutDir = "Assets/Animation/";
    const string ScenePath = "Assets/Scenes/AnimationDemo.unity";
    const int PlayerLayer = 8, RagdollLayer = 9;
    const float WalkSpeed = 2f, SprintSpeed = 5.335f; // ThirdPersonController MoveSpeed / SprintSpeed

    [MenuItem("MrDirty/Build Animation Demo")]
    public static void BuildAll()
    {
        System.IO.Directory.CreateDirectory(OutDir);
        SetupLayers();
        AddMetaChannels();
        var controller = BuildController();
        BuildScene(controller);
        Debug.Log("MrDirty animation demo built: " + ScenePath);
    }

    static void SetupLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Player";
        layers.GetArrayElementAtIndex(RagdollLayer).stringValue = "Ragdoll";
        tagManager.ApplyModifiedProperties();
    }

    // Meta channels: animation events and a custom curve authored on the Blender clips' import settings.
    // Times are normalised (0-1). Clean wipes twice per loop, hand furthest out at frames 12 and 36 of 48.
    static void AddMetaChannels()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(AnimPath);
        var clips = importer.clipAnimations;
        foreach (var clip in clips)
        {
            if (clip.name == "Wave")
                clip.events = new[] { Event("OnWave", 0.27f), Event("OnWave", 0.64f) };
            if (clip.name == "Clean")
            {
                clip.events = new[] { Event("OnWipe", 0.25f), Event("OnWipe", 0.75f) };
                clip.curves = new[]
                {
                    new ClipAnimationInfoCurve
                    {
                        name = "BubbleRate", // drives the Animator float parameter of the same name
                        curve = new AnimationCurve(new Keyframe(0f, 5f), new Keyframe(0.25f, 60f),
                            new Keyframe(0.5f, 5f), new Keyframe(0.75f, 60f), new Keyframe(1f, 5f))
                    }
                };
            }
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static AnimationEvent Event(string function, float time) => new AnimationEvent { functionName = function, time = time };

    static AnimationClip Clip(string path, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => c.name == name);

    static AnimatorController BuildController()
    {
        var path = OutDir + "MrDirty.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);

        // Parameters ThirdPersonController writes, plus our own.
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Jump", AnimatorControllerParameterType.Bool);
        ac.AddParameter("FreeFall", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Gesturing", AnimatorControllerParameterType.Bool);
        ac.AddParameter("GestureBlend", AnimatorControllerParameterType.Float);
        ac.AddParameter("BubbleRate", AnimatorControllerParameterType.Float);
        var parameters = ac.parameters;
        parameters.First(p => p.name == "MotionSpeed").defaultFloat = 1f;
        parameters.First(p => p.name == "Grounded").defaultBool = true;
        ac.parameters = parameters;

        // Base layer: locomotion blend tree (retargeted Starter Assets clips) and the jump cycle.
        var sm = ac.layers[0].stateMachine;
        var locomotion = ac.CreateBlendTreeInController("Locomotion", out var locoTree, 0);
        locoTree.blendParameter = "Speed";
        locoTree.useAutomaticThresholds = false; // thresholds are the controller's real speeds (m/s)
        locoTree.AddChild(Clip(StarterAnims + "Stand--Idle.anim.fbx", "Idle"), 0f);
        locoTree.AddChild(Clip(StarterAnims + "Locomotion--Walk_N.anim.fbx", "Walk_N"), WalkSpeed);
        locoTree.AddChild(Clip(StarterAnims + "Locomotion--Run_N.anim.fbx", "Run_N"), SprintSpeed);
        locomotion.speedParameterActive = true;
        locomotion.speedParameter = "MotionSpeed";

        var jumpStart = sm.AddState("JumpStart");
        jumpStart.motion = Clip(StarterAnims + "Jump--Jump.anim.fbx", "JumpStart");
        var inAir = sm.AddState("InAir");
        inAir.motion = Clip(StarterAnims + "Jump--InAir.anim.fbx", "InAir");
        var land = sm.AddState("JumpLand");
        land.motion = Clip(StarterAnims + "Jump--Jump.anim.fbx", "JumpLand");
        sm.defaultState = locomotion;
        Layout(sm, ("Locomotion", 300, 120), ("JumpStart", 560, 20), ("InAir", 820, 120), ("JumpLand", 560, 220));

        Transition(locomotion, jumpStart, 0.1f, "Jump", true);
        Transition(locomotion, inAir, 0.2f, "FreeFall", true);
        Transition(jumpStart, inAir, 0.1f, exitTime: 0.8f);
        Transition(inAir, land, 0.1f, "Grounded", true);
        Transition(land, locomotion, 0.25f, exitTime: 0.6f);

        // Gestures layer: upper-body override with a blend tree of the two Blender clips.
        ac.AddLayer("Gestures");
        var layers = ac.layers;
        layers[1].avatarMask = UpperBodyMask();
        layers[1].defaultWeight = 1f;
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        ac.layers = layers;

        var gsm = ac.layers[1].stateMachine;
        var none = gsm.AddState("No Gesture"); // empty state: the base layer shows through
        var gesture = ac.CreateBlendTreeInController("Gesture", out var gestureTree, 1);
        gestureTree.blendParameter = "GestureBlend";
        gestureTree.useAutomaticThresholds = false;
        gestureTree.AddChild(Clip(AnimPath, "Wave"), 0f);
        gestureTree.AddChild(Clip(AnimPath, "Clean"), 1f);
        gsm.defaultState = none;
        Layout(gsm, ("No Gesture", 300, 120), ("Gesture", 600, 120));
        Transition(none, gesture, 0.25f, "Gesturing", true);
        Transition(gesture, none, 0.3f, "Gesturing", false);

        AssetDatabase.SaveAssets();
        return ac;
    }

    // Tidy node positions so the graph reads left to right in the Animator window.
    static void Layout(AnimatorStateMachine sm, params (string name, float x, float y)[] places)
    {
        var states = sm.states;
        for (int i = 0; i < states.Length; i++)
            foreach (var p in places)
                if (states[i].state.name == p.name) states[i].position = new Vector3(p.x, p.y);
        sm.states = states;
        sm.entryPosition = new Vector3(40, 120);
        sm.anyStatePosition = new Vector3(40, 20);
        sm.exitPosition = new Vector3(40, 240);
    }

    static void Transition(AnimatorState from, AnimatorState to, float duration,
        string boolParam = null, bool value = true, float exitTime = -1f)
    {
        var t = from.AddTransition(to);
        t.duration = duration;
        t.hasExitTime = exitTime >= 0f;
        if (t.hasExitTime) t.exitTime = exitTime;
        if (boolParam != null)
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, boolParam);
    }

    static AvatarMask UpperBodyMask()
    {
        var path = OutDir + "UpperBody.mask";
        AssetDatabase.DeleteAsset(path);
        var mask = new AvatarMask();
        var upper = new[]
        {
            AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm,
            AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers,
            AvatarMaskBodyPart.LeftHandIK, AvatarMaskBodyPart.RightHandIK
        };
        for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            mask.SetHumanoidBodyPartActive(part, upper.Contains(part));
        AssetDatabase.CreateAsset(mask, path);
        return mask;
    }

    static void BuildScene(AnimatorController controller)
    {
        AssetDatabase.DeleteAsset(ScenePath);
        AssetDatabase.CopyAsset(Playground, ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath);

        // Swap the Starter Assets mannequin for MrDirty, keeping its controller, input and camera rig.
        var player = GameObject.Find("PlayerArmature");
        PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Object.DestroyImmediate(player.transform.Find("Geometry").gameObject);
        Object.DestroyImmediate(player.transform.Find("Skeleton").gameObject);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var child in model.transform.Cast<Transform>().ToArray())
            child.SetParent(player.transform, false);
        Object.DestroyImmediate(model);
        player.name = "MrDirty";
        player.layer = PlayerLayer;

        var animator = player.GetComponent<Animator>();
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().First();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        var cc = player.GetComponent<CharacterController>();
        cc.height = 1.85f;
        cc.center = new Vector3(0f, 0.95f, 0f);

        BuildRagdoll(animator);

        var fx = new GameObject("MetaChannelFX").transform;
        var effects = player.AddComponent<MetaChannelEffects>();
        effects.dust = Particles("Dust", fx, new Color(0.55f, 0.47f, 0.38f, 0.8f), 0.8f, 1.2f, 0.25f, -0.05f);
        effects.bubbles = Particles("SoapBubbles", fx, new Color(0.75f, 0.9f, 1f, 0.7f), 1.6f, 0.4f, 0.08f, -0.08f);
        effects.sparkles = Particles("Sparkles", fx, new Color(1f, 0.9f, 0.3f, 1f), 0.6f, 2.5f, 0.06f, 0.2f);

        var gestures = player.AddComponent<GestureController>();
        var ragdoll = player.AddComponent<RagdollController>();
        ragdoll.disableWhileRagdoll = new[] { (Behaviour)player.GetComponent("ThirdPersonController"), gestures };
        ragdoll.spongeMaterial = SpongeMaterial();
        player.AddComponent<DemoHUD>();

        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    // Unity's own GameObject > 3D Object > Ragdoll... wizard (internal class), driven by code.
    static void BuildRagdoll(Animator animator)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var type = System.Type.GetType("UnityEditor.RagdollBuilder, UnityEditor.PhysicsModule");
        var wizard = System.Activator.CreateInstance(type, true); // plain class in Unity 6 (was a ScriptableWizard)
        void Bone(string field, HumanBodyBones bone) => type.GetField(field, any).SetValue(wizard, animator.GetBoneTransform(bone));
        Bone("pelvis", HumanBodyBones.Hips);
        Bone("leftHips", HumanBodyBones.LeftUpperLeg);
        Bone("leftKnee", HumanBodyBones.LeftLowerLeg);
        Bone("leftFoot", HumanBodyBones.LeftFoot);
        Bone("rightHips", HumanBodyBones.RightUpperLeg);
        Bone("rightKnee", HumanBodyBones.RightLowerLeg);
        Bone("rightFoot", HumanBodyBones.RightFoot);
        Bone("leftArm", HumanBodyBones.LeftUpperArm);
        Bone("leftElbow", HumanBodyBones.LeftLowerArm);
        Bone("rightArm", HumanBodyBones.RightUpperArm);
        Bone("rightElbow", HumanBodyBones.RightLowerArm);
        Bone("middleSpine", HumanBodyBones.Chest);
        Bone("head", HumanBodyBones.Head);
        type.GetField("totalMass", any).SetValue(wizard, 70f);
        type.GetMethod("OnWizardUpdate", any).Invoke(wizard, null);
        type.GetMethod("OnWizardCreate", any).Invoke(wizard, null);

        foreach (var body in animator.GetComponentsInChildren<Rigidbody>())
        {
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.gameObject.layer = RagdollLayer;
        }
    }

    static ParticleSystem Particles(string name, Transform parent, Color color, float life, float speed, float size, float gravity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f; // bursts come from animation events, bubbles from the BubbleRate curve
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial =
            AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        return ps;
    }

    static Material SpongeMaterial()
    {
        var path = OutDir + "Sponge.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", new Color(1f, 0.85f, 0.2f));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
