using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The flag: where people go who have just been trained here.</summary>
    public sealed partial class Building
    {
        /// <summary>A source where they work, a building where they help, or just a place.</summary>
        public ResourceNode RallyNode; public Building RallyTo; public Vector3? RallyPoint;
        public Vector3? Flag => RallyTo.Here() ? RallyTo.Doorstep : RallyNode ? RallyNode.transform.position : RallyPoint;
        public void PlantFlag(ResourceNode node, Vector3? at, Building to) { RallyNode = node; RallyTo = to; RallyPoint = at; }

        /// <summary>What the flag means for new people, as the end of a sentence. Null: they just walk there.</summary>
        public string FlagText
        {
            get
            {
                bool folk = Trains.Contains(UnitKind.Villager); if (folk && RallyNode && RallyNode.Amount > 0) return Balance.NameOf(RallyNode.Kind) is var n && RallyNode.Owner ? $"work at the {RallyNode.Owner.Title}" : $"gather {n}"; if (!RallyTo.Here()) return null; string there = RallyTo.Title;
                return folk && !RallyTo.Complete ? $"help to build the {there}" : folk && RallyTo.Life < .995f ? $"repair the {there}" : (folk || Trains.Contains(UnitKind.Monk)) && RallyTo.Complete && RallyTo.Info.Prayers ? $"pray in the {there}" : !folk && RallyTo.Complete && RallyTo.Info.Walk > 0 ? "climb the wall if they can shoot" : folk && RallyTo.Kind == BuildingKind.ForesterLodge ? "plant and fell trees at the Forester" : null;
            }
        }

        /// <summary>Somebody has come from far away, and does what everyone does who is trained here. Without a flag they come to the door.</summary>
        internal void Receive(Villager v) { if (Flag != null) SendOff(v); if (v.Task == VillagerTask.Idle) v.MoveTo(Doorstep); }
        /// <summary>Somebody new steps out and sees the flag.</summary>
        void SendOff(Unit unit)
        {
            if (unit is Villager v && RallyNode && RallyNode.Amount > 0 && v.Gather(RallyNode)) return;
            if (RallyTo.Here() && (unit is Villager helper ? helper.Help(RallyTo) : unit is Monk o && RallyTo.OpensForPrayer ? o.Pray(RallyTo) : RallyTo.Complete && RallyTo.Info.Walk > 0 && unit.CanMan && new Errand { Deed = Deed.Man, Who = RallyTo, At = RallyTo.transform.position }.Start(unit, Game))) return;
            var at = Flag; if (unit is Villager w) { if (at is { } p) w.MoveTo(p); } else if (unit is Monk m) { if (at is { } p) m.MoveTo(p); else if (Info.Prayers) m.Pray(this); }
            else if (unit is Fighter f) { if (at is { } p) f.AttackMove(p); else f.MoveTo(Doorstep + (Doorstep - transform.position).normalized * (3 + unit.Id % 3 * 2) + transform.right * ((unit.Id / 3 % 5 - 2) * 2.2f)); }
        }
    }
}
