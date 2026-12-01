using PathOfDawn.Core;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    // Coordinates this one household interaction. The story director owns the
    // clock so skipping to a cue or restoring a settled pose takes the same path.
    [DefaultExecutionOrder(150)]
    public sealed class GospelVisitationCast : MonoBehaviour
    {
        public GospelNprCharacterView Mary { get; private set; }
        public GospelNprCharacterView Elizabeth { get; private set; }
        GospelVisitSupplies table;
        GospelPackingHand hand;
        GospelVisitSupply selected;
        Transform room;
        Vector3 start, pickupMark, parcelMark, pickup, parcel;
        float prior, carryTilt;
        bool inHand, carryingParcel;
        Vector3 parcelHome;
        Quaternion parcelRest;
        void LateUpdate()
        {
            if (!table || !hand) return;
            if (inHand) table.CarryAt(selected, hand.GripPosition, carryTilt);
            if (carryingParcel)
            {
                // A tied bundle hangs below the knuckles while she walks.
                var node = table.BundleAnchor;
                node.rotation = Quaternion.AngleAxis(Mary.FacingYaw, Vector3.up) * parcelRest;
                node.position += hand.GripPosition - table.TieGrip;
            }
        }

        void RestoreParcel()
        {
            if (!carryingParcel || !table) return;
            table.BundleAnchor.localPosition = parcelHome;
            table.BundleAnchor.localRotation = parcelRest;
            carryingParcel = false;
        }


        internal void Bind(Transform stageSpace, GospelNprCharacterView mary)
        {
            room = stageSpace;
            Mary = mary;
            hand = mary.gameObject.AddComponent<GospelPackingHand>();
        }

        internal void SetElizabeth(GospelNprCharacterView elder) => Elizabeth = elder;

        public void PreparePacking(GospelVisitSupplies supplies)
        {
            RestoreParcel();
            inHand = false;
            table = supplies;
            parcelHome = table.BundleAnchor.localPosition;
            parcelRest = table.BundleAnchor.localRotation;
            hand.Clear();
            Mary.gameObject.SetActive(true);
            Mary.SetMotion(Vector3.zero, true, room.eulerAngles.y + 8f);
            Mary.SetEyeline(table.BundleAnchor.position);
            Mary.SetExpressionCue(GospelNprCharacterView.ExpressionCue.Gentle);
        }

        public void BeginSupply(GospelVisitSupply supply)
        {
            selected = supply;
            start = Mary.transform.position;
            pickup = table.RestGrip(supply);
            parcel = table.PackedGrip(supply);
            pickupMark = BenchMark(pickup);
            parcelMark = BenchMark(parcel);
            prior = 0;
            Mary.SetEyeline(pickup);
        }

        Vector3 BenchMark(Vector3 grip)
        {
            var local = room.InverseTransformPoint(grip);
            // Measured from Mary's animated right palm. Step close enough to
            // the bench for the lower loaf as well as the high waterskin loop.
            return room.TransformPoint(new Vector3(local.x - .17f, .055f, local.z - .23f));
        }

        public void SampleSupply(float t)
        {
            t = Mathf.Clamp01(t);
            float approach = Ease(t, 0, .27f);
            float carrying = Ease(t, .43f, .79f);
            var foot = Vector3.Lerp(Vector3.Lerp(start, pickupMark, approach), parcelMark, carrying);
            Move(Mary, foot, room.eulerAngles.y + 6, t, 3.6f, 33);
            // The raised middle of the transfer clears the hem of the bag and
            // the opposite side of the table. Gaze arrives before the wrist.
            var held = Vector3.Lerp(pickup, parcel, carrying)
                + Vector3.up * ((.065f + .045f * carrying) * Mathf.Sin(Mathf.PI * carrying));
            Mary.SetEyeline(Vector3.Lerp(pickup, parcel, Ease(t, .37f, .58f)));
            hand.Aim(Mary, held, Ease(t, .13f, .40f) * (1 - Ease(t, .83f, 1)));
            inHand = t >= .43f && t < .79f;
            carryTilt = Mathf.Sin(Mathf.PI * carrying) * 7f;
            if (t < .43f) table.SetCarried(selected, 0);
            else if (t >= .79f) table.SetCarried(selected, 1);
            else table.CarryAt(selected, held, Mathf.Sin(Mathf.PI * carrying) * 7f);
            prior = t;
        }

        public void BeginWrap()
        {
            inHand = false;
            prior = 0;
            start = Mary.transform.position;
            parcel = table.TieGrip;
            parcelMark = BenchMark(parcel);
            Mary.SetEyeline(parcel);
        }

        public void SampleWrap(float t)
        {
            t = Mathf.Clamp01(t);
            var foot = Vector3.Lerp(start, parcelMark, Ease(t, 0, .34f));
            Move(Mary, foot, room.eulerAngles.y + 5, t, 1.8f, 22);
            float fold = Ease(t, .23f, .82f);
            var corner = parcel + room.TransformVector(new Vector3(Mathf.Lerp(.085f, -.022f, fold),
                .040f + .045f * Mathf.Sin(fold * Mathf.PI), -.034f * (1 - fold)));
            hand.Aim(Mary, corner, Ease(t, 0, .23f) * (1 - Ease(t, .82f, 1)));
            table.SetWrap(fold);
            Mary.SetExpressionCue(GospelNprCharacterView.ExpressionCue.Gentle);
            prior = t;
        }

        public void BeginDeparture()
        {
            prior = 0;
            inHand = false;
            hand.Clear();
            parcel = table.TieGrip;
            start = Mary.transform.position;
            Mary.SetEyeline(room.TransformPoint(new Vector3(-1.4f, 1.42f, -2.7f)));
        }

        public void SampleDeparture(float t)
        {
            t = Mathf.Clamp01(t);
            var clearBench = room.TransformPoint(new Vector3(-.22f, .055f, -.18f));
            var threshold = room.TransformPoint(new Vector3(-1.38f, .055f, -2.43f));
            var foot = Vector3.Lerp(Vector3.Lerp(start, clearBench, Ease(t, .17f, .43f)),
                threshold, Ease(t, .40f, 1));
            Move(Mary, foot, room.eulerAngles.y + 203f, t, 2.6f);
            if (t < .18f) hand.Aim(Mary, parcel, Ease(t, 0, .17f));
            else
            {
                var forward = Mary.VisualRoot.forward;
                var atHip = Mary.transform.position + Vector3.up * .87f + Mary.VisualRoot.right * .24f + forward * .14f;
                hand.Aim(Mary, Vector3.Lerp(parcel, atHip, Ease(t, .18f, .39f)), 1);
                carryingParcel = true;
            }
            prior = t;
        }

        public void BeginGreeting()
        {
            prior = 0;
            RestoreParcel();
            hand.Clear();
            var guest = room.TransformPoint(new Vector3(-.94f, .055f, .51f));
            var hostess = room.TransformPoint(new Vector3(-.84f, .055f, -2.08f));
            Mary.gameObject.SetActive(true);
            Mary.transform.position = guest;
            Mary.SnapFacing(room.eulerAngles.y + 44f);
            Elizabeth.gameObject.SetActive(true);
            Elizabeth.transform.position = hostess;
            Elizabeth.SnapFacing(room.eulerAngles.y + 20f);
            Mary.SetSpeaking(false);
            Elizabeth.SetSpeaking(false);
            Mary.SetExpressionCue(GospelNprCharacterView.ExpressionCue.Gentle);
            Elizabeth.SetExpressionCue(GospelNprCharacterView.ExpressionCue.Joy);
            SampleGreeting(0);
        }

        public void SampleGreeting(float t)
        {
            t = Mathf.Clamp01(t);
            var guest = Vector3.Lerp(new Vector3(-.94f,.055f,.51f), new Vector3(-.70f,.055f,.06f), Ease(t,0,.51f));
            var hostess = Vector3.Lerp(new Vector3(-.84f,.055f,-2.08f), new Vector3(.38f,.055f,.13f), Ease(t,.03f,.86f));
            Move(Mary, room.TransformPoint(guest), room.eulerAngles.y + 57f, t, 2.6f);
            Move(Elizabeth, room.TransformPoint(hostess), room.eulerAngles.y - 54f, t, 2.6f);
            Mary.SetEyeline(Elizabeth.EyePosition);
            Elizabeth.SetEyeline(Mary.EyePosition);
            prior = t;
        }

        void Move(GospelNprCharacterView actor, Vector3 foot, float restYaw, float normalized, float duration, float maxTurn = 180)
        {
            var delta = foot - actor.transform.position;
            float dt = (normalized - prior) * duration;
            // A seek or a restored scene establishes its pose immediately, with
            // no accumulated walking velocity from an old frame or an old save.
            bool seek = dt <= .00001f || dt > .30f;
            bool moving = !seek && delta.sqrMagnitude > .00000016f && normalized < 1;
            float direction = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            float yaw = moving ? restYaw + Mathf.Clamp(Mathf.DeltaAngle(restYaw, direction), -maxTurn, maxTurn) : restYaw;
            actor.transform.position = foot;
            actor.SetMotion(moving ? delta / dt : Vector3.zero, true, yaw);
            if (seek || normalized >= 1) actor.SnapFacing(restYaw);
        }

        static float Ease(float x, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        public void Hide()
        {
            inHand = false;
            RestoreParcel();
            if (hand) hand.Clear();
            if (Elizabeth)
            {
                Elizabeth.SetSpeaking(false);
                Elizabeth.SetEyeline(null);
                Elizabeth.gameObject.SetActive(false);
            }
            if (Mary) Mary.SetEyeline(null);
            table = null;
        }
    }
}
