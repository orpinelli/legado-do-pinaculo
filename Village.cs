using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Runs;

namespace SpireLegacy;

/// <summary>Formato antigo das expedicoes (ate a 0.15), lido so para pagar o que ficou em andamento.</summary>
public sealed class Trip { public int Back { get; set; } public bool Gold { get; set; } public int Reward { get; set; } }

/// <summary>Estado da vila. O tempo e contado em partidas concluidas (a partir do 5o andar).</summary>
public sealed class CampData
{
    public int Runs { get; set; }
    public Dictionary<string, Trip> Trips { get; set; } = new();
    public string Meal { get; set; } = "";
    public int PlantedAt { get; set; } = -1;
    public int Potions { get; set; }                 // guardadas; uma por partida
    public string Relic { get; set; } = "";          // comprada, para a proxima partida
    public string MerchantDay { get; set; } = "";
    public string Offer { get; set; } = "";          // reliquia a venda; vazio = o mercador nao veio
    public int Visitor { get; set; } = -1;
    public string VisitorHero { get; set; } = "";
    public int VisitorNext { get; set; }
}

public sealed record Meal(string Key, string Name, string Text, int Cost, string Icon);
public sealed record Visit(string Speech, string Give, string Get, int Cost);

public static class Village
{
    public const int RelicCost = 200;
    private const string Bar = "res://images/atlases/ui_atlas.sprites/top_bar/";
    private static CampData C => Store.Data.Camp;
    private static readonly Random Rng = new();

    public static readonly Meal[] Meals =
    {
        new("ensopado", "Ensopado forte", "Começa a próxima partida com +8 de vida máxima", 80, Bar + "top_bar_heart.tres"),
        new("infusao", "Infusão da mata", "Começa a próxima partida com uma poção", 100, "res://images/atlases/power_atlas.sprites/regen_power.tres"),
        new("torta", "Torta da sorte", "Começa a próxima partida com +50 de ouro", 60, Bar + "top_bar_gold.tres"),
    };

    // ---------- Cozinha e horta ----------
    public static int MealCost(Meal m) => m.Cost - m.Cost * Works.Bonus(6, 25, 50) / 100;
    public static bool Cook(Meal m)
    {
        if (C.Meal != "" || !Store.Spend(MealCost(m))) return false;
        C.Meal = m.Key; return true;
    }

    // ---------- Mercador e visitante ----------
    /// <summary>Atualiza quem esta na vila. O mercador vem em 1 a cada 3 dias; na primeira vez, sempre.</summary>
    public static void Tick()
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd"); var changed = false;
        if (C.MerchantDay != today)
        {
            var comes = C.MerchantDay == "" || Rng.Next(3) == 0;
            C.MerchantDay = today; C.Offer = comes ? RandomRelic()?.Id.Entry ?? "" : ""; changed = true;
        }
        if (C.Visitor < 0 && C.Runs >= C.VisitorNext)
        {
            C.Visitor = Rng.Next(Kinds); changed = true;
            var heroes = Rules.Heroes(); C.VisitorHero = heroes[Rng.Next(heroes.Count)].Id.Entry;
        }
        if (changed) Store.Save();
    }

    private static List<RelicModel> Relics() => ModelDb.RelicPool<SharedRelicPool>().AllRelics.Where(r => r.Rarity == RelicRarity.Common && !r.HasUponPickupEffect).ToList();
    private static RelicModel RandomRelic() { try { var l = Relics(); return l.Count == 0 ? null : l[Rng.Next(l.Count)]; } catch (Exception e) { ModEntry.Error("reliquia do mercador", e); return null; } }
    public static RelicModel Relic(string id) => Relics().FirstOrDefault(r => r.Id.Entry == id);
    public static bool BuyRelic()
    {
        if (C.Offer == "" || C.Relic != "" || !Store.Spend(RelicCost)) return false;
        C.Relic = C.Offer; C.Offer = ""; return true;
    }

    private const int Kinds = 4;
    public static CharacterModel VisitorHero() => Rules.Heroes().FirstOrDefault(c => c.Id.Entry == C.VisitorHero) ?? Rules.Heroes().First();
    public static Visit Current()
    {
        var hero = VisitorHero().Title.GetFormattedText();
        return C.Visitor switch
        {
            0 => new("Trago uma carta que poucos já viram.", "300 de ouro", $"1 carta rara de {hero}", 300),
            1 => new("Conheço golpes que nenhum mestre ensina.", "150 de ouro", $"150 de XP para {hero}", 150),
            2 => new("Sua fogueira me aqueceu. Aceite isto.", "nada", "80 de ouro", 0),
            3 => new("Estes frascos pesam demais na minha bolsa.", "90 de ouro", "2 poções, uma para cada próxima partida", 90),
            _ => null
        };
    }
    /// <summary>Aceita a troca. Devolve a carta recebida, quando houver.</summary>
    public static bool Accept(out CardModel card)
    {
        card = null; var v = Current();
        if (v == null || !Store.Spend(v.Cost)) return false;
        var hero = VisitorHero(); var data = Store.Char(hero);
        switch (C.Visitor)
        {
            case 0: var rares = Rules.ShopCards(hero).Where(c => c.Rarity == CardRarity.Rare).ToList(); card = rares[Rng.Next(rares.Count)]; data.Owned[card.Id.Entry] = data.Owned.GetValueOrDefault(card.Id.Entry) + 1; break;
            case 1: data.Xp += 150; break;
            case 2: Store.Data.Gold += 80; break;
            case 3: C.Potions += 2; break;
        }
        Dismiss(); return true;
    }
    public static void Dismiss() { C.Visitor = -1; C.VisitorNext = C.Runs + Rng.Next(3, 6); }

    // ---------- Crescimento da vila ----------
    private static readonly int[] Steps = { 5, 10, 16, 24 };
    private static readonly string[] StepNames = { "bandeirinhas", "muralha", "novas tendas", "torre de vigia" };
    public static int Score() => Tree.Epochs() + Store.Data.Chars.Values.Sum(c => Levels.Of(c.Xp).level);
    public static int Stage(int score) => Steps.Count(s => score >= s);
    public static string Progress()
    {
        var score = Score(); var stage = Stage(score);
        return stage == Steps.Length ? "Vila completa" : $"Vila nível {stage + 1}. Próxima melhoria: {StepNames[stage]}, com mais {Steps[stage] - score} {(Steps[stage] - score == 1 ? "nível de herói ou época" : "níveis de herói ou épocas")}.";
    }

    // ---------- Partidas ----------
    public static void RunEnded() => C.Runs++;

    /// <summary>Entrega no inicio da partida o que foi preparado na vila.</summary>
    public static void Pack(Player player)
    {
        var notes = new List<string>();
        void Try(string what, Action act) { try { act(); notes.Add(what); } catch (Exception e) { ModEntry.Error("preparo: " + what, e); } }
        var meal = C.Meal; C.Meal = "";
        if (meal == "ensopado") Try("+8 de vida", () => { var c = player.Creature; var hp = c.CurrentHp; c.SetMaxHpInternal(c.MaxHp + 8); c.SetCurrentHpInternal(hp + 8); });
        if (meal == "torta") Try("+50 de ouro", () => player.Gold += 50);
        if (meal == "infusao") Try("poção da cozinha", () => AddPotion(player));
        Farm.Deliver(player, notes);
        if (C.Potions > 0 && player.HasOpenPotionSlots) { C.Potions--; Try("poção guardada", () => AddPotion(player)); }
        if (C.Relic != "")
        {
            var id = C.Relic; C.Relic = "";
            Try("relíquia " + id, () =>
            {
                var relic = Relic(id).ToMutable(); relic.FloorAddedToDeck = 1;
                player.AddRelicInternal(relic, -1, true);
                Packed = Relic(id);
            });
        }
        if (notes.Count > 0) ModEntry.Log("preparos da vila: " + string.Join(", ", notes));
        Store.Save();
    }
    /// <summary>Reliquia entregue agora, para nao ser sorteada de novo na mesma partida.</summary>
    public static RelicModel Packed;

    private static void AddPotion(Player player)
    {
        var pool = ModelDb.PotionPool<SharedPotionPool>().AllPotions.Concat(player.Character.PotionPool.AllPotions).Where(p => p.Rarity is PotionRarity.Common or PotionRarity.Uncommon).ToList();
        player.AddPotionInternal(pool[Rng.Next(pool.Count)].ToMutable(), -1, true);
    }
}

[HarmonyPatch(typeof(RunState), nameof(RunState.CreateForNewRun))]
internal static class PackPatch
{
    private static void Prefix(IReadOnlyList<Player> players, GameMode gameMode)
    {
        Village.Packed = null;
        try { if (players.Count == 1 && gameMode == GameMode.Standard) Village.Pack(players[0]); }
        catch (Exception e) { ModEntry.Error("preparos da vila", e); }
    }

    private static void Postfix(RunState __result)
    {
        if (Village.Packed == null || __result == null) return;
        try { __result.SharedRelicGrabBag.Remove(Village.Packed); foreach (var p in __result.Players) p.RelicGrabBag.Remove(Village.Packed); }
        catch (Exception e) { ModEntry.Error("sorteio de reliquias", e); }
        Village.Packed = null;
    }
}
