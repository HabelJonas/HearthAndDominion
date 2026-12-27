using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Where people work in the yard of a workshop, and what they look at. It has to fit the models in concept-art/source/civ_goods.py and how plots.py fits them on their squares.</summary>
    public static class ShopPlaces
    {
        static Vector3 At(float x, float z) => new(x, 0, z);
        public static readonly Dictionary<string, (Vector3 stand, Vector3 view)[]> All = new()
        {
            ["GermanBakery"] = new[] { (At(3.22f, 4.8f), At(3.22f, 2.1f)), (At(-1.98f, 4.6f), At(-1.98f, 3.1f)), (At(-3.64f, 4.6f), At(-3.64f, 3.1f)) },
            ["GreekBakery"] = new[] { (At(3.22f, 4.8f), At(3.22f, 2.1f)), (At(-1.98f, 4.6f), At(-1.98f, 3.1f)), (At(-3.64f, 4.6f), At(-3.64f, 3.1f)) },
            ["GermanBrewery"] = new[] { (At(3.18f, 4.68f), At(3.18f, 2.97f)), (At(.58f, 4.68f), At(.58f, 2.97f)), (At(4.73f, 3.15f), At(3.18f, 2.97f)) },
            ["GreekBrewery"] = new[] { (At(2.9f, 2.88f), At(2.9f, 4.86f)), (At(-.58f, 4.59f), At(-.58f, 3.15f)), (At(.87f, 4.59f), At(.87f, 3.15f)) },
            ["GermanWeaver"] = new[] { (At(-3f, 3.85f), At(-3f, 2.16f)), (At(-.6f, 3.85f), At(-.6f, 2.16f)), (At(3.4f, 4.98f), At(3.4f, 3.75f)) },
            ["GreekWeaver"] = new[] { (At(-3f, 3.85f), At(-3f, 2.16f)), (At(-.6f, 3.85f), At(-.6f, 2.16f)), (At(3.4f, 4.98f), At(3.4f, 3.75f)) },
        };
    }
}
