using System;
using System.Collections.Generic;
using Bifrost.ConstEnum;
using HarmonyLib;
using Mimic.Actors;
using ReluProtocol;
using ReluProtocol.Enum;

namespace Infection.Plugin
{
    [HarmonyPatch(typeof(DungeonRoom), "OnAllMemberEntered")]
    internal static class DungeonStartPatch
    {
        private static void Postfix(DungeonRoom __instance) => InfectionMod.Guard(() => HostSession.Begin(__instance));
    }

    /// <summary>One check decides sight, attacks and grabs for everyone, so both target rules live here.</summary>
    [HarmonyPatch(typeof(VActor), nameof(VActor.IsValidTarget), typeof(HitTargetType), typeof(VActor))]
    internal static class TargetPatch
    {
        private static void Postfix(VActor __instance, HitTargetType type, VActor actor, ref bool __result)
        {
            var rules = HostSession.Active;
            if (rules == null || !(actor is VPlayer victim)) return;
            if (__result)
            {
                if (rules.MonstersIgnore(victim.SteamID) && GameAccess.IsMonster(__instance)) __result = false;
            }
            else if (type == HitTargetType.Enemy && victim.IsAliveStatus() && victim.UntargetReason == 0 && victim.HarmRestrictedToActorID == 0
                     && GameAccess.Source(__instance) is VPlayer attacker)
            {
                __result = rules.AllowsPlayerDamage(attacker.SteamID, victim.SteamID);
            }
        }
    }

    [HarmonyPatch(typeof(StatManager), "OnDamaged")]
    internal static class DamagePatch
    {
        private static bool Prefix(VCreature ____self, StatManager __instance, ref ApplyDamageArgs args)
        {
            var rules = HostSession.Active;
            if (rules == null || !(____self is VPlayer victim)) return true;
            var source = GameAccess.Source(args.Attacker);
            if (source is VPlayer attacker)
                return attacker == victim || rules.AllowsPlayerDamage(attacker.SteamID, victim.SteamID);
            if (!GameAccess.IsMonster(source)) return true;

            long limited = rules.LimitMonsterDamage(victim.SteamID, __instance.GetCurrentHP(), args.Damage);
            if (limited != args.Damage)
                args = new ApplyDamageArgs(args.Attacker, args.Victim, args.MutableStatChangeCause, limited, args.GrogyValue,
                    args.SkillMasterID, args.SkillSequenceID, args.HitType, args.SkillName);
            return true;
        }
    }

    /// <summary>Catches monster harm that skips OnDamaged: contamination and direct health loss.</summary>
    [HarmonyPatch(typeof(StatManager), nameof(StatManager.AddMutableStat))]
    internal static class StatPatch
    {
        private static void Prefix(VCreature ____self, StatManager __instance, MutableStatType type, ref long delta, VActor occuredActor)
        {
            var rules = HostSession.Active;
            if (rules == null || !(____self is VPlayer victim)) return;
            if (!MonsterContamination.InProgress && !GameAccess.IsMonster(occuredActor)) return;
            if (type == MutableStatType.HP && delta < 0)
                delta = -rules.LimitMonsterDamage(victim.SteamID, __instance.GetCurrentHP(), -delta);
            else if (type == MutableStatType.Conta && delta > 0)
                delta = rules.LimitMonsterDamage(victim.SteamID,
                    GameAccess.MaxContamination - __instance.GetCurrentConta(), delta);
        }
    }

    /// <summary>The game drops the attacker when it adds contamination, so remember whether it is a monster.</summary>
    internal static class MonsterContamination
    {
        private static int _depth;
        internal static bool InProgress => _depth > 0;

        internal static void Enter(VActor? source, out bool entered)
        {
            entered = GameAccess.IsMonster(source);
            if (entered) _depth++;
        }

        internal static void Exit(bool entered)
        {
            if (entered) _depth--;
        }
    }

    [HarmonyPatch(typeof(SkillController), nameof(SkillController.Update))]
    internal static class SkillContaminationPatch
    {
        private static void Prefix(VCreature ____self, out bool __state) => MonsterContamination.Enter(____self, out __state);
        private static void Finalizer(bool __state) => MonsterContamination.Exit(__state);
    }

    [HarmonyPatch(typeof(FieldSkillObject), "ProcessMutableValue")]
    internal static class AreaContaminationPatch
    {
        private static void Prefix(FieldSkillObject __instance, out bool __state) => MonsterContamination.Enter(__instance, out __state);
        private static void Finalizer(bool __state) => MonsterContamination.Exit(__state);
    }

    [HarmonyPatch(typeof(VProjectileObject), nameof(VProjectileObject.OnHit))]
    internal static class ProjectileContaminationPatch
    {
        private static void Prefix(VProjectileObject __instance, out bool __state) => MonsterContamination.Enter(__instance, out __state);
        private static void Finalizer(bool __state) => MonsterContamination.Exit(__state);
    }

    /// <summary>Spectators see the copied name while the mimic is disguised.</summary>
    [HarmonyPatch(typeof(GameMainBase), nameof(GameMainBase.ResolveNickName), typeof(ProtoActor), typeof(string))]
    internal static class NamePatch
    {
        private static void Postfix(ProtoActor actor, ref string __result)
        {
            if (actor != null && ClientSession.TryGetDisguise(actor.steamID, out ulong target)) __result = GameAccess.Name(target);
        }
    }

    /// <summary>The results screen shows real names.</summary>
    [HarmonyPatch(typeof(GamePlayScene), nameof(GamePlayScene.OnEndDungeonSig))]
    internal static class ResultsPatch
    {
        private static void Prefix() => InfectionMod.Guard(ClientSession.DropDisguise);
    }
}
