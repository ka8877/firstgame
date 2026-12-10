using System;
using System.Collections;
using PathOfDawn.Core;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelPilgrimageApp
    {
        Coroutine visitMotion;
        Action finishVisitMotion;
        bool welcomeOnArrival;

        void BeginVisitPacking(GospelChronicle story, string beat)
        {
            if (!InGame || Ui.CurrentView != "story" || Chronicle != story || Chronicle.StoryVoiceKey != beat
                || !Chronicle.CanPackForVisit) return;
            Voice?.Stop("prepare-visit");
            StopSpeakingModel();
            PresentVisitTable(false);
        }

        void PresentVisitTable(bool alreadyPacked)
        {
            var table = OpeningStage.ShowVisitTable();
            var cast = OpeningStage.VisitationCast;
            cast.PreparePacking(table);
            if (alreadyPacked)
            {
                cast.BeginSupply(Chronicle.VisitSupply);
                cast.SampleSupply(1);
                cast.BeginWrap();
                cast.SampleWrap(1);
            }
            OpeningStage.FrameVisitTable(table);
            Ui.ShowVisitTable(table, SceneCamera, alreadyPacked, ChooseVisitSupply, DepartForVisit, ShowStory);
        }

        void ChooseVisitSupply(GospelVisitSupply item)
        {
            if (!InGame || Ui.CurrentView != "visit-pack" || !Chronicle.TryPackForVisit(item)) return;
            Save(false);
            var cast = OpeningStage.VisitationCast;
            cast.BeginSupply(item);
            Ui.ShowVisitAction("나사렛", SkipVisitMotion);
            PlayVisitMotion(2.35f, cast.SampleSupply, () =>
            {
                cast.BeginWrap();
                PlayVisitMotion(1.15f, cast.SampleWrap, () =>
                    Ui.ShowVisitTable(OpeningStage.VisitTable, SceneCamera, true,
                        ChooseVisitSupply, DepartForVisit, ShowStory), "visit-wrap", .23f);
            }, item == GospelVisitSupply.Bread ? "visit-bread" : "visit-water", .43f);
        }

        void DepartForVisit()
        {
            if (!InGame || Ui.CurrentView != "visit-pack" || Chronicle.VisitSupply == GospelVisitSupply.None) return;
            var story = Chronicle;
            int index = story.QuestIndex;
            string key = story.StoryVoiceKey;
            var cast = OpeningStage.VisitationCast;
            cast.BeginDeparture();
            OpeningStage.FrameVisitThreshold(false);
            Ui.ShowVisitAction("유다 산지로", SkipVisitMotion);
            PlayVisitMotion(2.2f, cast.SampleDeparture, () =>
            {
                welcomeOnArrival = true;
                AdvancePresentedStory(story, index, key, true, "visit-action");
            });
        }

        void PresentVisitGreeting()
        {
            var cast = OpeningStage.VisitationCast;
            cast.BeginGreeting();
            OpeningStage.FrameVisitThreshold(true);
            Ui.ShowVisitAction("유다 산지 · 엘리사벳의 집", SkipVisitMotion);
            PlayVisitMotion(2.4f, cast.SampleGreeting, ShowStory);
        }

        void PlayVisitMotion(float seconds, Action<float> sample, Action complete, string contactCue = null, float contactTime = 0)
        {
            void Finish()
            {
                sample(1f);
                complete();
            }
            finishVisitMotion = Finish;
            visitMotion = StartCoroutine(Advance());
            IEnumerator Advance()
            {
                float elapsed = 0;
                sample(0);
                while (elapsed < seconds)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / seconds);
                    sample(t);
                    if (contactCue != null && t >= contactTime)
                    {
                        music.Play(contactCue);
                        contactCue = null;
                    }
                }
                visitMotion = null;
                finishVisitMotion = null;
                complete();
            }
        }

        void SkipVisitMotion()
        {
            var finish = finishVisitMotion;
            StopVisitMotion();
            finish?.Invoke();
        }

        void StopVisitMotion()
        {
            if (visitMotion != null) StopCoroutine(visitMotion);
            visitMotion = null;
            finishVisitMotion = null;
        }
    }

    public sealed partial class GospelNprOpeningStage
    {
        public void FrameVisitTable(GospelVisitSupplies table)
        {
            Vector3 center = content.InverseTransformPoint(table.BundleAnchor.position);
            var focus = center + new Vector3(-.44f, .23f, -.13f);
            SetVisitCamera(focus + new Vector3(.12f, .88f, 2.12f), focus, 41);
        }

        public void FrameVisitThreshold(bool arrival)
        {
            var focus = arrival ? new Vector3(-.40f, 1.08f, -.35f) : new Vector3(-.85f, 1.06f, -.60f);
            SetVisitCamera(focus + new Vector3(arrival ? -.23f : .57f, .44f, 3.5f), focus, 43);
        }

        void SetVisitCamera(Vector3 eye, Vector3 focus, float lens)
        {
            framedBeat = null;
            portraitFocus?.Clear();
            cameraView.fieldOfView = lens;
            cameraView.transform.position = content.TransformPoint(eye);
            cameraView.transform.LookAt(content.TransformPoint(focus), Vector3.up);
        }
    }
}
