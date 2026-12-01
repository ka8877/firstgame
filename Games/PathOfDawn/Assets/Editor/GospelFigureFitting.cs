using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FirstGame.Editor
{
    /// <summary>Bind a measured, fully three-dimensional costume to the existing expressive travelling
    /// cast.</summary>
    public static class GospelFigureFitting
    {
        const string Art = "Assets/Art/GalileeFigure/";
        const string PreviousArt = "Assets/Art/GalileeAtelier/";
        static readonly string[] Actors = { "JesusChild", "Mary", "Joseph", "JesusAdult", "Teacher" };

        static Vector2 Read2(BinaryReader s) => new Vector2(s.ReadSingle(), s.ReadSingle());
        static Vector3 Read3(BinaryReader s) => new Vector3(s.ReadSingle(), s.ReadSingle(), s.ReadSingle());
        static string ReadName(BinaryReader s)
        {
            int size = s.ReadInt32();
            if (size < 1 || size > 120)
                throw new InvalidDataException("Invalid fitting bone name");
            return System.Text.Encoding.UTF8.GetString(s.ReadBytes(size));
        }

        static Material Fabric(string id)
        {
            string atlas = Art + id + "-figure.jpg";
            var importer = AssetImporter.GetAtPath(atlas) as TextureImporter;
            if (!importer)
                throw new FileNotFoundException(atlas);
            var web = importer.GetPlatformTextureSettings("WebGL");
            if (importer.maxTextureSize != 2048 || importer.wrapMode != TextureWrapMode.Clamp || !web.overridden ||
                web.format != TextureImporterFormat.DXT1)
            {
                importer.maxTextureSize = 2048;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                web.name = "WebGL";
                web.overridden = true;
                web.maxTextureSize = 2048;
                web.format = TextureImporterFormat.DXT1;
                web.compressionQuality = 85;
                importer.SetPlatformTextureSettings(web);
                importer.SaveAndReimport();
            }
            string path = Art + id + " fitted garment.mat";
            var shader = Shader.Find("FirstGame/Galilee/Fitted figure");
            if (!shader)
                throw new InvalidOperationException("The fitted figure shader did not import");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader) { name = id + " fitted garment" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlas));
            mat.SetTexture("_AnatomyMap",
                           AssetDatabase.LoadAssetAtPath<Texture2D>(PreviousArt + id + "-exposed.jpg"));
            mat.SetTexture("_HideMap",
                           AssetDatabase.LoadAssetAtPath<Texture2D>(PreviousArt + "brown_leather-color.jpg"));
            mat.SetTexture("_WeaveNormal",
                           AssetDatabase.LoadAssetAtPath<Texture2D>(PreviousArt + "rough_linen-normal.jpg"));
            if (id == "Mary" || id == "Teacher")
                mat.SetTexture("_BorderMap",
                               AssetDatabase.LoadAssetAtPath<Texture2D>(PreviousArt + id + "-tabletweave.jpg"));
            if (id == "Mary" || id == "Teacher")
            {
                mat.SetTexture("_VeilWeave",
                               AssetDatabase.LoadAssetAtPath<Texture2D>(PreviousArt + "rough_linen-color.jpg"));
                ColorUtility.TryParseHtmlString(id == "Mary" ? "#47615d" : "#74644f", out var dye);
                mat.SetColor("_VeilTint", dye);
            }
            mat.SetColor("_Color", Color.white);
            mat.SetColor("_SkinBalance", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BindEyes(SkinnedMeshRenderer portrait, Mesh mesh, int[] indices, Vector3[] world)
        {
            // The fitted globes sit at different points from the original avatar's eyes.
            // Two pivots centered on the actual corneas let gaze move inside the lids.
            var nodes = portrait.bones.Take(2).ToList();
            var bind = mesh.bindposes.Take(2).ToList();
            var skin = mesh.boneWeights;
            // A preceding GFS4 fit can have shared garment influences on the
            // lower neck. Restore its head/neck binding before recycling the
            // bone palette, including when reopening an older GFS3 fitting.
            for (int i = 0; i < skin.Length; ++i)
            {
                var w = skin[i];
                if (w.boneIndex0 < 4 && w.boneIndex1 < 4 && w.boneIndex2 < 4 && w.boneIndex3 < 4) continue;
                float neck = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(nodes[1].position.y - .014f,
                    nodes[0].position.y + .010f, world[i].y));
                skin[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - neck, boneIndex1 = 1, weight1 = neck };
            }
            float mid = indices.Average(i => world[i].x);
            foreach (bool right in new[] { false, true })
            {
                var region = indices.Where(i => (world[i].x > mid) == right).ToArray();
                var bounds = new Bounds(world[region[0]], Vector3.zero);
                foreach (int i in region) bounds.Encapsulate(world[i]);
                string name = right ? "Gaze R" : "Gaze L";
                var pivot = portrait.transform.Find(name);
                if (!pivot)
                {
                    pivot = new GameObject(name).transform;
                    pivot.SetParent(portrait.transform, false);
                }
                // The iris is projected onto the corneal cap; include the whole globe
                // in the center so a rotation cannot pop the cap out of the eye socket.
                pivot.localRotation = Quaternion.identity;
                pivot.position = bounds.center;
                int bone = nodes.Count;
                nodes.Add(pivot);
                bind.Add(pivot.worldToLocalMatrix * portrait.localToWorldMatrix);
                foreach (int i in region) skin[i] = new BoneWeight {boneIndex0 = bone, weight0 = 1};
            }
            portrait.bones = nodes.ToArray();
            mesh.bindposes = bind.ToArray();
            mesh.boneWeights = skin;
        }

        // Bring the portrait's existing open skin surface down to the shirt.
        // At the bottom it follows the same animated shoulder/chest bones as
        // the sewn neck opening, so turning the head cannot reveal a second collar.
        static void SewNeck(SkinnedMeshRenderer portrait, SkinnedMeshRenderer figure, int[] rim,
                            float[] distance, int[] triangles, Vector3[] points, Transform neck)
        {
            var mesh = portrait.sharedMesh;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var weights = mesh.boneWeights;
            var bones = portrait.bones.ToList();
            var binds = mesh.bindposes.ToList();
            int Bone(Transform bone)
            {
                int j = bones.IndexOf(bone);
                if (j >= 0) return j;
                bones.Add(bone);
                binds.Add(bone.worldToLocalMatrix * portrait.transform.localToWorldMatrix);
                return bones.Count - 1;
            }
            var shirt = figure.sharedMesh;
            var clothing = shirt.vertices;
            var clothWeights = shirt.boneWeights;
            var clothBones = figure.bones;
            var seam = rim.Select(i => figure.transform.TransformPoint(clothing[i])).ToArray();
            var center = seam.Aggregate(Vector3.zero, (a, b) => a + b) / seam.Length;
            float Angle(Vector3 p) => Mathf.Atan2(p.x - center.x, p.z - center.z) * Mathf.Rad2Deg;
            float[] angles = seam.Select(Angle).ToArray();
            var affected = new float[points.Length];
            var head = portrait.bones[0];
            for (int i = 0; i < distance.Length; ++i)
            {
                if (distance[i] >= .066f) continue;
                float amount = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .066f, distance[i]));
                affected[i] = amount;
                var original = points[i];
                float angle = Angle(original);
                int before = 0, after = 0;
                float left = 360, right = 360;
                for (int k = 0; k < rim.Length; k++)
                {
                    float previous = Mathf.Repeat(angle - angles[k], 360);
                    float next = Mathf.Repeat(angles[k] - angle, 360);
                    if (previous < left) { left = previous; before = k; }
                    if (next < right) { right = next; after = k; }
                }
                var contact = Vector3.Lerp(seam[before], seam[after], left / Mathf.Max(.0001f, left + right));
                int j = left < right ? before : after;
                Vector3 radial = Vector3.ProjectOnPlane(contact - center, Vector3.up).normalized;
                // Meet the cloth at its actual height even on the higher outer
                // clavicles. Lowering the entire rim instead leaves a cavity
                // between the long side of the neck and the sloping collar.
                // Tuck under the inward-facing sewn return, clear of the
                // outer face of the collar, where bare skin must never reappear.
                var target = contact - radial * .0045f - Vector3.up * .0035f;
                // The base flares into the clavicles while the middle of the
                // throat follows the actual anatomical neck above that flare.
                var fitted = Vector3.Lerp(original, target, amount * amount);
                fitted.y = Mathf.Lerp(original.y, target.y, amount);
                vertices[i] += portrait.transform.InverseTransformVector(fitted - original);
                float neckWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(
                    neck.position.y - .014f, head.position.y + .010f, original.y));
                var mix = new Dictionary<int, float>();
                void Add(int index, float w)
                {
                    if (w <= .000001f) return;
                    mix.TryGetValue(index, out float prior);
                    mix[index] = w + prior;
                }
                Add(0, (1 - neckWeight) * (1 - amount));
                Add(1, neckWeight * (1 - amount));
                var w = clothWeights[rim[j]];
                void Garment(int index, float weight)
                {
                    if (weight > 0) Add(Bone(clothBones[index]), weight * amount);
                }
                Garment(w.boneIndex0, w.weight0);
                Garment(w.boneIndex1, w.weight1);
                Garment(w.boneIndex2, w.weight2);
                Garment(w.boneIndex3, w.weight3);
                var selected = mix.OrderByDescending(v => v.Value).Take(4).ToArray();
                var b = new int[4]; var value = new float[4];
                float total = selected.Sum(v => v.Value);
                for (int k = 0; k < selected.Length; ++k)
                { b[k] = selected[k].Key; value[k] = selected[k].Value / total; }
                weights[i] = new BoneWeight {boneIndex0=b[0],boneIndex1=b[1],boneIndex2=b[2],boneIndex3=b[3],
                    weight0=value[0],weight1=value[1],weight2=value[2],weight3=value[3]};
            }
            // Average normals across UV duplicates before blending into the
            // unmodified submandibular skin and its original sculpted normals.
            var shared = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(int i) => Vector3Int.RoundToInt(vertices[i] * 100000);
            for (int k = 0; k < triangles.Length; k += 3)
            {
                int a = triangles[k], b = triangles[k + 1], c = triangles[k + 2];
                var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                for (int l = 0; l < 3; ++l)
                {
                    int i = triangles[k + l];
                    if (affected[i] <= 0) continue;
                    var key = Key(i);
                    shared.TryGetValue(key, out var sum);
                    shared[key] = sum + n;
                }
            }
            for (int i = 0; i < distance.Length; ++i)
                if (affected[i] > 0 && shared.TryGetValue(Key(i), out var n) && n.sqrMagnitude > 1e-14f)
                    normals[i] = Vector3.Slerp(normals[i], n.normalized, Mathf.Min(1, affected[i] * 2)).normalized;
            portrait.bones = bones.ToArray();
            mesh.bindposes = binds.ToArray();
            mesh.boneWeights = weights;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            portrait.localBounds = mesh.bounds;
        }

        static void FitNeckOpening(GameObject root, string id, Vector4 registration, Texture fittedPigment, string headSource,
                                   SkinnedMeshRenderer figure, int[] rim, float[] distance)
        {
            var portrait = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(
                r => r.name == id + "__SculptedPortrait");
            var mesh = portrait.sharedMesh;
            GospelSculptedCastBaker.RestoreFittingGeometry(mesh, headSource, id);
            var animator = root.GetComponentInChildren<Animator>();
            var neck = animator.GetBoneTransform(HumanBodyBones.Neck).position;
            float stature = animator.GetBoneTransform(HumanBodyBones.Head).position.y;
            var skin = Array.FindIndex(portrait.sharedMaterials, m => m.name == id + " skin");
            var p = GospelSculptedCastBaker.WorldVertices(portrait);
            var source = mesh.GetTriangles(skin);
            var vertices = mesh.vertices;
            // Fit the collar around a continuous throat. Move only the former shoulder
            // fan inward; the jaw and its complete expression topology keep their rest shape.
            var originalNormals = mesh.normals;
            foreach (int i in source.Distinct())
            {
                var offset = (p[i] - neck) / stature;
                if (offset.y >= .025f)
                    continue;
                float throat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.035f, .025f, offset.y));
                float rx = Mathf.Lerp(.024f, .044f, throat);
                float rz = Mathf.Lerp(.029f, .046f, throat);
                float radius = new Vector2(offset.x / rx, (offset.z - .006f) / rz).magnitude;
                if (radius <= 1.001f)
                    continue;
                var dest =
                    neck + stature * new Vector3(offset.x / radius, offset.y, .006f + (offset.z - .006f) / radius);
                float fit = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.002f, .025f, offset.y));
                vertices[i] += portrait.transform.InverseTransformVector(dest - p[i]) * fit;
                var radial = new Vector3(offset.x / (rx * rx), .14f, (offset.z - .006f) / (rz * rz));
                originalNormals[i] = Vector3.Slerp(originalNormals[i],
                    portrait.transform.InverseTransformDirection(radial.normalized), .65f * fit).normalized;
            }
            mesh.vertices = vertices;
            mesh.normals = originalNormals;
            mesh.RecalculateTangents();
            var materials = portrait.sharedMaterials;
            var eyes = Array.FindIndex(materials, m => m.name == id + " eyes");
            var eyeIds = mesh.GetTriangles(eyes).Distinct().ToArray();
            var eyeBounds = new Bounds(p[eyeIds[0]], Vector3.zero);
            foreach (int i in eyeIds)
                eyeBounds.Encapsulate(p[i]);
            var eye = eyeBounds.center;
            var fittedRest = rim == null ? null : GospelSculptedCastBaker.WorldVertices(portrait);
            BindEyes(portrait, mesh, eyeIds, p);
            if (rim != null)
                SewNeck(portrait, figure, rim, distance, source,
                    fittedRest, animator.GetBoneTransform(HumanBodyBones.Neck));
            var maps = new Vector4[mesh.vertexCount];
            var weights = new Vector2[mesh.vertexCount];
            if (!fittedPigment || !AssetDatabase.Contains(fittedPigment))
                throw new InvalidOperationException("Missing persistent figure texture for " + id);
            for (int slot = 0; slot < materials.Length; slot++)
            {
                var mat = materials[slot];
                bool isSkin = slot == skin;
                if (!isSkin && mat.name != id + " hair" && mat.name != id + " crown" && mat.name != id + " wisps")
                    continue;
                mat.SetTexture("_TailoredPigment", fittedPigment);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
                foreach (int i in mesh.GetTriangles(slot).Distinct())
                {
                    var pos = (p[i] - eye) / registration.x;
                    if (id != "JesusChild")
                    {
                        // Rear/profile pigment was registered before sculpting.
                        // Return to that photographic scale about the actual eyes.
                        var scale = GospelSculptedCastBaker.PortraitScale(id);
                        pos = new Vector3(pos.x / scale.x, pos.y / scale.y, pos.z / scale.z);
                    }
                    float y = registration.z + pos.y;
                    float angle = (new Vector2(pos.x, pos.z + .049f)).normalized.y;
                    float side = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.85f, -.08f, angle));
                    float back = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .85f, angle));
                    float lowerLimit = !isSkin && (id == "JesusAdult" || id == "Mary") ? -.119f : -.066f;
                    float pigment = (isSkin ? .56f : .76f) * back *
                                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lowerLimit - .028f, lowerLimit + .029f, pos.y));
                    float row = Mathf.Clamp(y, registration.z + lowerLimit, .987f);
                    float rear = (1162.5f + 944 * pos.x) / 2048f;
                    float profile = (1934.5f + .83f * (registration.w - 400 + 944 * pos.z)) / 2048f;
                    // The skin has a complete face and throat atlas. Harvesting
                    // color from the pictured jaw paints an extra serrated chin
                    // that breaks when this real lower jaw turns or speaks.
                    if (isSkin)
                        pigment *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.043f, -.022f, pos.y));
                    if (isSkin)
                    {
                        // Pigment the roots of the existing scalp only above the
                        // hairline, so a gap between two locks reveals dark roots.
                        float temples = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.028f, .053f, Mathf.Abs(pos.x)));
                        float line = Mathf.Lerp(.046f, .019f, temples) - .042f * back;
                        float roots = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(line, line + .012f, pos.y));
                        if (roots > 0)
                        {
                            row = Mathf.Lerp(row, registration.z + .042f + .18f * pos.y, roots);
                            rear = Mathf.Lerp(rear, (1162.5f + 300 * pos.x) / 2048f, roots);
                            side *= 1 - roots;
                            pigment = Mathf.Lerp(pigment, .97f, roots);
                        }
                    }
                    if (isSkin && pos.y < -.050f)
                    {
                        // Register the real bare throat between jaw and tunic.
                        // The photographed side of the neck contains beard and
                        // mantle, so only sample the middle of this narrow strip.
                        float end = id == "JesusAdult" ? 194 : id == "Joseph" ? 205 : 210;
                        float start = id == "JesusAdult" ? 178 : id == "Joseph" ? 191 : 187;
                        float throat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.050f, -.085f, pos.y));
                        float sourceRow = Mathf.Lerp(start, end, throat);
                        row = (986f - sourceRow) / 944f;
                        rear = (387.5f - 944 * Mathf.Clamp(pos.x * .38f, -.015f, .015f)) / 2048f;
                        side = 0;
                        pigment = throat * (rim != null ? .14f : .71f);
                    }
                    if (!isSkin && id == "JesusAdult")
                    {
                        // The curls end over the collar in 3D. Stop the pigment
                        // before the red wrap in the rear photograph.
                        row = Mathf.Max(row, (986f - 160f) / 944f);
                        float tips = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.085f, -.036f, pos.y));
                        rear = Mathf.Lerp(rear, (1162.5f + 420 * pos.x) / 2048f, tips);
                        side *= 1 - tips;
                    }
                    float v = 1 - (986.5f - 944 * row) / 1024f;
                    maps[i] = new Vector4(rear, v, profile, v);
                    weights[i] = new Vector2(side, pigment);
                }
            }
            mesh.SetUVs(2, new List<Vector4>(maps));
            mesh.SetUVs(3, new List<Vector2>(weights));
            EditorUtility.SetDirty(mesh);
        }

        static void Fit(GameObject root, string id, string file)
        {
            using var input = new BinaryReader(File.OpenRead(file));
            string version = System.Text.Encoding.ASCII.GetString(input.ReadBytes(4));
            if (version != "GFS3" && version != "GFS4")
                throw new InvalidDataException(file);
            var registration =
                new Vector4(input.ReadSingle(), input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
            var nodes = root.GetComponentsInChildren<Transform>(true).ToDictionary(t => t.GetInstanceID());
            int boneCount = input.ReadInt32();
            if (boneCount < 20 || boneCount > 100)
                throw new InvalidDataException("Invalid fitting skeleton");
            var bones = new Transform[boneCount];
            for (int b = 0; b < boneCount; b++)
            {
                string name = ReadName(input);
                bones[b] = nodes.Values.Single(t => t.name == name);
            }
            int count = input.ReadInt32(), indices = input.ReadInt32();
            if (count < 1000 || count > 200000 || indices < 3 || indices % 3 != 0)
                throw new InvalidDataException("Invalid fitting topology");
            var points = new Vector3[count];
            var grain = new Vector2[count];
            var frontBack = new List<Vector4>(count);
            var sideWeight = new List<Vector4>(count);
            var surface = new Color32[count];
            var skin = new BoneWeight[count];
            var hems = new Vector2[count];
            var stride = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = Read3(input);
                grain[i] = Read2(input);
                var front = Read2(input);
                var back = Read2(input);
                var side = Read2(input);
                var views = Read3(input);
                frontBack.Add(new Vector4(front.x, front.y, back.x, back.y));
                sideWeight.Add(new Vector4(side.x, side.y, views.x, views.y));
                surface[i] =
                    new Color(input.ReadSingle(), input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                hems[i] = Read2(input);
                stride[i] = Read2(input);
                skin[i] = new BoneWeight { boneIndex0 = input.ReadInt32(), boneIndex1 = input.ReadInt32(),
                                           boneIndex2 = input.ReadInt32(), boneIndex3 = input.ReadInt32(),
                                           weight0 = input.ReadSingle(),   weight1 = input.ReadSingle(),
                                           weight2 = input.ReadSingle(),   weight3 = input.ReadSingle() };
            }
            var triangles = new int[indices];
            for (int i = 0; i < indices; i++)
            {
                triangles[i] = input.ReadInt32();
                if ((uint)triangles[i] >= (uint)count)
                    throw new InvalidDataException("Invalid triangle");
            }
            int[] rim = null;
            float[] neckDistances = null;
            if (version == "GFS4")
            {
                int sewCount = input.ReadInt32();
                if (sewCount < 16 || sewCount > 512) throw new InvalidDataException("Invalid neck opening");
                rim = Enumerable.Range(0, sewCount).Select(_ => input.ReadInt32()).ToArray();
                if (rim.Any(i => (uint)i >= (uint)count)) throw new InvalidDataException("Unknown neckline vertex");
                int skinCount = input.ReadInt32();
                if (skinCount < 512 || skinCount > 30000) throw new InvalidDataException("Invalid neck fitting");
                neckDistances = Enumerable.Range(0, skinCount).Select(_ => input.ReadSingle()).ToArray();
            }
            if (input.BaseStream.Position != input.BaseStream.Length)
                throw new InvalidDataException("Unexpected fitting data");
            string asset = Art + id + " tailored figure.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            bool fresh = !mesh;
            if (fresh)
                mesh = new Mesh();
            else
            {
                mesh.ClearBlendShapes();
                mesh.Clear(false);
            }
            mesh.name = id + " sculpted travelling figure";
            mesh.indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = points;
            mesh.uv = grain;
            mesh.SetUVs(1, frontBack);
            mesh.SetUVs(2, sideWeight);
            mesh.colors32 = surface;
            mesh.triangles = triangles;
            mesh.boneWeights = skin;
            mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            float span = root.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Neck).position.y;
            foreach (int side in new[] { -1, 1 })
            {
                var delta = new Vector3[count];
                for (int i = 0; i < count; i++)
                    delta[i] = span * hems[i].x *
                               new Vector3(.027f * side, .009f * (1 + side * hems[i].y),
                                           -.034f * (.64f + .36f * side * hems[i].y));
                mesh.AddBlendShapeFrame(side < 0 ? "MantleStepLeft" : "MantleStepRight", 100, delta, null, null);
                var sweep = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float influence = side < 0 ? stride[i].x : stride[i].y;
                    sweep[i] = new Vector3(.002f * side, .004f, .020f) * influence *span;
                }
                mesh.AddBlendShapeFrame(side < 0 ? "FrontHemLeft" : "FrontHemRight", 100, sweep, null, null);
            }
            mesh.RecalculateBounds();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Off);
            if (fresh)
                AssetDatabase.CreateAsset(mesh, asset);
            else
                EditorUtility.SetDirty(mesh);
            var renderer = root.transform.Find(id + "__TravelCostume").GetComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = new[] { Fabric(id) };
            renderer.bones = bones;
            renderer.rootBone = root.transform;
            renderer.localBounds = mesh.bounds;
            renderer.updateWhenOffscreen = true;
            renderer.enabled = true;
            string source = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(file)), id + ".head");
            FitNeckOpening(root, id, registration, renderer.sharedMaterial.GetTexture("_BaseMap"), source, renderer, rim, neckDistances);
            foreach (var former in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (former.name == id + "__OpenVeil")
                    former.enabled = false;
        }

        public static void Bake()
        {
            string master = Environment.GetEnvironmentVariable("FIRSTGAME_FIGURE_INPUT");
            if (string.IsNullOrWhiteSpace(master))
                throw new InvalidOperationException("Provide the external fitted figure directory");
            foreach (string id in Actors)
            {
                string folder = id == "JesusChild" ? "GospelHero20261119" : "GospelNpr";
                string path = "Assets/Resources/Art/" + folder + "/Characters/" + id + ".prefab";
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Fit(root, id, Path.Combine(master, "fitted", id + ".figure"));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FIRSTGAME_FIGURE_STUDIO")))
                GospelFigureStudio.Capture();
        }
    }
}
