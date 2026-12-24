using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

public sealed class Mission
{
    public string Stat { get; set; }
    public int Goal { get; set; }
    public int Reward { get; set; }
    public int Progress { get; set; }
    public bool Claimed { get; set; }
    public bool Done() => Progress >= Goal;
}

public sealed class DailyData
{
    public string Date { get; set; } = "";
    public List<Mission> Missions { get; set; } = new();
}

/// <summary>Modelo de missao: texto, icone e metas (alvo, recompensa) para o dia (ouro) e para uma partida (XP).</summary>
public sealed record Template(string Stat, string Icon, Func<int, string> Text, (int goal, int reward)[] Daily, (int goal, int reward)[] Run);

public static class Missions
{
    private const string Map = "res://images/atlases/ui_atlas.sprites/map/icons/", Bar = "res://images/atlases/ui_atlas.sprites/top_bar/";
    private static string S(int n, string one, string many) => n == 1 ? one : string.Format(many, n);

    public static readonly Template[] All =
    {
        new("floors", Bar + "top_bar_floor.tres", n => $"Percorra {n} andares", new[] { (20, 50), (35, 80) }, new[] { (12, 30), (20, 50), (30, 70) }),
        new("monsters", Map + "map_monster.tres", n => $"Vença {n} combates comuns", new[] { (8, 50), (14, 80) }, new[] { (6, 35), (10, 55) }),
        new("elites", Map + "map_elite.tres", n => S(n, "Derrote 1 elite", "Derrote {0} elites"), new[] { (2, 60), (3, 90) }, new[] { (1, 30), (2, 50), (4, 80) }),
        new("bosses", Map + "map_chest_boss.tres", n => S(n, "Derrote 1 chefe", "Derrote {0} chefes"), new[] { (1, 70), (2, 110) }, new[] { (1, 50), (2, 80) }),
        new("flawless", Bar + "top_bar_heart.tres", n => S(n, "Vença 1 combate sem sofrer dano", "Vença {0} combates sem sofrer dano"), new[] { (2, 60), (4, 90) }, new[] { (1, 30), (3, 60) }),
        new("upgrades", Map + "map_rest.tres", n => $"Aprimore {n} cartas", new[] { (3, 50), (5, 80) }, new[] { (2, 35), (4, 60) }),
        new("spent", Map + "map_shop.tres", n => $"Gaste {n} de ouro", new[] { (200, 60), (400, 100) }, new[] { (150, 40), (300, 70) }),
        new("earned", Bar + "top_bar_gold.tres", n => $"Arrecade {n} de ouro", new[] { (300, 50), (600, 90) }, new[] { (250, 40), (450, 70) }),
        new("cards", Bar + "top_bar_deck.tres", n => $"Adicione {n} cartas ao deck", new[] { (6, 40), (12, 70) }, new[] { (5, 30), (9, 50) }),
        new("potions", "res://images/ui/reward_screen/reward_icon_special_card.png", n => $"Use {n} poções", new[] { (2, 50), (4, 80) }, new[] { (2, 40), (3, 55) }),
    };

    public static Template Of(Mission m) => All.FirstOrDefault(t => t.Stat == m.Stat);
    public static string Text(Mission m) => Of(m)?.Text(m.Goal) ?? "";

    private static List<Mission> Draw(Random rng, bool daily) => All.OrderBy(_ => rng.Next()).Take(3).Select(t =>
    {
        var options = daily ? t.Daily : t.Run;
        var (goal, reward) = options[rng.Next(options.Length)];
        return new Mission { Stat = t.Stat, Goal = goal, Reward = reward };
    }).ToList();

    /// <summary>Tres missoes por dia. Na virada, recompensas prontas e nao resgatadas sao creditadas.</summary>
    public static DailyData Today()
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        var d = Store.Data.Daily;
        if (d != null && d.Date == today && d.Missions.Count > 0) return d;
        if (d != null) foreach (var m in d.Missions) if (m.Done() && !m.Claimed) Store.Data.Gold += m.Reward;
        Store.Data.Daily = d = new DailyData { Date = today, Missions = Draw(new Random(), true) };
        Store.Save();
        return d;
    }

    public static bool Claim(Mission m)
    {
        if (!m.Done() || m.Claimed) return false;
        m.Claimed = true; Store.Data.Gold += m.Reward + Percent.Up(m.Reward, Works.Bonus(2, 25, 50)); Store.Save();
        return true;
    }

    /// <summary>Missoes da proxima partida com o personagem. Ficam fixas ate ele jogar, para nao serem sorteadas de novo.</summary>
    public static List<Mission> ForNextRun(CharData data, out bool isNew)
    {
        isNew = data.NextMissions is not { Count: > 0 };
        if (isNew) { data.NextMissions = Draw(new Random(), false); Store.Save(); }
        return data.NextMissions;
    }
}

public static class Levels
{
    public const int Max = 12;
    /// <summary>XP para sair do nivel informado: 100, 160, 220...</summary>
    public static int Need(int level) => 100 + 60 * level;

    public static (int level, int into, int need) Of(int xp)
    {
        var level = 0;
        while (level < Max && xp >= Need(level)) { xp -= Need(level); level++; }
        return (level, level == Max ? 0 : xp, level == Max ? 0 : Need(level));
    }

    public static int FromRun(Dictionary<string, int> s, bool won) => s["floors"] * 5 + s["elites"] * 20 + s["bosses"] * 60 + (won ? 100 : 0);
}

/// <summary>Resumo da ultima partida, usado na tela final.</summary>
public sealed class Summary
{
    public CharacterModel Hero;
    public bool Cards;
    public int Earned, Share, Banked, XpBefore, XpGain;
    public List<Mission> Run = new();
    public List<string> News = new(); // rivais

    /// <summary>Le o historico que o proprio jogo grava, andar por andar.</summary>
    public static Dictionary<string, int> Stats(SerializableRun run, bool won)
    {
        var s = Missions.All.ToDictionary(t => t.Stat, _ => 0);
        var points = run.MapPointHistory?.SelectMany(a => a).ToList() ?? new();
        s["floors"] = points.Count;
        for (var i = 0; i < points.Count; i++)
        {
            var e = points[i];
            var p = e.PlayerStats is { Count: > 0 } list ? list[0] : null;
            var fights = e.Rooms.Where(r => r.RoomType is RoomType.Monster or RoomType.Elite or RoomType.Boss).ToList();
            var lost = !won && i == points.Count - 1; // o ultimo combate nao foi vencido
            if (!lost)
            {
                s["monsters"] += fights.Count(r => r.RoomType == RoomType.Monster);
                s["elites"] += fights.Count(r => r.RoomType == RoomType.Elite);
                s["bosses"] += fights.Count(r => r.RoomType == RoomType.Boss);
                if (fights.Count > 0 && p is { DamageTaken: 0 }) s["flawless"]++;
            }
            if (p == null) continue;
            s["earned"] += Math.Max(0, p.GoldGained);
            s["spent"] += Math.Max(0, p.GoldSpent);
            s["upgrades"] += p.UpgradedCards?.Count ?? 0;
            s["cards"] += p.CardsGained?.Count ?? 0;
            s["potions"] += p.PotionUsed?.Count ?? 0;
        }
        return s;
    }
}
