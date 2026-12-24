using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SpireLegacy;

public sealed record Decoration(string Key, string Name, int Cost, params Vector2[] At);

/// <summary>Niveis dos lugares, enfeites da vila e versos de carta.</summary>
public static class Works
{
    public const int Max = 3;
    private static readonly int[] Costs = { 300, 900 };
    /// <summary>Efeito dos niveis 2 e 3 de cada lugar.</summary>
    public static readonly Dictionary<int, string[]> Effects = new()
    {
        [0] = new[] { "+3 de vida em toda partida", "+6 de vida em toda partida" },
        [1] = new[] { "+10% de XP dos heróis", "+20% de XP dos heróis" },
        [2] = new[] { "+25% de ouro nas missões diárias", "+50% de ouro nas missões diárias" },
        [3] = new[] { "cartas 5% mais baratas", "cartas 10% mais baratas" },
        [4] = new[] { "decks de até 22 cartas", "decks de até 25 cartas" },
        [5] = new[] { "aprimorar custa 10% menos", "aprimorar custa 20% menos" },
        [6] = new[] { "refeições 25% mais baratas", "refeições pela metade do preço" },
        [7] = new[] { "4 canteiros", "6 canteiros" },
        [8] = new[] { "+10% de ouro nas excursões", "+20% de ouro nas excursões" },
        [11] = new[] { "leva 2 poções por partida", "leva 3 poções por partida" },
    };
    public static int Level(int page) => Math.Clamp(Store.Data.Levels.GetValueOrDefault(page, 1), 1, Max);
    public static int Cost(int page) => Level(page) >= Max ? 0 : Costs[Level(page) - 1];
    /// <summary>Valor do nivel atual: zero no primeiro.</summary>
    public static int Bonus(int page, int second, int third) => Level(page) switch { 2 => second, >= 3 => third, _ => 0 };
    public static bool Improve(int page)
    {
        if (!Effects.ContainsKey(page) || Level(page) >= Max || !Store.Spend(Cost(page))) return false;
        Store.Data.Levels[page] = Level(page) + 1; return true;
    }

    public static readonly Decoration[] Decorations =
    {
        new("flowers", "Canteiro de flores", 80, new Vector2(960, 748)),
        new("flags", "Bandeiras", 120, new Vector2(1428, 908)),
        new("torch", "Tochas", 150, new Vector2(735, 520), new Vector2(1185, 520)),
        new("tent", "Tenda roxa", 250, new Vector2(142, 508)),
        new("statue", "Estátua do herói", 500, new Vector2(1330, 640)),
        new("fountain", "Fonte", 800, new Vector2(570, 628)),
    };
    public static readonly (string key, string name, int cost)[] Backs =
    {
        ("fogueira", "Fogueira", 100), ("floresta", "Floresta", 150), ("torre", "Torre", 200), ("lua", "Lua", 300), ("dragao", "Dragão", 500), ("ouro", "Tesouro", 1000)
    };
    public static bool Shown(string deco) => Store.Data.Deco.GetValueOrDefault(deco);
    public static Texture2D Back() => Store.Data.Back == "" ? null : Ui.Art($"back_{Store.Data.Back}.png");
}

internal sealed partial class LegacyScreen
{
    private readonly HBoxContainer _works = Ui.Sep(new HBoxContainer(), 12);

    /// <summary>Nivel do lugar e botao de melhoria, ao lado do titulo da janela.</summary>
    private void DrawWorks()
    {
        Ui.Clear(_works);
        if (!Works.Effects.TryGetValue(_page, out var effects)) return;
        var level = Works.Level(_page);
        _works.AddChild(Ui.Text($"Nível {level}", 20, Ui.LevelColor(level - 1)));
        if (level > 1) _works.AddChild(Ui.Text(effects[level - 2], 16, Ui.Cream));
        if (level >= Works.Max) return;
        var cost = Works.Cost(_page); var page = _page; Button b = null;
        b = Ui.Btn($"Melhorar: {cost}", () => Ui.Ask(b, true, () =>
        {
            if (!Works.Improve(page)) return;
            Ui.Toast(Names[page], $"Nível {Works.Level(page)}: {effects[Works.Level(page) - 2]}"); CampScreen.Sfx("card_smith.mp3", 0.9f); Done(page);
        }), 170, 36, 17);
        b.Disabled = Store.Data.Gold < cost; _works.AddChild(b);
        _works.AddChild(Ui.Text(effects[level - 1], 16, Ui.Muted));
    }

    private void BuildDecor()
    {
        var row = Shelf(12, "Enfeites da vila", out var col);
        foreach (var item in Works.Decorations)
        {
            var o = item; var owned = Store.Data.Deco.ContainsKey(o.Key); var on = Works.Shown(o.Key);
            var c = Tile(row, Ui.Art($"v_deco_{o.Key}_d.webp"), o.Name, owned ? on ? "Na vila" : "Guardado" : " ", 190, 110, on);
            if (!owned) Pay(c, $"Comprar: {o.Cost}", o.Cost, true, () => { if (Store.Spend(o.Cost)) { Store.Data.Deco[o.Key] = true; Done(12); } }, 180);
            else Act(c, on ? "Guardar" : "Colocar", true, () => { Store.Data.Deco[o.Key] = !on; Done(12); }, 180);
        }
        col.AddChild(Ui.Text("Versos de carta: aparecem nos seus decks e nas cartas viradas do fim da partida", 19, Ui.Cream, true));
        var backs = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 20); col.AddChild(backs);
        foreach (var item in Works.Backs)
        {
            var (key, name, cost) = item; var owned = Store.Data.Backs.Contains(key); var on = Store.Data.Back == key;
            var p = Ui.Panel(12, 0.65f, on ? new Color(Ui.Gold, 0.9f) : null); backs.AddChild(p);
            var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(190, 0) }, 7); p.AddChild(c);
            c.AddChild(Ui.Image(Ui.Art($"back_{key}.png"), new Vector2(118, 166))); c.AddChild(Ui.Text(name, 19, Ui.Gold, true, Ui.TitleFont));
            if (!owned) Pay(c, $"Comprar: {cost}", cost, true, () => { if (Store.Spend(cost)) { Store.Data.Backs.Add(key); Store.Data.Back = key; Done(12); } }, 180);
            else Act(c, on ? "Retirar" : "Usar", true, () => { Store.Data.Back = on ? "" : key; Done(12); }, 180);
        }
    }
}
