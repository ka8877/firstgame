using System;
using System.Collections;
using System.Linq;
using FirstGame.Shared;
using NUnit.Framework;
using PathOfDawn.Core;
using PathOfDawn.Presentation;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PathOfDawn.SmokeTests
{
    /// <summary>Live-world dialogue, unchanged opening, ordinary input and durable dialogue cursor.</summary>
    public sealed class GospelEncounterSmokeTests
    {
        IDisposable storage;
        MemorySaveBackend backend;
        Keyboard keyboard;
        Touchscreen addedTouch;
        InputSettings previousInputs, testInputs;
        bool hadSlot, hadMute, hadVolume, hadVoice;
        string oldSlot, attempt;
        int oldMute, oldVoice;
        float oldVolume;
        GospelPilgrimageApp App => UnityEngine.Object.FindFirstObjectByType<GospelPilgrimageApp>();
        GospelStorybookAudio Audio => App.GetComponent<GospelStorybookAudio>();

        IEnumerator Click(string text) { SmokeUi.Click(text); yield return null; yield return null; }
        IEnumerator Shot(string name, int width = 1280, int height = 720) =>
            SmokeUi.Capture("PathOfDawn", "g1-" + attempt + "-" + name, width, height, settleSeconds: .35f);
        void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        static float Planar(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        string VisibleText() => string.Join("\n", UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
            .Where(t => t.gameObject.activeInHierarchy).Select(t => t.text));

        [UnitySetUp] public IEnumerator SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            attempt = Environment.GetEnvironmentVariable("FIRSTGAME_NATIVE_ATTEMPT") ?? DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            backend = new MemorySaveBackend(); backend.WriteAtomic("g1-preserved-player", "original player bytes");
            storage = PersistentSaves.UseBackendForTesting(backend);
            hadSlot = PlayerPrefs.HasKey("GOSPEL.activeSlot"); oldSlot = PlayerPrefs.GetString("GOSPEL.activeSlot", "");
            hadMute = PlayerPrefs.HasKey("GOSPEL.music.muted"); oldMute = PlayerPrefs.GetInt("GOSPEL.music.muted", 0);
            hadVolume = PlayerPrefs.HasKey("GOSPEL.music.volume"); oldVolume = PlayerPrefs.GetFloat("GOSPEL.music.volume", .5f);
            hadVoice = PlayerPrefs.HasKey("GOSPEL.voice.enabled"); oldVoice = PlayerPrefs.GetInt("GOSPEL.voice.enabled", 1);
            PlayerPrefs.DeleteKey("GOSPEL.activeSlot"); PlayerPrefs.SetInt("GOSPEL.music.muted", 0);
            PlayerPrefs.SetFloat("GOSPEL.music.volume", .5f); PlayerPrefs.SetInt("GOSPEL.voice.enabled", 1);
            previousInputs = InputSystem.settings; testInputs = UnityEngine.Object.Instantiate(previousInputs);
            testInputs.hideFlags = HideFlags.HideAndDontSave;
            testInputs.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testInputs.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings = testInputs;
            keyboard = InputSystem.AddDevice<Keyboard>(); yield return SmokeUi.LoadBoot();
            yield return new WaitForSecondsRealtime(.25f);
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Keys(); yield return SmokeUi.UnloadBoot();
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (addedTouch != null && addedTouch.added) InputSystem.RemoveDevice(addedTouch);
            if (previousInputs != null) InputSystem.settings = previousInputs;
            storage?.Dispose();
            if (hadSlot) PlayerPrefs.SetString("GOSPEL.activeSlot", oldSlot); else PlayerPrefs.DeleteKey("GOSPEL.activeSlot");
            if (hadMute) PlayerPrefs.SetInt("GOSPEL.music.muted", oldMute); else PlayerPrefs.DeleteKey("GOSPEL.music.muted");
            if (hadVolume) PlayerPrefs.SetFloat("GOSPEL.music.volume", oldVolume); else PlayerPrefs.DeleteKey("GOSPEL.music.volume");
            if (hadVoice) PlayerPrefs.SetInt("GOSPEL.voice.enabled", oldVoice); else PlayerPrefs.DeleteKey("GOSPEL.voice.enabled");
            PlayerPrefs.Save();
            if (Application.isPlaying) yield return new ExitPlayMode();
            if (testInputs != null && InputSystem.settings != testInputs) UnityEngine.Object.DestroyImmediate(testInputs);
        }

        IEnumerator StartOpening()
        {
            Assert.That(App, Is.Not.Null); Audio.NotifyUserGesture();
            yield return Click("새 여정 시작");
            Assert.That(App.Ui.CurrentView, Is.EqualTo("story"));
        }

        IEnumerator ReachFirstField()
        {
            yield return StartOpening();
            int guard = 0;
            while (App.Chronicle.CurrentQuest.IsPrologue && guard++ < 60)
            {
                Assert.That(App.Ui.CurrentView, Is.EqualTo("story"));
                yield return Click("이야기 계속");
            }
            Assert.That(guard, Is.EqualTo(51), "The unchanged opening still advances through its actual51 story turns.");
            Assert.That(App.Chronicle.CurrentQuest.Id, Is.EqualTo("nazareth-departure"));
            Assert.That(App.Chronicle.DiscoveredCount, Is.EqualTo(11));
            Assert.That(App.Ui.CurrentView, Is.EqualTo("chapter"));
            yield return Click("이야기 속으로");
            Assert.That(App.Ui.CurrentView, Is.EqualTo("journey"));
        }

        IEnumerator ReachNpc()
        {
            float deadline = Time.realtimeSinceStartup + 25;
            while (!App.CanInteract && Time.realtimeSinceStartup < deadline)
            {
                var delta = App.ObjectivePosition - App.Player.Position;
                var keys = new System.Collections.Generic.List<Key> { Key.LeftShift };
                if (Mathf.Abs(delta.x) > .20f) keys.Add(delta.x > 0 ? Key.D : Key.A);
                if (Mathf.Abs(delta.z) > .20f) keys.Add(delta.z > 0 ? Key.W : Key.S);
                Keys(keys.ToArray()); yield return new WaitForSecondsRealtime(.06f);
            }
            Keys(); yield return new WaitForSecondsRealtime(.15f);
            Assert.That(App.CanInteract, Is.True, "Real XZ steering must reach the current physical NPC.");
        }

        void AssertFieldPresentation()
        {
            Assert.That(App.Ui.CurrentView, Is.EqualTo("story"));
            Assert.That(App.Chronicle.CurrentQuest.IsPrologue, Is.False);
            Assert.That(App.IsModal, Is.True); Assert.That(App.Player.Enabled, Is.False);
            Assert.That(App.CameraRig.InputEnabled, Is.False);
            Assert.That(App.World.gameObject.activeInHierarchy, Is.True);
            Assert.That(App.SceneCamera.isActiveAndEnabled, Is.True);
            Assert.That(GameObject.Find("Field conversation context"), Is.Not.Null);
            Assert.That(GameObject.Find("Story scene illustration"), Is.Null);
            Assert.That(GameObject.Find("Story location gradient"), Is.Null);
            Assert.That(GameObject.Find("Atmospheric menu shade"), Is.Null);
            Assert.That(SmokeUi.HasText(App.Chronicle.CurrentStoryBeat.Text), Is.True);
            Assert.That(App.Chronicle.CurrentStoryReference, Is.Not.Empty, "The source remains in the story model.");
            Assert.That(SmokeUi.HasText(App.Chronicle.CurrentStoryReference), Is.False,
                "The player's conversation must not be interrupted by source/explanation labels.");
            Assert.That(SmokeUi.HasText(App.Chronicle.CurrentStoryBeat.Speaker), Is.True);
            var fullCover = App.Ui.CanvasView.GetComponentsInChildren<Graphic>()
                .Where(g => g.gameObject.activeInHierarchy && g.color.a > .15f &&
                    g.rectTransform.rect.width >= 1100 && g.rectTransform.rect.height >= 600).ToArray();
            Assert.That(fullCover, Is.Empty, "The new field conversation cannot hide the live encounter under a replacement full-screen painting or veil.");
            var person = App.Actor.GetComponentInChildren<SpriteRenderer>();
            Assert.That(person, Is.Not.Null); Assert.That(person.enabled && person.gameObject.activeInHierarchy && person.sprite != null, Is.True);
            var npc = GameObject.Find("Encounter · " + App.Chronicle.CurrentQuest.NpcName);
            Assert.That(npc, Is.Not.Null);
            Assert.That(npc.GetComponentsInChildren<SpriteRenderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy && r.sprite != null), Is.True);
            Assert.That(App.SceneCamera.WorldToViewportPoint(person.bounds.center).z, Is.GreaterThan(0));
        }

        [UnityTest] public IEnumerator NazarethOpeningFramesMaryListeningAndSpeakingAcrossBookReturn()
        {
            yield return new WaitForSecondsRealtime(3.6f);
            var title = App.GetComponentInChildren<GospelTitlePortrait>();
            Assert.That(title, Is.Not.Null);
            var adult = title.GetComponentInChildren<GospelNprCharacterView>();
            Assert.That(adult, Is.Not.Null);
            Assert.That(adult.ModelIdentity, Is.EqualTo("JesusAdult"));
            Assert.That(title.GetComponentInChildren<GospelPilgrimageMotor>(), Is.Null,
                "The title performer must not replace the traveler's physical motor.");
            yield return Shot("nazareth-title-adult");
            yield return StartOpening();
            Assert.That(App.GetComponentInChildren<GospelTitlePortrait>(), Is.Null,
                "Starting the story releases the title camera and its actor.");
            var stage = App.OpeningStage;
            var camera = App.SceneCamera;
            var mary = stage.ModelFor("mary");
            Assert.That(mary, Is.Not.Null);
            Assert.That(stage.CurrentSet, Is.EqualTo("nazareth"));
            yield return new WaitForSecondsRealtime(3.6f);
            yield return Shot("nazareth-opening-00-courtyard");

            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("가브리엘"));
            var cutStart = camera.transform.position;
            yield return new WaitForSecondsRealtime(3.6f);
            Assert.That(Vector3.Distance(cutStart, camera.transform.position), Is.GreaterThan(.005f),
                "The listener shot advances after the cut while the story stays on Gabriel's line.");
            var listenerDistance = Vector3.Distance(camera.transform.position, mary.Head.position);
            yield return Shot("nazareth-opening-01-gabriel");

            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("마리아"));
            yield return new WaitForSecondsRealtime(3.6f);
            var eyeBones = mary.SkinnedRenderers.SelectMany(r => r.bones)
                .Where(b => b != null && (b.name == "Gaze L" || b.name == "Gaze R")).Distinct().ToArray();
            Assert.That(eyeBones.Length, Is.EqualTo(2), "Both corneas must be bound to the speaking model.");
            foreach (var eye in eyeBones)
                Assert.That(Quaternion.Angle(Quaternion.identity, eye.localRotation), Is.GreaterThan(.2f),
                    "The speaking performer looks towards her scene partner.");
            var speakerDistance = Vector3.Distance(camera.transform.position, mary.Head.position);
            Assert.That(speakerDistance, Is.LessThan(listenerDistance * .9f),
                "Mary's answer moves from the listener frame into her speaking close-up.");
            var head = camera.WorldToViewportPoint(mary.Head.position);
            Assert.That(head.z, Is.GreaterThan(camera.nearClipPlane));
            Assert.That(head.x, Is.InRange(.12f, .88f));
            Assert.That(head.y, Is.InRange(.40f, .93f), "Mary's face must remain above the dialogue panel.");
            yield return Shot("nazareth-opening-02-mary");
            yield return Shot("nazareth-opening-02-mary-mobile", 844, 390);

            string beat = App.Chronicle.StoryVoiceKey;
            var frame = camera.transform.position;
            float fov = camera.fieldOfView;
            App.ShowBible(); yield return null;
            Assert.That(App.Ui.CurrentView, Is.EqualTo("bible"));
            yield return Click("여정으로");
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(beat));
            yield return new WaitForSecondsRealtime(3.6f);
            Assert.That(Vector3.Distance(frame, camera.transform.position), Is.LessThan(.10f));
            Assert.That(camera.fieldOfView, Is.EqualTo(fov).Within(.1f));
            Assert.That(stage.ModelFor("mary"), Is.SameAs(mary));

            yield return Click("이야기 계속");
            yield return Click("이야기 계속");
            yield return new WaitForSecondsRealtime(3.6f);
            yield return Shot("nazareth-opening-04-joseph");
            yield return Click("이야기 계속");
            yield return new WaitForSecondsRealtime(3.6f);
            Assert.That(stage.CurrentSet, Is.EqualTo("workshop"));
            Assert.That(stage.ModelFor("joseph"), Is.Not.Null);
            yield return Shot("nazareth-opening-05-workshop");
        }

        [UnityTest] public IEnumerator MaryPacksBreadByKeyboardAndVisitsElizabeth() =>
            FollowVisitation(GospelVisitSupply.Bread);

        [UnityTest] public IEnumerator MaryPacksWaterFromTheWorldAndVisitsElizabeth() =>
            FollowVisitation(GospelVisitSupply.Water);

        IEnumerator FollowVisitation(GospelVisitSupply supply)
        {
            string item = supply.ToString().ToLowerInvariant();
            yield return StartOpening();
            yield return Click("이야기 계속");
            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("마리아"));
            Assert.That(App.Chronicle.CanPackForVisit, Is.True);
            Assert.That(SmokeUi.HasText("이야기 계속"), Is.True);
            yield return Click("길 떠날 채비");
            Assert.That(App.Ui.CurrentView, Is.EqualTo("visit-pack"));
            var table = App.OpeningStage.VisitTable;
            var mary = App.OpeningStage.VisitationCast.Mary;
            var hand = mary.GetComponent<GospelPackingHand>();
            Assert.That(hand, Is.Not.Null);
            yield return Shot("visit-" + item + "-choices", 844, 390);
            Vector3 rest = table.RestGrip(supply), packed = table.PackedGrip(supply);
            var other = supply == GospelVisitSupply.Bread ? GospelVisitSupply.Water : GospelVisitSupply.Bread;
            Vector3 unselectedRest = table.Grip(other).position;
            var cloth = table.BundleAnchor.GetComponent<MeshFilter>().sharedMesh;
            var open = cloth.vertices;
            if (supply == GospelVisitSupply.Bread)
            {
                Keys(Key.Digit1); yield return null; yield return null; Keys();
            }
            else
            {
                var hotspot = GameObject.Find("Visit item Water").GetComponent<RectTransform>();
                Vector2 position = App.SceneCamera.WorldToScreenPoint(table.Grip(supply).position);
                Assert.That(RectTransformUtility.RectangleContainsScreenPoint(hotspot, position), Is.True,
                    "The world waterskin and its touch target must coincide.");
                addedTouch = InputSystem.AddDevice<Touchscreen>();
                InputSystem.QueueStateEvent(addedTouch, new TouchState {touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = position});
                yield return null; yield return null;
                InputSystem.QueueStateEvent(addedTouch, new TouchState {touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = position});
            }
            yield return SmokeUi.WaitUntil(() => App.Ui.CurrentView == "visit-action", 4,
                "The actual keyboard or world touch starts Mary's packing motion.");
            Assert.That(App.Chronicle.VisitSupply, Is.EqualTo(supply));
            bool sampledCarry = false;
            float leastPalmDistance = float.MaxValue;
            float deadline = Time.realtimeSinceStartup + 14f;
            while (!table.IsWrapped && Time.realtimeSinceStartup < deadline)
            {
                Vector3 grip = table.Grip(supply).position;
                if (Vector3.Distance(grip, rest) > .045f && Vector3.Distance(grip, packed) > .045f)
                {
                    leastPalmDistance = Mathf.Min(leastPalmDistance, Vector3.Distance(hand.GripPosition, grip));
                    if (!sampledCarry)
                    {
                        sampledCarry = true;
                        yield return SmokeUi.Capture("PathOfDawn", "g1-" + attempt + "-visit-" + item + "-moving-grip", 1280, 720, settleSeconds: .015f);
                    }
                }
                yield return null;
            }
            Assert.That(sampledCarry, Is.True, "The selected prop travels from the table to Mary's bag.");
            Assert.That(leastPalmDistance, Is.LessThan(.11f), "Mary's rigged palm must reach her moving prop.");
            Assert.That(Vector3.Distance(table.Grip(other).position, unselectedRest), Is.LessThan(.006f));
            Assert.That(table.IsWrapped, Is.True);
            var contactCues = Audio.History.Where(c => c.cue.StartsWith("visit-", StringComparison.Ordinal)).ToArray();
            Assert.That(contactCues.Select(c => c.cue), Is.EqualTo(new[] { "visit-" + item, "visit-wrap" }));
            Assert.That(contactCues.All(c => c.clip != null), Is.True);
            Assert.That(cloth.vertices.Zip(open, Vector3.Distance).Max(), Is.GreaterThan(.09f), "The cloth mesh folds around the selected item.");
            yield return SmokeUi.WaitUntil(() => SmokeUi.HasText("산길로 출발"), 5, "The packed bag unlocks departure.");
            yield return Click("성경");
            yield return Click("여정으로");
            Assert.That(App.OpeningStage.VisitTable.IsWrapped, Is.True);
            yield return SmokeUi.LoadBoot(); Audio.NotifyUserGesture(); yield return Click("이어하기");
            Assert.That(App.Ui.CurrentView, Is.EqualTo("visit-pack"));
            Assert.That(App.Chronicle.VisitSupply, Is.EqualTo(supply));
            Assert.That(App.OpeningStage.VisitTable.IsWrapped, Is.True);
            yield return Shot("visit-" + item + "-packed-restored");
            yield return Click("산길로 출발");
            yield return SmokeUi.WaitUntil(() => App.Chronicle.IsVisitingElizabeth && App.Ui.CurrentView == "story", 15,
                "Mary enters Elizabeth's home and hears her greeting.");
            AssertVisitGreeting(supply);
            yield return WaitForVisitVoice();
            yield return Shot("visit-" + item + "-elizabeth", 844, 390);
            yield return Shot("visit-" + item + "-elizabeth-desktop");
            yield return Click("성경"); yield return Click("여정으로");
            AssertVisitGreeting(supply);
            yield return SmokeUi.LoadBoot(); Audio.NotifyUserGesture(); yield return Click("이어하기");
            AssertVisitGreeting(supply);
            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.StoryVoiceKey, Does.EndWith(":visit-mary"));
            Assert.That(SmokeUi.HasText(App.Chronicle.CurrentStoryBeat.Text), Is.True);
            Assert.That(App.OpeningStage.ReceivedVisitGift.gameObject.activeInHierarchy, Is.True);
            yield return WaitForVisitVoice();
            yield return Shot("visit-" + item + "-mary-reply");
            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.VisitSupply, Is.EqualTo(GospelVisitSupply.None));
            Assert.That(App.Chronicle.StoryBeatIndex, Is.EqualTo(4));
            Assert.That(App.OpeningStage.CurrentSet, Is.EqualTo("workshop"));
            Assert.That(App.OpeningStage.ReceivedVisitGift, Is.Null);
            Assert.That(App.Chronicle.DiscoveredCount, Is.Zero);
        }

        IEnumerator WaitForVisitVoice()
        {
            string key = App.Chronicle.StoryVoiceKey;
            yield return SmokeUi.WaitUntil(() => App.Voice.IsPlaying && App.Voice.CurrentKey == key &&
                App.Voice.Source != null && App.Voice.Source.isPlaying && App.Voice.Source.time > .7f,
                7, "The current speaker plays the matching narrated line.");
        }

        void AssertVisitGreeting(GospelVisitSupply supply)
        {
            Assert.That(App.Chronicle.StoryVoiceKey, Does.EndWith(":visit-elizabeth"));
            Assert.That(App.Chronicle.VisitSupply, Is.EqualTo(supply));
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("엘리사벳"));
            Assert.That(App.Chronicle.CurrentStoryBeat.PortraitKey, Is.EqualTo("elizabeth"));
            Assert.That(SmokeUi.HasText(App.Chronicle.CurrentStoryBeat.Text), Is.True);
            Assert.That(App.OpeningStage.CurrentSet, Is.EqualTo("hill-house"));
            var gift = App.OpeningStage.ReceivedVisitGift;
            Assert.That(gift.gameObject.activeInHierarchy, Is.True);
            Assert.That(gift.name, Does.StartWith(supply.ToString()));
            var cast = App.OpeningStage.VisitationCast;
            Assert.That(cast.Elizabeth, Is.SameAs(App.OpeningStage.ModelFor("elizabeth")));
            Assert.That(cast.Mary.gameObject.activeInHierarchy && cast.Elizabeth.gameObject.activeInHierarchy, Is.True);
            Assert.That(Vector3.Distance(cast.Mary.Head.position, cast.Elizabeth.Head.position), Is.GreaterThan(.30f));
        }

        [UnityTest] public IEnumerator IllustratedBirthStillRetainsItsVoicedLineAcrossTheBible()
        {
            yield return StartOpening();
            var painting = GameObject.Find("Story scene illustration"); Assert.That(painting, Is.Not.Null);
            var raw = painting.GetComponent<RawImage>(); Assert.That(raw, Is.Not.Null); Assert.That(raw.texture, Is.Not.Null);
            Assert.That(raw.rectTransform.rect.size, Is.EqualTo(new Vector2(1280, 720)));
            Assert.That(GameObject.Find("Field conversation context"), Is.Null);
            var key = App.Chronicle.StoryVoiceKey; var text = App.Chronicle.CurrentStoryBeat.Text;
            yield return SmokeUi.WaitUntil(() => App.Voice.IsPlaying && App.Voice.CurrentKey == key &&
                App.Voice.Source != null && App.Voice.Source.isPlaying && App.Voice.Source.time > .03f,
                8, "Actual opening narration must still play its matching visible line.");
            yield return Shot("opening-cinematic-preserved");
            App.ShowBible(); yield return null;
            Assert.That(App.Voice.IsPlaying || App.Voice.IsPending, Is.False);
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key)); Assert.That(App.Chronicle.DiscoveredCount, Is.Zero);
            yield return Click("여정으로");
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key)); Assert.That(SmokeUi.HasText(text), Is.True);
            Assert.That(GameObject.Find("Story scene illustration"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator MarysOpeningVoiceMovesHerOwnFaceAndStopsWhenReading()
        {
            yield return StartOpening();
            yield return Click("이야기 계속");
            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("마리아"));
            yield return ObserveSpokenFace("Mary", App.OpeningStage.ModelFor("mary"));
        }

        [UnityTest]
        public IEnumerator JosephsFieldVoiceMovesHisOwnFaceAndStopsWhenReading()
        {
            yield return ReachFirstField();
            yield return ReachNpc();
            App.Interact();
            yield return SmokeUi.WaitUntil(() => App.Ui.CurrentView == "story", 8, "Joseph opens his field dialogue.");
            Assert.That(App.Chronicle.CurrentStoryBeat.Speaker, Is.EqualTo("요셉"));
            var joseph = App.People.CurrentPerson.RootTransform.GetComponentInChildren<GospelPilgrimageActor>().CharacterView;
            yield return ObserveSpokenFace("Joseph", joseph);
        }

        [Serializable] sealed class CastCueAsset { public int frameRate; public CastCue[] clips; }
        [Serializable] sealed class CastCue { public string name, weights; }

        IEnumerator ObserveSpokenFace(string role, GospelNprCharacterView actor)
        {
            Assert.That(actor, Is.Not.Null);
            yield return SmokeUi.WaitUntil(() => App.Voice.IsPlaying && actor.IsSpeaking, 8,
                "The actual " + role + " actor is speaking over the active voice source.");
            var face = actor.GetComponentsInChildren<SkinnedMeshRenderer>(false)
                .Single(item => item.name == role + "__SculptedPortrait");
            int[] vowels = { face.sharedMesh.GetBlendShapeIndex("aa"), face.sharedMesh.GetBlendShapeIndex("ih"),
                face.sharedMesh.GetBlendShapeIndex("oh") };
            Assert.That(vowels.All(index => index >= 0), Is.True);
            var source = App.Voice.Source;
            string clip = source.clip.name;
            var tracks = JsonUtility.FromJson<CastCueAsset>(
                Resources.Load<TextAsset>("Voice/GospelNativity/speech-articulation").text);
            var samples = Convert.FromBase64String(tracks.clips.Single(cue => cue.name == clip).weights);
            float firstTime = source.time, high = 0, low = 100;
            float openPeak = 0, pauseLow = 100;
            int frames = 0, voiced = 0, pauses = 0;
            float deadline = Time.realtimeSinceStartup + 5.2f;
            while (source.isPlaying && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                float value = vowels.Max(index => face.GetBlendShapeWeight(index));
                high = Mathf.Max(high, value);
                low = Mathf.Min(low, value);
                int frame = Mathf.Clamp(Mathf.FloorToInt(source.time * tracks.frameRate), 0, samples.Length / 3 - 1);
                int offset = frame * 3;
                int current = Math.Max(samples[offset], Math.Max(samples[offset + 1], samples[offset + 2]));
                if (current >= 20)
                {
                    voiced++;
                    openPeak = Mathf.Max(openPeak, value);
                }
                else if (frame >= 2 && current < 3 && Enumerable.Range(offset - 6, 6).All(i => samples[i] < 3))
                {
                    pauses++;
                    pauseLow = Mathf.Min(pauseLow, value);
                }
                frames++;
            }
            Assert.That(voiced, Is.GreaterThan(0), "Sample at least one audible syllable in this recording.");
            Assert.That(pauses, Is.GreaterThan(0), "Sample a genuine pause within this recording.");
            Assert.That(openPeak - pauseLow, Is.GreaterThan(5), role + " articulates on the active line and relaxes in its silence.");
            Assert.That(frames, Is.GreaterThan(4));
            Assert.That(high, Is.GreaterThan(5), role + " actually articulates on its visible mesh.");
            Assert.That(high - low, Is.GreaterThan(4), "The mouth changes shape during this specific line.");
            Assert.That(source.time > firstTime || !source.isPlaying, Is.True);
            yield return Click("성경");
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(App.Voice.IsPlaying, Is.False);
            Assert.That(actor.IsSpeaking, Is.False);
            Assert.That(vowels.Max(index => face.GetBlendShapeWeight(index)), Is.LessThan(2));
            Debug.Log($"GOSPEL_CAST_PLAYBACK role={role} clip={clip} frames={frames} min={low:F1} max={high:F1} voiced={voiced} openPeak={openPeak:F1} pauses={pauses} pauseLow={pauseLow:F1}");
        }

        [UnityTest] public IEnumerator FieldConversationPreservesItsPhysicalEncounterAndSaveCursorAcrossBookAndReload()
        {
            yield return ReachFirstField(); yield return ReachNpc();
            var before = App.Player.Position; App.Interact(); yield return null; yield return null;
            AssertFieldPresentation();
            string key = App.Chronicle.StoryVoiceKey, text = App.Chronicle.CurrentStoryBeat.Text;
            int found = App.Chronicle.DiscoveredCount;
            var stale = SmokeUi.FindButton("이야기 계속"); Assert.That(stale, Is.Not.Null);
            yield return Shot("joseph-field-dialogue"); yield return Shot("joseph-field-dialogue-touch-layout", 844, 390);
            Keys(Key.D); yield return new WaitForSecondsRealtime(.18f); Keys(); yield return null;
            Assert.That(Planar(App.Player.Position, before), Is.LessThan(.04f), "Conversation must block ordinary movement while showing the world.");
            App.ShowBible(); yield return null;
            Assert.That(App.Ui.CurrentView, Is.EqualTo("bible"));
            Assert.That(App.Voice.IsPlaying || App.Voice.IsPending, Is.False);
            stale.onClick.Invoke(); yield return null;
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key), "A hidden old conversation callback cannot advance the book's story.");
            Assert.That(App.Chronicle.DiscoveredCount, Is.EqualTo(found));
            foreach (var future in GospelChronicleCatalog.Readings.Where(r => !App.Chronicle.HasReading(r.Id)))
                Assert.That(VisibleText(), Does.Not.Contain(future.Text));
            yield return Click("여정으로"); AssertFieldPresentation();
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key));
            Assert.That(App.Save(false), Is.True); string slot = App.ActiveSaveSlot;
            yield return SmokeUi.LoadBoot(); Audio.NotifyUserGesture(); yield return Click("이어하기");
            Assert.That(App.ActiveSaveSlot, Is.EqualTo(slot)); Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key));
            Assert.That(App.Chronicle.DiscoveredCount, Is.EqualTo(found));
            Assert.That(Planar(App.Player.Position, before), Is.LessThan(.10f));
            Assert.That(SmokeUi.HasText(text), Is.True); AssertFieldPresentation();
            yield return Shot("joseph-field-dialogue-reloaded");
            yield return Click("이야기 계속");
            Assert.That(App.Chronicle.StoryVoiceKey, Is.Not.EqualTo(key));
            Assert.That(App.Chronicle.DiscoveredCount, Is.EqualTo(found), "Joseph's non-awarding event cannot invent a Scripture acquisition.");
            Assert.That(backend.Read("g1-preserved-player"), Is.EqualTo("original player bytes"));
        }

        IEnumerator FinishNonAwardingEncounter(string questId)
        {
            Assert.That(App.Chronicle.CurrentQuest.Id, Is.EqualTo(questId));
            yield return ReachNpc(); App.Interact(); yield return null; yield return null;
            int guard = 0;
            while (App.Chronicle.CurrentQuest.Id == questId && guard++ < 12)
            {
                Assert.That(App.Ui.CurrentView, Is.EqualTo("story"));
                yield return Click("이야기 계속");
            }
            Assert.That(App.Chronicle.CurrentQuest.Id, Is.Not.EqualTo(questId));
        }

        void AssertGuideHeadClearsActualGatewayCoping()
        {
            var encounter = GameObject.Find("Encounter · " + App.Chronicle.CurrentQuest.NpcName);
            Assert.That(encounter, Is.Not.Null);
            var person = encounter.GetComponentInChildren<GospelPilgrimageActor>();
            Assert.That(person, Is.Not.Null); Assert.That(person.Renderer.sprite, Is.Not.Null);
            var coping = GameObject.Find("Gateway crest coping"); Assert.That(coping, Is.Not.Null);
            var mesh = coping.GetComponent<MeshFilter>(); Assert.That(mesh, Is.Not.Null);
            // Original source renderers are disabled after architecture batching.
            // Use the exact source mesh/transform, not an unrelated physics collider
            // (the production coping intentionally has no collision component).
            var probe = new GameObject("G1 exact coping occlusion probe");
            try
            {
                probe.transform.SetPositionAndRotation(coping.transform.position, coping.transform.rotation);
                probe.transform.localScale = coping.transform.lossyScale;
                var collision = probe.AddComponent<MeshCollider>(); collision.sharedMesh = mesh.sharedMesh;
                Physics.SyncTransforms();
                var bounds = person.Renderer.sprite.bounds;
                foreach (float y in new[] { .76f, .84f, .92f })
                foreach (float x in new[] { -.08f, 0f, .08f })
                {
                    var local = new Vector3(bounds.center.x + bounds.size.x * x,
                        bounds.min.y + bounds.size.y * y, 0);
                    var face = person.Renderer.transform.TransformPoint(local);
                    var viewport = App.SceneCamera.WorldToViewportPoint(face);
                    Assert.That(viewport.z, Is.GreaterThan(0));
                    Assert.That(viewport.x, Is.InRange(.02f, .98f));
                    Assert.That(viewport.y, Is.InRange(.02f, .98f));
                    var ray = App.SceneCamera.ViewportPointToRay(viewport);
                    float depth = Vector3.Dot(face - ray.origin, ray.direction);
                    Assert.That(collision.Raycast(ray, out var hit, depth - .01f), Is.False,
                        "The actual foreground gateway coping must not cover the guide's upper face in the shipping camera.");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(probe); }
        }

        [UnityTest] public IEnumerator TempleGuideHeadRemainsVisibleAndLegacyEncounterSaveKeepsItsPosition()
        {
            yield return ReachFirstField();
            yield return FinishNonAwardingEncounter("nazareth-departure");
            yield return FinishNonAwardingEncounter("pilgrim-spring");
            Assert.That(App.Chronicle.CurrentQuest.Id, Is.EqualTo("festival-courtyard"));
            yield return ReachNpc(); App.Interact(); yield return new WaitForSecondsRealtime(.4f);
            AssertFieldPresentation(); AssertGuideHeadClearsActualGatewayCoping();
            yield return Shot("temple-guide-unobscured");
            string key = App.Chronicle.StoryVoiceKey; int found = App.Chronicle.DiscoveredCount;
            Assert.That(App.Save(false), Is.True); string slot = App.ActiveSaveSlot;
            // Isolated compatibility fixture: same actual event/cursor, but the
            // original guide-area pose. Never relocate an existing player's save.
            var legacy = App.Journey.CaptureSave(); legacy.playerX = 2f; legacy.playerZ = 1f;
            legacy.playerY = App.World.HeightAt(legacy.playerX, legacy.playerZ);
            Assert.That(PersistentSaves.TrySave(slot, GospelJourney.GameId, GospelJourney.SchemaVersion,
                GospelJourney.ContentVersion, GospelSaveCodec.Encode(legacy), out var error), Is.True, error);
            string original = backend.Read(slot);
            yield return SmokeUi.LoadBoot(); Audio.NotifyUserGesture(); yield return Click("이어하기");
            Assert.That(App.Chronicle.CurrentQuest.Id, Is.EqualTo("festival-courtyard"));
            Assert.That(App.Chronicle.StoryVoiceKey, Is.EqualTo(key));
            Assert.That(App.Chronicle.DiscoveredCount, Is.EqualTo(found));
            Assert.That(App.Journey.PlayerX, Is.EqualTo(legacy.playerX));
            Assert.That(App.Journey.PlayerY, Is.EqualTo(legacy.playerY));
            Assert.That(App.Journey.PlayerZ, Is.EqualTo(legacy.playerZ));
            Assert.That(Planar(App.Player.Position, new Vector3(legacy.playerX, legacy.playerY, legacy.playerZ)), Is.LessThan(.10f));
            Assert.That(backend.Read(slot), Is.EqualTo(original));
            AssertGuideHeadClearsActualGatewayCoping();
            yield return Shot("temple-guide-legacy-pose-reloaded");
        }

        [UnityTest] public IEnumerator EncounterHudDirectionUsesTheActualCameraAndKeepsInteractionState()
        {
            var journey = GospelJourney.NewChronicleJourney();
            App.Ui.ShowHud(journey, App.Actor.CurrentSprite);
            var player = App.Player.Position;
            var right = Vector3.ProjectOnPlane(App.SceneCamera.transform.right, Vector3.up).normalized;
            var target = player + right * 6;
            yield return new WaitForSecondsRealtime(.12f);
            App.Ui.UpdateHud(journey, player, target, false, App.SceneCamera);
            Assert.That(VisibleText(), Does.Contain("화면 오른쪽"));
            Assert.That(SmokeUi.FindButton("대화").interactable, Is.False);
            yield return new WaitForSecondsRealtime(.12f);
            var cameraPosition = App.SceneCamera.transform.position; var cameraRotation = App.SceneCamera.transform.rotation;
            try
            {
                App.SceneCamera.transform.RotateAround(player, Vector3.up, 180);
                App.Ui.UpdateHud(journey, player, target, false, App.SceneCamera);
                Assert.That(VisibleText(), Does.Contain("화면 왼쪽"), "Direction must follow the visible camera rather than fixed world X.");
            }
            finally { App.SceneCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation); }
            yield return new WaitForSecondsRealtime(.12f);
            App.Ui.UpdateHud(journey, player, player, true, App.SceneCamera);
            Assert.That(VisibleText(), Does.Contain("대화 가능"));
            Assert.That(VisibleText(), Does.Contain(Touchscreen.current == null ? "[E]" : "[대화]"));
            Assert.That(SmokeUi.FindButton("대화").interactable, Is.True);
            if (Touchscreen.current == null) addedTouch = InputSystem.AddDevice<Touchscreen>();
            App.Ui.ShowHud(journey, App.Actor.CurrentSprite); yield return new WaitForSecondsRealtime(.12f);
            App.Ui.UpdateHud(journey, player, player, true, App.SceneCamera);
            Assert.That(VisibleText(), Does.Contain("대화 가능").And.Contain("[대화]"));
            var pad = GameObject.Find("Two axis touch movement"); Assert.That(pad, Is.Not.Null); Assert.That(pad.activeInHierarchy, Is.True);
            Assert.That(SmokeUi.FindButton("대화").interactable, Is.True);
        }
    }
}
