using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMaxEnergy))]
internal static class EnergyPatch
{
    private static void Postfix(Player player, ref decimal __result)
    {
        try
        {
            if (player == null) return;
            var run = player.RunState;
            if (run == null || run.Players.Count != 1 || run.GameMode == GameMode.Daily) return;
            __result += Store.EnergyBonus;
        }
        catch (Exception e) { ModEntry.Error("energia", e); }
    }
}

[HarmonyPatch(typeof(RunState), nameof(RunState.CreateForNewRun))]
internal static class DeckPatch
{
    private static void Prefix(IReadOnlyList<Player> players, GameMode gameMode)
    {
        try
        {
            if (players.Count != 1 || gameMode != GameMode.Standard) return;
            var player = players[0];
            var data = Store.Char(player.Character);
            data.RunMissions = Missions.ForNextRun(data, out _); data.NextMissions = null; Store.Save();
            var deck = data.Selected < 0 ? null : data.Decks[data.Selected];
            deck ??= new DeckData { Name = "Deck inicial", Cards = Rules.StartingIds(player.Character) };
            if (data.Selected < 0 && !deck.Cards.Any(c => c.EndsWith('+'))) return; // nada mudou no deck inicial

            // Monta tudo antes de mexer no deck: se algo falhar, a partida comeca com o deck inicial.
            var left = Rules.Available(player.Character).ToDictionary(a => a.Key, a => (stock: a, n: a.Max));
            var cards = new List<CardModel>();
            foreach (var id in deck.Cards)
            {
                if (!left.TryGetValue(id, out var a) || a.n < 1) continue;
                left[id] = (a.stock, a.n - 1);
                cards.Add(Forge.At(a.stock.Card, a.stock.Level));
            }
            if (cards.Count < Rules.MinDeck(player.Character)) { ModEntry.Log("deck incompleto, usando o inicial"); return; }

            var starters = player.Character.StartingDeck.Select(c => c.Id.Entry).ToHashSet();
            var old = player.Deck.Cards.Where(c => starters.Contains(c.Id.Entry)).ToList();
            var sample = old.FirstOrDefault();
            foreach (var c in cards)
            {
                if (sample == null) break;
                c.FloorAddedToDeck = sample.FloorAddedToDeck;
                if (HasOwner(sample)) c.Owner = player;
            }
            foreach (var c in old) player.Deck.RemoveInternal(c, true);
            foreach (var c in cards) player.Deck.AddInternal(c, -1, true);
            ModEntry.Log($"deck '{deck.Name}' aplicado com {cards.Count} cartas");
        }
        catch (Exception e) { ModEntry.Error("deck", e); }
    }

    private static bool HasOwner(CardModel c) { try { return c.Owner != null; } catch { return false; } }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.OnEnded))]
internal static class BankPatch
{
    /// <summary>Resumo a mostrar na tela de fim de partida.</summary>
    public static Summary Pending;

    private static void Postfix(SerializableRun __result, bool __0)
    {
        Pending = null; // nunca mostrar a recompensa de uma partida anterior
        try
        {
            if (__result?.Players is not { Count: 1 } || __result.GameMode != GameMode.Standard) return;
            if (__result.StartTime == Store.Data.LastRun) return;
            var stats = Summary.Stats(__result, __0);
            var share = Tree.Share();
            var sum = new Summary { Earned = stats["earned"], Share = share, Banked = Percent.Up(stats["earned"], share), Cards = stats["floors"] >= Rules.MinFloor };
            Store.Data.Gold += sum.Banked;
            if (stats["floors"] >= Rules.MinFloor) Village.RunEnded();
            Store.Data.LastRun = __result.StartTime;
            try
            {
                var died = !RunManager.Instance.IsAbandoned && __result.Players[0].CurrentHp <= 0;
                Rivals.Settle(__result, __0, died, new Random(), Rivals.NameOf, sum.News, out var prize);
                Store.Data.Gold += prize;
                foreach (var n in sum.News) ModEntry.Log(n);
                sum.News.RemoveAll(n => !n.StartsWith("Vingança")); // o jogador descobre o rival jogando
            }
            catch (Exception e) { ModEntry.Error("rivais", e); }
            foreach (var c in Store.Data.Chars.Values) c.Offers = null; // novas ofertas a cada partida
            foreach (var m in Missions.Today().Missions) if (!m.Claimed) m.Progress = Math.Min(m.Goal, m.Progress + stats.GetValueOrDefault(m.Stat));
            Store.Save(); // o ouro fica garantido mesmo que algo abaixo falhe

            sum.Hero = ModelDb.GetById<CharacterModel>(__result.Players[0].CharacterId);
            var data = Store.Char(sum.Hero);
            sum.XpBefore = data.Xp;
            sum.XpGain = Levels.FromRun(stats, __0);
            foreach (var m in data.RunMissions ?? new())
            {
                m.Progress = Math.Min(m.Goal, stats.GetValueOrDefault(m.Stat));
                if (m.Done()) sum.XpGain += m.Reward;
                sum.Run.Add(m);
            }
            data.RunMissions = null;
            sum.XpGain += Percent.Up(sum.XpGain, Works.Bonus(1, 10, 20));
            data.Xp += sum.XpGain;
            Store.Save();
            Pending = sum;
            ModEntry.Log($"arrecadado {sum.Earned}, cofre +{sum.Banked} ({share}%), total {Store.Data.Gold}; XP +{sum.XpGain}; " + string.Join(" ", stats.Select(x => $"{x.Key}={x.Value}")));
        }
        catch (Exception e) { ModEntry.Error("fim de partida", e); }
    }
}
