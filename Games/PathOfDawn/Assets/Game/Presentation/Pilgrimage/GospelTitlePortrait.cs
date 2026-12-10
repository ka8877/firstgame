using UnityEngine;

namespace PathOfDawn.Presentation
{
    // The title portrait shares the village's live light, wind and horizon.
    // Its performer has no motor, save or quest identity.
    [DefaultExecutionOrder(120)]
    public sealed class GospelTitlePortrait : MonoBehaviour
    {
        GospelPilgrimageApp app;
        GospelNprCharacterView performer;
        GameObject hiddenTraveler;
        GospelPortraitFocus portraitFocus;
        Vector3 position, forward, right;

        public void Prepare(GospelPilgrimageApp owner)
        {
            app = owner;
            // Returning from a save can leave the physical traveler inside this shot.
            // Hide only its visual child for the duration of the title presentation.
            if (app.Journey != null && app.Actor.gameObject.activeSelf)
            {
                hiddenTraveler = app.Actor.gameObject;
                hiddenTraveler.SetActive(false);
            }
            float yaw = GospelPilgrimageCamera.DefaultYaw;
            forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            right = Vector3.Cross(Vector3.up, forward);
            position = app.World.SpawnForChapter(app.World.Chapter) + forward * 3.18f + right * .35f;
            position.y = app.World.HeightAt(position.x, position.z);
            float facing = yaw + 199f;
            var figure = new GameObject("Title performer · Jesus of Nazareth");
            figure.transform.SetParent(transform, false);
            figure.transform.position = position;
            performer = figure.AddComponent<GospelNprCharacterView>();
            performer.LoadModel("JesusAdult", GospelNprCharacterView.HeightFor("JesusAdult"), Color.white);
            performer.SetMotion(Vector3.zero, true, facing);
            performer.SnapFacing(facing);
            performer.SetExpressionCue(GospelNprCharacterView.ExpressionCue.Gentle);
            portraitFocus = GospelPortraitFocus.Attach(figure.transform);
            Vector3 eyes = performer.EyePosition;
            performer.SetEyeline(eyes - forward * 2.2f - right * .65f - Vector3.up * .17f);

            // Warm daylight reflected from the limestone arch reaches the shadowed cheek.
            var bounce = new GameObject("Limestone bounce");
            bounce.transform.SetParent(figure.transform, false);
            bounce.transform.position = eyes - forward * 1.44f - right * .78f + Vector3.up * .27f;
            var light = bounce.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .93f, .82f);
            light.intensity = 1.10f;
            light.range = 3.8f;
            light.shadows = LightShadows.None;
        }

        void OnDisable()
        {
            if (hiddenTraveler != null) hiddenTraveler.SetActive(true);
            hiddenTraveler = null;
        }

        void LateUpdate()
        {
            if (app == null || performer == null) return;
            bool visible = !app.InGame && app.Ui.CanvasView.isActiveAndEnabled
                && (app.Ui.CurrentView == "title" || app.Ui.CurrentView == "settings")
                && app.CameraRig.Target == app.Player.transform && !app.CameraRig.InputEnabled;
            if (visible != performer.gameObject.activeSelf) performer.gameObject.SetActive(visible);
            if (!visible) return;
            performer.Tick(Time.deltaTime);

            var camera = app.SceneCamera;
            // Reserve the left side for the Korean title and menu at any aspect ratio.
            // Knee-up portrait: the face reads at phone resolution while the
            // mantle, waist and hands remain in view beside the menu.
            float height = performer.StandingHeight;
            float halfFrame = height * .385f;
            float distance = halfFrame / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float halfWidth = halfFrame * camera.aspect;
            Vector3 focus = position + Vector3.up * (height * .675f) - right * (halfWidth * .40f);
            Vector3 eye = focus - forward * distance + Vector3.up * .12f;
            portraitFocus.FocusAt(distance);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye, Vector3.up));
        }
    }
}
