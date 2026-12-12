using System.Collections.Generic;
using System.Linq;
using Moba.Abilities;
using Moba.Items;
using UnityEngine;

namespace Moba.Objectives
{
    // The Reliquary's reward (game#51): each hero on the opening team is offered three mods, drawn at random from
    // the shop's mods that suit at least one of their spells (all mods if fewer than three do), and takes one for
    // free whenever they like. Picks wait while the inventory is full; several openings queue up. Bots take the
    // first. Decided on the server; NetworkHero sends the current offer to clients, who choose through it.
    [DisallowMultipleComponent]
    public class RelicPicks : MonoBehaviour
    {
        public const int Choices = 3;

        readonly List<ModDefinition[]> _offers = new();
        HeroController _hero;
        // Game-server clients: the server's current offer and how many are waiting.
        ModDefinition[] _remoteOffer;
        int _remotePending;

        // Goes up whenever a hero gets this component, so the HUD and NetworkHero look it up only then.
        public static int Created { get; private set; }

        public ModDefinition[] Current => Net.NetSession.IsRemoteClient ? _remoteOffer : _offers.Count > 0 ? _offers[0] : null;
        public int Pending => Net.NetSession.IsRemoteClient ? _remotePending : _offers.Count;

        void Awake()
        {
            _hero = GetComponent<HeroController>();
            Created++;
        }

        // `cached` stays as it is until a RelicPicks has been added somewhere since `seen`.
        public static RelicPicks Find(Component hero, ref RelicPicks cached, ref int seen)
        {
            if (cached != null || hero == null || seen == Created) return cached;
            seen = Created;
            hero.TryGetComponent(out cached);
            return cached;
        }

        public static RelicPicks Of(HeroController hero) =>
            hero == null ? null : hero.TryGetComponent(out RelicPicks picks) ? picks : hero.gameObject.AddComponent<RelicPicks>();

        // Server (or offline): a new offer for `hero`.
        public static void Offer(HeroController hero)
        {
            if (hero == null || Net.NetSession.IsRemoteClient) return;
            ModDefinition[] offer = Draw(hero);
            if (offer.Length == 0) return;
            RelicPicks picks = Of(hero);
            picks._offers.Add(offer);
            if (hero.TryGetComponent(out Bots.BotBrain _)) picks.Choose(0);
        }

        // Takes option `index` of the current offer. Returns null, or why it couldn't.
        public string Choose(int index)
        {
            ModDefinition[] offer = Current;
            if (offer == null || index < 0 || index >= offer.Length) return null;
            if (!TryGetComponent(out Inventory inventory)) return null;
            if (inventory.IsFull) return "Inventory is full: make room to take the mod.";
            if (Net.NetSession.IsRemoteClient)
            {
                _hero.Remote?.SendRelicPick(index);
                return null;
            }
            inventory.Set(inventory.FirstEmptySlot(), offer[index]);
            _offers.RemoveAt(0);
            return null;
        }

        public void SetFromServer(ModDefinition[] offer, int pending)
        {
            _remoteOffer = offer;
            _remotePending = pending;
        }

        static ModDefinition[] Draw(HeroController hero)
        {
            Shop shop = Shop.ForTeam(hero.Unit.team);
            if (shop == null || shop.catalog == null) return System.Array.Empty<ModDefinition>();
            List<ModDefinition> mods = shop.catalog.items.OfType<ModDefinition>().ToList();
            AbilityCaster caster = hero.Abilities;
            List<ModDefinition> fits = mods.Where(mod =>
            {
                for (int s = 0; s < AbilityCaster.SlotCount; s++)
                    if (caster.GetSlot(s).ability != null && mod.Supports(caster.GetSlot(s).ability)) return true;
                return false;
            }).ToList();
            List<ModDefinition> pool = fits.Count >= Choices ? fits : mods;
            var offer = new List<ModDefinition>();
            while (offer.Count < Choices && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                offer.Add(pool[i]);
                pool = pool.Where((_, k) => k != i).ToList();
            }
            return offer.ToArray();
        }
    }
}
