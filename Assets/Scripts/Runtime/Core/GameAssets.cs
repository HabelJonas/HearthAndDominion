using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>All models and materials the game spawns. Filled by the "Hearth and Dominion" editor menu.</summary>
    [CreateAssetMenu(menuName = "Hearth and Dominion/Game Assets")]
    public sealed class GameAssets : ScriptableObject
    {
        public GameObject[] Models; public Material Paint, Ground, Grass, Foliage, Sea, Overlay, Ghost, Zone, Bars, Wake, Cloud, Flakes;
        Dictionary<string, GameObject> byName;
        public bool Has(string model) { byName ??= Models.Where(m => m).ToDictionary(m => m.name); return byName.ContainsKey(model); }

        public GameObject Prefab(string model) => Has(model) ? byName[model] : null;

        public GameObject Spawn(string model, Transform parent, Player owner = null)
        {
            if (!Has(model)) { Debug.LogError($"Model '{model}' is missing from the game assets."); return new GameObject(model); }
            var go = Instantiate(byName[model], parent, false); go.name = model; if (owner != null) Tint(go, owner); return go;
        }

        /// <summary>Paints a model in the colour of its owner, also when it changes sides.</summary>
        public static void Tint(GameObject go, Player owner, Player before = null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] && m[i].HasProperty("_TeamColor")) m[i] = owner.TeamMaterial(before?.Plain(m[i]) ?? m[i]); r.sharedMaterials = m; }
        }
    }
}
