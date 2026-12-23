using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Crates and barrels adrift at sea. The first ship to reach them takes the goods.</summary>
    public sealed partial class Flotsam : MonoBehaviour
    {
        [field: Unsaved] public ResourceKind Kind { get; private set; }
        public int Amount { get; private set; } public int Id { get; private set; }
        public bool Shown => model.activeSelf;
        Game game; GameObject model; [Unsaved] float phase; float warned;

        public void Setup(Game owner, ResourceKind kind, int amount) { game = owner; Id = game.NextThing(); Kind = kind; Amount = amount; model = game.Assets.Spawn("Flotsam", transform); phase = transform.position.x; transform.rotation = Quaternion.Euler(0, phase * 7, 0); }
        public void SetShown(bool shown) { if (model.activeSelf != shown) model.SetActive(shown); }

        public void Collect(Ship ship)
        {
            var player = ship.Owner; int got = Mathf.FloorToInt(ship.Stow(Kind, Amount)); if (got <= 0) { if (warned < game.Clock) game.Notify(player, "The hold is full. Unload it at your Hearth or a Dock."); warned = game.Clock + 20; return; }
            Amount -= got; ship.ShowCargo(); game.Popup(player, transform.position + Vector3.up * 6, $"+{got}{Balance.Unit(Kind)}", Kind, true); game.Notify(player, $"Your crew took {got} {Balance.NameOf(Kind)} on board."); game.Echo?.Left(this); if (Amount <= 0) Vanish();
        }
        void Vanish()
        {
            game.Flotsam.Remove(this); Sounds.At("crate", transform.position); if (Shown) game.Effects.Burst(transform.position + Vector3.up, new Color(.85f, .95f, 1), 14, 5); Destroy(gameObject);
        }

        void Update() { float t = Time.time + phase; model.transform.SetLocalPositionAndRotation(new Vector3(0, Mathf.Sin(t * 1.2f) * .2f, 0), Quaternion.Euler(Mathf.Sin(t * .9f) * 5, Mathf.Sin(t * .2f) * 20, Mathf.Sin(t * .7f + 1) * 6)); }
    }
}
