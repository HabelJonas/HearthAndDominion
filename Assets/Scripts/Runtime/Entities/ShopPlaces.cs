using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Where people work in the yard of a workshop, and what they look at. It has to fit the models in concept-art/source/civ_goods.py.</summary>
    public static class ShopPlaces
    {
        static Vector3 At(float x, float z) => new(x, 0, z);
        public static readonly Dictionary<string, (Vector3 stand, Vector3 view)[]> All = new()
        {
            ["GermanBakery"] = new[] { (At(3.1f, 5.1f), At(3.1f, 2.4f)), (At(-1.9f, 4.9f), At(-1.9f, 3.4f)), (At(-3.5f, 4.9f), At(-3.5f, 3.4f)) },
            ["GreekBakery"] = new[] { (At(3.1f, 5.1f), At(3.1f, 2.4f)), (At(-1.9f, 4.9f), At(-1.9f, 3.4f)), (At(-3.5f, 4.9f), At(-3.5f, 3.4f)) },
            ["GermanBrewery"] = new[] { (At(3.3f, 5.3f), At(3.3f, 3.4f)), (At(.6f, 5.3f), At(.6f, 3.4f)), (At(4.9f, 3.6f), At(3.3f, 3.4f)) },
            ["GreekBrewery"] = new[] { (At(3, 3.3f), At(3, 5.5f)), (At(-.6f, 5.2f), At(-.6f, 3.6f)), (At(.9f, 5.2f), At(.9f, 3.6f)) },
            ["GermanWeaver"] = new[] { (At(-3, 4.2f), At(-3, 2.4f)), (At(-.6f, 4.2f), At(-.6f, 2.4f)), (At(3.4f, 5.4f), At(3.4f, 4.1f)) },
            ["GreekWeaver"] = new[] { (At(-3, 4.2f), At(-3, 2.4f)), (At(-.6f, 4.2f), At(-.6f, 2.4f)), (At(3.4f, 5.4f), At(3.4f, 4.1f)) },
        };
    }
}
