using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>One mesh with a small bar over everyone who is wounded, selected or busy.</summary>
    public sealed class HealthBars : MonoBehaviour
    {
        public Game Game; public Controls Controls; public RtsCamera Rig;
        readonly List<Vector3> v = new(); readonly List<Color32> c = new(); readonly List<int> t = new(); Mesh mesh; MeshRenderer view;
        static readonly Color32 Dark = new(12, 11, 10, 205), Good = new(116, 168, 84, 255), Fair = new(206, 164, 66, 255), Bad = new(196, 58, 40, 255), Work = new(201, 168, 104, 255), Holy = new(222, 204, 146, 255);
        public int Count { get; private set; }

        void Start() { mesh = new Mesh { name = "Health Bars" }; mesh.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; view = gameObject.AddComponent<MeshRenderer>(); view.sharedMaterial = Game.Assets.Bars; view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        void LateUpdate()
        {
            v.Clear(); c.Clear(); t.Clear(); Count = 0; if (!Game.Running) return; var turn = Rig.transform.rotation; Vector3 right = turn * Vector3.right, up = turn * Vector3.up; float zoom = Mathf.Clamp(Rig.Distance / 90, .55f, 1.6f);
            foreach (var p in Game.Players) Draw(p); if (Game.Wild != null) Draw(Game.Wild);
            mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3000);

            void Draw(Player p)
            {
                foreach (var e in p.Entities)
                {
                    if (!e.Present || !e.Shown) continue; var b = e as Building; bool chosen = Controls.Selection.Contains(e); float extra = b ? !b.Complete ? b.Progress : p == Game.Human && b.Making != null ? b.MakeProgress : p == Game.Human && b.Queued > 0 ? b.TrainProgress : -1 : e is Monk { Converting: not null } m ? m.Conversion : -1;
                    if (e.Life > .995f && !chosen && extra < 0 || b && !b.Complete && extra < 0) continue;
                    float w = (b ? Mathf.Clamp(b.Foot.X * .9f, b.Info.Closes ? 2.2f : 3.4f, 9) : e is Ship ? 5.5f : 1.05f * Mathf.Max(1, e.Size / 1.4f)) * zoom, h = (b || e is Ship ? .4f : .2f) * zoom; var at = e.transform.position + Vector3.up * (b ? e.Height * 1.15f + 1.5f : e is Ship ? 13 : e.Height + .9f); Count++;
                    if (!b || b.Complete || e.Life < b.Progress * .85f) { Quad(at, w + h * .5f, h * 1.6f, 0, 1, Dark); Quad(at, w, h, 0, e.Life, e.Life > .6f ? Good : e.Life > .3f ? Fair : Bad); at += up * h * 1.9f; }
                    if (extra >= 0) { Quad(at, w + h * .5f, h * 1.3f, 0, 1, Dark); Quad(at, w, h * .7f, 0, extra, b ? Work : Holy); }
                }
            }
            void Quad(Vector3 at, float w, float h, float a, float b, Color32 color)
            {
                int i = v.Count; Vector3 l = at + right * ((a - .5f) * 2 * w), r = at + right * ((b - .5f) * 2 * w); v.Add(l - up * h); v.Add(l + up * h); v.Add(r + up * h); v.Add(r - up * h); for (int k = 0; k < 4; k++) c.Add(color); t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
        }
    }
}
