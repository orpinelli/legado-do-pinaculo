using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

/// <summary>Elite ou chefe que derrotou o jogador. Ocupa uma linha no arquivo salvo e nao expira.</summary>
public sealed class Rival
{
    public string Name { get; set; } = "";
    public bool Boss { get; set; }
    public int Level { get; set; }
    public bool ExtraCard { get; set; }
}

public static class Rivals
{
    public const int MaxLevel = 3;
    public static int HpPercent(Rival r) => 10 + 10 * r.Level;
    public static int Strength(Rival r) => r.Level;
    public static int GoldTimes(Rival r) => r.Level >= MaxLevel ? 3 : 2;
    /// <summary>O ultimo chefe nao abre tela de recompensas, entao a vinganca paga direto no cofre.</summary>
    public static int FinalPrize(Rival r) => 100 * r.Level;

    public static string Power(Rival r) => $"+{HpPercent(r)}% de vida e +{Strength(r)} de Força";
    public static string Prize(Rival r) => (GoldTimes(r) == 3 ? "ouro triplicado" : "ouro em dobro") + (r.ExtraCard ? " e segunda carta" : "");

    /// <summary>Rival correspondente ao encontro. Quem ja foi vencido nesta partida volta ao normal.</summary>
    public static Rival Of(IRunState run, EncounterModel enc, bool countCurrent)
    {
        if (run == null || enc == null || Store.Data.Rivals.Count == 0) return null;
        if (run.Players.Count != 1 || run.GameMode != GameMode.Standard) return null;
        var key = enc.Id.ToString();
        if (!Store.Data.Rivals.TryGetValue(key, out var r)) return null;
        var points = run.MapPointHistory.SelectMany(a => a).ToList();
        var before = countCurrent ? points.Count : points.Count - 1;
        return points.Take(before).Any(p => p.Rooms.Any(x => x.ModelId?.ToString() == key)) ? null : r;
    }

    /// <summary>Fim de partida: remove os rivais vencidos e registra quem derrotou o jogador.</summary>
    public static void Settle(SerializableRun run, bool won, bool died, Random rng, Func<string, string> name, List<string> news, out int prize)
    {
        prize = 0;
        var rooms = (run.MapPointHistory ?? new()).SelectMany(a => a).SelectMany(p => p.Rooms)
            .Where(x => x.RoomType is RoomType.Elite or RoomType.Boss && x.ModelId != null).ToList();
        var lastPoint = run.MapPointHistory?.LastOrDefault(a => a.Count > 0)?.LastOrDefault();
        var last = lastPoint?.Rooms.LastOrDefault();
        for (var i = 0; i < rooms.Count; i++)
        {
            var isLast = ReferenceEquals(rooms[i], last);
            if (isLast && !won) continue; // este combate nao foi vencido
            if (!Store.Data.Rivals.Remove(rooms[i].ModelId.ToString(), out var r)) continue;
            if (isLast) { prize += FinalPrize(r); news.Add($"Vingança: {r.Name} (+{FinalPrize(r)} no cofre)"); }
            else news.Add($"Vingança: {r.Name}");
        }
        if (won || !died || last?.ModelId == null || last.RoomType is not (RoomType.Elite or RoomType.Boss)) return;
        var key = last.ModelId.ToString();
        if (!Store.Data.Rivals.TryGetValue(key, out var killer)) Store.Data.Rivals[key] = killer = new Rival();
        killer.Level = Math.Min(MaxLevel, killer.Level + 1);
        killer.Boss = last.RoomType == RoomType.Boss;
        killer.ExtraCard = killer.Level > 1 || rng.Next(2) == 0;
        killer.Name = name(key);
        news.Add($"{(killer.Level == 1 ? "Novo rival" : "Rival fortalecido")}: {killer.Name}, nível {killer.Level}");
    }

    public static string NameOf(string key)
    {
        try { return ModelDb.GetByIdOrNull<EncounterModel>(ModelId.Deserialize(key))?.Title.GetFormattedText() ?? key; }
        catch (Exception e) { ModEntry.Error("nome do rival", e); return key; }
    }

    /// <summary>Primeiro turno: o rival fica mais forte e e anunciado.</summary>
    public static async Task Empower(PlayerChoiceContext ctx, Player player)
    {
        try
        {
            var combat = player.Creature.CombatState;
            if (Of(player.RunState, combat.Encounter, false) is not { } r) return;
            Announce(r);
            foreach (var foe in combat.Enemies.Where(e => e.IsAlive).ToList())
            {
                await CreatureCmd.SetMaxAndCurrentHp(foe, foe.MaxHp + Math.Ceiling(foe.MaxHp * HpPercent(r) / 100m));
                await PowerCmd.Apply<StrengthPower>(ctx, foe, Strength(r), foe, null);
            }
            ModEntry.Log($"rival em combate: {r.Name}, nivel {r.Level}");
        }
        catch (Exception e) { ModEntry.Error("rival em combate", e); }
    }

    private static void Announce(Rival r) => Banner($"Rival: {r.Name}", $"{Power(r)}. Prêmio: {Prize(r)}.");

    /// <summary>Faixa no alto do combate, por alguns segundos.</summary>
    public static void Banner(string title, string text, float top = 190)
    {
        if (NCombatRoom.Instance is not { } room) return;
        var box = Ui.Panel(18, 0.85f, new Color(0.9f, 0.35f, 0.2f)); box.MouseFilter = Control.MouseFilterEnum.Ignore;
        room.AddChild(box);
        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 2); box.AddChild(col);
        col.AddChild(Ui.Text(title, 30, Ui.Gold, true, Ui.TitleFont));
        col.AddChild(Ui.Text(text, 18, Ui.Cream, true));
        box.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        box.GrowHorizontal = Control.GrowDirection.Both; box.OffsetLeft = box.OffsetRight = 0; box.OffsetTop = box.OffsetBottom = top;
        box.Modulate = Colors.Transparent;
        var t = box.CreateTween();
        t.TweenProperty(box, "modulate", Colors.White, 0.25); t.TweenInterval(2.4);
        t.TweenProperty(box, "modulate", Colors.Transparent, 0.5); t.TweenCallback(Callable.From(box.QueueFree));
    }

    public static void AddRewards(Rival r, int gold, Player player, List<Reward> rewards, CombatRoom fight)
    {
        if (gold > 0) rewards.Add(new GoldReward(gold * (GoldTimes(r) - 1), player));
        if (r.ExtraCard) rewards.Add(new CardReward(CardCreationOptions.ForRoom(player, fight.RoomType), 3, player));
        ModEntry.Log($"premio do rival {r.Name}: +{gold * (GoldTimes(r) - 1)} de ouro, segunda carta: {r.ExtraCard}");
    }
}

/// <summary>Destaca no mapa os pontos em que o rival sera encontrado. Calculado so ao abrir o mapa.</summary>
[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.Open))]
internal static class RivalMapPatch
{
    private const string Mark = "SpireLegacyRival";
    private static readonly AccessTools.FieldRef<ActModel, RoomSet> Rooms = AccessTools.FieldRefAccess<ActModel, RoomSet>("_rooms");

    private static void Postfix(NMapScreen __instance)
    {
        try { Draw(__instance, RunManager.Instance.DebugOnlyGetState()); }
        catch (Exception e) { ModEntry.Error("rival no mapa", e); }
    }

    private static void Draw(NMapScreen map, IRunState run)
    {
        Drop(map);
        var found = new List<(Rival r, string where)>();
        var points = Points(map).ToList();
        foreach (var p in points) Drop(p);
        if (run == null || Store.Data.Rivals.Count == 0) return;

        // O jogo ja definiu a ordem dos elites do ato: qualquer elite escolhido agora sera o proximo da fila.
        var elite = Rivals.Of(run, Rooms(run.Act)?.NextEliteEncounter, true);
        var boss = Rivals.Of(run, run.Act.BossEncounter, true);
        var row = run.CurrentMapCoord?.row ?? -1;
        var ahead = run.CurrentMapPoint == null ? null : Ahead(run.CurrentMapPoint);
        foreach (var p in points)
        {
            if (p.Point == null || p.Point.coord.row <= row || ahead != null && !ahead.Contains(p.Point)) continue;
            var r = p.Point.PointType == MapPointType.Elite ? elite : p.Point.PointType == MapPointType.Boss ? boss : null;
            if (r != null) Light(p, r);
        }
        if (elite != null) found.Add((elite, "Próximo elite"));
        if (boss != null) found.Add((boss, "Chefe do ato"));
        if (found.Count == 0) return;

        var panel = Ui.Panel(16, 0.88f, new Color(0.9f, 0.35f, 0.2f)); panel.Name = Mark; panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        map.AddChild(panel);
        panel.OffsetLeft = 36; panel.OffsetTop = 240; panel.OffsetRight = 336;
        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 4); panel.AddChild(col);
        foreach (var (r, where) in found)
        {
            col.AddChild(Ui.Wrap(Ui.Text($"Rival: {r.Name}", 20, Ui.Gold)));
            foreach (var line in new[] { $"{where}, nível {r.Level}", Rivals.Power(r), "Prêmio: " + Rivals.Prize(r) }) col.AddChild(Ui.Wrap(Ui.Text(line, 16, Ui.Cream)));
        }
    }

    /// <summary>Pontos que ainda podem ser alcancados a partir do atual.</summary>
    private static HashSet<MapPoint> Ahead(MapPoint from)
    {
        var seen = new HashSet<MapPoint>(); var queue = new Queue<MapPoint>(); queue.Enqueue(from);
        while (queue.Count > 0) foreach (var next in queue.Dequeue().Children) if (seen.Add(next)) queue.Enqueue(next);
        return seen;
    }

    private static void Drop(Node n)
    {
        if (n.GetNodeOrNull(Mark) is { } old) { n.RemoveChild(old); old.QueueFree(); }
    }

    internal static IEnumerable<NMapPoint> Points(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is NMapPoint p) { yield return p; continue; }
            foreach (var x in Points(c)) yield return x;
        }
    }

    private static GradientTexture2D _halo;
    private static void Light(NMapPoint point, Rival r)
    {
        _halo ??= new GradientTexture2D
        {
            Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
            Gradient = new Gradient { Offsets = new[] { 0f, 0.45f, 1f }, Colors = new[] { new Color(1f, 0.75f, 0.25f, 0.95f), new Color(1f, 0.4f, 0.12f, 0.6f), new Color(1f, 0.25f, 0.05f, 0f) } }
        };
        var size = point.Size;
        var width = r.Boss ? 520f : 150f;
        var holder = new Control { Name = Mark, MouseFilter = Control.MouseFilterEnum.Ignore };
        point.AddChild(holder); point.MoveChild(holder, 0); // atras do icone
        var halo = Ui.Image(_halo, new Vector2(width, width)); holder.AddChild(halo);
        halo.Size = new Vector2(width, width); halo.Position = size / 2 - halo.Size / 2; halo.PivotOffset = halo.Size / 2;
        var tag = Ui.Text("Rival", r.Boss ? 26 : 17, Ui.Gold, true); holder.AddChild(tag);
        tag.Size = new Vector2(120, 28); tag.Position = new Vector2(size.X / 2 - 60, r.Boss ? size.Y - 6 : size.Y + 12);
        var t = halo.CreateTween().SetLoops();
        t.TweenProperty(halo, "scale", Vector2.One * 1.15f, 0.9).SetTrans(Tween.TransitionType.Sine);
        t.TweenProperty(halo, "scale", Vector2.One * 0.95f, 0.9).SetTrans(Tween.TransitionType.Sine);
    }
}
