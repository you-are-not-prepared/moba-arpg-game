using System;
using Moba.Abilities;
using Moba.Items;
using UnityEngine;
using UnityEngine.AI;

namespace Moba.Objectives
{
    public enum WaygateNotice : byte { Started, Interrupted, Arrived, NotReady }

    // Travelling from base to an outpost the team holds (Frontier, game#107): the hero stands still in its base for
    // `ChannelSeconds`, then appears at the outpost; `CooldownSeconds` before the next time. Moving, attacking, casting,
    // dying, being stunned or losing the outpost ends it (with no cooldown). Both teams see a ring where the hero will
    // land. Runs on the server (or offline); added to a hero the first time it travels.
    [DisallowMultipleComponent]
    public class Waygate : MonoBehaviour
    {
        public const float ChannelSeconds = 3f;
        public const float CooldownSeconds = 20f;

        // (hero, what happened, seconds or the spot) on the server or offline; on a client for its own hero only.
        public static event Action<Unit, WaygateNotice, float> Noticed;

        Unit _unit;
        Outpost _outpost;
        int _spot;
        Vector3 _start, _landing;
        float _arriveAt, _readyAt, _exposed;
        int _startLook, _landLook;

        public static bool IsTravelling(Unit unit) => unit != null && unit.TryGetComponent(out Waygate w) && w._outpost != null;

        public static float CooldownLeft(Unit unit) =>
            unit != null && unit.TryGetComponent(out Waygate w) ? Mathf.Max(0f, w._readyAt - Time.time) : 0f;

        // Whether a hero could set off now, cooldown aside: alive and in its own base (the shop's reach).
        public static bool InBase(Unit unit)
        {
            if (unit == null || !unit.IsAlive) return false;
            Shop shop = Shop.ForTeam(unit.team);
            return shop != null && shop.CanUse(unit);
        }

        // Sets off for the outpost at a spot. Nothing happens unless the hero is in base and its team holds it.
        public static bool TryTravel(HeroController hero, int spot)
        {
            Unit unit = hero.Unit;
            Outpost outpost = Outpost.AtSpot(spot);
            if (outpost == null || outpost.Holder != unit.team || !InBase(unit)) return false;
            if (Stun.IsStunned(unit) || Channel.IsChanneling(unit) || Leap.IsLeaping(unit)) return false;
            if (!unit.TryGetComponent(out Waygate gate))
            {
                gate = unit.gameObject.AddComponent<Waygate>();
                gate._unit = unit;
            }
            if (gate._outpost != null) return gate._outpost == outpost;
            if (Time.time < gate._readyAt)
            {
                Raise(unit, WaygateNotice.NotReady, gate._readyAt - Time.time);
                return false;
            }
            hero.Stop();
            gate.Begin(outpost, spot);
            return true;
        }

        void Begin(Outpost outpost, int spot)
        {
            _outpost = outpost;
            _spot = spot;
            _start = transform.position;
            _arriveAt = Time.time + ChannelSeconds;
            _exposed = _unit.ExposedUntil;
            // On the side of the outpost that faces the hero's base.
            Vector3 at = outpost.transform.position, home = _start - at;
            home.y = 0f;
            _landing = at + home.normalized * 2.5f;
            if (NavMesh.SamplePosition(_landing, out NavMeshHit hit, 3f, NavMesh.AllAreas)) _landing = hit.position;
            _startLook = WorldLook.Show(WorldLookKind.Ring, DamageType.Air, _unit, null, _start, _start, 1.2f, ChannelSeconds);
            _landLook = WorldLook.Show(WorldLookKind.Ring, DamageType.Air, _unit, null, _landing, _landing, 1.2f, ChannelSeconds);
            Raise(_unit, WaygateNotice.Started, ChannelSeconds);
        }

        void Update()
        {
            if (_outpost == null) return;
            Vector3 moved = transform.position - _start;
            moved.y = 0f;
            if (!_unit.IsAlive || _outpost.Holder != _unit.team || moved.magnitude > 0.5f || _unit.ExposedUntil > _exposed
                || Stun.IsStunned(_unit) || Fear.Has(_unit))
            {
                End(WaygateNotice.Interrupted, 0f);
                return;
            }
            if (Time.time < _arriveAt) return;
            if (TryGetComponent(out NavMeshAgent agent) && agent.enabled) agent.Warp(_landing);
            transform.position = _landing;
            if (TryGetComponent(out Net.NetworkHero networkHero)) networkHero.JumpOnClients();
            _readyAt = Time.time + CooldownSeconds;
            End(WaygateNotice.Arrived, _spot);
        }

        void End(WaygateNotice notice, float value)
        {
            _outpost = null;
            WorldLook.End(_startLook);
            WorldLook.End(_landLook);
            Raise(_unit, notice, value);
        }

        // Also called by NetworkHero on the client whose hero it is.
        public static void Raise(Unit unit, WaygateNotice notice, float value) => Noticed?.Invoke(unit, notice, value);
    }
}
