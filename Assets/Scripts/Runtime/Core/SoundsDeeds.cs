using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What people and things do: work, blows, shots, and everything that falls.</summary>
    public sealed partial class Sounds
    {
        /// <summary>The tool of a villager strikes.</summary>
        public static void Work(Act act, ResourceNode node, Building site, Vector3 at)
        {
            string name = act switch { Act.Hammer => site && site.OfStone && Random.value < .6f ? "chisel" : "hammer", Act.Hoe => "hoe", Act.Scythe => "scythe", Act.Fish => "cast", Act.Haul => "bucket", Act.Butcher => "cut", Act.Berries => "berries", Act.Mine => node && node.Kind == ResourceKind.Gold ? "gold" : "pick", Act.Chop or Act.Split => "chop", Act.Bake => "bake", Act.Knead => "knead", Act.Stir => "stir", Act.Tread => "tread", Act.Weave => "weave", Act.Shear => "shear", _ => null }; if (name != null) At(name, at);
        }
        /// <summary>A load is put down at the store. The bundles have the names of their models: LoadWood, LoadFood ...</summary>
        public static void Stored(string load, Vector3 at, float wait = 0) => At("store" + load[4..].ToLowerInvariant(), at, 1, wait);

        /// <summary>Iron on iron, on a shield, on wood or stone, the teeth of a wolf or the head of a ram.</summary>
        public static void Blow(Unit from, Entity t, bool charge)
        {
            if (!current) return; var house = t as Building; var at = house ? house.Foot.Edge(from.transform.position, 0) : t.transform.position; if (from is Animal a) { At(a.Animal_ == AnimalKind.Wolf ? "bite" : "hit", at); return; } if (from.Class == UnitClass.Siege) { At("ram", at); return; }
            if (from.Class == UnitClass.Myth) { At(from.Info.Legs == 0 ? "breath" : "bellow", at, .7f); At("hit", at); return; } if (charge) At("lance", at); if (house) { At(from is Villager || !house.OfStone ? "chop" : Random.value < .6f ? "sword" : "pick", at); return; }
            bool armored = t is Unit { IsSoldier: true } and not { Class: UnitClass.Ranged }; float roll = Random.value; At(!armored || roll > .86f ? "hit" : roll < .26f ? "shield" : roll < .6f && Game.LookOf(from) == CivKind.Greeks ? "bronze" : roll < .78f ? "sword" : "scrape", at);
        }

        /// <summary>An arrow, a bolt, a stone or a pot of fire starts.</summary>
        public static void Shot(string model, Entity by, Vector3 from)
        {
            if (!current) return; switch (model)
            {
                case "Boulder": At("catapult", from); break; case "BallistaBolt": At("ballista", from); break; case "FirePot": At(by is Building ? "flame" : "catapult", from); At("flame", from, .8f); break; case "Flame": At("bow", from, .8f); At("flame", from); break;
                case "FireArrow": At("flame", from, .35f); goto default;
                default: At(by is Unit { Kind: UnitKind.Archer } u && Game.LookOf(u) == CivKind.Germans ? "crossbow" : "bow", from); break;
            }
        }
        public static void Landed(string model, Vector3 at) => At(model switch { "Boulder" => "boulder", "FirePot" => "firepot", _ => "arrowhit" }, at, model == "BallistaBolt" ? 1.7f : 1);

        /// <summary>Somebody dies or something breaks down.</summary>
        public static void Fallen(Entity e)
        {
            if (!current || !e.Shown) return; var at = e.transform.position; if (e is Building b) { At(b.OfStone ? "fallstone" : "fallwood", at, Mathf.Clamp(b.Info.Radius / 8, .55f, 1.1f)); if (b.Owner == Game.Current.Human && b.IsWall) Cry(b.Info.Part switch { WallPart.Gate => "gate", WallPart.Tower => "tower", _ => "wall" }, .7f, 25); return; }
            if (e is Ship) { At("sink", at); return; } if (Game.Current.Swims(at)) { At("drown", at); return; } if (e is Animal a) { At(CallOf(a), at); return; } var u = (Unit)e; if (u.Class == UnitClass.Myth) { At(RoarOf(u), at, .8f); return; } if (u.Class == UnitClass.Siege) At("shatter", at); else if (u.Class == UnitClass.Cavalry) At("horsefall", at); Say(u, 0, "die");
        }

        public static void Bless(Player by, Blessing kind, Vector3 at)
        {
            var g = Game.Current; if (!current || !g || !g.Running) return; bool mine = by == g.Human, seen = g.Fog.IsVisible(at); switch (kind)
            {
                case Blessing.Thunder: for (int i = 0; i < 3; i++) if (seen) At("thunder", at, 1 - i * .15f, i * .24f); else if (mine) Here("thunder", .4f, i * .24f); break; case Blessing.Storm: if (seen) At("storm", at); else if (mine) Here("storm", .5f); break;
                default: if (mine) Here(kind.ToString().ToLowerInvariant()); else Here("notice"); break;
            }
        }
        /// <summary>The mood of the own people has changed: a merry round of the tavern, or a sigh.</summary>
        public static void Mood(int level, bool worse) { if (!current) return; if (level > 0) Here("merry"); else if (worse) Here("sullen"); }
        /// <summary>A patron has heard the prayers: the bells of the church, or a lyre.</summary>
        public static void Patron(Player by) { if (current && by == Game.Current.Human) Here("patron" + PeopleOf(by)); }
        /// <summary>Danger: the horn or the salpinx of the own people, and the crier. Wild animals only growl, and for a fire the bell rings.</summary>
        public static void Alarm(Vector3 at, Peril peril) { if (!current) return; if (peril == Peril.Beasts) { Here("notice"); Here("growl", .8f, .1f); return; } if (peril == Peril.Fire) { if (!current.Rarely("fire", 12)) return; Here("firebell" + PeopleOf(Game.Current.Human)); Cry("fire", .9f, 20); return; } Here("alarm" + PeopleOf(Game.Current.Human)); Cry("alarm", 1.4f, 18); }
        /// <summary>The match is over.</summary>
        public static void End(bool won) { MusicPlayer.Hush(won ? 8 : 6.5f); Here(won ? "victory" : "defeat"); Cry(won ? "victory" : "defeat", won ? 2.5f : 3.5f); }
    }
}
