using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace SpireLegacy;

/// <summary>
/// Segundo aprimoramento: o jogo repete a mesma melhoria da carta (10, 12, 14). O limite e 2, somando a colecao e a
/// partida, e passa a 3 na partida depois do primeiro chefe.
/// </summary>
public static class Forge
{
    public const int Max = 2, Top = 3;
    private static readonly Dictionary<Type, int> Cache = new();
    private static readonly Dictionary<Type, int> Failures = new();
    [ThreadStatic] private static bool _testing;

    /// <summary>Niveis que realmente mudam algo na carta: 1, 2 ou 3.</summary>
    public static int Levels(CardModel card)
    {
        if (_testing) return Top;
        var type = card.GetType();
        lock (Cache) if (Cache.TryGetValue(type, out var known)) return known;
        _testing = true;
        try
        {
            var origin = card.IsMutable ? card.CanonicalInstance : card;
            if (origin == null) return 1;
            var copy = origin.ToMutable();
            copy.UpgradeInternal();
            var levels = 1; var last = Signature(copy);
            while (levels < Top)
            {
                copy.UpgradeInternal();
                var now = Signature(copy);
                if (now == last) break;
                last = now; levels++;
            }
            lock (Cache) Cache[type] = levels;
            return levels;
        }
        catch (Exception e)
        {
            lock (Cache)
            {
                Failures[type] = Failures.GetValueOrDefault(type) + 1;
                if (Failures[type] >= 3) { Cache[type] = 1; ModEntry.Error("aprimoramentos de " + type.Name, e); }
            }
            return 1;
        }
        finally { _testing = false; }
    }

    /// <summary>O +3 so existe na partida, depois do primeiro chefe: passar do primeiro ato exige derrota-lo.</summary>
    public static bool BossSlain(CardModel card)
    {
        try { return card.IsMutable && card.Owner?.RunState is { CurrentActIndex: > 0 }; }
        catch { return false; }
    }

    private static int Cost(CardModel c) => c.EnergyCost.GetWithModifiers(CostModifiers.None);

    private static string Signature(CardModel c) =>
        string.Join(";", c.DynamicVars.Keys.OrderBy(k => k).Select(k => $"{k}={c.DynamicVars[k].BaseValue}"))
        + $"|{Cost(c)}|{c.BaseStarCost}|{c.BaseReplayCount}|" + string.Join(",", c.Keywords.Select(k => k.ToString()).OrderBy(k => k));

    public sealed record State(Dictionary<string, decimal> Vars, int Cost, int Stars);
    public static State Capture(CardModel c) => new(c.DynamicVars.Keys.ToDictionary(k => k, k => c.DynamicVars[k].BaseValue), Cost(c), c.BaseStarCost);

    /// <summary>Repetir a melhoria nao pode gerar custo negativo nem levar a zero valores que diminuem (ex.: "a cada 2 cartas").</summary>
    public static void Clamp(CardModel c, State before)
    {
        foreach (var (key, old) in before.Vars)
        {
            if (!c.DynamicVars.Keys.Contains(key)) continue;
            var v = c.DynamicVars[key];
            var floor = old >= 1 ? 1m : old;
            if (v.BaseValue < old && v.BaseValue < floor) v.BaseValue = floor;
        }
        var cost = Cost(c);
        if (!c.EnergyCost.CostsX && before.Cost >= 0 && cost < 0) c.EnergyCost.UpgradeBy(-cost);
        if (before.Stars >= 0 && c.BaseStarCost < 0)
            AccessTools.Method(typeof(CardModel), "UpgradeStarCostBy")?.Invoke(c, new object[] { -c.BaseStarCost });
    }

    /// <summary>Copia da carta no nivel pedido, respeitando o limite.</summary>
    public static CardModel At(CardModel card, int level, bool keepHighlight = false)
    {
        var c = card.ToMutable();
        for (var i = 0; i < level && c.IsUpgradable; i++)
        {
            if (i > 0) c.FinalizeUpgradeInternal();
            c.UpgradeInternal();
        }
        if (!keepHighlight) c.FinalizeUpgradeInternal();
        return c;
    }

    private static bool _reported;
    public static void Report()
    {
        if (_reported) return;
        _reported = true;
        try
        {
            var all = ModelDb.AllCards.ToList();
            var once = all.Where(c => c.MaxUpgradeLevel == 1).Select(c => c.Title).ToList();
            ModEntry.Log($"aprimoramentos: {all.Count(c => c.MaxUpgradeLevel == 3)} cartas ate +3, {all.Count(c => c.MaxUpgradeLevel == 2)} ate +2; so um nivel: {once.Count} ({string.Join(", ", once)})");
            ModEntry.Log("acima de 2 niveis no proprio jogo: " + string.Join(", ", all.Where(c => c.MaxUpgradeLevel > 3).Select(c => c.Title)));
        }
        catch (Exception e) { ModEntry.Error("lista de aprimoramentos", e); }
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.MaxUpgradeLevel), MethodType.Getter)]
internal static class MaxUpgradePatch
{
    private static void Postfix(CardModel __instance, ref int __result)
    {
        if (__result == 1) __result = Forge.Levels(__instance); // o +3 so pode ser feito quando UpgradablePatch deixa
    }
}

/// <summary>
/// Trava do +3. Fica aqui, e nao no limite acima, para que uma partida salva com cartas +3 carregue sem depender da ordem.
/// </summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.IsUpgradable), MethodType.Getter)]
internal static class UpgradablePatch
{
    private static void Postfix(CardModel __instance, ref bool __result)
    {
        if (__result && __instance.CurrentUpgradeLevel == Forge.Max && !Forge.BossSlain(__instance)) __result = false;
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.UpgradeInternal))]
internal static class SecondUpgradePatch
{
    private static void Prefix(CardModel __instance, out Forge.State __state)
    {
        __state = null;
        try { if (__instance.CurrentUpgradeLevel >= 1) __state = Forge.Capture(__instance); }
        catch (Exception e) { ModEntry.Error("antes do aprimoramento", e); }
    }

    private static void Postfix(CardModel __instance, Forge.State __state)
    {
        try { if (__state != null) Forge.Clamp(__instance, __state); }
        catch (Exception e) { ModEntry.Error("depois do aprimoramento", e); }
    }
}

/// <summary>Garante que o segundo nivel seja visivel no nome: "Golpe+" e depois "Golpe++".</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.Title), MethodType.Getter)]
internal static class TitlePatch
{
    private static void Postfix(CardModel __instance, ref string __result)
    {
        if (__instance.CurrentUpgradeLevel > 1 && __result != null && __result.EndsWith("+") && !__result.EndsWith("++")) __result += "+";
    }
}

/// <summary>Nome em azul no segundo nivel: branco e normal, verde e +1, azul e +2, dourado e +3. Vale em todas as telas do jogo.</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Cards.NCard), nameof(MegaCrit.Sts2.Core.Nodes.Cards.NCard.UpdateVisuals))]
internal static class TitleColorPatch
{
    private static readonly Godot.Color Blue = new(0.04f, 0.13f, 0.36f), Gold = new(0.36f, 0.17f, 0.02f);

    private static void Postfix(MegaCrit.Sts2.Core.Nodes.Cards.NCard __instance)
    {
        try
        {
            if (__instance.Model is not { CurrentUpgradeLevel: > 1 }) return;
            if (__instance.GetNodeOrNull<Godot.Control>("CardContainer/TitleLabel") is not { } title) return;
            title.AddThemeColorOverride("font_color", Ui.LevelColor(__instance.Model.CurrentUpgradeLevel));
            title.AddThemeColorOverride("font_outline_color", __instance.Model.CurrentUpgradeLevel > 2 ? Gold : Blue);
        }
        catch (Exception e) { ModEntry.Error("cor do nome", e); }
    }
}
