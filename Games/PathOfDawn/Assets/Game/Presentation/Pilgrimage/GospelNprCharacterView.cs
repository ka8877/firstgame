using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PathOfDawn.Presentation
{
    /// <summary>
    /// A real humanoid NPR model. It never moves the physical owner and never
    /// substitutes an atlas when a required prefab, rig or controller is absent.
    /// </summary>
    public sealed class GospelNprCharacterView : MonoBehaviour
    {
        public enum ExpressionCue { Neutral, Attentive, Gentle, Concerned, Joy }
        public const string CharacterResourceRoot = "Art/GospelNpr/Characters/";
        const string ExpressionResource = "Art/GospelCharacter20261118/ExpressionBindings";
        public const int PortraitLayer = 31;
        static readonly int MoveSpeedId = Animator.StringToHash("MoveSpeed");
        static readonly int GroundedId = Animator.StringToHash("Grounded");
        static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        static readonly string[] facingNames = { "Back", "BackRight", "Right", "FrontRight", "Front", "FrontLeft", "Left", "BackLeft" };
        static int portraitStageSequence;

        sealed class FaceBinding
        {
            public SkinnedMeshRenderer Renderer;
            public int Index;
            public float Baseline;
            public float Gain = 1;
        }

        struct RestingFinger
        {
            public Transform bone;
            public Quaternion rest, animated, applied;
            public float release;
            public bool hasSample;
        }
        // The Animator evaluates first. Add small upper-body motions to its current
        // sample and restore only our own last write when a clip leaves a joint alone.
        struct ActingJoint
        {
            public Transform bone;
            Quaternion baseline, written;
            bool sampled;

            public void Restore()
            {
                if (!bone) return;
                var current = bone.localRotation;
                if (sampled && Mathf.Abs(Quaternion.Dot(current, written)) > .9999999f)
                    bone.localRotation = baseline;
                baseline = bone.localRotation;
            }

            public void Turn(Quaternion worldTurn)
            {
                if (!bone) return;
                bone.rotation = worldTurn * bone.rotation;
                written = bone.localRotation;
                sampled = true;
            }
        }
        ActingJoint chest, neck, head, speakingArm, speakingForearm;
        Transform leftEye, rightEye;
        Vector3? eyeline;
        float bodyClock, actorPhase, eyeYaw, eyePitch, headYaw, headPitch;
        float nextFixation;
        Vector2 fixationOffset;
        uint fixationSequence;
        RestingFinger[] fingers = Array.Empty<RestingFinger>();

        [Serializable] sealed class ExpressionCatalog { public int schema; public ActorExpressions[] actors; }
        [Serializable] sealed class ActorExpressions { public string id; public PresetBinding[] presets; }
        [Serializable] sealed class PresetBinding { public string preset, renderer, shapeKey; public float weight = 1; }
        static ExpressionCatalog expressionCatalog;

        GameObject prefab, model;
        Transform visualRoot;
        SkinnedMeshRenderer[] renderers = Array.Empty<SkinnedMeshRenderer>();
        IReadOnlyList<SkinnedMeshRenderer> rendererView = Array.Empty<SkinnedMeshRenderer>();
        IReadOnlyList<Transform> boneView = Array.Empty<Transform>();
        readonly List<FaceBinding> blinks = new List<FaceBinding>();
        readonly List<FaceBinding> mouths = new List<FaceBinding>();
        readonly List<FaceBinding> portraitBlinks = new List<FaceBinding>();
        readonly List<FaceBinding> portraitMouths = new List<FaceBinding>();
        readonly List<FaceBinding> mouthI = new List<FaceBinding>(), mouthO = new List<FaceBinding>();
        readonly List<FaceBinding> relaxed = new List<FaceBinding>(), concerned = new List<FaceBinding>(), joyful = new List<FaceBinding>();
        readonly List<FaceBinding> portraitMouthI = new List<FaceBinding>(), portraitMouthO = new List<FaceBinding>();
        readonly List<FaceBinding> portraitRelaxed = new List<FaceBinding>(), portraitConcerned = new List<FaceBinding>(), portraitJoyful = new List<FaceBinding>();
        Vector3 velocity;
        bool onGround = true, hasMotionSample, speaking, portraitVisible;
        SkinnedMeshRenderer travellingMantle;
        int leftHem, rightHem, leftKneeHem, rightKneeHem;
        Transform leftThigh, rightThigh, leftKnee, rightKnee;
        float hemSwing, hemTravel;
        Transform leftFoot, rightFoot;
        float desiredYaw = 180, nextBlink, blinkStart = -100;
        float speechStarted, speechBlend, faceClock, relaxedWeight, concernWeight, joyWeight;
        AudioSource voiceSource;
        AudioClip voiceClip;
        GospelSpeechTrack speechTrack;
        ExpressionCue expressionBeforeSpeech;
        string activeStoryExpressionKey;
        ExpressionCue expressionCue;
        Color garmentTint = Color.white;
        RenderTexture portraitTexture;
        Transform portraitStage;
        GameObject portraitModel;
        Camera portraitCamera;
        Animator portraitAnimator;
        GUIStyle errorStyle;

        public bool IsReady { get; private set; }
        public string LoadError { get; private set; } = "";
        public string ModelIdentity { get; private set; } = "";
        string RigIdentity => ModelIdentity == "Elizabeth" ? "Mary" : ModelIdentity;
        public string ModelResource { get; private set; } = "";
        public float StandingHeight { get; private set; }
        public Animator Animator { get; private set; }
        public Transform VisualRoot => visualRoot;
        public Transform FootRoot => transform;
        public Transform Head { get; private set; }
        public Vector3 FaceForward
        {
            get
            {
                Vector3 body = visualRoot != null ? visualRoot.forward : transform.forward;
                if (leftEye == null || rightEye == null) return body;
                Vector3 forward = Vector3.Cross(rightEye.position - leftEye.position, Vector3.up);
                if (forward.sqrMagnitude < .000001f) return body;
                return Vector3.Dot(forward, body) >= 0 ? forward.normalized : -forward.normalized;
            }
        }

        public Vector3 EyePosition => leftEye != null && rightEye != null
            ? (leftEye.position + rightEye.position) * .5f
            : Head != null ? Head.position + Vector3.up * .05f : transform.position + Vector3.up * (StandingHeight * .91f);
        public Transform RightHand { get; private set; }
        public IReadOnlyList<SkinnedMeshRenderer> SkinnedRenderers => rendererView;
        public IReadOnlyList<Transform> Bones => boneView;
        public string MotionState { get; private set; } = "Idle";
        public float MeasuredPlanarSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        public float FacingYaw => visualRoot != null ? Mathf.Repeat(visualRoot.eulerAngles.y, 360) : desiredYaw;
        public string FacingName => facingNames[Mathf.RoundToInt(FacingYaw / 45f) % facingNames.Length];
        public int BlinkShapeCount => blinks.Count;
        public int MouthShapeCount => mouths.Count;
        public bool IsSpeaking => speaking;
        public ExpressionCue CurrentExpression => expressionCue;
        public int ExpressionBindingCount => mouthI.Count + mouthO.Count + relaxed.Count + concerned.Count + joyful.Count;
        public bool HasSourceExpressionMap { get; private set; }
        public Vector3? ConversationTarget { get; private set; }
        public RenderTexture CachedPortraitTexture => portraitTexture;
        public Texture PortraitTexture => GetPortraitTexture();
        public Camera PortraitCamera => portraitCamera;
        public bool HasVisiblePortrait => portraitVisible && isActiveAndEnabled && portraitCamera != null && portraitCamera.enabled
            && portraitModel != null && portraitModel.activeInHierarchy;

        public Bounds WorldBounds
        {
            get
            {
                var result = new Bounds(transform.position, Vector3.zero); bool first = true;
                foreach (var renderer in renderers)
                {
                    if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    if (first) { result = renderer.bounds; first = false; } else result.Encapsulate(renderer.bounds);
                }
                return result;
            }
        }

        public static float HeightFor(string modelIdentity)
        {
            switch (modelIdentity)
            {
                case "JesusChild": return 1.42f;
                case "JesusAdult": return 1.78f;
                case "Mary": return 1.64f;
                case "Elizabeth": return 1.53f;
                case "Joseph": return 1.79f;
                case "Teacher": return 1.75f;
                default: throw new ArgumentException("Unknown NPR model identity: " + modelIdentity, nameof(modelIdentity));
            }
        }

        public static uint StableIdentityHash(string identity)
        {
            uint value = 2166136261;
            foreach (char c in identity ?? "") unchecked { value = (value ^ c) * 16777619; }
            return value;
        }

        public void LoadModel(string identity, float height, Color tint)
        {
            if (!Finite(height) || height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            ModelIdentity = identity;
            float authoredHeight = HeightFor(RigIdentity);
            ModelResource = CharacterResourceRoot + RigIdentity;
            StandingHeight = height; garmentTint = tint; IsReady = false; LoadError = "";
            if (visualRoot != null) { visualRoot.gameObject.SetActive(false); Destroy(visualRoot.gameObject); }
            Animator = null; Head = RightHand = null;
            renderers = Array.Empty<SkinnedMeshRenderer>();
            rendererView = Array.Empty<SkinnedMeshRenderer>(); boneView = Array.Empty<Transform>();
            blinks.Clear(); mouths.Clear(); mouthI.Clear(); mouthO.Clear();
            relaxed.Clear(); concerned.Clear(); joyful.Clear();
            HasSourceExpressionMap = false; expressionCue = ExpressionCue.Neutral;
            speechBlend = relaxedWeight = concernWeight = joyWeight = 0; speaking = false; activeStoryExpressionKey = null;
            voiceSource = null; voiceClip = null; speechTrack = null;
            if (GospelHeroModelProfile.TryResolve(identity, out var heroPrefab, out string heroError))
            {
                prefab = heroPrefab;
                ModelResource = GospelHeroModelProfile.CharacterResourceRoot + identity;
            }
            else if (heroError != null) Fail(heroError);
            else prefab = Resources.Load<GameObject>(ModelResource);
            if (prefab == null) Fail("Missing required NPR character prefab: " + ModelResource);
            visualRoot = new GameObject("NPR visual feet · " + identity).transform;
            visualRoot.SetParent(transform, false);
            // Root's imported prefabs have feet at zero, +Z forward and their
            // declared authored height. Only an ambient stature variant scales.
            visualRoot.localScale = Vector3.one * (height / authoredHeight);
            model = Instantiate(prefab, visualRoot, false);
            model.name = "Skinned " + identity;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var sourceCamera in model.GetComponentsInChildren<Camera>(true)) sourceCamera.enabled = false;
            foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            Animator = model.GetComponentInChildren<Animator>(true);
            if (Animator == null || Animator.avatar == null || !Animator.avatar.isValid || !Animator.avatar.isHuman)
                Fail("NPR character requires its valid humanoid Avatar: " + ModelResource);
            if (Animator.runtimeAnimatorController == null)
                Fail("NPR character has no locomotion AnimatorController: " + ModelResource);
            RequireParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            RequireParameter("Grounded", AnimatorControllerParameterType.Bool);
            RequireParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            Animator.applyRootMotion = false;
            Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Animator.updateMode = AnimatorUpdateMode.Normal;
            Animator.Rebind();
            Animator.SetFloat(MoveSpeedId, 0); Animator.SetBool(GroundedId, true); Animator.SetFloat(VerticalSpeedId, 0);
            CaptureRelaxedHandPose();
            Animator.Update(0);
            Head = Animator.GetBoneTransform(HumanBodyBones.Head);
            RightHand = Animator.GetBoneTransform(HumanBodyBones.RightHand);
            // Scale at the wrist so the phalanges, grip, and their skeleton
            // share the same proportions when a sleeve uncovers the palm.
            var leftHand = Animator.GetBoneTransform(HumanBodyBones.LeftHand);
            float palmScale = identity == "Joseph" || identity == "JesusAdult" ? 1.16f : 1.07f;
            if (leftHand) leftHand.localScale *= palmScale;
            if (RightHand) RightHand.localScale *= palmScale;
            if (Head == null || RightHand == null)
                Fail("NPR humanoid is missing its head or right hand: " + ModelResource);
            var portrait = Head.Find(RigIdentity + "__SculptedPortrait");
            leftEye = portrait ? portrait.Find("Gaze L") : null;
            rightEye = portrait ? portrait.Find("Gaze R") : null;
            chest = new ActingJoint { bone = Animator.GetBoneTransform(HumanBodyBones.Chest) };
            neck = new ActingJoint { bone = Animator.GetBoneTransform(HumanBodyBones.Neck) };
            head = new ActingJoint { bone = Head };
            bool gestureLeft = RigIdentity == "Mary" || identity == "Teacher";
            speakingArm = new ActingJoint { bone = Animator.GetBoneTransform(gestureLeft
                ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm) };
            speakingForearm = new ActingJoint { bone = Animator.GetBoneTransform(gestureLeft
                ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm) };
            eyeline = ConversationTarget = null;
            actorPhase = StableIdentityHash(identity + "|" + transform.parent?.name) % 4093 * .0131f;
            bodyClock = eyeYaw = eyePitch = headYaw = headPitch = 0;
            renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            travellingMantle = Array.Find(renderers, r => r.name.EndsWith("__TravelCostume", StringComparison.Ordinal));
            leftHem = travellingMantle ? travellingMantle.sharedMesh.GetBlendShapeIndex("MantleStepLeft") : -1;
            rightHem = travellingMantle ? travellingMantle.sharedMesh.GetBlendShapeIndex("MantleStepRight") : -1;
            leftKneeHem = travellingMantle ? travellingMantle.sharedMesh.GetBlendShapeIndex("FrontHemLeft") : -1;
            rightKneeHem = travellingMantle ? travellingMantle.sharedMesh.GetBlendShapeIndex("FrontHemRight") : -1;
            leftThigh = Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightThigh = Animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftKnee = Animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            rightKnee = Animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            leftFoot = Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = Animator.GetBoneTransform(HumanBodyBones.RightFoot);
            hemSwing = hemTravel = 0;
            if (renderers.Length == 0) Fail("NPR model has no SkinnedMeshRenderer: " + ModelResource);
            var bones = new List<Transform>(); var seen = new HashSet<Transform>();
            foreach (var renderer in renderers)
            {
                if (renderer.sharedMesh == null || renderer.sharedMesh.vertexCount == 0 || renderer.bones.Length == 0)
                    Fail("NPR model has an empty or unbound skinned mesh: " + ModelResource);
                if (renderer.sharedMaterials.Length == 0) Fail("NPR mesh has no authored material: " + ModelResource);
                foreach (var material in renderer.sharedMaterials)
                    if (material == null || material.shader == null) Fail("NPR mesh has a missing material/shader: " + ModelResource);
                renderer.updateWhenOffscreen = true;
                renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
                foreach (var bone in renderer.bones) if (bone != null && seen.Add(bone)) bones.Add(bone);
            }
            rendererView = Array.AsReadOnly(renderers); boneView = bones.AsReadOnly();
#if UNITY_WEBGL && !UNITY_EDITOR
            // Read-only player diagnostics distinguish the active NPR pass from a GPU fallback.
            var reportedMaterials = new HashSet<Material>();
            foreach (var skin in renderers) foreach (var material in skin.sharedMaterials)
                if (material != null && reportedMaterials.Add(material))
                {
                    string passNames = "";
                    for (int pass = 0; pass < material.passCount; pass++) passNames += material.GetPassName(pass) + ";";
                    var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                    Debug.Log("NPR_WEB_MATERIAL identity=" + identity + " shader=" + material.shader.name
                        + " supported=" + material.shader.isSupported + " forward=" + material.FindPass("FORWARD")
                        + " passes=" + passNames + " mainTexture=" + (texture != null ? texture.name : "null")
                        + " shaderLevel=" + SystemInfo.graphicsShaderLevel);
                }
#endif
            SeedOriginalCharacterColorBlocks(renderers);
            ApplyGarmentTint(renderers, tint);
            if (identity == "Elizabeth") model.AddComponent<GospelElizabethAppearance>().Dress(renderers);
            FindFaceBindings(renderers, blinks, mouths);
            HasSourceExpressionMap = BindSourceExpressions(renderers, mouthI, mouthO, relaxed, concerned, joyful);
            hasMotionSample = false;
            visualRoot.rotation = Quaternion.Euler(0, desiredYaw, 0);
            uint seed = StableIdentityHash(identity + "|" + transform.parent?.name);
            fixationSequence = seed;
            fixationOffset = Vector2.zero;
            nextFixation = bodyClock;
            nextBlink = Time.unscaledTime + 2.2f + seed % 230 * .01f;
            blinkStart = -100;
            faceClock = Time.unscaledTime;
            IsReady = true;
            if (portraitTexture != null) RebuildPortraitModel();
        }

        void CaptureRelaxedHandPose()
        {
            var bindings = new List<RestingFinger>(30);
            for (int i = (int)HumanBodyBones.LeftThumbProximal; i <= (int)HumanBodyBones.RightLittleDistal; i++)
            {
                var bone = Animator.GetBoneTransform((HumanBodyBones)i);
                if (!bone) continue;
                int joint = (i - (int)HumanBodyBones.LeftThumbProximal) % 15;
                float release = joint < 3 ? .36f : joint < 6 ? .76f : joint < 9 ? .65f : .51f;
                bindings.Add(new RestingFinger { bone = bone, rest = bone.localRotation, release = release });
            }
            fingers = bindings.ToArray();
        }

        void LateUpdate() => UpdatePoseDetails();

        // Open the grip in the imported travelling motions while retaining each
        // finger's animated curl, wrist movement and the bend of the knuckles.
        public void UpdatePoseDetails()
        {
            if (!IsReady || leftKneeHem < 0 || !travellingMantle) return;
            ApplyActing();
            float activity = Mathf.Lerp(1f, .68f, Mathf.Clamp01(MeasuredPlanarSpeed / 4.3f));
            for (int i = 0; i < fingers.Length; ++i)
            {
                ref var finger = ref fingers[i];
                var current = finger.bone.localRotation;
                if (!finger.hasSample || Mathf.Abs(Quaternion.Dot(current, finger.applied)) < .999999f)
                    finger.animated = current;
                finger.applied = Quaternion.Slerp(finger.animated, finger.rest, finger.release * activity);
                finger.bone.localRotation = finger.applied;
                finger.hasSample = true;
            }
            UpdateKneeHem(leftKneeHem, leftThigh, leftKnee);
            UpdateKneeHem(rightKneeHem, rightThigh, rightKnee);
        }

        public void SetEyeline(Vector3? worldEyePoint)
        {
            if (worldEyePoint.HasValue)
            {
                var p = worldEyePoint.Value;
                if (!Finite(p.x) || !Finite(p.y) || !Finite(p.z))
                    throw new ArgumentOutOfRangeException(nameof(worldEyePoint));
            }
            eyeline = worldEyePoint;
        }

        void ApplyActing()
        {
            chest.Restore(); neck.Restore(); head.Restore();
            speakingArm.Restore(); speakingForearm.Restore();
            // The inhalation is quicker than the release. A separate phrase accent
            // carries through the forearm before relaxing again at the comma.
            float breathing = Mathf.Sin(bodyClock * 1.46f + actorPhase);
            float still = 1 - Mathf.Clamp01(MeasuredPlanarSpeed / 2.5f);
            float accent = Syllable(Mathf.Repeat(bodyClock + actorPhase, 4.65f), .32f, 1.18f, 2.75f)
                * speechBlend * still;
            Vector3 across = visualRoot.right;
            Vector3 up = visualRoot.up;
            chest.Turn(Quaternion.AngleAxis((-.85f * breathing - 1.35f * accent) * still, across));
            speakingArm.Turn(Quaternion.AngleAxis(-9f * accent, across));
            speakingForearm.Turn(Quaternion.AngleAxis(-15f * accent, across));

            float nod = speechBlend * still * Mathf.Sin(bodyClock * 3.37f + actorPhase) * 1.25f;
            neck.Turn(Quaternion.AngleAxis(headYaw * .32f, up) *
                      Quaternion.AngleAxis(headPitch * .30f + .35f * breathing * still, across));
            head.Turn(Quaternion.AngleAxis(headYaw * .68f, up) *
                      Quaternion.AngleAxis(headPitch * .70f + nod, across));

            // These eye pivots are fitted at the true centers in the portrait's
            // forward-facing local frame. A small convergence keeps close targets
            // unified and the steady neutral pose has parallel visual axes.
            float converge = 0;
            if (eyeline.HasValue && leftEye && rightEye)
            {
                float distance = Vector3.Distance(eyeline.Value, (leftEye.position + rightEye.position) * .5f);
                float halfSpan = Vector3.Distance(leftEye.position, rightEye.position) * .5f;
                converge = Mathf.Clamp(Mathf.Atan2(halfSpan, Mathf.Max(.5f, distance)) * Mathf.Rad2Deg, 0, 2.6f);
            }
            if (leftEye) leftEye.localRotation = Quaternion.Euler(eyePitch, eyeYaw + converge, 0);
            if (rightEye) rightEye.localRotation = Quaternion.Euler(eyePitch, eyeYaw - converge, 0);
        }

        void TickEyeline(float dt)
        {
            bodyClock += dt;
            float yaw = 0, pitch = 0;
            if (eyeline.HasValue && leftEye)
            {
                var origin = (leftEye.position + rightEye.position) * .5f;
                var delta = visualRoot.InverseTransformDirection(eyeline.Value - origin);
                yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(delta.y, Mathf.Max(.01f, new Vector2(delta.x, delta.z).magnitude)) * Mathf.Rad2Deg;
                // An offscreen speaker behind an actor first gets a glance, rather
                // than pushing the neck around past its anatomical range.
                yaw = Mathf.Clamp(yaw, -39, 39);
                pitch = Mathf.Clamp(pitch, -25, 22);
            }
            float smoothHead = 1 - Mathf.Exp(-4.5f * dt);
            headYaw = Mathf.Lerp(headYaw, .61f * yaw, smoothHead);
            headPitch = Mathf.Lerp(headPitch, .61f * pitch, smoothHead);
            float smoothEye = 1 - Mathf.Exp(-13.5f * dt);
            // Subtract the animated gaze axis too: the resting clip already turns
            // the face sideways relative to the character root.
            if (eyeline.HasValue && leftEye)
            {
                Vector3 ray = leftEye.parent.InverseTransformDirection(eyeline.Value - leftEye.position);
                yaw = Mathf.Atan2(ray.x, ray.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(ray.y, new Vector2(ray.x, ray.z).magnitude) * Mathf.Rad2Deg;
            }
            if (!eyeline.HasValue) fixationOffset = Vector2.zero;
            else if (bodyClock >= nextFixation)
            {
                // Look from one eye to the other, occasionally down to the lips.
                // The gaze rests on a feature between short saccades.
                fixationSequence = unchecked(fixationSequence * 1664525u + 1013904223u);
                int index = (int)(fixationSequence >> 30);
                fixationOffset = index == 0 ? new Vector2(0, .9f) :
                    new Vector2(index == 1 ? -.8f : index == 2 ? .8f : 0, -.2f);
                nextFixation = bodyClock + .68f + ((fixationSequence >> 8) & 255) * .006f;
            }
            eyeYaw = Mathf.Lerp(eyeYaw, Mathf.Clamp(yaw + fixationOffset.x, -15f, 15f), smoothEye);
            eyePitch = Mathf.Lerp(eyePitch, Mathf.Clamp(pitch + fixationOffset.y, -11f, 12f), smoothEye);
        }

        void UpdateKneeHem(int shape, Transform thigh, Transform knee)
        {
            if (shape < 0 || !thigh || !knee) return;
            float forward = Vector3.Dot((knee.position - thigh.position).normalized, visualRoot.forward);
            float lift = Mathf.SmoothStep(0,100,Mathf.InverseLerp(.09f,.76f,forward));
            travellingMantle.SetBlendShapeWeight(shape,lift);
        }

        void RequireParameter(string name, AnimatorControllerParameterType type)
        {
            foreach (var parameter in Animator.parameters) if (parameter.name == name && parameter.type == type) return;
            Fail("NPR Animator parameter missing or incorrectly typed: " + name + " in " + ModelResource);
        }

        void Fail(string detail)
        {
            IsReady = false; LoadError = detail;
            if (visualRoot != null) visualRoot.gameObject.SetActive(false);
            if (portraitCamera != null) portraitCamera.enabled = false;
            if (portraitModel != null) portraitModel.SetActive(false);
            Debug.LogError("FIRSTGAME_NPR_CHARACTER_LOAD_FAILED " + detail);
            throw new InvalidOperationException(detail);
        }

        public void SetMotion(Vector3 actualVelocity, bool grounded, float worldYaw)
        {
            velocity = Finite(actualVelocity.x) && Finite(actualVelocity.y) && Finite(actualVelocity.z) ? actualVelocity : Vector3.zero;
            if (velocity.sqrMagnitude > .01f && ConversationTarget.HasValue)
            {
                eyeline = ConversationTarget = null;
            }
            onGround = grounded;
            if (Finite(worldYaw)) desiredYaw = Mathf.Repeat(worldYaw, 360);
            if (!hasMotionSample && visualRoot != null)
            {
                visualRoot.rotation = Quaternion.Euler(0, desiredYaw, 0); hasMotionSample = true;
            }
        }

        public void FaceConversationPartner(Vector3 worldPosition)
        {
            if (!Finite(worldPosition.x) || !Finite(worldPosition.y) || !Finite(worldPosition.z))
                throw new ArgumentOutOfRangeException(nameof(worldPosition));
            var delta = worldPosition - transform.position; delta.y = 0;
            if (delta.sqrMagnitude > .0001f) desiredYaw = Mathf.Repeat(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 360);
            if (!ConversationTarget.HasValue || (ConversationTarget.Value - worldPosition).sqrMagnitude > .0001f)
                SetEyeline(worldPosition + Vector3.up * (StandingHeight * .88f));
            velocity = Vector3.zero; onGround = true; ConversationTarget = worldPosition;
            if (visualRoot != null) visualRoot.rotation = Quaternion.Euler(0, desiredYaw, 0);
            MotionState = "Idle";
        }

        /// <summary>Restore an existing physical heading without playing a new turn.</summary>
        public void SnapFacing(float worldYaw)
        {
            if (!Finite(worldYaw)) throw new ArgumentOutOfRangeException(nameof(worldYaw));
            desiredYaw = Mathf.Repeat(worldYaw, 360);
            if (visualRoot != null) visualRoot.rotation = Quaternion.Euler(0, desiredYaw, 0);
            hasMotionSample = true;
        }

        /// <summary>Pose preview and presenters without a recorded performance.</summary>
        public void SetSpeaking(bool value)
        {
            if (value && !speaking)
            {
                speechStarted = Time.unscaledTime;
                expressionBeforeSpeech = expressionCue;
                expressionCue = ExpressionCue.Attentive;
            }
            if (!value)
            {
                expressionCue = speaking ? expressionBeforeSpeech : ExpressionCue.Neutral;
                activeStoryExpressionKey = null;
                voiceSource = null; voiceClip = null; speechTrack = null;
            }
            speaking = value;
        }

        /// <summary>Use the existing stable quest/beat key; this never changes story text or saves.</summary>
        public void SetSpeaking(bool value, string storyVoiceKey)
        {
            SetSpeaking(value);
            if (!value) return;
            if (activeStoryExpressionKey == storyVoiceKey) return;
            activeStoryExpressionKey = storyVoiceKey;
            expressionCue = ExpressionCue.Attentive;
            string quest = (storyVoiceKey ?? "").Split(':')[0];
            if (quest == "parents-reunite" && ModelIdentity == "Mary") expressionCue = ExpressionCue.Concerned;
            else if (storyVoiceKey == "birth-road-bethlehem:visit-elizabeth" || quest == "birth-name-jesus"
                || quest == "birth-birth-good-news" || quest == "birth-manger-witnesses") expressionCue = ExpressionCue.Joy;
            else if (storyVoiceKey == "birth-road-bethlehem:visit-mary" || storyVoiceKey == "birth-road-bethlehem:2"
                || quest == "birth-birth-manger" || quest == "nazareth-departure" || quest == "nazareth-return"
                || quest == "pilgrim-spring") expressionCue = ExpressionCue.Gentle;
        }

        public void SetRecordedSpeech(AudioSource source, string storyVoiceKey)
        {
            if (!source || !source.clip) { SetSpeaking(false); return; }
            SetSpeaking(true, storyVoiceKey);
            if (voiceSource == source && voiceClip == source.clip) return;
            voiceSource = source;
            voiceClip = source.clip;
            speechTrack = GospelSpeechTrack.ForClip(voiceClip);
        }

        public void SetExpressionCue(ExpressionCue cue) => expressionCue = cue;

        public void Tick(float deltaTime)
        {
            if (!IsReady || Animator == null) return;
            float dt = Finite(deltaTime) ? Mathf.Clamp(deltaTime, 0, Time.maximumDeltaTime) : 0;
            float speed = MeasuredPlanarSpeed;
            MotionState = !onGround ? "Air" : speed < .08f ? "Idle" : speed >= 4.325f ? "Run" : "Walk";
            if (dt > 0 && speed >= .08f) Animator.SetFloat(MoveSpeedId, speed, .075f, dt);
            else Animator.SetFloat(MoveSpeedId, speed);
            Animator.SetBool(GroundedId, onGround);
            Animator.SetFloat(VerticalSpeedId, onGround ? 0 : velocity.y);
            if (visualRoot != null)
                visualRoot.rotation = Quaternion.RotateTowards(visualRoot.rotation, Quaternion.Euler(0, desiredYaw, 0), 720 * dt);
            float gait = onGround ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(speed / 1.2f)) : 0;
            Animator.speed = Mathf.Lerp(1, Mathf.Clamp(1.72f / StandingHeight, .88f, 1.24f), gait);
            if (leftHem >= 0 && rightHem >= 0 && leftFoot && rightFoot)
            {
                hemTravel = Mathf.Lerp(hemTravel, Mathf.Clamp01(speed / 4.3f), 1 - Mathf.Exp(-5.2f * dt));
                // Cloth trails the evaluated legs when accelerating, turning, or
                // stopping. The same stride that plants the sandal lifts the hem.
                float separation = Vector3.Dot(rightFoot.position - leftFoot.position, visualRoot.forward);
                float stride = Mathf.Clamp(separation / (.30f * StandingHeight), -1, 1);
                hemSwing = Mathf.Lerp(hemSwing, stride, 1 - Mathf.Exp(-12f * dt));
                float rest = 2.6f + 1.8f * Mathf.Sin(Time.time * 1.4f);
                travellingMantle.SetBlendShapeWeight(leftHem, rest + 92 * hemTravel * Mathf.Max(0, -hemSwing));
                travellingMantle.SetBlendShapeWeight(rightHem, rest + 92 * hemTravel * Mathf.Max(0, hemSwing));
            }
            TickEyeline(dt);
            TickFace();
            if (HasVisiblePortrait && portraitAnimator != null)
            {
                portraitAnimator.SetFloat(MoveSpeedId, 0); portraitAnimator.SetBool(GroundedId, true); portraitAnimator.SetFloat(VerticalSpeedId, 0);
            }
        }

        void TickFace()
        {
            float now = Time.unscaledTime;
            float dt = Mathf.Clamp(now - faceClock, 0, .1f); faceClock = now;
            float ease = 1 - Mathf.Exp(-9 * dt);
            Vector3 recorded = RecordedMouth();
            float accent = voiceSource ? Mathf.Clamp01((recorded.x + recorded.y + recorded.z) / 31f) : speaking ? 1 : 0;
            speechBlend = Mathf.Lerp(speechBlend, accent, ease);
            relaxedWeight = Mathf.Lerp(relaxedWeight, expressionCue == ExpressionCue.Gentle ? 14 : expressionCue == ExpressionCue.Attentive ? 5 : 0, ease);
            concernWeight = Mathf.Lerp(concernWeight, expressionCue == ExpressionCue.Concerned ? 17 : 0, ease);
            joyWeight = Mathf.Lerp(joyWeight, expressionCue == ExpressionCue.Joy ? 16 : 0, ease);
            if (now >= nextBlink)
            {
                blinkStart = now;
                nextBlink = now + 3.05f + (StableIdentityHash(ModelIdentity + Mathf.FloorToInt(now)) % 220) * .01f;
            }
            float blink = BlinkWeight(now);
            Vector3 mouth = voiceSource ? recorded : PreviewMouth(now);
            SetFaceWeights(blinks, blink); SetFaceWeights(mouths, mouth.x);
            SetFaceWeights(mouthI, mouth.y); SetFaceWeights(mouthO, mouth.z);
            SetFaceWeights(relaxed, relaxedWeight); SetFaceWeights(concerned, concernWeight); SetFaceWeights(joyful, joyWeight);
            if (HasVisiblePortrait) SynchronizePortraitFace(blink, mouth);
        }

        float BlinkWeight(float now)
        {
            float t = now - blinkStart;
            return (t < 0 || t > .18f ? 0 : t < .06f ? Mathf.SmoothStep(0, 1, t / .06f)
                : t < .085f ? 1 : Mathf.SmoothStep(1, 0, (t - .085f) / .095f)) * 100;
        }

        static float Syllable(float t, float start, float peak, float end) =>
            t <= start || t >= end ? 0 : t < peak ? Mathf.SmoothStep(0, 1, (t - start) / (peak - start))
                : Mathf.SmoothStep(1, 0, (t - peak) / (end - peak));

        Vector3 RecordedMouth() => voiceSource && speechTrack != null && voiceSource.isPlaying
            ? speechTrack.At(voiceSource.time) : Vector3.zero;

        Vector3 PreviewMouth(float now)
        {
            if (!speaking) return Vector3.zero;
            float t = Mathf.Repeat(now - speechStarted, 1.18f);
            return speechBlend * new Vector3(25 * Syllable(t, .00f, .08f, .17f) + 20 * Syllable(t, .40f, .48f, .59f),
                18 * Syllable(t, .19f, .26f, .36f), 20 * Syllable(t, .66f, .75f, .87f));
        }

        void SynchronizePortraitFace()
        {
            float now = Time.unscaledTime;
            Vector3 mouth = voiceSource ? RecordedMouth() : PreviewMouth(now);
            SynchronizePortraitFace(BlinkWeight(now), mouth);
        }

        void SynchronizePortraitFace(float blink, Vector3 mouth)
        {
            SetFaceWeights(portraitBlinks, blink); SetFaceWeights(portraitMouths, mouth.x);
            SetFaceWeights(portraitMouthI, mouth.y); SetFaceWeights(portraitMouthO, mouth.z);
            SetFaceWeights(portraitRelaxed, relaxedWeight); SetFaceWeights(portraitConcerned, concernWeight); SetFaceWeights(portraitJoyful, joyWeight);
        }

        bool BindSourceExpressions(SkinnedMeshRenderer[] skins, List<FaceBinding> narrow, List<FaceBinding> round,
            List<FaceBinding> gentle, List<FaceBinding> concern, List<FaceBinding> joy)
        {
            narrow.Clear(); round.Clear(); gentle.Clear(); concern.Clear(); joy.Clear();
            ExpressionCatalog selectedCatalog;
            var heroProfile = model != null ? model.GetComponent<GospelHeroModelProfile>() : null;
            if (heroProfile != null)
            {
                if (!heroProfile.ExpressionBindings)
                    throw new InvalidOperationException("Missing admitted hero expression map: " + ModelIdentity);
                selectedCatalog = JsonUtility.FromJson<ExpressionCatalog>(heroProfile.ExpressionBindings.text);
                if (selectedCatalog?.actors == null || selectedCatalog.schema != 1)
                    throw new InvalidOperationException("Malformed admitted hero expression map: " + ModelIdentity);
            }
            else
            {
                if (expressionCatalog == null)
                {
                    var json = Resources.Load<TextAsset>(ExpressionResource);
                    if (json == null) return false; // Preserved legacy model/test API; new preparation supplies the map.
                    expressionCatalog = JsonUtility.FromJson<ExpressionCatalog>(json.text);
                    if (expressionCatalog?.actors == null || expressionCatalog.schema != 1)
                        throw new InvalidOperationException("Malformed source-bound expression catalog");
                }
                selectedCatalog = expressionCatalog;
            }
            ActorExpressions actor = null;
            foreach (var candidate in selectedCatalog.actors)
                if (candidate.id == RigIdentity) { if (actor != null) throw new InvalidOperationException("Duplicate expression actor"); actor = candidate; }
            if (actor?.presets == null) throw new InvalidOperationException("Missing expression actor: " + ModelIdentity);
            foreach (var preset in actor.presets)
            {
                if (!Finite(preset.weight) || preset.weight <= 0 || preset.weight > 1)
                    throw new InvalidOperationException("Invalid source expression weight: " + ModelIdentity);
                List<FaceBinding> destination = preset.preset == "ih" ? narrow : preset.preset == "oh" ? round
                    : preset.preset == "relaxed" ? gentle : preset.preset == "sad" ? concern : preset.preset == "happy" ? joy : null;
                if (destination == null) continue;
                int matches = 0;
                foreach (var renderer in skins)
                {
                    if (renderer.name != preset.renderer || renderer.sharedMesh == null) continue;
                    for (int i = 0; i < renderer.sharedMesh.blendShapeCount; i++)
                    {
                        string name = renderer.sharedMesh.GetBlendShapeName(i);
                        if (name != preset.shapeKey && !name.EndsWith("." + preset.shapeKey, StringComparison.Ordinal)) continue;
                        AddBinding(destination, renderer, i, preset.weight); matches++;
                    }
                }
                if (matches != 1) throw new InvalidOperationException("Source expression must resolve once: " + ModelIdentity + "/" + preset.shapeKey);
            }
            foreach (var renderer in skins)
            {
                if (renderer.name != RigIdentity + "__SculptedPortrait") continue;
                void BindPortrait(string pose, List<FaceBinding> destination)
                {
                    int index = renderer.sharedMesh.GetBlendShapeIndex(pose);
                    if (index < 0) throw new InvalidOperationException("Missing sculpted expression " + pose);
                    AddBinding(destination, renderer, index);
                }
                BindPortrait("ih", narrow); BindPortrait("oh", round);
                BindPortrait("relaxed", gentle); BindPortrait("concerned", concern); BindPortrait("happy", joy);
            }
            if (narrow.Count == 0 || round.Count == 0 || gentle.Count == 0 || concern.Count == 0 || joy.Count == 0)
                throw new InvalidOperationException("Incomplete actual expression presets: " + ModelIdentity);
            return true;
        }

        static void SetFaceWeights(List<FaceBinding> bindings, float weight)
        {
            foreach (var binding in bindings)
            {
                if (binding.Renderer == null) continue;
                float desired = binding.Baseline + (100 - binding.Baseline) * weight * .01f * binding.Gain;
                // Read the actual renderer value so another expression owner
                // cannot invalidate a private last-written-value cache.
                if (!Mathf.Approximately(binding.Renderer.GetBlendShapeWeight(binding.Index), desired))
                    binding.Renderer.SetBlendShapeWeight(binding.Index, desired);
            }
        }

        static void FindFaceBindings(SkinnedMeshRenderer[] meshes, List<FaceBinding> blink, List<FaceBinding> mouth)
        {
            blink.Clear(); mouth.Clear();
            foreach (var renderer in meshes)
            {
                var mesh = renderer.sharedMesh; if (mesh == null) continue;
                var partialBlinks = new List<int>(); int wholeBlink = -1, mouthA = -1;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    string name = mesh.GetBlendShapeName(i).ToLowerInvariant();
                    // FBX may prefix the exact source-derived VRM preset alias
                    // with its mesh/channel name. Keep the leaf, not a guessed index.
                    string leaf = name.Substring(name.LastIndexOf('.') + 1);
                    if (name.EndsWith("fcl_eye_close", StringComparison.Ordinal) || leaf == "blink" || leaf == "eyesclosed"
                        || leaf == "blink_eye_close") wholeBlink = i;
                    else if (name.EndsWith("fcl_eye_close_l", StringComparison.Ordinal) || name.EndsWith("fcl_eye_close_r", StringComparison.Ordinal)
                        || leaf == "blink_l" || leaf == "blink_r" || leaf == "blinkleft_eye_close" || leaf == "blinkright_eye_close") partialBlinks.Add(i);
                    if (name.EndsWith("fcl_mth_a", StringComparison.Ordinal) || leaf == "aa" || leaf == "mouthopen"
                        || leaf == "mouth_open" || leaf == "moutha") mouthA = i;
                }
                if (wholeBlink >= 0) AddBinding(blink, renderer, wholeBlink);
                else foreach (int index in partialBlinks) AddBinding(blink, renderer, index);
                if (mouthA >= 0) AddBinding(mouth, renderer, mouthA);
            }
        }

        static void AddBinding(List<FaceBinding> list, SkinnedMeshRenderer renderer, int index, float gain = 1) =>
            list.Add(new FaceBinding { Renderer = renderer, Index = index, Baseline = renderer.GetBlendShapeWeight(index), Gain = gain });

        // A nonempty block on each material draw intentionally keeps these
        // skinned characters on Unity's regular renderer path. Keep scenery's
        // SRP Batcher setting and every shader/material/mesh unchanged.
        // The original per-slot color makes this visually neutral; never seed
        // one renderer-wide color across materials with different base colors.
        static void SeedOriginalCharacterColorBlocks(SkinnedMeshRenderer[] meshes)
        {
            int colorId = Shader.PropertyToID("_Color");
            foreach (var renderer in meshes)
            {
                var row = renderer.sharedMaterials;
                for (int slot = 0; slot < row.Length; slot++)
                {
                    var material = row[slot];
                    if (material == null || !material.HasProperty(colorId))
                        throw new InvalidOperationException("NPR character material must retain its authored _Color: " + renderer.name);
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block, slot);
                    // Unity gives per-material blocks precedence. If this slot
                    // has none, retain its existing renderer-level overrides.
                    if (block.isEmpty) renderer.GetPropertyBlock(block);
                    // Preserve any existing explicit color, including a prior
                    // tint, instead of multiplying or replacing it here.
                    if (!block.HasProperty(colorId))
                        block.SetColor(colorId, material.GetColor(colorId));
                    renderer.SetPropertyBlock(block, slot);
                }
            }
        }

        static void ApplyGarmentTint(SkinnedMeshRenderer[] meshes, Color tint)
        {
            foreach (var renderer in meshes)
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i]; if (material == null) continue;
                    string name = material.name.ToLowerInvariant();
                    if (!name.Contains("cloth") && !name.Contains("robe") && !name.Contains("linen") && !name.Contains("tunic")
                        && !name.Contains("mantle") && !name.Contains("garment") && !name.Contains("period")) continue;
                    var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block, i);
                    foreach (string property in new[] { "_BaseColor", "_Color", "_LitColor" })
                        if (material.HasProperty(property)) block.SetColor(property, material.GetColor(property) * tint);
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        /// <summary>Actual current model, materials and neutral pose; no painted portrait substitute.</summary>
        public Texture GetPortraitTexture(int resolution = 512)
        {
            if (!IsReady) return null;
            resolution = Mathf.Clamp(resolution, 128, 1024);
            if (portraitTexture == null)
            {
                var descriptor = new RenderTextureDescriptor(resolution, resolution, RenderTextureFormat.ARGB32, 24)
                    { msaaSamples = 4, sRGB = true };
                descriptor.msaaSamples = Mathf.Max(1, SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
                portraitTexture = new RenderTexture(descriptor) { name = "Actual NPR portrait · " + ModelIdentity };
                if (!portraitTexture.Create()) Fail("Could not allocate the actual NPR portrait texture: " + ModelIdentity);
                portraitStage = new GameObject("NPR portrait stage · isolated from the world").transform;
                int slot = portraitStageSequence++ % 4096;
                portraitStage.position = new Vector3(2048 + slot % 32 * 24, -2048 + slot / 32 * 24, 2048);
                var cameraObject = new GameObject("NPR head and shoulders camera", typeof(Camera));
                cameraObject.transform.SetParent(portraitStage, false);
                portraitCamera = cameraObject.GetComponent<Camera>();
                portraitCamera.enabled = false; // Render only after the clone and current expression are ready.
                portraitCamera.cullingMask = 1 << PortraitLayer;
                portraitCamera.clearFlags = CameraClearFlags.SolidColor;
                portraitCamera.backgroundColor = new Color(.79f, .86f, .86f, 1);
                portraitCamera.orthographic = false; portraitCamera.fieldOfView = 28;
                portraitCamera.nearClipPlane = .025f; portraitCamera.farClipPlane = 8;
                portraitCamera.allowHDR = false; portraitCamera.allowMSAA = true; portraitCamera.depth = -20;
                portraitCamera.targetTexture = portraitTexture;
                var data = portraitCamera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None;
                RebuildPortraitModel();
            }
            SetPortraitVisible(true);
            return portraitTexture;
        }

        void RebuildPortraitModel()
        {
            if (portraitStage == null || portraitCamera == null || prefab == null) return;
            if (portraitModel != null) { portraitModel.SetActive(false); Destroy(portraitModel); }
            portraitModel = Instantiate(prefab, portraitStage, false);
            portraitModel.name = "Same actual NPR model · neutral portrait";
            portraitModel.transform.localScale *= StandingHeight / HeightFor(RigIdentity);
            foreach (var node in portraitModel.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = PortraitLayer;
            foreach (var collider in portraitModel.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var camera in portraitModel.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (var audio in portraitModel.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
            // Keep imported gameplay/camera behaviors disabled. This sealed
            // renderer-only binder publishes the clone's animated head axes
            // to its own material slots; it owns no pose, expression or motion.
            foreach (var behavior in portraitModel.GetComponentsInChildren<MonoBehaviour>(true))
                behavior.enabled = behavior is GospelHeroHeadFrame;
            var portraitRenderers = portraitModel.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var renderer in portraitRenderers)
            {
                renderer.updateWhenOffscreen = true; renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            SeedOriginalCharacterColorBlocks(portraitRenderers);
            ApplyGarmentTint(portraitRenderers, garmentTint);
            if (ModelIdentity == "Elizabeth")
                portraitModel.AddComponent<GospelElizabethAppearance>().Dress(portraitRenderers);
            FindFaceBindings(portraitRenderers, portraitBlinks, portraitMouths);
            BindSourceExpressions(portraitRenderers, portraitMouthI, portraitMouthO, portraitRelaxed, portraitConcerned, portraitJoyful);
            portraitAnimator = portraitModel.GetComponentInChildren<Animator>(true);
            if (portraitAnimator != null)
            {
                portraitAnimator.applyRootMotion = false; portraitAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                portraitAnimator.Rebind();
                portraitAnimator.SetFloat(MoveSpeedId, 0); portraitAnimator.SetBool(GroundedId, true); portraitAnimator.SetFloat(VerticalSpeedId, 0);
                portraitAnimator.Update(0);
            }
            var portraitHead = portraitAnimator != null ? portraitAnimator.GetBoneTransform(HumanBodyBones.Head) : null;
            // Frame the actual face and shoulders rather than a small face
            // above most of the torso. The shallow three-quarter view keeps
            // the original eyes/nose/cheek geometry readable at UI scale.
            // Keep the hair margin above the real skull while moving the
            // camera in: a portrait should spend pixels on the face rather
            // than the lower chest. Scale both horizontal/depth offsets to
            // retain the same gentle view angle for every authored stature.
            var target = portraitHead != null ? portraitHead.position + Vector3.up * (StandingHeight * .025f)
                : portraitStage.position + Vector3.up * (StandingHeight * .89f);
            portraitCamera.transform.position = target + new Vector3(StandingHeight * .08f, StandingHeight * .015f, StandingHeight * .56f);
            portraitCamera.transform.LookAt(target, Vector3.up);
            // Construct and frame the real rig while active, then apply the
            // requested visibility. A replacement clone must synchronize even
            // when the preceding clone had already been visible.
            portraitCamera.enabled = false;
            SetPortraitVisible(portraitVisible);
        }

        public void SetPortraitVisible(bool visible)
        {
            bool wasVisible = HasVisiblePortrait;
            portraitVisible = visible;
            bool show = visible && isActiveAndEnabled;
            // Hide the camera first. On activation restore only this isolated
            // clone, then synchronize its face before enabling its camera.
            if (!show && portraitCamera != null) portraitCamera.enabled = false;
            if (portraitAnimator != null) portraitAnimator.enabled = show;
            if (portraitModel != null && portraitModel.activeSelf != show) portraitModel.SetActive(show);
            if (show && !wasVisible && portraitModel != null && portraitModel.activeInHierarchy) SynchronizePortraitFace();
            if (portraitCamera != null) portraitCamera.enabled = show;
        }

        public void ReleasePortrait()
        {
            if (portraitCamera != null) { portraitCamera.enabled = false; portraitCamera.targetTexture = null; }
            if (portraitStage != null) { portraitStage.gameObject.SetActive(false); Destroy(portraitStage.gameObject); }
            if (portraitTexture != null) { portraitTexture.Release(); Destroy(portraitTexture); }
            portraitCamera = null; portraitAnimator = null; portraitStage = null; portraitModel = null; portraitTexture = null;
            portraitBlinks.Clear(); portraitMouths.Clear();
            portraitMouthI.Clear(); portraitMouthO.Clear(); portraitRelaxed.Clear(); portraitConcerned.Clear(); portraitJoyful.Clear();
        }

        void OnDisable()
        {
            eyeline = ConversationTarget = null;
            speaking = false; speechBlend = relaxedWeight = concernWeight = joyWeight = 0;
            voiceSource = null; voiceClip = null; speechTrack = null;
            expressionCue = ExpressionCue.Neutral; activeStoryExpressionKey = null;
            foreach (var bindings in new[] { blinks, mouths, mouthI, mouthO, relaxed, concerned, joyful }) SetFaceWeights(bindings, 0);
            if (portraitCamera != null) portraitCamera.enabled = false;
            if (portraitAnimator != null) portraitAnimator.enabled = false;
            if (portraitModel != null) portraitModel.SetActive(false);
            // Keep portraitVisible as the request to restore on OnEnable.
        }
        void OnEnable() => SetPortraitVisible(portraitVisible);
        void OnDestroy() => ReleasePortrait();

        void OnGUI()
        {
            if (string.IsNullOrEmpty(LoadError)) return;
            if (errorStyle == null) errorStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = Color.white } };
            var rect = new Rect(16, 16, Mathf.Max(200, Mathf.Min(680, Screen.width - 32)), 84);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 12, rect.y + 10, rect.width - 24, rect.height - 20),
                "인물 모델을 불러오지 못했습니다. 새로고침한 뒤 다시 시작해 주세요.", errorStyle);
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
