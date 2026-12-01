using UnityEngine;

namespace PathOfDawn.Presentation
{
    // A brief right-hand reach over the packing bench. It layers on the
    // performer's current idle after the Animator, face and speaking joints.
    [DefaultExecutionOrder(120)]
    public sealed class GospelPackingHand : MonoBehaviour
    {
        GospelNprCharacterView performer;
        Transform arm, forearm, wrist, middle;
        Quaternion upperRest, lowerRest, handRest, upperLast, lowerLast, handLast;
        bool applied;
        Vector3 target;
        float influence;

        public Vector3 GripPosition => wrist && middle
            ? Vector3.Lerp(wrist.position, middle.position, .82f) : transform.position;

        public void Aim(GospelNprCharacterView actor, Vector3 grip, float amount)
        {
            if (actor != performer || !wrist)
            {
                Clear();
                performer = actor;
                if (!actor || !actor.IsReady) return;
                arm = actor.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                forearm = actor.Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                wrist = actor.RightHand;
                middle = actor.Animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            }
            target = grip;
            influence = Mathf.Clamp01(amount);
        }

        // The clip and speaking gesture are free to replace the preceding
        // sample. Restore only joints that still carry this component's write.
        void Restore()
        {
            if (!applied) return;
            if (arm && Mathf.Abs(Quaternion.Dot(arm.localRotation, upperLast)) > .999999f)
                arm.localRotation = upperRest;
            if (forearm && Mathf.Abs(Quaternion.Dot(forearm.localRotation, lowerLast)) > .999999f)
                forearm.localRotation = lowerRest;
            if (wrist && Mathf.Abs(Quaternion.Dot(wrist.localRotation, handLast)) > .999999f)
                wrist.localRotation = handRest;
            applied = false;
        }

        public void Clear()
        {
            influence = 0;
            Restore();
        }

        void Update() => Restore();
        void OnDisable() => Clear();

        void LateUpdate()
        {
            if (influence <= 0 || !arm || !forearm || !wrist || !middle || !performer.isActiveAndEnabled) return;
            Restore();
            upperRest = arm.localRotation;
            lowerRest = forearm.localRotation;
            handRest = wrist.localRotation;
            Vector3 shoulder = arm.position;
            float above = Vector3.Distance(shoulder, forearm.position);
            float below = Vector3.Distance(forearm.position, wrist.position);
            if (above < .02f || below < .02f) return;

            Vector3 fingers = middle.position - wrist.position;
            Vector3 forward = performer.VisualRoot.forward;
            // Reach over the handle from above, with fingers angled down
            // around it; the wrist keeps its natural roll from the live clip.
            Quaternion palmTurn = Quaternion.FromToRotation(fingers, forward * .58f - Vector3.up);
            Quaternion wantedHand = Quaternion.Slerp(Quaternion.identity, palmTurn, influence) * wrist.rotation;
            Vector3 handOffset = wantedHand * Quaternion.Inverse(wrist.rotation) * (GripPosition - wrist.position);
            Vector3 goal = Vector3.Lerp(wrist.position, target - handOffset, influence);
            Vector3 delta = goal - shoulder;
            if (delta.sqrMagnitude < .00001f) return;
            Vector3 toward = delta.normalized;
            float span = Mathf.Clamp(delta.magnitude, Mathf.Abs(above - below) + .001f, above + below - .001f);
            float along = (above * above - below * below + span * span) / (2 * span);
            float bend = Mathf.Sqrt(Mathf.Max(0, above * above - along * along));
            Vector3 currentBend = Vector3.ProjectOnPlane(forearm.position - shoulder, toward);
            Vector3 outward = Vector3.ProjectOnPlane(performer.VisualRoot.right * .72f
                - Vector3.up * .56f - forward * .20f, toward);
            Vector3 pole = Vector3.Lerp(currentBend.normalized, outward.normalized, influence).normalized;
            if (pole.sqrMagnitude < .001f) pole = outward.normalized;
            Vector3 elbow = shoulder + toward * along + pole * bend;

            arm.rotation = Quaternion.FromToRotation(forearm.position - shoulder, elbow - shoulder) * arm.rotation;
            Vector3 goalWrist = shoulder + toward * span;
            forearm.rotation = Quaternion.FromToRotation(wrist.position - forearm.position,
                goalWrist - forearm.position) * forearm.rotation;
            wrist.rotation = wantedHand;
            upperLast = arm.localRotation;
            lowerLast = forearm.localRotation;
            handLast = wrist.localRotation;
            applied = true;
        }
    }
}
