using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearthAndDominion
{
    public readonly struct Bone { public readonly string Name; public readonly Vector3 At; public Bone(string name, float x, float y, float z) { Name = name; At = new Vector3(x, y, z); } }

    /// <summary>The bones of everybody in one table for the graphics card: three rows of a matrix for each. LowPolyVertexColor.shader bends the models with it, so their corners never have to leave the memory of the card. A battle of four hundred runs more than three times as fast as with a SkinnedMeshRenderer for each of them.</summary>
    static class BoneTable
    {
        const int Wide = 1024; public const uint Mark = 0x3F800000; // the shader knows a figure by these bits; together with the number of its first bone they are an ordinary number between 1 and 2
        static readonly int id = Shader.PropertyToID("_HDBones"); static readonly Dictionary<int, Stack<int>> free = new(); static Texture2D map; static int used; static bool changed;
        public static Vector4[] Rows { get; private set; } = new Vector4[Wide * 16];
        static BoneTable() => RenderPipelineManager.beginContextRendering += (_, _) => Send();

        public static int Rent(int bones)
        {
            if (free.TryGetValue(bones, out var left) && left.Count > 0) return left.Pop(); int first = used; used += bones; if (used * 3 > Rows.Length) { var more = new Vector4[Rows.Length * 2]; System.Array.Copy(Rows, more, Rows.Length); Rows = more; } return first;
        }
        public static void Return(int first, int bones) { if (!free.TryGetValue(bones, out var left)) free[bones] = left = new Stack<int>(); left.Push(first); }
        public static void Changed() => changed = true;
        /// <summary>Once for every picture, right before it is drawn.</summary>
        static void Send()
        {
            int high = Rows.Length / Wide; if (map && map.height == high && !changed) return; if (!map || map.height != high) { if (map) Object.Destroy(map); map = new Texture2D(Wide, high, TextureFormat.RGBAFloat, false, true) { name = "Bones", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave }; }
            map.SetPixelData(Rows, 0); map.Apply(false); Shader.SetGlobalTexture(id, map); changed = false;
        }
    }

    /// <summary>A model that bends: one skin, and every corner of it hangs on one bone. Bones are set in the space of the body, limbs hang straight down when nothing turns them.</summary>
    public sealed class Figure : MonoBehaviour
    {
        sealed class Cast { public Mesh Mesh; public Material[] Paint; public Bone[] Bones; }
        static readonly Dictionary<string, Cast> casts = new();
        Cast cast; int first = -1; public Vector3[] At { get; private set; } public Quaternion[] Turn { get; private set; } Vector3[] scale;
        public MeshRenderer Skin { get; private set; }
        public Bone[] Bones => cast.Bones;
        public static bool Bends(string model) => Rigs.All.ContainsKey(model);

        static Cast CastOf(GameAssets assets, string model)
        {
            if (casts.TryGetValue(model, out var c) && c.Mesh) return c; var f = assets.Prefab(model).GetComponentInChildren<MeshFilter>(); var from = f.sharedMesh; var m = f.transform.localToWorldMatrix; var bones = Rigs.All[model];
            var mesh = new Mesh { name = model + " skin", hideFlags = HideFlags.DontSave, indexFormat = from.indexFormat }; var v = from.vertices; var n = from.normals; var uv = from.uv;
            for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); n[i] = m.MultiplyVector(n[i]).normalized; uv[i] = new Vector2(Mathf.Clamp(Mathf.RoundToInt(uv[i].x), 0, bones.Length - 1), 0); }
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.colors32 = from.colors32; mesh.subMeshCount = from.subMeshCount; for (int i = 0; i < from.subMeshCount; i++) mesh.SetTriangles(from.GetTriangles(i), i); mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            return casts[model] = new Cast { Mesh = mesh, Paint = f.GetComponent<Renderer>().sharedMaterials, Bones = bones };
        }

        public static Figure Make(GameAssets assets, string model, Transform parent, Player owner = null)
        {
            var c = CastOf(assets, model); var go = new GameObject(model); go.transform.SetParent(parent, false); var f = go.AddComponent<Figure>(); f.cast = c; int n = c.Bones.Length; f.At = new Vector3[n]; f.Turn = new Quaternion[n]; f.scale = new Vector3[n];
            for (int i = 0; i < n; i++) { f.At[i] = c.Bones[i].At; f.Turn[i] = Quaternion.identity; f.scale[i] = Vector3.one; } f.first = BoneTable.Rent(n); f.Commit();
            go.AddComponent<MeshFilter>().sharedMesh = c.Mesh; var s = f.Skin = go.AddComponent<MeshRenderer>(); s.sharedMaterials = c.Paint; s.SetShaderUserValue(BoneTable.Mark | (uint)f.first); var b = c.Mesh.bounds; b.Expand(b.size.y * .7f + .6f); s.localBounds = b; // big enough for every movement
            if (owner != null) GameAssets.Tint(go, owner); return f;
        }

        void OnDestroy() { if (first >= 0) BoneTable.Return(first, At.Length); first = -1; }
        /// <summary>Snow stays on this one in winter. On people it does not.</summary>
        public void CarriesSnow() => Skin.SetShaderUserValue(BoneTable.Mark | 1u << 22 | (uint)first);

        public int Find(string name) { for (int i = 0; i < cast.Bones.Length; i++) if (cast.Bones[i].Name == name) return i; return -1; }
        public Vector3 Rest(int bone) => cast.Bones[bone].At;
        public void Set(int bone, Vector3 at, Quaternion turn) { if (bone < 0) return; At[bone] = at; Turn[bone] = turn; }
        public void Size(int bone, Vector3 s) { if (bone >= 0) scale[bone] = s; }
        /// <summary>Where a point of the resting model is now, when it hangs on this bone.</summary>
        public Vector3 On(int bone, Vector3 rest) => At[bone] + Turn[bone] * (rest - cast.Bones[bone].At);
        /// <summary>Lets a bone hang on another one and turns it.</summary>
        public void Hang(int bone, int on, Quaternion turn) { if (bone >= 0) Set(bone, On(on, Rest(bone)), Turn[on] * turn); }
        /// <summary>Hands the pose over to the graphics card.</summary>
        public void Commit()
        {
            var rows = BoneTable.Rows; var bones = cast.Bones; int k = first * 3; for (int i = 0; i < bones.Length; i++)
            {
                Quaternion q = Turn[i]; Vector3 s = scale[i], p = At[i], r = bones[i].At; float x = q.x * 2, y = q.y * 2, z = q.z * 2, xx = q.x * x, yy = q.y * y, zz = q.z * z, xy = q.x * y, xz = q.x * z, yz = q.y * z, wx = q.w * x, wy = q.w * y, wz = q.w * z;
                float a = (1 - yy - zz) * s.x, b = (xy - wz) * s.y, c = (xz + wy) * s.z; rows[k++] = new Vector4(a, b, c, p.x - a * r.x - b * r.y - c * r.z);
                a = (xy + wz) * s.x; b = (1 - xx - zz) * s.y; c = (yz - wx) * s.z; rows[k++] = new Vector4(a, b, c, p.y - a * r.x - b * r.y - c * r.z);
                a = (xz - wy) * s.x; b = (yz + wx) * s.y; c = (1 - xx - yy) * s.z; rows[k++] = new Vector4(a, b, c, p.z - a * r.x - b * r.y - c * r.z);
            }
            BoneTable.Changed();
        }

        /// <summary>Bends an arm or a leg so that its end reaches the goal. The middle joint points towards the hint, the front of the limb follows it (legs) or looks away from it (arms).</summary>
        public Vector3 Reach(int upper, int lower, int end, Vector3 root, Vector3 goal, Vector3 hint, bool leg)
        {
            float a = Vector3.Distance(Rest(upper), Rest(lower)), b = Vector3.Distance(Rest(lower), Rest(end)); var d = goal - root; float l = d.magnitude; var dir = l > 1e-4f ? d / l : Vector3.down; l = Mathf.Clamp(l, Mathf.Abs(a - b) + a * .25f, (a + b) * .998f); goal = root + dir * l;
            var side = Vector3.ProjectOnPlane(hint, dir); side = side.sqrMagnitude < 1e-6f ? Vector3.ProjectOnPlane(Vector3.forward, dir).normalized : side.normalized; float k = (a * a - b * b + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, a * a - k * k)); var mid = root + dir * k + side * h; var front = leg ? side : -side;
            Set(upper, root, Along(mid - root, front)); Set(lower, mid, Along(goal - mid, front)); Set(end, goal, Turn[lower]); return goal;
        }
        static Quaternion Along(Vector3 down, Vector3 front) { var up = -down.normalized; return Quaternion.LookRotation(Vector3.ProjectOnPlane(front, up), up); }
    }
}
