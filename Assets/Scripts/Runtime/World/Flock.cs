using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The sheep of a weaver: one holds still to be shorn, the other one grazes in the yard, looks up and hops a few steps on. Nothing in the rules depends on them.</summary>
    public sealed class Flock : MonoBehaviour
    {
        sealed class Sheep { public Transform Body, Up, Down; public Rect Yard; public Vector3 To; public float Wait, Hop; }
        Sheep[] sheep;
        /// <summary>Where the sheep stands that is being shorn. Fits ShopPlaces.</summary>
        public static readonly Vector3 Shorn = new(3.4f, 0, 3.75f);

        public static void Graze(Transform yard, GameAssets assets)
        {
            var f = new GameObject("Flock").AddComponent<Flock>(); f.transform.SetParent(yard, false); f.sheep = new[] { f.Add(assets, Shorn, 90, default), f.Add(assets, new(4.3f, 0, 1.4f), 200, new(3.7f, .7f, 1.3f, 1.4f)) };
        }
        Sheep Add(GameAssets assets, Vector3 at, float turn, Rect room)
        {
            var body = new GameObject("Sheep").transform; body.SetParent(transform, false); body.localPosition = at; body.localRotation = Quaternion.Euler(0, turn, 0); body.localScale = Vector3.one * Random.Range(1.14f, 1.3f); var s = new Sheep { Body = body, Up = assets.Spawn("Sheep", body).transform, Down = assets.Spawn("SheepGrazing", body).transform, Yard = room, To = at, Wait = Random.Range(1f, 6f) }; Bow(s, room.width > 0); return s;
        }
        static void Bow(Sheep s, bool on) { s.Up.gameObject.SetActive(!on); s.Down.gameObject.SetActive(on); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            foreach (var s in sheep)
            {
                float breath = 1 + Mathf.Sin(Time.time * 2.1f + s.Body.localScale.x * 40) * .012f; s.Up.localScale = s.Down.localScale = new(breath, 1, breath); if (s.Yard.width <= 0) continue; var gap = s.To - s.Body.localPosition; gap.y = 0;
                if (gap.magnitude > .08f)
                {
                    var way = Quaternion.LookRotation(gap); s.Body.localRotation = Quaternion.RotateTowards(s.Body.localRotation, way, 170 * dt); if (Quaternion.Angle(s.Body.localRotation, way) > 25) continue; s.Hop += dt * 2.3f; var p = Vector3.MoveTowards(s.Body.localPosition, s.To, .62f * dt); p.y = Mathf.Abs(Mathf.Sin(s.Hop * Mathf.PI)) * .09f; s.Body.localPosition = p; continue;
                }
                if (s.Body.localPosition.y > 0) { var p = s.Body.localPosition; p.y = 0; s.Body.localPosition = p; }
                if ((s.Wait -= dt) > 0) continue; if (s.Down.gameObject.activeSelf) { Bow(s, false); s.Wait = Random.Range(.8f, 2.5f); if (Random.value < .6f) s.To = new(Random.Range(s.Yard.xMin, s.Yard.xMax), 0, Random.Range(s.Yard.yMin, s.Yard.yMax)); } else { Bow(s, true); s.Wait = Random.Range(3f, 9f); }
            }
        }
    }
}
