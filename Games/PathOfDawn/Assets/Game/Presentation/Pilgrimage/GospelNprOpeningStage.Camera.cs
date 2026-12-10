using PathOfDawn.Core;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNprOpeningStage
    {
        string framedBeat;
        Vector3 shotStartEye, shotEndEye, shotStartAim, shotAim;
        GospelPortraitFocus portraitFocus;
        bool focusOnFaces;
        float shotTime, shotDuration, shotHold;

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
            shotHold = 0;
            focusOnFaces = performer != null && performer.Head != null;
            if (story.IsVisitingElizabeth && speaker == "elizabeth")
            {
                // Establish the gift and both women before moving to the hostess
                // during her longer blessing. The camera stays on their open side.
                Vector3 hostess = content.InverseTransformPoint(VisitationCast.Elizabeth.EyePosition);
                Vector3 guest = content.InverseTransformPoint(VisitationCast.Mary.EyePosition);
                shotStartAim = Vector3.Lerp(guest, hostess, .54f) + Vector3.down * .38f;
                float distance = 2.97f * Mathf.Max(1f, 1.28f / cameraView.aspect);
                shotStartEye = shotStartAim + new Vector3(-.415f, .245f, distance);
                shotEndEye = hostess + new Vector3(-.72f, .045f, 1.37f);
                shotAim = hostess + new Vector3(-.15f, -.19f, 0);
                cameraView.fieldOfView = 36f;
                shotHold = 2.4f;
                shotDuration = 7.8f;
            }
            else if (focusOnFaces)
            {
                float side = performer == ModelFor("mary") ? 1f : -1f;
                Vector3 eyes = content.InverseTransformPoint(performer.EyePosition);
                float scale = performer.StandingHeight / 1.70f;
                float margin = Mathf.Min(1f, cameraView.aspect);
                shotAim = eyes + new Vector3(side * (listener ? .16f : .10f) * margin,
                    listener ? -.21f : -.133f, 0) * scale;
                shotStartAim = shotAim;
                Vector3 facing = content.InverseTransformDirection(performer.VisualRoot.forward);
                facing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
                // Follow the actual face direction at the meeting; a straight
                // stage-axis shot loses the far eye under Mary's profile veil.
                Vector3 approach = story.IsVisitingElizabeth ? Vector3.Slerp(Vector3.forward, facing, .87f)
                    : Quaternion.Euler(0, side * (listener ? 16f : 12f), 0) * Vector3.forward;
                shotEndEye = eyes + (approach * (listener ? 1.80f : 1.37f)
                    + Vector3.up * (listener ? .05f : .024f)) * scale;
                shotStartEye = shotEndEye + approach * (listener ? .13f : .08f) * scale;
                cameraView.fieldOfView = listener ? 37f : 31.5f;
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
                shotStartAim = shotAim;
                float lateral = singleJoseph ? -.45f : .43f;
                shotEndEye = shotAim + new Vector3(lateral, exterior ? .74f : .34f, distance);
                shotStartEye = shotEndEye + new Vector3(lateral * .55f, .075f, .32f);
                cameraView.fieldOfView = exterior ? 45f : 43f;
                shotDuration = 5.5f;
            }
            if (focusOnFaces && portraitFocus == null) portraitFocus = GospelPortraitFocus.Attach(content);
            if (!focusOnFaces) portraitFocus?.Clear();
            shotTime = 0;
            AdvanceOpeningShot(0);
        }

        void AdvanceOpeningShot(float deltaTime)
        {
            if (framedBeat == null || shotTime >= shotDuration) return;
            shotTime = Mathf.Min(shotTime + deltaTime, shotDuration);
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(shotHold, shotDuration, shotTime));
            Vector3 eye = content.TransformPoint(Vector3.Lerp(shotStartEye, shotEndEye, t));
            Vector3 target = content.TransformPoint(Vector3.Lerp(shotStartAim, shotAim, t));
            if (focusOnFaces) portraitFocus.FocusAt(Vector3.Distance(eye, target));
            cameraView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye, Vector3.up));
        }
    }
}
