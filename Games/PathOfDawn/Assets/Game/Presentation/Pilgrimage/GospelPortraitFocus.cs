using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PathOfDawn.Presentation
{
    // Far-field defocus only. Costumes, eyes, hands and foreground props remain
    // on the sharp side of the focus plane; overlay dialogue stays full resolution.
    internal sealed class GospelPortraitFocus : MonoBehaviour
    {
        Volume lens;
        DepthOfField depth;
        VolumeProfile profile;

        public static GospelPortraitFocus Attach(Transform parent)
        {
            var holder = new GameObject("Portrait lens");
            holder.transform.SetParent(parent, false);
            var result = holder.AddComponent<GospelPortraitFocus>();
            result.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            result.depth = result.profile.Add<DepthOfField>();
            result.depth.mode.Override(DepthOfFieldMode.Gaussian);
            result.depth.gaussianMaxRadius.Override(1.05f);
            result.depth.highQualitySampling.Override(false);
            result.lens = holder.AddComponent<Volume>();
            result.lens.isGlobal = true;
            result.lens.priority = 35;
            result.lens.sharedProfile = result.profile;
            result.lens.enabled = false;
            return result;
        }

        public void FocusAt(float distance)
        {
            depth.gaussianStart.Override(distance + .55f);
            depth.gaussianEnd.Override(distance + 3.5f);
            lens.enabled = true;
        }

        public void Clear() => lens.enabled = false;

        void OnDestroy()
        {
            if (profile != null)
            {
                profile.components.Clear();
                Destroy(depth);
                Destroy(profile);
            }
        }
    }
}
