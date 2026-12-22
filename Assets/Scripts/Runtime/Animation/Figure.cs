using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    public readonly struct Bone { public readonly string Name; public readonly Vector3 At; public Bone(string name, float x, float y, float z) { Name = name; At = new Vector3(x, y, z); } }

    /// <summary>A model that bends: one skin and one joint for every bone. Joints are set in the space of the body, limbs hang straight down when nothing turns them.</summary>
    public sealed class Figure : MonoBehaviour
    {
        sealed class Cast { public Mesh Mesh; public Material[] Paint; public Bone[] Bones; public Matrix4x4[] Bind; }
        static readonly Dictionary<string, Cast> casts = new();
        Cast cast; Transform[] joints; public Vector3[] At { get; private set; } public Quaternion[] Turn { get; private set; } Vector3[] scale;
        public SkinnedMeshRenderer Skin { get; private set; }
        public Bone[] Bones => cast.Bones;
        public static bool Bends(string model) => Rigs.All.ContainsKey(model);

        static Cast CastOf(GameAssets assets, string model)
        {
            if (casts.TryGetValue(model, out var c) && c.Mesh) return c; var f = assets.Prefab(model).GetComponentInChildren<MeshFilter>(); var from = f.sharedMesh; var m = f.transform.localToWorldMatrix; var bones = Rigs.All[model];
            var mesh = new Mesh { name = model + " skin", hideFlags = HideFlags.DontSave, indexFormat = from.indexFormat }; var v = from.vertices; var n = from.normals; var uv = from.uv; var w = new BoneWeight[v.Length];
            for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]); n[i] = m.MultiplyVector(n[i]).normalized; w[i] = new BoneWeight { boneIndex0 = Mathf.Clamp(Mathf.RoundToInt(uv[i].x), 0, bones.Length - 1), weight0 = 1 }; }
            mesh.vertices = v; mesh.normals = n; mesh.colors32 = from.colors32; mesh.subMeshCount = from.subMeshCount; for (int i = 0; i < from.subMeshCount; i++) mesh.SetTriangles(from.GetTriangles(i), i); mesh.boneWeights = w;
            var bind = new Matrix4x4[bones.Length]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.Translate(-bones[i].At); mesh.bindposes = bind; mesh.RecalculateBounds(); mesh.UploadMeshData(false);
            return casts[model] = new Cast { Mesh = mesh, Paint = f.GetComponent<Renderer>().sharedMaterials, Bones = bones };
        }

        public static Figure Make(GameAssets assets, string model, Transform parent, Player owner = null)
        {
            var c = CastOf(assets, model); var go = new GameObject(model); go.transform.SetParent(parent, false); var f = go.AddComponent<Figure>(); f.cast = c; int n = c.Bones.Length; f.joints = new Transform[n]; f.At = new Vector3[n]; f.Turn = new Quaternion[n]; f.scale = new Vector3[n];
            for (int i = 0; i < n; i++) { var j = f.joints[i] = new GameObject(c.Bones[i].Name).transform; j.SetParent(go.transform, false); f.At[i] = c.Bones[i].At; f.Turn[i] = Quaternion.identity; f.scale[i] = Vector3.one; j.localPosition = f.At[i]; }
            var s = f.Skin = go.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = c.Mesh; s.bones = f.joints; s.sharedMaterials = c.Paint; s.quality = SkinQuality.Bone1; s.updateWhenOffscreen = false; s.skinnedMotionVectors = false; var b = c.Mesh.bounds; b.Expand(b.size.y * .7f + .6f); s.localBounds = b;
            if (owner != null) GameAssets.Tint(go, owner); return f;
        }

        public int Find(string name) { for (int i = 0; i < cast.Bones.Length; i++) if (cast.Bones[i].Name == name) return i; return -1; }
        public Vector3 Rest(int bone) => cast.Bones[bone].At;
        public Transform Joint(int bone) => joints[bone];
        public void Set(int bone, Vector3 at, Quaternion turn) { if (bone < 0) return; At[bone] = at; Turn[bone] = turn; }
        public void Size(int bone, Vector3 s) { if (bone < 0) return; scale[bone] = s; joints[bone].localScale = s; }
        /// <summary>Where a point of the resting model is now, when it hangs on this bone.</summary>
        public Vector3 On(int bone, Vector3 rest) => At[bone] + Turn[bone] * (rest - cast.Bones[bone].At);
        /// <summary>Lets a bone hang on another one and turns it.</summary>
        public void Hang(int bone, int on, Quaternion turn) { if (bone >= 0) Set(bone, On(on, Rest(bone)), Turn[on] * turn); }
        public void Commit() { for (int i = 0; i < joints.Length; i++) joints[i].SetLocalPositionAndRotation(At[i], Turn[i]); }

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
