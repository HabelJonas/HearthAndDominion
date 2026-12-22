using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Height of every building and where its smoke rises. Written by concept-art/source/model_points.py.</summary>
    public static class ModelPoints
    {
        public static readonly Dictionary<string, (float Height, Vector3[] Smoke)> All = new()
        {
            ["GermanHearth1"] = (10.8f, new Vector3[] { new(-0.4f, 10.9f, -5.8f), new(-5.8f, 5.5f, 3.4f) }),
            ["GermanHearth2"] = (21.8f, new Vector3[] { new(-0.2f, 14.6f, -6.2f), new(-5.6f, 6.9f, 3.4f) }),
            ["GermanHearth3"] = (30.0f, new Vector3[] { new(-5.8f, 8.2f, 3.6f) }),
            ["GermanHouse1"] = (8.7f, new Vector3[] { new(-1.9f, 8.9f, -1.3f) }),
            ["GermanHouse2"] = (11.8f, new Vector3[] { new(-1.9f, 12.0f, -1.5f) }),
            ["GermanWell"] = (5.9f, new Vector3[] {  }),
            ["GermanStorehouse"] = (8.5f, new Vector3[] {  }),
            ["GermanFarm"] = (6.0f, new Vector3[] {  }),
            ["GermanFisherHut"] = (6.2f, new Vector3[] {  }),
            ["GermanForesterLodge"] = (7.8f, new Vector3[] {  }),
            ["GermanHunterLodge"] = (7.6f, new Vector3[] {  }),
            ["GermanWorkshop"] = (10.0f, new Vector3[] {  }),
            ["GermanLookout"] = (15.6f, new Vector3[] {  }),
            ["GermanBarracks"] = (17.1f, new Vector3[] { new(4.2f, 12.4f, -3.6f) }),
            ["GermanArcheryRange"] = (10.8f, new Vector3[] { new(4.8f, 8.9f, -3.8f) }),
            ["GermanStable"] = (8.1f, new Vector3[] {  }),
            ["GermanSmithy"] = (10.8f, new Vector3[] { new(2.6f, 7.1f, -2.7f) }),
            ["GermanTemple"] = (21.5f, new Vector3[] {  }),
            ["GermanDock"] = (9.6f, new Vector3[] {  }),
            ["GreekHearth1"] = (9.5f, new Vector3[] { new(-5.8f, 5.5f, 3.4f) }),
            ["GreekHearth2"] = (10.8f, new Vector3[] { new(-5.8f, 7.1f, 3.6f) }),
            ["GreekHearth3"] = (12.9f, new Vector3[] { new(-5.8f, 8.5f, 4.0f) }),
            ["GreekHouse1"] = (3.5f, new Vector3[] {  }),
            ["GreekHouse2"] = (8.3f, new Vector3[] {  }),
            ["GreekWell"] = (5.7f, new Vector3[] {  }),
            ["GreekStorehouse"] = (6.8f, new Vector3[] {  }),
            ["GreekFarm"] = (3.2f, new Vector3[] {  }),
            ["GreekFisherHut"] = (3.6f, new Vector3[] {  }),
            ["GreekForesterLodge"] = (3.7f, new Vector3[] {  }),
            ["GreekHunterLodge"] = (5.1f, new Vector3[] {  }),
            ["GreekWorkshop"] = (6.3f, new Vector3[] {  }),
            ["GreekLookout"] = (15.2f, new Vector3[] {  }),
            ["GreekBarracks"] = (7.8f, new Vector3[] {  }),
            ["GreekArcheryRange"] = (5.6f, new Vector3[] {  }),
            ["GreekStable"] = (5.8f, new Vector3[] {  }),
            ["GreekSmithy"] = (6.8f, new Vector3[] { new(2.6f, 7.1f, -2.7f) }),
            ["GreekTemple"] = (10.4f, new Vector3[] {  }),
            ["GreekDock"] = (7.0f, new Vector3[] {  }),
            ["Palatinate"] = (22.1f, new Vector3[] {  }),
            ["Corvey"] = (24.2f, new Vector3[] {  }),
            ["Marksburg"] = (28.4f, new Vector3[] {  }),
            ["Kontor"] = (14.2f, new Vector3[] {  }),
            ["Armoury"] = (17.8f, new Vector3[] {  }),
            ["CologneCathedral"] = (30.2f, new Vector3[] {  }),
            ["AachenCathedral"] = (25.5f, new Vector3[] {  }),
            ["SwanCastle"] = (33.9f, new Vector3[] {  }),
            ["Agora"] = (8.1f, new Vector3[] {  }),
            ["Delphi"] = (14.3f, new Vector3[] {  }),
            ["LionGate"] = (14.7f, new Vector3[] {  }),
            ["Pharos"] = (33.3f, new Vector3[] {  }),
            ["Parthenon"] = (14.8f, new Vector3[] {  }),
            ["Theatre"] = (7.9f, new Vector3[] {  }),
            ["Colossus"] = (34.2f, new Vector3[] {  }),
            ["ZeusOlympia"] = (14.8f, new Vector3[] {  }),
        };
    }
}
