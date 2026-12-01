using PathOfDawn.Core;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNprOpeningStage
    {
        string framedBeat;
        Vector3 shotStartEye, shotEndEye, shotAim;
        float shotTime, shotDuration;

        void Frame(string set, GospelChronicle story)
        {
            string beat = story.StoryVoiceKey;
            // Opening the Bible, then returning to the same line, keeps its composition.
            if (beat == framedBeat) return;
            framedBeat = beat;

            string speaker = GospelPilgrimageUi.ModelSpeakerIdentity(story.CurrentStoryBeat);
            var performer = ModelFor(speaker);
            bool listener = false;
            if (performer == null && (story.CurrentStoryBeat.Speaker == "가브리엘"
                    || story.CurrentStoryBeat.Speaker == "주의 사자"))
            {
                performer = ModelFor(set == "workshop" ? "joseph" : "mary");
                listener = performer != null;
            }

            cameraView.farClipPlane = 90;
            if (story.IsVisitingElizabeth && speaker == "elizabeth")
            {
                // Keep the gift and both women in frame during the blessing.
                // The reply cuts in to Mary's face along the same eyeline.
                Vector3 hostess = content.InverseTransformPoint(VisitationCast.Elizabeth.EyePosition);
                Vector3 guest = content.InverseTransformPoint(VisitationCast.Mary.EyePosition);
                shotAim = Vector3.Lerp(guest, hostess, .54f) + new Vector3(0, -.38f, 0);
                float distance = 2.8f * Mathf.Max(1f, 1.28f / cameraView.aspect);
                shotEndEye = shotAim + new Vector3(-.34f, .18f, distance);
                shotStartEye = shotEndEye + new Vector3(-.075f, .065f, .24f);
                cameraView.fieldOfView = 38f;
                shotDuration = 4.5f;
            }
            else if (performer != null && performer.Head != null)
            {
                // The head joint is at the base of the skull. Aim below it to keep the eyes
                // in the upper third, above the dialogue box, with room along the eyeline.
                float side = performer == ModelFor("mary") ? 1f : -1f;
                Vector3 head = content.InverseTransformPoint(performer.Head.position);
                float scale = performer.StandingHeight / 1.70f;
                float margin = Mathf.Min(1f, cameraView.aspect);
                shotAim = head + new Vector3(side * (listener ? .19f : .11f) * margin,
                    listener ? -.23f : -.135f, 0) * scale;
                float lateral = story.IsVisitingElizabeth ? .65f : listener ? .56f : .30f;
                shotEndEye = head + new Vector3(side * lateral,
                    listener ? .025f : .075f, listener ? 1.95f : 1.36f) * scale;
                shotStartEye = shotEndEye + new Vector3(side * .065f, .016f, listener ? .18f : .09f);
                cameraView.fieldOfView = listener ? 39f : 35f;
                shotDuration = listener ? 4.2f : 3.4f;
            }
            else
            {
                bool exterior = set == "road" || set == "hillside" || set == "temple" || set == "silent-village";
                bool singleMary = set == "nazareth" || set == "hill-house";
                bool singleJoseph = set == "workshop";
                float x = singleMary ? -.55f : singleJoseph ? .61f : 0;
                float distance = exterior ? 5.2f : set == "stable" ? 4.15f : 3.05f;
                // Keep an ensemble or an empty village legible on narrow displays.
                if (!singleMary && !singleJoseph) distance *= Mathf.Max(1f, 1.38f / cameraView.aspect);
                shotAim = new Vector3(x, set == "stable" ? .79f : exterior ? 1f : 1.15f, 0);
                float lateral = singleJoseph ? -.45f : .43f;
                shotEndEye = shotAim + new Vector3(lateral, exterior ? .74f : .34f, distance);
                shotStartEye = shotEndEye + new Vector3(lateral * .55f, .075f, .32f);
                cameraView.fieldOfView = exterior ? 45f : 43f;
                shotDuration = 5.5f;
            }
            shotTime = 0;
            AdvanceOpeningShot(0);
        }

        void AdvanceOpeningShot(float deltaTime)
        {
            if (framedBeat == null || shotTime >= shotDuration) return;
            shotTime = Mathf.Min(shotTime + deltaTime, shotDuration);
            float t = Mathf.SmoothStep(0, 1, shotTime / shotDuration);
            Vector3 eye = content.TransformPoint(Vector3.Lerp(shotStartEye, shotEndEye, t));
            Vector3 target = content.TransformPoint(shotAim);
            cameraView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
        }
    }
}
