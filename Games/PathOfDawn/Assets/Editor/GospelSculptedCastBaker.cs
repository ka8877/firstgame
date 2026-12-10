using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace FirstGame.Editor
{
// Imports the fitted, UV-mapped portrait surfaces exported by the HM08 authoring tool.
public static class GospelSculptedCastBaker
{
    const string Art = "Assets/Art/GalileeAtelier/";
    static readonly string[] Actors = { "JesusChild", "Mary", "Joseph", "JesusAdult", "Teacher" };
    struct Delta
    {
        public int vertex;
        public Vector3 delta;
    }
    sealed class Part
    {
        public string name;
        public Vector3[] vertices, normals;
        public Vector2[] uv;
        public int[] triangles;
        public Delta[][] poses;
    }
    static string String(BinaryReader f) => System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadInt32()));
    static Vector3 V3(BinaryReader f) => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());

    public static void Bake()
    {
        string input = Environment.GetEnvironmentVariable("FIRSTGAME_ATELIER_INPUT");
        if (string.IsNullOrEmpty(input))
            throw new InvalidOperationException(
                "Set FIRSTGAME_ATELIER_INPUT to the directory of fitted head exports.");
        foreach (var id in Actors)
            Install(id, Path.Combine(input, id + ".head"));
        AssetDatabase.SaveAssets();
    }

    static Part[] Read(string file, out string[] names)
    {
        using var f = new BinaryReader(File.OpenRead(file));
        if (System.Text.Encoding.ASCII.GetString(f.ReadBytes(4)) != "GH02")
            throw new InvalidDataException(file);
        int count = f.ReadInt32(), shapeCount = f.ReadInt32();
        names = Enumerable.Range(0, shapeCount).Select(i => String(f)).ToArray();
        var parts = new Part[count];
        for (int pi = 0; pi < count; pi++)
        {
            var p = parts[pi] = new Part { name = String(f) };
            int n = f.ReadInt32(), indices = f.ReadInt32();
            p.vertices = new Vector3[n];
            p.normals = new Vector3[n];
            p.uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                p.vertices[i] = V3(f);
                p.normals[i] = V3(f);
                p.uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle());
            }
            p.triangles = Enumerable.Range(0, indices).Select(i => f.ReadInt32()).ToArray();
            p.poses = new Delta[shapeCount][];
            for (int j = 0; j < shapeCount; j++)
            {
                int length = f.ReadInt32();
                p.poses[j] = new Delta[length];
                for (int i = 0; i < length; i++)
                    p.poses[j][i] = new Delta { vertex = f.ReadInt32(), delta = V3(f) };
            }
        }
        if (f.BaseStream.Position != f.BaseStream.Length)
            throw new InvalidDataException("Unexpected trailing portrait data");
        return parts;
    }

    // Refit the adult in the portrait's original eye-centred, metre-scale space.
    // Skin, lids, teeth and the two corneas share the same continuous facial field:
    // expressions and eye contact still use their corresponding anatomical surfaces.
    static Vector3 AdultPortraitPoint(Vector3 p, bool groom)
    {
        float x = Mathf.Abs(p.x), y = p.y, z = p.z;
        float Smooth(float lo, float hi, float t) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lo, hi, t));
        float Bell(float t, float center, float radius)
        {
            float d = (t - center) / radius;
            return Mathf.Exp(-d * d);
        }

        // Anchor the underside of the throat at the garment, blend across the
        // nape, and keep the frontal mandible on the same scale as the cranium.
        float face = Smooth(-.093f, -.025f, z);
        float free = groom ? 1 : Smooth(-.185f, Mathf.Lerp(-.108f, -.147f, face), y);
        var q = new Vector3(p.x * .846f, y * .758f - .021f, -.047f + (z + .047f) * .839f);
        q.y -= .0054f * Smooth(.019f, .134f, y);
        q.y += .0024f * (1 - Smooth(-.135f, -.079f, y));
        if (groom)
        {
            float side = Smooth(.068f, .136f, x);
            float ends = 1 - Smooth(-.108f, .019f, y);
            // Lift some weight from the temple and turn the hanging ends toward
            // the neck. Keep loose, parted locks around the cheekbones.
            q.x *= 1 - side * (.104f + .070f * ends);
            q.y += .008f * ends * (.6f + .4f * Mathf.Sin(28 * p.x + 20 * z));
            float top = Smooth(.034f, .100f, y);
            q.x += .0034f * top * Smooth(-.13f, .008f, z);
            q.z -= .006f * side * ends;
        }
        else
        {
            // Close the medial brow's frown and lift the malar plane, retaining
            // a broad nasal root, clean sidewalls and a defined adult jaw angle.
            float front = Smooth(-.030f, .010f, z);
            float orbit = Bell(x, .031f, .029f) * Bell(y, .002f, .024f) * front;
            q.x += Mathf.Sign(p.x) * .0028f * orbit;
            q.y += .0019f * Bell(x,.019f,.015f) * Bell(y,.014f,.008f) * front;
            float cheek = Bell(x,.051f,.022f) * Bell(y,-.040f,.023f) * front;
            q.z += .0049f * cheek;
            q.y += .0018f * cheek;
            float jaw = Bell(y,-.101f,.033f) * Smooth(.033f,.068f,x) * Smooth(-.091f,-.023f,z);
            q.x += Mathf.Sign(p.x) * .0036f * jaw;
            float chin = Bell(x,0,.035f) * Bell(y,-.119f,.024f) * front;
            q.z += .0042f * chin;
            q.y -= .0021f * chin;
            float nose = Bell(x,0,.012f) * Bell(y,-.029f,.026f) * front;
            q.z += .0022f * nose;
            float alar = Bell(x,.018f,.009f) * Bell(y,-.052f,.013f) * front;
            q.x -= Mathf.Sign(p.x) * .0016f * alar;
            float corner = Bell(x,.027f,.011f) * Bell(y,-.087f,.010f) * front;
            q.y += .0013f * corner;
            q.z -= .0011f * corner;
        }
        return Vector3.Lerp(p, q, free);
    }

    // Each adult has different cranial proportions; a child keeps the original
    // larger juvenile cranium. The veil fitter uses these same eye-centred scales.
    internal static Vector3 PortraitScale(string id)
    {
        switch (id)
        {
            case "JesusAdult": return new Vector3(.846f, .758f, .839f);
            case "Mary": return new Vector3(.890f, .814f, .891f);
            case "Joseph": return new Vector3(.889f, .795f, .863f);
            case "Teacher": return new Vector3(.869f, .788f, .856f);
            default: return Vector3.one;
        }
    }

    static Vector3 PortraitPoint(Vector3 p, bool groom, string id)
    {
        if (id == "JesusAdult") return AdultPortraitPoint(p, groom);
        var scale = PortraitScale(id);
        float drop = id == "Mary" ? .012f : id == "Teacher" ? .015f : .016f;
        float front = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.093f, -.025f, p.z));
        float free = groom ? 1 : Mathf.SmoothStep(0, 1,
            Mathf.InverseLerp(-.185f, Mathf.Lerp(-.108f, -.147f, front), p.y));
        var pivot = new Vector3(0, 0, -.047f);
        Vector3 fitted = pivot + Vector3.Scale(p - pivot, scale) - Vector3.up * drop;
        return Vector3.Lerp(p, fitted, free);
    }

    static void RefitPortrait(Part[] parts, string[] poses, Mesh mesh, string id)
    {
        const float step = .00018f;
        var frames = poses.Select(_ => new Vector3[mesh.vertexCount]).ToArray();
        int offset = 0;
        foreach (var part in parts)
        {
            bool groom = part.name == "hair" || part.name == "wisps" || part.name == "crown";
            var rest = part.vertices;
            var shaped = new Vector3[rest.Length];
            for (int i = 0; i < rest.Length; ++i)
            {
                var p = rest[i];
                shaped[i] = PortraitPoint(p, groom, id);
                Vector3 Axis(Vector3 a) => (PortraitPoint(p + a * step, groom, id) -
                                             PortraitPoint(p - a * step, groom, id)) / (2 * step);
                Vector3 dx = Axis(Vector3.right), dy = Axis(Vector3.up), dz = Axis(Vector3.forward);
                var n = part.normals[i];
                part.normals[i] = (n.x * Vector3.Cross(dy,dz) + n.y * Vector3.Cross(dz,dx) +
                                   n.z * Vector3.Cross(dx,dy)).normalized;
            }
            for (int i = 0; i < poses.Length; ++i)
                foreach (var d in part.poses[i])
                    frames[i][offset + d.vertex] =
                        PortraitPoint(rest[d.vertex] + d.delta, groom, id) - shaped[d.vertex];
            part.vertices = shaped;
            offset += rest.Length;
        }
        mesh.ClearBlendShapes();
        for (int i = 0; i < poses.Length; ++i)
            mesh.AddBlendShapeFrame(poses[i], 100, frames[i], null, null);
    }

    internal static void RestoreFittingGeometry(Mesh mesh, string file, string id)
    {
        // Always start at the archived rest geometry. Every fit (including
        // a repeat after adjusting a collar) must give the same silhouette.
        var parts = Read(file, out var poseNames);
        if (parts.Sum(part => part.vertices.Length) != mesh.vertexCount)
            throw new InvalidDataException("Portrait rest topology changed for " + id);
        foreach (var part in parts)
        {
            if (part.name == "wisps")
            {
                foreach (int i in Enumerable.Range(0, part.vertices.Length))
                {
                    var v = part.vertices[i];
                    // Short flyaways follow the temple. Draw any sparse cards
                    // lying across bare central forehead back beneath the hair.
                    float fringe = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.052f, .078f, Mathf.Abs(v.x)))) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.040f, .009f, v.z)) *
                        (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.032f, .070f, v.y)));
                    v.z -= .034f * fringe;
                    part.vertices[i] = v;
                }
            }
            if (part.name != "hair" || (id != "Mary" && id != "JesusAdult")) continue;
            for (int i = 0; i < part.vertices.Length; ++i)
            {
                var v = part.vertices[i];
                // The donor back hair originally falls over half a metre in a
                // single flat sheet. Dress those same locks in a short layered
                // cut that turns under the nape and rests clear of the mantle.
                float length = Mathf.Max(0, -.025f - v.y);
                float curl = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.015f, .23f, length));
                float rootAngle = Mathf.Atan2(v.x, v.z + .084f);
                v.y += length - length / (1 + length / (id == "Mary" ? .139f : .192f));
                v.y += curl * (.010f * Mathf.Sin(7 * rootAngle) + .006f * Mathf.Sin(13 * rootAngle + .8f));
                float wave = Mathf.Sin(8 * rootAngle + 30 * length) + .46f * Mathf.Sin(13 * rootAngle - 19 * length);
                float radius = 1 - .22f * curl + .045f * wave * curl;
                v.x *= radius;
                v.z = -.085f + (v.z + .085f) * (radius - .14f * curl);
                part.vertices[i] = v;
            }
        }
        if (id != "JesusChild") RefitPortrait(parts, poseNames, mesh, id);
        mesh.vertices = parts.SelectMany(part => part.vertices).ToArray();
        mesh.normals = parts.SelectMany(part => part.normals).ToArray();
        mesh.RecalculateBounds();
    }

    static Texture2D Texture(string file, bool color, bool cutout)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        if (!importer)
            throw new InvalidOperationException("Missing portrait texture " + file);
        const int max = 1024;
        if (importer.sRGBTexture != color || importer.alphaIsTransparency != cutout ||
            importer.maxTextureSize != max || importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.sRGBTexture = color;
            importer.alphaIsTransparency = cutout;
            importer.maxTextureSize = max;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }
    static Material MaterialFor(string id, string part)
    {
        bool fine = part == "brows" || part == "lashes" || part == "wisps";
        bool fiber = fine || part == "crown" || part == "hair" || part == "beard";
        bool skin = part == "skin", eyes = part == "eyes";
        string matName = part == "teeth" ? "Ivory enamel" : id + " " + part;
        string path = Art + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("FirstGame/Galilee/Portrait surface");
        if (!shader)
            throw new InvalidOperationException("Portrait shader isn't imported");
        if (!mat)
        {
            mat = new Material(shader) { name = matName };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_Color", part == "teeth" ? new Color(.77f, .70f, .62f) : Color.white);
        mat.SetFloat("_SurfaceKind", skin ? 0 : fiber ? 1 : eyes ? 2 : 3);
        if (eyes && id == "JesusAdult") mat.SetFloat("_IrisCenterY", .256f);
        mat.SetFloat("_Cull", fiber ? 0 : 2);
        mat.SetFloat("_Cutoff", part == "brows" ? .15f : part == "lashes" ? .18f : .25f);
        mat.SetFloat("_ReliefStrength", skin ? .36f : 0f);
        mat.SetFloat("_HasGroomPigment", part == "hair" || part == "wisps" ? 1 : 0);
        if (part == "hair" || part == "wisps")
            mat.SetTexture("_GroomPigment", Texture(id + "-groom-color.png", true, true));
        if (skin)
            mat.SetTexture("_Relief", Texture(id + "-relief.jpg", false, false));
        if (part != "teeth")
            mat.SetTexture("_BaseMap", Texture(eyes ? id + "-iris.jpg" : part == "crown" ? id + "-groom-color.png" : id + "-" + part + (skin ? ".jpg" : ".png"),
                                               true, fiber));
        mat.SetFloat("_AlphaClip", fiber ? 1 : 0);
        mat.SetFloat("_SrcBlend", fine ? 5 : 1);
        mat.SetFloat("_DstBlend", fine ? 10 : 0);
        mat.SetFloat("_ZWrite", fine ? 0 : 1);
        mat.SetFloat("_StrokeOpacity", part == "lashes" ? .33f : part == "brows" ? .52f : part == "wisps" ? .74f : 1);
        mat.SetFloat("_GroomHairline", part == "hair" ? 1 : 0);
        if (fine) mat.SetFloat("_Cutoff", .019f);
        if (part == "crown") mat.SetFloat("_Cutoff", .19f);
        if (fiber)
        {
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = fine ? 2995 : 2450;
            mat.SetShaderPassEnabled("ShadowCaster", !fine);
            mat.SetShaderPassEnabled("DepthOnly", !fine);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
        }
        else
        {
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = 2000;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Skinning in model space avoids applying a nested FBX's import scale twice.
    internal static Vector3[] WorldVertices(SkinnedMeshRenderer renderer)
    {
        var mesh = renderer.sharedMesh;
        var p = mesh.vertices;
        var w = mesh.boneWeights;
        var b = renderer.bones;
        var bind = mesh.bindposes;
        var matrices = b.Select((t, i) => t.localToWorldMatrix * bind[i]).ToArray();
        var vertices = new Vector3[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            var weights = w[i];
            vertices[i] = matrices[weights.boneIndex0].MultiplyPoint3x4(p[i]) * weights.weight0 +
                          matrices[weights.boneIndex1].MultiplyPoint3x4(p[i]) * weights.weight1 +
                          matrices[weights.boneIndex2].MultiplyPoint3x4(p[i]) * weights.weight2 +
                          matrices[weights.boneIndex3].MultiplyPoint3x4(p[i]) * weights.weight3;
        }
        return vertices;
    }
    static T Store<T>(T value, string path)
        where T : UnityEngine.Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }
        if (existing == value)
        {
            EditorUtility.SetDirty(existing);
            return existing;
        }
        EditorUtility.CopySerialized(value, existing);
        UnityEngine.Object.DestroyImmediate(value);
        EditorUtility.SetDirty(existing);
        return existing;
    }
    static void TrimBase(string id, SkinnedMeshRenderer body, Transform neck)
    {
        string dest = Art + id + " neckline.asset";
        if (AssetDatabase.GetAssetPath(body.sharedMesh) == dest)
            return;
        var mesh = UnityEngine.Object.Instantiate(body.sharedMesh);
        var points = WorldVertices(body);
        for (int i = 0; i < body.sharedMaterials.Length; i++)
        {
            var name = body.sharedMaterials[i].name.ToLowerInvariant();
            if (name.Contains("hair"))
            {
                mesh.SetTriangles(Array.Empty<int>(), i);
                continue;
            }
            if (!name.Contains("skin"))
                continue;
            var src = mesh.GetTriangles(i);
            var visible = new List<int>();
            for (int j = 0; j < src.Length; j += 3)
            {
                float y = (points[src[j]].y + points[src[j + 1]].y + points[src[j + 2]].y) / 3;
                if (y < neck.position.y + .004f)
                {
                    visible.Add(src[j]);
                    visible.Add(src[j + 1]);
                    visible.Add(src[j + 2]);
                }
            }
            mesh.SetTriangles(visible, i);
        }
        mesh.name = id + " torso at collar";
        body.sharedMesh = Store(mesh, dest);
    }

    static void Install(string id, string file)
    {
        var parts = Read(file, out var poseNames);
        string folder = id == "JesusChild" ? "GospelHero20261119" : "GospelNpr";
        string path = "Assets/Resources/Art/" + folder + "/Characters/" + id + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var rig = root.GetComponentInChildren<Animator>();
            var head = rig.GetBoneTransform(HumanBodyBones.Head);
            var neck = rig.GetBoneTransform(HumanBodyBones.Neck);
            var all = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var old = all.Single(r => r.name == (id == "JesusChild" ? "Face" : id + "__Face"));
            var eyeSlot = Array.FindIndex(old.sharedMaterials,
                                          m => m.name.IndexOf("EyeIris", StringComparison.OrdinalIgnoreCase) >= 0);
            var points = WorldVertices(old);
            var eyeIds = old.sharedMesh.GetTriangles(eyeSlot).Distinct().ToArray();
            var eyeBounds = new Bounds(points[eyeIds[0]], Vector3.zero);
            foreach (var i in eyeIds)
                eyeBounds.Encapsulate(points[i]);
            var node = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(
                t => t.name == id + "__SculptedPortrait");
            if (!node)
                node = new GameObject(id + "__SculptedPortrait").transform;
            node.SetParent(null, true);
            node.SetPositionAndRotation(eyeBounds.center - root.transform.forward * .011f, root.transform.rotation);
            node.localScale = Vector3.one;
            node.SetParent(head, true);
            var render = node.GetComponent<SkinnedMeshRenderer>();
            if (!render)
                render = node.gameObject.AddComponent<SkinnedMeshRenderer>();
            string output = Art + id + " portrait.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(output);
            if (mesh)
            {
                mesh.ClearBlendShapes();
                mesh.Clear(false);
            }
            else
                mesh = new Mesh();
            mesh.name = id + " fitted portrait and groom";
            mesh.SetVertices(parts.SelectMany(p => p.vertices).ToList());
            mesh.SetNormals(parts.SelectMany(p => p.normals).ToList());
            mesh.SetUVs(0, parts.SelectMany(p => p.uv).ToList());
            // Bind the painted front to the groom in head space, including its transition into the authored sides.
            mesh.SetUVs(1, parts.SelectMany(p => p.vertices).Select(v =>
                new Vector4(.5f - 2420f * v.x / 768f, .57f + 2420f * v.y / 880f,
                            Mathf.InverseLerp(-.107f, -.021f, v.z), Mathf.InverseLerp(-.18f, -.07f, v.z))).ToList());
            mesh.subMeshCount = parts.Length;
            var weights = new List<BoneWeight>();
            var materials = new List<Material>();
            int offset = 0;
            foreach (var p in parts)
            {
                mesh.SetTriangles(p.triangles.Select(k => k + offset).ToArray(), materials.Count);
                materials.Add(MaterialFor(id, p.name));
                foreach (var v in p.vertices)
                {
                    float y = node.TransformPoint(v).y;
                    float blend =
                        1 - Mathf.SmoothStep(
                                0, 1, Mathf.InverseLerp(neck.position.y - .014f, head.position.y + .010f, y));
                    if (p.name != "skin" && p.name != "hair")
                        blend = 0;
                    if (p.name == "hair")
                        blend *= .40f;
                    weights.Add(
                        new BoneWeight { boneIndex0 = 0, weight0 = 1 - blend, boneIndex1 = 1, weight1 = blend });
                }
                offset += p.vertices.Length;
            }
            mesh.boneWeights = weights.ToArray();
            render.bones = new[] { head, neck };
            render.rootBone = node;
            mesh.bindposes = render.bones.Select(b => b.worldToLocalMatrix * node.localToWorldMatrix).ToArray();
            for (int i = 0; i < poseNames.Length; i++)
            {
                var delta = new Vector3[mesh.vertexCount];
                int start = 0;
                foreach (var part in parts)
                {
                    foreach (var d in part.poses[i])
                        delta[start + d.vertex] = d.delta;
                    start += part.vertices.Length;
                }
                mesh.AddBlendShapeFrame(poseNames[i], 100f, delta, null, null);
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            render.sharedMesh = Store(mesh, output);
            render.localBounds = render.sharedMesh.bounds;
            render.updateWhenOffscreen = true;
            render.sharedMaterials = materials.ToArray();
            foreach (var r in all)
                if (r == old || r.name == "Hair001" || r.name.EndsWith("__Hair") ||
                    r.name.EndsWith("__CharacterBeard") || r.name.EndsWith("__LayeredHairV1"))
                    r.enabled = false;
            TrimBase(id, all.Single(r => r.name == (id == "JesusChild" ? "Body" : id + "__Body")), neck);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("GALILEE_PRINCIPAL " + id + " vertices=" + render.sharedMesh.vertexCount + " eyes=" +
                      eyeBounds.center.ToString("F3") + " height=" + render.localBounds.size.y.ToString("F3"));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
}
