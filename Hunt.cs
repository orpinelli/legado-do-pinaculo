using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace SpireLegacy;

/// <summary>
/// Surpresas da partida: sementes, elite marcado e ladrao de ouro. Os sorteios saem da semente da partida e do andar,
/// entao recarregar o jogo nao muda o resultado.
/// </summary>
public static class Hunt
{
    public const int ThiefChance = 7, ThiefTurns = 3, EliteGold = 75;

    public static int Hash(string s) { unchecked { var h = 2166136261u; foreach (var c in s) h = (h ^ c) * 16777619u; return (int)(h & 0x7fffffff); } }
    private static Random Dice(IRunState run, string what) => new(Hash($"{run.Rng.StringSeed}|{run.CurrentActIndex}|{run.TotalFloor}|{what}"));
    private static bool Plays(IRunState run) => run is { Players.Count: 1, GameMode: GameMode.Standard };

    // ---------- Sementes ----------
    public static void Won(CombatRoom room, Player player)
    {
        try
        {
            var run = player.RunState; if (!Plays(run)) return;
            var key = $"{run.Rng.StringSeed}|{run.TotalFloor}"; var farm = Store.Data.Farm;
            if (farm.LastDrop == key) return;
            farm.LastDrop = key;
            if (Farm.Roll(Dice(run, "semente"), room.RoomType == RoomType.Elite, room.RoomType == RoomType.Boss) is { } plant)
            {
                Farm.GiveSeed(plant.Key);
                ModEntry.Log("semente: " + plant.Key); Ui.Toast("Semente encontrada!", plant.Seed + " foi para a Horta");
            }
            Store.Save();
        }
        catch (Exception e) { ModEntry.Error("semente", e); }
    }

    // ---------- Elite marcado ----------
    /// <summary>Um elite por mapa, sempre o mesmo naquela partida.</summary>
    public static MapPoint Marked(IRunState run)
    {
        if (!Plays(run) || run.Map == null) return null;
        var elites = run.Map.GetAllMapPoints().Where(p => p.PointType == MapPointType.Elite).OrderBy(p => p.coord.row).ThenBy(p => p.coord.col).ToList();
        return elites.Count == 0 ? null : elites[Hash($"{run.Rng.StringSeed}|{run.CurrentActIndex}|elite") % elites.Count];
    }
    private static bool OnMarked(IRunState run) => Marked(run) is { } m && run.CurrentMapCoord is { } at && at == m.coord;

    // ---------- Ladrao de ouro ----------
    private static Creature _thief; private static ICombatState _where; private static Label _tag;
    private static int Loot(IRunState run) => 100 + 40 * run.CurrentActIndex;

    public static async Task Turn(Player player, bool first)
    {
        try
        {
            var combat = player.Creature.CombatState; var run = player.RunState;
            if (first) Begin(combat, run);
            else if (_thief is { IsAlive: true } && ReferenceEquals(combat, _where))
            {
                var left = ThiefTurns + 1 - combat.RoundNumber;
                if (left > 0) { if (GodotObject.IsInstanceValid(_tag)) _tag.Text = Left(left); return; }
                var t = _thief; _thief = null;
                if (GodotObject.IsInstanceValid(_tag)) _tag.QueueFree();
                ModEntry.Log("ladrao de ouro fugiu"); Ui.Toast("O ladrão fugiu!", "O ouro foi embora com ele.");
                await CreatureCmd.Escape(t);
            }
        }
        catch (Exception e) { ModEntry.Error("ladrao de ouro", e); }
    }
    private static string Left(int n) => n == 1 ? "Ladrão: último turno" : $"Ladrão: foge em {n} turnos";

    private static void Begin(ICombatState combat, IRunState run)
    {
        _thief = null; _where = combat; _tag = null;
        if (!Plays(run)) return;
        var type = combat.Encounter?.RoomType;
        if (type == RoomType.Elite && OnMarked(run)) { Rivals.Banner("Elite marcado", $"Prêmio: carta rara, {EliteGold} de ouro e uma semente do dragão.", 290); return; }
        if (type != RoomType.Monster || run.TotalFloor < 3 || Dice(run, "ladrao").Next(100) >= ThiefChance) return;
        var foes = combat.Enemies.Where(e => e.IsAlive).ToList(); if (foes.Count == 0) return;
        _thief = foes[Dice(run, "quem").Next(foes.Count)];
        ModEntry.Log("ladrao de ouro em combate");
        Rivals.Banner("Ladrão de ouro!", $"Derrote o inimigo dourado em {ThiefTurns} turnos e ganhe {Loot(run)} de ouro.");
        if (NCombatRoom.Instance?.GetCreatureNode(_thief)?.Visuals is not { } body) return;
        body.Modulate = new Color(1.5f, 1.2f, 0.45f);
        _tag = Ui.Text(Left(ThiefTurns), 20, Ui.Gold, true); body.AddChild(_tag);
        _tag.Size = new Vector2(260, 28); _tag.Position = new Vector2(-130, 14);
    }

    public static bool AddRewards(Player player, List<Reward> rewards, CombatRoom fight)
    {
        var changed = false; var run = player.RunState;
        if (_thief is { IsAlive: false } && ReferenceEquals(fight.CombatState, _where) && !_where.EscapedCreatures.Contains(_thief))
        {
            rewards.Add(new GoldReward(Loot(run), player)); changed = true; ModEntry.Log($"ladrao derrotado: +{Loot(run)}");
        }
        if (fight.RoomType == RoomType.Elite && OnMarked(run))
        {
            rewards.Add(new GoldReward(EliteGold, player));
            rewards.Add(new CardReward(CardCreationOptions.ForRoom(player, RoomType.Boss), 3, player)); changed = true; // chefes so dao cartas raras
            var key = $"{run.Rng.StringSeed}|{run.TotalFloor}|marcado";
            if (Store.Data.Farm.LastMarked != key) { Store.Data.Farm.LastMarked = key; Farm.GiveSeed("dragao"); Store.Save(); }
            ModEntry.Log("premio do elite marcado");
        }
        return changed;
    }
}

/// <summary>O icone do elite marcado brilha em roxo, de leve.</summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
internal static class HuntMapPatch
{
    private const string Mark = "SpireLegacyHunt";
    private static void Pulse(Control icon, string name, Texture2D shape, Vector2 size, Color color, float low, float high, bool light)
    {
        var i = Ui.Image(shape, size); i.Name = name; i.ShowBehindParent = !light; icon.AddChild(i); i.Modulate = new Color(color, low);
        if (light) i.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        var t = i.CreateTween().SetLoops();
        t.TweenProperty(i, "modulate:a", high, 1.1).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(i, "modulate:a", low, 1.1).SetTrans(Tween.TransitionType.Sine);
    }

    private static void Postfix(NMapScreen __instance)
    {
        try
        {
            var run = RunManager.Instance.DebugOnlyGetState();
            var marked = run == null ? null : Hunt.Marked(run);
            foreach (var p in RivalMapPatch.Points(__instance))
            {
                if (p.GetNodeOrNull<TextureRect>("IconContainer/Icon") is not { } icon) continue;
                foreach (var n in new[] { Mark, Mark + "Edge" }) if (icon.GetNodeOrNull(n) is { } old) { icon.RemoveChild(old); old.QueueFree(); }
                if (marked == null || p.Point == null || p.Point.coord != marked.coord || p.Point.coord.row <= (run.CurrentMapCoord?.row ?? -1)) continue;
                // Contorno do proprio icone por tras e o desenho iluminado por cima, ambos em roxo.
                if (icon.GetNodeOrNull<TextureRect>("Outline")?.Texture is { } edge) Pulse(icon, Mark + "Edge", edge, icon.Size, new Color(0.55f, 0.2f, 0.95f), 0.12f, 0.45f, false);
                Pulse(icon, Mark, icon.Texture, icon.Size, new Color(0.45f, 0.12f, 0.9f), 0.2f, 0.65f, true);
            }
        }
        catch (Exception e) { ModEntry.Error("elite marcado no mapa", e); }
    }
}
