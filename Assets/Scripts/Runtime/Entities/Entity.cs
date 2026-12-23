using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Something that belongs to a player or to the wild. Simulation runs in Tick, never in Update.</summary>
    public abstract partial class Entity : MonoBehaviour
    {
        [field: Unsaved] public Player Owner { get; private set; }
        protected Game Game { get; private set; }
        public abstract string Title { get; }
        public abstract float Sight { get; }
        public abstract float Size { get; }
        [field: Unsaved] public bool Shown { get; private set; } = true;
        public Transform Visual { get; private set; }

        // ---------- health ----------
        /// <summary>Health from 0 to 1, so better armor or masonry helps wounded people and buildings too.</summary>
        public float Life { get; protected set; } = 1;
        public abstract float MaxHealth { get; }
        public float Health => Life * MaxHealth;
        public bool Alive => Life > 0;
        /// <summary>Alive and standing in the world, not below deck.</summary>
        public virtual bool Present => Alive;
        public abstract UnitClass Class { get; }
        public abstract float Armor(bool arrow);
        public float HurtAt { get; private set; } = -99;
        public Entity HurtBy { get; private set; }
        /// <summary>Distance from a point to the closest side.</summary>
        public abstract float Distance(Vector3 p);

        public void Hurt(float damage, Entity by)
        {
            if (!Present || damage <= 0) return; HurtAt = Game.Clock; if (by) HurtBy = by; Life -= damage / MaxHealth; if (Life < .0001f) { Life = 0; Game.Died(this, by); return; }
            OnHurt(by); Game.Alarm(this, by);
        }
        /// <summary>Goes away without a fight.</summary>
        internal void Vanish() => Life = 0;
        public virtual void Heal(float health) { if (Alive) Life = Mathf.Min(1, Life + health / MaxHealth); }
        protected virtual void OnHurt(Entity by) { }
        /// <summary>Called once when it is over, before the object goes away.</summary>
        public virtual void Fall() { }
        /// <summary>Called once after loading, when everything knows its values again: puts right what one can see.</summary>
        public virtual void Restored() { }

        /// <summary>A running number, the same in every match with the same seed.</summary>
        public int Id { get; private set; }
        public void Attach(Game game, Player owner) { Game = game; Owner = owner; Id = game.NextId(); Visual = new GameObject("Visual").transform; Visual.SetParent(transform, false); }
        public virtual void ChangeOwner(Player owner) { GameAssets.Tint(Visual.gameObject, owner, Owner); Owner = owner; }
        public abstract void Tick(float dt);
        public virtual void UpdateSeen(bool visibleNow) => SetShown(visibleNow);
        protected void SetShown(bool shown) { if (shown == Shown) return; Shown = shown; Visual.gameObject.SetActive(shown); }

        /// <summary>The clickable box in local space: the body of the thing, without piers, flags and yards.</summary>
        protected abstract Bounds Body { get; }
        public float Height => Body.max.y;
        public bool Hit(Ray ray, out float distance)
        {
            var local = new Ray(transform.InverseTransformPoint(ray.origin), transform.InverseTransformDirection(ray.direction)); return Body.IntersectRay(local, out distance);
        }
    }


    public static class EntityExtensions
    {
        /// <summary>Destroyed objects and dead people are both gone.</summary>
        public static bool Here(this Entity e) => e && e.Present;
    }
}
