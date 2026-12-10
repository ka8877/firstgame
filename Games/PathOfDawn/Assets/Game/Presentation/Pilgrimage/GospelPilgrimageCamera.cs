using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace PathOfDawn.Presentation
{
    /// <summary>
    /// A perspective exploration camera for the real three-dimensional field.
    /// It observes the physical traveler; orbit, collision and framing never move that traveler.
    /// </summary>
    public sealed class GospelPilgrimageCamera : MonoBehaviour
    {
        public const float MinimumZoom = 2.6f, MaximumZoom = 8.6f;
        public const float DefaultZoom = 3.8f, DefaultYaw = 47f, DefaultPitch = 18f;
        const float MinimumPitch = -4f, MaximumPitch = 62f;
        const float CollisionRadius = .22f, CollisionPadding = .08f;
        const float MaximumAvoidancePitch = 80f, ClearanceReleaseSeconds = .28f;
        static readonly float[] AvoidanceYawOffsets = { 30, -30, 60, -60, 90, -90 };
        static readonly float[] SideViewPitches = { 35, 50, 65 };
        static readonly float[] ConversationYawOffsets = { 0, 15, -15, 30, -30, 45, -45 };
        static readonly float[] ConversationPitches = { 5, 12, 20, 32 };
        const int CameraCollisionMask = ~(1 << 2 | 1 << 5);

        public Camera View { get; private set; }
        public float Zoom => zoom;
        public float Zoom01 => Mathf.InverseLerp(MinimumZoom, MaximumZoom, zoom);
        public float Yaw => yaw;
        public float Pitch => pitch;
        public float ResolvedDistance => cameraDistance;
        public float EffectiveYaw => effectiveYaw;
        public float EffectivePitch => effectivePitch;
        public bool IsAvoidingObstruction { get; private set; }
        public float DesiredPathDistance { get; private set; }
        public float FinalPathDistance { get; private set; }
        public float ComfortableDistance { get; private set; }
        public int FinalObstructionCount { get; private set; }
        public int AvoidanceProbeCount { get; private set; }
        public bool HasReadableView { get; private set; }
        public bool IsObstructed { get; private set; }
        public int ObstructionCount { get; private set; }
        public Transform Target { get; private set; }
        public Transform ConversationTarget { get; private set; }
        public bool HasReadableConversationView { get; private set; }
        public bool IsSpeakerCloseup => conversationReady && speakingCloseup;
        public float ConversationScreenSeparation { get; private set; }
        public int ConversationObstructionCount { get; private set; }
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                inputEnabled = value;
                if (!value) ReleasePointer();
            }
        }

        readonly RaycastHit[] collisionHits = new RaycastHit[64];
        readonly Collider[] initialOverlaps = new Collider[64], endpointOverlaps = new Collider[64];
        readonly Vector3[] bodyPoints = new Vector3[5];
        readonly Vector3[] conversationPoints = new Vector3[5];
        int initialOverlapCount, initialObstacleCount;
        Transform targetHead, targetHips, targetLeftFoot, targetRightFoot;
        Transform conversationHead, conversationHips, conversationLeftFoot, conversationRightFoot;
        GospelPilgrimageActor conversationActor, targetActor;
        bool frameSpeakingFace;
        float speakerFrontYaw;
        GospelPilgrimageActor[] conversationPeople;
        bool conversationReady, conversationPoseHeld, travelerSpeaking, speakingCloseup;
        float conversationHeight = 1.6f, conversationYaw, conversationPitch = 18f;
        float? explorationFov;
        int conversationSide;
        readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        GospelPilgrimageMotor motor;
        SkinnedMeshRenderer[] targetRenderers;
        bool inputEnabled = true, mouseOrbit, uiOwnsTouchOrbit;
        int orbitTouchId = -1;
        Vector2 previousTouchPosition, pendingUiLook;
        Vector3 focus, focusVelocity, lookAhead, lastTargetPosition;
        float zoom = DefaultZoom, yaw = DefaultYaw, pitch = DefaultPitch;
        float currentYaw = DefaultYaw, currentPitch = DefaultPitch, yawVelocity, pitchVelocity;
        float cameraDistance, distanceVelocity, groundedHeight, actorHeight = 1.5f, nextHeightSample;
        float effectiveYaw = DefaultYaw, effectivePitch = DefaultPitch, renderYawVelocity, renderPitchVelocity;
        float clearSeconds, avoidanceYawOffset, avoidancePitch = DefaultPitch;

        struct CameraPose
        {
            public float Yaw, Pitch, Distance;
            public int Obstacles;
            public bool Valid;
            public Quaternion Rotation => Quaternion.Euler(Pitch, Yaw, 0);
            public Vector3 Direction => Rotation * Vector3.back;
        }

        public void Initialize(Camera camera, Transform target)
        {
            View = camera;
            SetObservedTarget(target);
            if (View == null) return;
            View.orthographic = false;
            View.fieldOfView = 47f;
            View.nearClipPlane = .10f;
            View.farClipPlane = 180f;
            View.allowHDR = true;
            View.allowMSAA = true;
            View.allowDynamicResolution = false;
            View.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            View.backgroundColor = new Color(.63f, .79f, .86f);
            var data = View.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.stopNaN = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            Snap();
        }

        public void SetTarget(Transform target)
        {
            SetObservedTarget(target);
            ConversationTarget = null;
            conversationSide = 0;
            Snap();
        }

        void SetObservedTarget(Transform target)
        {
            Target = target;
            motor = Target != null ? Target.GetComponent<GospelPilgrimageMotor>() : null;
            targetRenderers = null;
            targetActor = null;
            nextHeightSample = 0;
            targetHead = targetHips = targetLeftFoot = targetRightFoot = null;
            ResetAvoidance();
        }

        public void SetZoom01(float value) => SetZoom(Mathf.Lerp(MinimumZoom, MaximumZoom, Mathf.Clamp01(value)));
        public void SetZoom(float value)
        {
            if (Finite(value)) zoom = Mathf.Clamp(value, MinimumZoom, MaximumZoom);
        }
        public void ZoomBy(float delta) { if (Finite(delta)) SetZoom(zoom + delta); }

        /// <summary>The UI owns its right-side touch pad; the camera owns pixel-to-angle sensitivity.</summary>
        public void SetUiTouchCapture(bool enabled)
        {
            if (uiOwnsTouchOrbit == enabled) return;
            uiOwnsTouchOrbit = enabled;
            orbitTouchId = -1;
        }

        public void AddLookDelta(Vector2 pixelDelta)
        {
            if (!InputEnabled || !Finite(pixelDelta.x) || !Finite(pixelDelta.y)) return;
            pendingUiLook += pixelDelta;
        }

        /// <summary>Camera-only orbit; arguments are degrees, independent of frame rate.</summary>
        public void OrbitBy(Vector2 degrees)
        {
            if (!Finite(degrees.x) || !Finite(degrees.y)) return;
            yaw = Mathf.Repeat(yaw + degrees.x, 360f);
            pitch = Mathf.Clamp(pitch + degrees.y, MinimumPitch, MaximumPitch);
        }

        public void SetOrbit(float yawDegrees, float pitchDegrees)
        {
            if (!Finite(yawDegrees) || !Finite(pitchDegrees)) return;
            yaw = Mathf.Repeat(yawDegrees, 360f);
            pitch = Mathf.Clamp(pitchDegrees, MinimumPitch, MaximumPitch);
        }

        public void ResetOrbit()
        {
            yaw = DefaultYaw;
            pitch = DefaultPitch;
            SetZoom(DefaultZoom);
            ResetAvoidance();
        }

        /// <summary>Optional dialogue framing. Clearing the partner restores the exploration composition.</summary>
        public void SetConversationTarget(Transform partner, bool travelerIsSpeaker = false, bool namedSpeaker = false)
        {
            if (ConversationTarget == partner && travelerSpeaking == travelerIsSpeaker && speakingCloseup == namedSpeaker) return;
            if (ConversationTarget != partner) conversationSide = 0;
            speakingCloseup = namedSpeaker;
            travelerSpeaking = travelerIsSpeaker;
            ConversationTarget = partner;
            conversationActor = null;
            conversationPeople = null;
            conversationHead = conversationHips = conversationLeftFoot = conversationRightFoot = null;
            conversationReady = conversationPoseHeld = false;
            HasReadableConversationView = false;
            ConversationScreenSeparation = 0; ConversationObstructionCount = 0;
            // The authored exploration orbit/zoom remain untouched. A dialogue
            // chooses a reversible composition, not a new physical facing.
            renderYawVelocity = renderPitchVelocity = 0;
        }

        public bool IsConversationActor(GospelPilgrimageActor actor) => ConversationTarget != null && actor != null
            && (actor.transform == ConversationTarget || actor.transform.IsChildOf(ConversationTarget));

        public void Snap()
        {
            if (View == null || Target == null) return;
            SampleActorHeight(true);
            RefreshConversation();
            RefreshConversationLens();
            groundedHeight = Target.position.y;
            lookAhead = Vector3.zero;
            currentYaw = yaw;
            currentPitch = pitch;
            ResetAvoidance();
            focus = ResolveFocus(DesiredFocus());
            var pose = ResolveCameraPose(focus, DesiredDistance(), 0, true);
            cameraDistance = pose.Distance;
            View.transform.SetPositionAndRotation(focus + pose.Direction * cameraDistance, pose.Rotation);
            ObserveConversationView();
            focusVelocity = Vector3.zero;
            distanceVelocity = yawVelocity = pitchVelocity = 0;
            lastTargetPosition = Target.position;
        }

        void Update()
        {
            if (!InputEnabled || View == null || Target == null)
            {
                ReleasePointer();
                return;
            }

            Vector2 uiLook = pendingUiLook;
            pendingUiLook = Vector2.zero;
            if (uiLook.sqrMagnitude > .0001f) ApplyTouchDelta(uiLook);
            bool touchPressed = uiOwnsTouchOrbit ? AnyTouchPressed() : HandleTouchOrbit();
            var mouse = Mouse.current;
            if (!touchPressed && mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                bool pressed = mouse.rightButton.isPressed || mouse.leftButton.isPressed;
                if (mouse.rightButton.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
                    mouseOrbit = !OverUi(position);
                if (!pressed) mouseOrbit = false;
                if (mouseOrbit && pressed)
                {
                    Vector2 movement = mouse.delta.ReadValue();
                    float scale = 140f / Mathf.Max(360f, Screen.height);
                    OrbitBy(new Vector2(movement.x * scale, -movement.y * scale));
                }
                if (!OverUi(position))
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > .001f) ZoomBy(-Mathf.Sign(scroll) * .45f);
                }
            }
            else mouseOrbit = false;

            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.rightStick.ReadValue();
                if (stick.sqrMagnitude > .025f)
                    OrbitBy(new Vector2(stick.x * 115f, -stick.y * 80f) * Time.unscaledDeltaTime);
            }
        }

        bool HandleTouchOrbit()
        {
            var screen = Touchscreen.current;
            if (screen == null) { orbitTouchId = -1; return false; }
            bool anyPressed = false, tracked = false;
            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed) continue;
                anyPressed = true;
                int id = touch.touchId.ReadValue();
                Vector2 position = touch.position.ReadValue();
                if (orbitTouchId < 0 && touch.press.wasPressedThisFrame
                    && position.x > Screen.width * .45f && position.y > Screen.height * .14f
                    && position.y < Screen.height * .90f && !OverUi(position))
                {
                    orbitTouchId = id;
                    previousTouchPosition = position;
                }
                if (id != orbitTouchId) continue;
                tracked = true;
                Vector2 movement = position - previousTouchPosition;
                previousTouchPosition = position;
                ApplyTouchDelta(movement);
            }
            if (!tracked) orbitTouchId = -1;
            return anyPressed;
        }

        void ApplyTouchDelta(Vector2 movement)
        {
            float scale = 145f / Mathf.Max(360f, Screen.height);
            OrbitBy(new Vector2(movement.x * scale, -movement.y * scale * .78f));
        }

        static bool AnyTouchPressed()
        {
            if (Touchscreen.current == null) return false;
            foreach (var touch in Touchscreen.current.touches)
                if (touch.press.isPressed) return true;
            return false;
        }

        bool OverUi(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            pointerHits.Clear();
            var pointer = new PointerEventData(EventSystem.current) { position = position };
            EventSystem.current.RaycastAll(pointer, pointerHits);
            return pointerHits.Count != 0;
        }

        void LateUpdate()
        {
            if (View == null || Target == null) return;
            float dt = Mathf.Min(Time.deltaTime, Time.maximumDeltaTime);
            if (dt <= 0) return;
            if ((Target.position - lastTargetPosition).sqrMagnitude > 100f)
            {
                Snap();
                return;
            }
            lastTargetPosition = Target.position;
            SampleActorHeight(false);
            RefreshConversation();
            RefreshConversationLens();
            if (motor == null || motor.IsGrounded)
                groundedHeight = Mathf.Lerp(groundedHeight, Target.position.y, 1f - Mathf.Exp(-dt * 14f));
            Vector3 travel = motor != null && InputEnabled ? motor.Velocity : Vector3.zero;
            travel.y = 0;
            lookAhead = Vector3.Lerp(lookAhead, Vector3.ClampMagnitude(travel * .09f, .48f), 1f - Mathf.Exp(-dt * 6f));
            currentYaw = Mathf.SmoothDampAngle(currentYaw, yaw, ref yawVelocity, .055f, Mathf.Infinity, dt);
            currentPitch = Mathf.SmoothDampAngle(currentPitch, pitch, ref pitchVelocity, .075f, Mathf.Infinity, dt);
            focus = ResolveFocus(Vector3.SmoothDamp(focus, DesiredFocus(), ref focusVelocity, .095f, Mathf.Infinity, dt));
            var pose = ResolveCameraPose(focus, DesiredDistance(), dt, false);
            if (pose.Distance < cameraDistance)
            {
                cameraDistance = pose.Distance; distanceVelocity = 0;
            }
            else
            {
                // A safe escape must not spend recovery frames inside the body.
                if (pose.Distance >= ComfortableDistance && cameraDistance < ComfortableDistance)
                { cameraDistance = ComfortableDistance; distanceVelocity = 0; }
                cameraDistance = Mathf.SmoothDamp(cameraDistance, pose.Distance, ref distanceVelocity, .22f, Mathf.Infinity, dt);
            }
            // Even distance recovery is checked at its actual endpoint. Initial
            // focus overlap can make an earlier, shorter point less safe.
            Vector3 endpoint = focus + pose.Direction * cameraDistance;
            if (Mathf.Abs(cameraDistance - pose.Distance) > .001f &&
                (!PositionClear(endpoint, out _) || !BodySightlinesClear(endpoint, out _)
                || (IsAvoidingObstruction || conversationReady) && !Readable(endpoint, pose.Rotation)))
            { cameraDistance = pose.Distance; distanceVelocity = 0; }
            HasReadableView = pose.Valid && Readable(focus + pose.Direction * cameraDistance, pose.Rotation);
            View.transform.SetPositionAndRotation(focus + pose.Direction * cameraDistance, pose.Rotation);
            ObserveConversationView();
        }

        void RefreshConversationLens()
        {
            if (IsSpeakerCloseup && !explorationFov.HasValue)
            {
                explorationFov = View.fieldOfView;
                View.fieldOfView = Mathf.Min(View.fieldOfView, 39f);
            }
            else if (!IsSpeakerCloseup && explorationFov.HasValue)
            {
                View.fieldOfView = explorationFov.Value;
                explorationFov = null;
            }
        }

        float DesiredDistance()
        {
            if (!conversationReady) return zoom * (actorHeight / 1.5f);
            if (speakingCloseup)
            {
                float stature = travelerSpeaking ? actorHeight : conversationHeight;
                float portrait = stature * Mathf.Max(.73f, .71f / Mathf.Max(View.aspect, .4f));
                // At arm's length the listener would be right against a normal portrait lens.
                // Back up just enough to keep both at comparable scale and separate their faces.
                float gap = Vector3.ProjectOnPlane(Target.position - ConversationTarget.position, Vector3.up).magnitude;
                return Mathf.Lerp(Mathf.Max(portrait, stature * 1.15f), portrait, Mathf.InverseLerp(.58f, 1.15f, gap));
            }
            float span = Vector3.Distance(Target.position, ConversationTarget.position);
            // Compose for the physical gap and the display, independently of field zoom.
            float halfWidth = Mathf.Tan(View.fieldOfView * Mathf.Deg2Rad * .5f) * View.aspect;
            return Mathf.Max(1.45f + span * .18f, (.46f + span * .52f) / Mathf.Max(.18f, halfWidth));
        }
        Vector3 PhysicalFocus()
        {
            Vector3 value = Target.position;
            // A small jump remains legible without making the landscape rise and fall with every step.
            value.y = groundedHeight + actorHeight * .74f
                + Mathf.Clamp(Target.position.y - groundedHeight, 0, 2f) * .20f;
            return value;
        }
        Vector3 DesiredFocus()
        {
            if (conversationReady)
            {
                Vector3 listener = travelerSpeaking ? ConversationTarget.position : Target.position;
                Vector3 speaker = travelerSpeaking ? Target.position : ConversationTarget.position;
                float speakerHeight = travelerSpeaking ? actorHeight : conversationHeight;
                float listenerHeight = travelerSpeaking ? conversationHeight : actorHeight;
                if (speakingCloseup)
                {
                    // Keep a little looking room towards the listener and the eyes above the text panel.
                    Vector3 towardListener = Vector3.ProjectOnPlane(listener - speaker, Vector3.up).normalized;
                    var head = travelerSpeaking ? targetHead : conversationHead;
                    float chin = head != null ? head.position.y : speaker.y + speakerHeight * .88f;
                    speaker.y = chin - speakerHeight * .088f;
                    return speaker + towardListener * .105f;
                }
                Vector3 conversationFocus = Vector3.Lerp(listener, speaker, .61f);
                conversationFocus.y = Mathf.Lerp(listener.y + listenerHeight * .82f,
                    speaker.y + speakerHeight * .82f, .61f) - .18f;
                return conversationFocus;
            }
            Vector3 value = PhysicalFocus();
            value += lookAhead + Quaternion.Euler(0, currentYaw, 0) * (Vector3.right * .22f);
            return value;
        }

        void RefreshConversation()
        {
            bool wasReady = conversationReady;
            conversationReady = ConversationTarget != null && ConversationTarget != Target
                && ConversationTarget.gameObject.activeInHierarchy;
            if (!conversationReady) { conversationPoseHeld = false; return; }
            if (conversationActor == null || !conversationActor.transform.IsChildOf(ConversationTarget))
            {
                conversationActor = ConversationTarget.GetComponentInChildren<GospelPilgrimageActor>();
                var animator = conversationActor != null ? conversationActor.Animator : null;
                conversationHead = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
                conversationHips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
                conversationLeftFoot = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
                conversationRightFoot = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightFoot) : null;
                var people = conversationActor != null ? conversationActor.GetComponentInParent<GospelPilgrimagePeople>() : null;
                conversationPeople = people != null ? people.GetComponentsInChildren<GospelPilgrimageActor>() : null;
            }
            conversationReady = conversationActor != null && conversationActor.HasSkinnedModel
                && conversationActor.isActiveAndEnabled;
            if (!conversationReady) { conversationPoseHeld = false; return; }
            conversationHeight = Mathf.Clamp(conversationActor.VisualHeight, 1.2f, 2.2f);
            if (!wasReady)
            {
                // Enter on the pair's real framing point instead of spending
                // the first dialogue frames aiming below one of its figures.
                focus = ResolveFocus(DesiredFocus()); focusVelocity = Vector3.zero;
            }
        }

        Vector3 ResolveFocus(Vector3 desired)
        {
            // The composition's shoulder offset and follow lag must not put the
            // cast origin through a nearby wall while the capsule turns a corner.
            Vector3 origin = PhysicalFocus();
            Vector3 offset = desired - origin;
            float length = offset.magnitude;
            if (length < .001f) return desired;
            float safeLength = length;
            int count = Physics.SphereCastNonAlloc(origin, CollisionRadius, offset / length, collisionHits,
                length, CameraCollisionMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (!CameraObstacle(collisionHits[i].collider)) continue;
                safeLength = Mathf.Min(safeLength, Mathf.Max(0, collisionHits[i].distance - .03f));
            }
            return origin + offset * (safeLength / length);
        }

        void SampleActorHeight(bool force)
        {
            if (!force && Time.unscaledTime < nextHeightSample) return;
            nextHeightSample = Time.unscaledTime + .6f;
            targetRenderers = Target.GetComponentsInChildren<SkinnedMeshRenderer>(false);
            bool found = false;
            Bounds bounds = default;
            foreach (var renderer in targetRenderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            // Authored stature stays stable while the idle head/cloth bounds
            // animate. Generic targets without a ready actor retain measured bounds.
            var actor = Target.GetComponentInChildren<GospelPilgrimageActor>(true);
            targetActor = actor;
            float stature = actor != null && actor.HasSkinnedModel ? actor.VisualHeight : 0;
            actorHeight = Finite(stature) && stature > 0 ? Mathf.Clamp(stature, 1.2f, 2.2f)
                : found ? Mathf.Clamp(bounds.size.y, 1.2f, 2.2f) : 1.5f;
            var animator = actor != null ? actor.Animator : null;
            targetHead = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            targetHips = animator != null ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            targetLeftFoot = animator != null ? animator.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
            targetRightFoot = animator != null ? animator.GetBoneTransform(HumanBodyBones.RightFoot) : null;
        }

        CameraPose ResolveCameraPose(Vector3 origin, float requested, float dt, bool snap)
        {
            AvoidanceProbeCount = 0;
            ComfortableDistance = Mathf.Min(requested, Mathf.Clamp(actorHeight * 1.65f, 2.35f, 2.8f));
            PrepareBodyPoints();
            if (conversationReady) return ResolveConversationPose(origin, requested, dt, snap);
            initialOverlapCount = Physics.OverlapSphereNonAlloc(origin, CollisionRadius, initialOverlaps,
                CameraCollisionMask, QueryTriggerInteraction.Collide);
            initialObstacleCount = 0;
            for (int i = 0; i < initialOverlapCount; i++) if (CameraObstacle(initialOverlaps[i])) initialObstacleCount++;

            CameraPose desired = Probe(origin, currentYaw, currentPitch, requested);
            // An origin already inside the expanded clearance volume is a real
            // requested-path obstruction, even if a candidate can escape it.
            DesiredPathDistance = initialObstacleCount != 0 ? 0 : desired.Distance;
            ObstructionCount = desired.Obstacles + initialObstacleCount;
            bool desiredClear = desired.Valid && desired.Distance >= Mathf.Min(requested, ComfortableDistance + .18f);
            clearSeconds = desiredClear ? clearSeconds + dt : 0;
            bool keepAvoidance = IsAvoidingObstruction && (!desiredClear || clearSeconds < ClearanceReleaseSeconds);
            CameraPose selected = desired;
            if (!desired.Valid || desired.Distance < ComfortableDistance || keepAvoidance)
                selected = FindEscape(origin, requested, desired, keepAvoidance);
            else { avoidanceYawOffset = 0; avoidancePitch = currentPitch; }

            float targetYaw = selected.Yaw, targetPitch = selected.Pitch;
            float smoothTime = desiredClear ? .30f : .08f;
            float nextYaw = snap ? targetYaw : Mathf.SmoothDampAngle(effectiveYaw, targetYaw, ref renderYawVelocity, smoothTime, Mathf.Infinity, dt);
            float nextPitch = snap ? targetPitch : Mathf.SmoothDamp(effectivePitch, targetPitch, ref renderPitchVelocity, smoothTime, Mathf.Infinity, dt);
            if (!IsAvoidingObstruction && Mathf.Abs(Mathf.DeltaAngle(targetYaw, currentYaw)) < .01f && Mathf.Abs(targetPitch - currentPitch) < .01f)
            { nextYaw = currentYaw; nextPitch = currentPitch; }
            CameraPose actual = Mathf.Abs(Mathf.DeltaAngle(nextYaw, desired.Yaw)) < .001f
                && Mathf.Abs(nextPitch - desired.Pitch) < .001f && Mathf.Abs(selected.Distance - desired.Distance) < .001f
                ? desired : Probe(origin, nextYaw, nextPitch, selected.Distance);
            // Do not interpolate through an occluder or an unreadable close-up.
            // Safety can move the camera immediately; it never moves its owner.
            if (selected.Valid && (!actual.Valid || actual.Distance < ComfortableDistance
                || !Readable(origin + actual.Direction * actual.Distance, actual.Rotation)))
            { actual = selected; renderYawVelocity = renderPitchVelocity = 0; }
            effectiveYaw = Mathf.Repeat(actual.Yaw, 360); effectivePitch = actual.Pitch;
            IsAvoidingObstruction = Mathf.Abs(Mathf.DeltaAngle(effectiveYaw, currentYaw)) > .1f
                || Mathf.Abs(effectivePitch - currentPitch) > .1f;
            FinalPathDistance = actual.Distance; FinalObstructionCount = actual.Obstacles;
            IsObstructed = !actual.Valid || DesiredPathDistance < requested - .01f || actual.Distance < requested - .01f || IsAvoidingObstruction;
            HasReadableView = actual.Valid && Readable(origin + actual.Direction * actual.Distance, actual.Rotation);
            return actual;
        }

        CameraPose ResolveConversationPose(Vector3 origin, float requested, float dt, bool snap)
        {
            initialOverlapCount = Physics.OverlapSphereNonAlloc(origin, CollisionRadius, initialOverlaps,
                CameraCollisionMask, QueryTriggerInteraction.Collide);
            initialObstacleCount = 0;
            for (int i = 0; i < initialOverlapCount; i++) if (CameraObstacle(initialOverlaps[i])) initialObstacleCount++;

            Vector3 across = ConversationTarget.position - Target.position; across.y = 0;
            float side = across.sqrMagnitude > .001f ? Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg : currentYaw;
            // Keep the same side of the line between characters on a reverse shot.
            float angleToSpeaker = speakingCloseup ? 29 : 68;
            float offsetFromLine = travelerSpeaking ? 180 - angleToSpeaker : angleToSpeaker;
            float first = Mathf.Repeat(side + offsetFromLine, 360), second = Mathf.Repeat(side - offsetFromLine, 360);
            if (conversationSide < 0 || (conversationSide == 0 &&
                Mathf.Abs(Mathf.DeltaAngle(first, currentYaw)) > Mathf.Abs(Mathf.DeltaAngle(second, currentYaw))))
            { float swap = first; first = second; second = swap; }

            // The speaker can retain a different physical heading after a save or approach
            // the other person obliquely. Frame the eyes on the actual animated head.
            var speaker = travelerSpeaking ? targetActor : conversationActor;
            var face = speaker != null ? speaker.CharacterView : null;
            frameSpeakingFace = speakingCloseup && face != null && face.Head != null;
            if (frameSpeakingFace)
            {
                Vector3 forward = face.FaceForward;
                speakerFrontYaw = Mathf.Atan2(-forward.x, -forward.z) * Mathf.Rad2Deg;
                float sideOfFace = Mathf.DeltaAngle(speakerFrontYaw, first) < 0 ? -1f : 1f;
                first = Mathf.Repeat(speakerFrontYaw + sideOfFace * 26f, 360);
                second = Mathf.Repeat(speakerFrontYaw - sideOfFace * 26f, 360);
            }

            var desired = Probe(origin, conversationPoseHeld ? conversationYaw : first,
                conversationPoseHeld ? conversationPitch : 5, requested);
            DesiredPathDistance = initialObstacleCount == 0 ? desired.Distance : 0;
            ObstructionCount = desired.Obstacles + initialObstacleCount;
            CameraPose selected = desired;
            bool readable = ConversationComfortable(origin, desired);
            if (!readable)
            {
                // Each side is evaluated against both real humanoids. Never
                // resolve a speaker/player overlap by suppressing either draw.
                foreach (float elevation in ConversationPitches)
                {
                    foreach (float offset in ConversationYawOffsets)
                    {
                        for (int bearing = 0; bearing < 2; bearing++)
                        {
                            var candidate = Probe(origin, (bearing == 0 ? first : second) + offset, elevation, requested);
                            if (ConversationComfortable(origin, candidate))
                            { selected = candidate; readable = true; break; }
                            if (candidate.Valid && (!selected.Valid || candidate.Distance > selected.Distance)) selected = candidate;
                        }
                        if (readable) break;
                    }
                    if (readable) break;
                }
            }
            if (readable)
            {
                conversationYaw = selected.Yaw; conversationPitch = selected.Pitch;
                float bearing = Mathf.DeltaAngle(side, selected.Yaw);
                if (Mathf.Abs(bearing) > 1f && Mathf.Abs(bearing) < 179f)
                    conversationSide = bearing > 0 ? 1 : -1;
                conversationPoseHeld = true;
            }
            float nextYaw = snap ? selected.Yaw : Mathf.SmoothDampAngle(effectiveYaw, selected.Yaw,
                ref renderYawVelocity, .16f, Mathf.Infinity, dt);
            float nextPitch = snap ? selected.Pitch : Mathf.SmoothDamp(effectivePitch, selected.Pitch,
                ref renderPitchVelocity, .16f, Mathf.Infinity, dt);
            var actual = Probe(origin, nextYaw, nextPitch, selected.Distance);
            // A transition may not pass through an unseen partner or geometry.
            if (readable && !ConversationComfortable(origin, actual))
            { actual = selected; renderYawVelocity = renderPitchVelocity = 0; }
            effectiveYaw = Mathf.Repeat(actual.Yaw, 360); effectivePitch = actual.Pitch;
            IsAvoidingObstruction = !desired.Valid || desired.Distance < requested - .01f;
            FinalPathDistance = actual.Distance; FinalObstructionCount = actual.Obstacles;
            ConversationObstructionCount = actual.Obstacles;
            IsObstructed = !actual.Valid || actual.Distance < requested - .01f;
            HasReadableView = actual.Valid && Readable(origin + actual.Direction * actual.Distance, actual.Rotation);
            return actual;
        }

        bool ConversationComfortable(Vector3 origin, CameraPose pose) => pose.Valid
            && (!frameSpeakingFace || Mathf.Abs(Mathf.DeltaAngle(pose.Yaw, speakerFrontYaw)) <= 44f)
            && pose.Distance >= ComfortableDistance
            && Readable(origin + pose.Direction * pose.Distance, pose.Rotation);

        CameraPose FindEscape(Vector3 origin, float requested, CameraPose desired, bool retain)
        {
            float range = Mathf.Min(requested, ComfortableDistance + .12f);
            float gentleLimit = Mathf.Min(currentPitch + 30f, Mathf.Max(55f, currentPitch));
            CameraPose best = desired, heldHigh = default;
            bool deferHigh = false;
            if (retain)
            {
                var held = Probe(origin, currentYaw + avoidanceYawOffset, Mathf.Max(currentPitch, avoidancePitch), range);
                bool comfortable = Comfortable(origin, held);
                bool highSameYaw = Mathf.Abs(Mathf.DeltaAngle(held.Yaw, currentYaw)) < .1f && held.Pitch > gentleLimit;
                if (comfortable && !highSameYaw) return held;
                if (comfortable) { heldHigh = held; deferHigh = true; }
                if (held.Valid && (!best.Valid || held.Distance > best.Distance)) best = held;
            }
            // Preserve the existing bounded angle set, but prefer a gentle
            // requested-yaw rise before rotating to a natural side view.
            int steps = Mathf.CeilToInt(Mathf.Max(0, MaximumAvoidancePitch - currentPitch) / 6f);
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.Min(MaximumAvoidancePitch, currentPitch + i * 6f);
                if (angle > gentleLimit) continue;
                var candidate = Probe(origin, currentYaw, angle, range);
                if (Comfortable(origin, candidate)) { avoidanceYawOffset = 0; avoidancePitch = angle; return candidate; }
                if (candidate.Valid && (!best.Valid || candidate.Distance > best.Distance)) best = candidate;
            }
            // Favor the lower side-view pitch across the same existing yaw
            // offsets before accepting a steeper side view near the original yaw.
            float preferredSign = avoidanceYawOffset < 0 ? -1 : 1;
            foreach (float elevation in SideViewPitches)
                foreach (float offset in AvoidanceYawOffsets)
                {
                    float yawOffset = offset * preferredSign;
                    float angle = Mathf.Max(currentPitch, elevation);
                    var candidate = Probe(origin, currentYaw + yawOffset, angle, range);
                    if (Comfortable(origin, candidate))
                    { avoidanceYawOffset = yawOffset; avoidancePitch = angle; return candidate; }
                    if (candidate.Valid && (!best.Valid || candidate.Distance > best.Distance)) best = candidate;
                }
            // A retained overhead view must not preempt a newly available
            // gentle/side view, but stays stable if those alternatives fail.
            if (deferHigh) return heldHigh;
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.Min(MaximumAvoidancePitch, currentPitch + i * 6f);
                if (angle <= gentleLimit) continue;
                var candidate = Probe(origin, currentYaw, angle, range);
                if (Comfortable(origin, candidate)) { avoidanceYawOffset = 0; avoidancePitch = angle; return candidate; }
                if (candidate.Valid && (!best.Valid || candidate.Distance > best.Distance)) best = candidate;
            }
            // Closed geometry can admit no readable camera. Retain the best
            // geometrically validated view; do not claim or fabricate success.
            avoidanceYawOffset = Mathf.DeltaAngle(currentYaw, best.Yaw); avoidancePitch = best.Pitch;
            return best;
        }

        bool Comfortable(Vector3 origin, CameraPose pose) => pose.Valid && pose.Distance >= ComfortableDistance
            && Readable(origin + pose.Direction * pose.Distance, pose.Rotation);

        CameraPose Probe(Vector3 origin, float renderYaw, float renderPitch, float requested)
        {
            AvoidanceProbeCount++;
            var pose = new CameraPose { Yaw = renderYaw, Pitch = Mathf.Clamp(renderPitch, MinimumPitch, MaximumAvoidancePitch), Distance = Mathf.Max(0, requested) };
            int count = Physics.SphereCastNonAlloc(origin, CollisionRadius, pose.Direction, collisionHits,
                pose.Distance, CameraCollisionMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var hit = collisionHits[i];
                if (!CameraObstacle(hit.collider)) continue;
                pose.Obstacles++;
                // The focus is a virtual framing point, not an occupied camera.
                // Escaping an initial expanded overlap requires independent
                // endpoint AND actual head/hips/feet visibility proof below.
                if (InitiallyOverlapping(hit.collider)) continue;
                pose.Distance = Mathf.Min(pose.Distance, Mathf.Max(0, hit.distance - CollisionPadding));
            }
            if (count >= collisionHits.Length) { pose.Distance = 0; return pose; }
            Vector3 endpoint = origin + pose.Direction * pose.Distance;
            int endpointBlockers = 0;
            bool endpointClear = pose.Distance > .01f && PositionClear(endpoint, out endpointBlockers);
            bool sightClear = BodySightlinesClear(endpoint, out int sightBlockers);
            pose.Obstacles += endpointBlockers + sightBlockers;
            pose.Valid = endpointClear && sightClear;
            return pose;
        }

        bool InitiallyOverlapping(Collider collider)
        {
            for (int i = 0; i < initialOverlapCount; i++) if (initialOverlaps[i] == collider) return true;
            return false;
        }

        bool PositionClear(Vector3 endpoint, out int blockers)
        {
            blockers = 0;
            int count = Physics.OverlapSphereNonAlloc(endpoint, CollisionRadius, endpointOverlaps,
                CameraCollisionMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++) if (CameraObstacle(endpointOverlaps[i])) blockers++;
            if (count >= endpointOverlaps.Length) blockers++;
            return blockers == 0;
        }

        bool BodySightlinesClear(Vector3 endpoint, out int blockers)
        {
            blockers = 0;
            int countPoints = IsSpeakerCloseup ? 2 : conversationReady ? bodyPoints.Length + conversationPoints.Length : bodyPoints.Length;
            for (int index = 0; index < countPoints; index++)
            {
                Vector3 point = SightlinePoint(index);
                Vector3 delta = point - endpoint; float length = delta.magnitude;
                if (length <= .03f) { blockers++; continue; }
                int count = Physics.RaycastNonAlloc(endpoint, delta / length, collisionHits, length - .025f,
                    CameraCollisionMask, QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++) if (CameraObstacle(collisionHits[i].collider)) blockers++;
                if (count >= collisionHits.Length) blockers++;
            }
            if (conversationReady && conversationPeople != null)
            {
                foreach (var person in conversationPeople)
                {
                    if (person == null || person == conversationActor || person.transform.IsChildOf(Target)
                        || !person.isActiveAndEnabled || !person.HasSkinnedModel) continue;
                    foreach (var renderer in person.SkinnedRenderers)
                    {
                        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy
                            || renderer.gameObject.layer == GospelNprCharacterView.PortraitLayer) continue;
                        Bounds bounds = renderer.bounds;
                        if (bounds.Contains(endpoint)) { blockers++; continue; }
                        for (int index = 0; index < countPoints; index++)
                        {
                            Vector3 point = SightlinePoint(index);
                            Vector3 delta = point - endpoint; float length = delta.magnitude;
                            if (length > .15f && bounds.IntersectRay(new Ray(endpoint, delta / length), out float distance)
                                && distance >= 0 && distance < length - .15f) { blockers++; break; }
                        }
                    }
                }
            }
            return blockers == 0;
        }

        Vector3 SightlinePoint(int index)
        {
            if (IsSpeakerCloseup)
            {
                var active = travelerSpeaking ? bodyPoints : conversationPoints;
                return active[index == 0 ? 0 : 4]; // Face and upper chest in the close shot.
            }
            return index < bodyPoints.Length ? bodyPoints[index] : conversationPoints[index - bodyPoints.Length];
        }

        void PrepareBodyPoints()
        {
            Vector3 foot = Target.position;
            bodyPoints[0] = targetHead != null ? targetHead.position : foot + Vector3.up * (actorHeight * .88f);
            bodyPoints[1] = targetHips != null ? targetHips.position : foot + Vector3.up * (actorHeight * .52f);
            bodyPoints[2] = (targetLeftFoot != null ? targetLeftFoot.position : foot) + Vector3.up * .07f;
            bodyPoints[3] = (targetRightFoot != null ? targetRightFoot.position : foot) + Vector3.up * .07f;
            bodyPoints[4] = Vector3.Lerp(bodyPoints[0], bodyPoints[1], .5f);
            if (conversationReady)
            {
                bodyPoints[0] += Vector3.up * (actorHeight * .065f);
                Vector3 partner = ConversationTarget.position;
                conversationPoints[0] = conversationHead != null ? conversationHead.position + Vector3.up * (conversationHeight * .065f)
                    : partner + Vector3.up * conversationHeight * .94f;
                conversationPoints[1] = conversationHips != null ? conversationHips.position : partner + Vector3.up * conversationHeight * .52f;
                conversationPoints[2] = (conversationLeftFoot != null ? conversationLeftFoot.position : partner) + Vector3.up * .07f;
                conversationPoints[3] = (conversationRightFoot != null ? conversationRightFoot.position : partner) + Vector3.up * .07f;
                conversationPoints[4] = Vector3.Lerp(conversationPoints[0], conversationPoints[1], .5f);
            }
        }

        bool Readable(Vector3 position, Quaternion rotation)
        {
            if (!conversationReady) return ReadableBody(bodyPoints, position, rotation, .07f, .93f);
            if (speakingCloseup)
            {
                var speaker = travelerSpeaking ? bodyPoints : conversationPoints;
                var listener = travelerSpeaking ? conversationPoints : bodyPoints;
                var actor = travelerSpeaking ? targetActor : conversationActor;
                var face = actor != null ? actor.CharacterView : null;
                if (face != null)
                {
                    Vector3 toCamera = Vector3.ProjectOnPlane(position - face.EyePosition, Vector3.up).normalized;
                    if (Vector3.Dot(face.FaceForward, toCamera) < .7071f) return false;
                }
                return FaceInFrame(speaker, position, rotation)
                    && ListenerAtFrameEdge(listener, travelerSpeaking ? conversationHeight : actorHeight,
                        speaker[0], position, rotation);
            }
            return FaceInFrame(bodyPoints, position, rotation) && FaceInFrame(conversationPoints, position, rotation)
                && PairScreenSeparation(position, rotation) >= .11f;
        }

        bool ListenerAtFrameEdge(Vector3[] body, float height, Vector3 speakerHead,
            Vector3 eye, Quaternion rotation)
        {
            // A clear ray to the eyes alone permits an entire foreground hood across
            // the speaker's shoulder. Project the listener's head, shoulders and hips
            // as volumes. An over-the-shoulder sliver can remain at either frame edge.
            var inverse = Quaternion.Inverse(rotation);
            Vector3 speaker = inverse * (speakerHead - eye);
            Vector3 listener = inverse * (body[0] - eye);
            float speakerDepth = speaker.z;
            float tan = Mathf.Tan(View.fieldOfView * .5f * Mathf.Deg2Rad);
            float halfWidth = tan * View.aspect;

            // In an intimate two-shot a moderately sized shoulder belongs in frame.
            // Require a gap between both projected heads and cap the listener's width.
            if (listener.z > View.nearClipPlane && speakerDepth > View.nearClipPlane
                && listener.z > speakerDepth * .70f)
            {
                float projectedGap = Mathf.Abs(listener.x / listener.z - speaker.x / speakerDepth);
                float headRadii = height * (.105f / listener.z + .064f / speakerDepth);
                if (projectedGap > headRadii && height * .115f / (halfWidth * listener.z) <= .265f) return true;
            }
            float centralHalfWidth = halfWidth * .68f;
            return ClearAt(body[0], height * .115f) && ClearAt(body[4], height * .17f)
                && ClearAt(body[1], height * .13f);

            bool ClearAt(Vector3 point, float radius)
            {
                Vector3 local = inverse * (point - eye);
                float far = local.z + radius;
                if (far <= View.nearClipPlane || local.z - radius >= speakerDepth) return true;
                if (Mathf.Abs(local.y) - radius >= far * tan) return true;
                return Mathf.Abs(local.x) - radius >= far * centralHalfWidth;
            }
        }

        bool FaceInFrame(Vector3[] points, Vector3 position, Quaternion rotation)
        {
            // The dialogue panel covers the lower third. Keep both faces and their
            // shoulders visible while allowing a waist or a hem below that panel.
            Quaternion inverse = Quaternion.Inverse(rotation);
            float scale = 2 * Mathf.Tan(View.fieldOfView * .5f * Mathf.Deg2Rad);
            Vector3 head = inverse * (points[0] - position);
            Vector3 chest = inverse * (points[4] - position);
            if (Mathf.Min(chest.z, head.z) <= View.nearClipPlane + .03f) return false;
            float x = .5f + head.x / (head.z * scale * View.aspect);
            float y = .5f + head.y / (head.z * scale);
            float chestY = .5f + chest.y / (chest.z * scale);
            return x >= .09f && x <= .91f && y >= .47f && y <= .925f && chestY >= .32f;
        }

        bool ReadableBody(Vector3[] points, Vector3 position, Quaternion rotation, float lowY, float highY)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            float tangent = Mathf.Tan(View.fieldOfView * .5f * Mathf.Deg2Rad);
            float minimumY = 1, maximumY = 0;
            foreach (var point in points)
            {
                Vector3 local = inverse * (point - position);
                if (local.z <= View.nearClipPlane + .03f) return false;
                float y = .5f + local.y / (2 * local.z * tangent);
                float x = .5f + local.x / (2 * local.z * tangent * View.aspect);
                if (x < .07f || x > .93f || y < lowY || y > highY) return false;
                minimumY = Mathf.Min(minimumY, y); maximumY = Mathf.Max(maximumY, y);
            }
            float span = maximumY - minimumY;
            return span >= .10f && span <= .75f;
        }

        float PairScreenSeparation(Vector3 position, Quaternion rotation)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector3 traveler = inverse * (bodyPoints[1] - position);
            Vector3 partner = inverse * (conversationPoints[1] - position);
            if (traveler.z <= View.nearClipPlane || partner.z <= View.nearClipPlane) return 0;
            float scale = 2 * Mathf.Tan(View.fieldOfView * .5f * Mathf.Deg2Rad) * View.aspect;
            return Mathf.Abs(traveler.x / (traveler.z * scale) - partner.x / (partner.z * scale));
        }

        void ObserveConversationView()
        {
            HasReadableConversationView = conversationReady && FinalObstructionCount == 0
                && Readable(View.transform.position, View.transform.rotation);
            ConversationScreenSeparation = conversationReady ? PairScreenSeparation(View.transform.position, View.transform.rotation) : 0;
            if (!conversationReady) ConversationObstructionCount = 0;
            if (IsSpeakerCloseup)
            {
                if (dialogueFocus == null) dialogueFocus = GospelPortraitFocus.Attach(transform);
                var head = travelerSpeaking ? bodyPoints[0] : conversationPoints[0];
                float distance = Vector3.Dot(head - View.transform.position, View.transform.forward);
                dialogueFocus.FocusAt(Mathf.Max(0, distance));
            }
            else dialogueFocus?.Clear();
        }

        GospelPortraitFocus dialogueFocus;

        void ResetAvoidance()
        {
            effectiveYaw = currentYaw; effectivePitch = currentPitch;
            renderYawVelocity = renderPitchVelocity = clearSeconds = avoidanceYawOffset = 0;
            avoidancePitch = currentPitch; IsAvoidingObstruction = false;
        }

        bool CameraObstacle(Collider obstacle)
        {
            if (obstacle == null || obstacle.transform.IsChildOf(Target)) return false;
            if (obstacle.isTrigger && obstacle.GetComponent<GospelNprCameraScenery>() == null) return false;
            // A person owns its controller on the marker parent; the visual
            // Actor is a child, so GetComponentInParent<Actor> cannot find it.
            if (obstacle is CharacterController && obstacle.GetComponentInParent<GospelPilgrimagePeople>() != null) return false;
            if (obstacle.GetComponentInParent<GospelPilgrimageActor>() != null
                || obstacle.GetComponentInParent<GospelPilgrimageMotor>() != null) return false;
            // The invisible movement fence limits the traveler, not a camera looking into the village.
            return obstacle.gameObject.name != "Diorama exploration boundary";
        }

        void ReleasePointer() { mouseOrbit = false; orbitTouchId = -1; pendingUiLook = Vector2.zero; }
        void OnDisable() { dialogueFocus?.Clear(); ReleasePointer(); ResetAvoidance(); }
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
