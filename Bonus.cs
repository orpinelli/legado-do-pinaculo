using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace SpireLegacy;

/// <summary>Ouro extra nas recompensas de combate: vitoria rapida e vinganca contra rival.</summary>
public static class Bonus
{
    private static readonly int[] Common = { 100, 75, 50, 25 }, Elite = { 100, 100, 75, 50, 25 }, Boss = { 100, 100, 100, 50 };

    /// <summary>Porcentagem extra conforme o turno da vitoria.</summary>
    public static int Percent(RoomType type, int turn)
    {
        var table = type switch { RoomType.Boss => Boss, RoomType.Elite => Elite, _ => Common };
        return turn >= 1 && turn <= table.Length ? table[turn - 1] : 0;
    }

    private static CombatRoom _room;
    private static int _turn;
    /// <summary>Guarda o turno em que o combate foi vencido.</summary>
    public static void Won(CombatRoom room)
    {
        _room = room; _turn = room?.CombatState?.RoundNumber ?? 0;
        try
        {
            if (room != null && SpireLegacyMeter.Current is { } me && Tree.Active(me) != null) Hunt.Won(room, me);
            if (room?.RoomType != RoomType.Boss || SpireLegacyMeter.Current is not { } p || Tree.Active(p) == null || p.RunState.CurrentActIndex != 0) return;
            ModEntry.Log("primeiro chefe derrotado: +3 liberado");
            Ui.Toast("Chefe derrotado!", "A partir do próximo ato, suas cartas podem chegar a +3.");
        }
        catch (Exception e) { ModEntry.Error("aviso do +3", e); }
    }

    private static readonly AccessTools.FieldRef<GoldReward, bool> Stolen = AccessTools.FieldRefAccess<GoldReward, bool>("_wasGoldStolenBack");

    public static bool AddRewards(Player player, List<Reward> rewards, AbstractRoom room)
    {
        try
        {
            if (room is not CombatRoom fight || Tree.Active(player) == null) return false;
            var at = rewards.FindIndex(r => r is GoldReward g && !Stolen(g));
            var turn = ReferenceEquals(fight, _room) && _turn > 0 ? _turn : player.RunState.CurrentMapPointHistoryEntry?.Rooms.LastOrDefault()?.TurnsTaken ?? 0;
            var percent = Percent(fight.RoomType, turn);
            var rival = Rivals.Of(player.RunState, fight.Encounter, false);
            var gold = 0;
            if (at >= 0 && (percent > 0 || rival != null))
            {
                // Sorteia ja o valor normal para que o bonus seja calculado sobre ele.
                var normal = (GoldReward)rewards[at];
                if (normal.Amount < 0) normal.Populate();
                gold = Math.Max(0, normal.Amount);
                rewards[at] = new GoldReward(gold, player);
            }
            var changed = gold > 0;
            var fast = SpireLegacy.Percent.Up(gold, percent);
            if (fast > 0)
            {
                rewards.Insert(at + 1, new GoldReward(fast, player));
                ModEntry.Log($"vitoria rapida: turno {turn}, {gold} +{percent}% = +{fast}");
                Ui.Toast("Vitória rápida!", $"{(turn == 1 ? "1 turno" : turn + " turnos")}: +{percent}% de ouro (+{fast})");
            }
            if (rival != null) { Rivals.AddRewards(rival, gold, player, rewards, fight); changed = true; }
            return Hunt.AddRewards(player, rewards, fight) || changed;
        }
        catch (Exception e) { ModEntry.Error("premios do combate", e); return false; }
    }
}
