using System;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    // Elizabeth inherits the proven female humanoid animation rig. Only her
    // own instance receives the widow's-peak groom, mature facial sculpt, linen
    // veil and indigo dress. A separately requested portrait uses the same art.
    public sealed class GospelElizabethAppearance : MonoBehaviour
    {
        const string Folder = "Art/GospelVisitation/Elizabeth/Elizabeth-";
        Mesh ownPortrait;

        static Texture2D Map(string suffix)
        {
            var map = Resources.Load<Texture2D>(Folder + suffix);
            if (!map) throw new InvalidOperationException("Missing Elizabeth texture: " + suffix);
            return map;
        }

        internal void Dress(SkinnedMeshRenderer[] renderers)
        {
            Texture2D figure = Map("figure"), gray = Map("hair"), painted = Map("groom");
            foreach (var renderer in renderers)
            {
                bool head = renderer.name == "Mary__SculptedPortrait";
                bool body = renderer.name == "Mary__TravelCostume";
                if (!head && !body) continue;
                if (head)
                {
                    ownPortrait = Instantiate(renderer.sharedMesh);
                    ownPortrait.name = "Elizabeth · expressive facial sculpt";
                    var vertices = ownPortrait.vertices;
                    var triangles = ownPortrait.GetTriangles(0);
                    var done = new bool[vertices.Length];
                    foreach (int i in triangles)
                    {
                        if (done[i]) continue;
                        done[i] = true;
                        var p = vertices[i];
                        float side = Mathf.Abs(p.x);
                        float forward = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.027f,.012f,p.z));
                        // Lower cheeks and a fuller jaw soften the chin; broader
                        // nasal planes, deeper upper lids and a longer tip change
                        // the profile without moving the registered corneal pivots.
                        float cheek = Bell(side,.044f,.022f) * Bell(p.y,-.070f,.026f) * forward;
                        float jaw = Bell(side,.048f,.022f) * Bell(p.y,-.105f,.025f) * forward;
                        float nose = Bell(side,0,.014f) * Bell(p.y,-.052f,.018f) * forward;
                        float lid = Bell(side,.031f,.017f) * Bell(p.y,-.002f,.005f) * forward;
                        p.x += Mathf.Sign(p.x) * (.0048f * cheek + .0037f * jaw + .0020f *
                            Bell(side,.014f,.006f) * Bell(p.y,-.056f,.012f) * forward);
                        p.z += .0046f * nose + .0020f * jaw - .0017f * cheek;
                        p.y -= .0048f * cheek + .0016f * lid + .0026f * nose;
                        vertices[i] = p;
                    }
                    ownPortrait.vertices = vertices;
                    ownPortrait.RecalculateBounds();
                    renderer.sharedMesh = ownPortrait;
                }
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    var material = materials[slot];
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block, slot);
                    if (body)
                    {
                        block.SetTexture("_BaseMap", figure);
                        block.SetColor("_VeilTint", new Color(.72f,.61f,.45f));
                    }
                    else
                    {
                        if (material.HasProperty("_TailoredPigment")) block.SetTexture("_TailoredPigment", figure);
                        switch (material.name)
                        {
                            case "Mary skin":
                                block.SetTexture("_BaseMap", Map("skin"));
                                block.SetTexture("_Relief", Map("relief"));
                                break;
                            case "Mary hair":
                                block.SetTexture("_BaseMap", gray);
                                block.SetTexture("_GroomPigment", painted);
                                break;
                            case "Mary crown": block.SetTexture("_BaseMap", painted); break;
                            case "Mary wisps": block.SetTexture("_BaseMap", Map("wisps")); break;
                        }
                    }
                    renderer.SetPropertyBlock(block, slot);
                }
            }
        }

        static float Bell(float t, float center, float width)
        {
            float distance = (t - center) / width;
            return Mathf.Exp(-distance * distance);
        }

        void OnDestroy()
        {
            if (ownPortrait) Destroy(ownPortrait);
        }
    }
}
