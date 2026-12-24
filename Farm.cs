using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Potions;

namespace SpireLegacy;

public sealed class Plot
{
    public string Seed { get; set; } = "";
    public int At { get; set; }        // partida em que foi plantada
    public int Seen { get; set; }      // ultima partida ja processada
    public int Need { get; set; }      // 0 nada, 1 agua, 2 praga
    public int Missed { get; set; }    // cuidados que ficaram para tras
}

public sealed class FarmData
{
    public List<Plot> Plots { get; set; } = new();
    public Dictionary<string, int> Seeds { get; set; } = new();
    public Dictionary<string, int> Items { get; set; } = new();   // ingredientes colhidos
    public Dictionary<string, int> Shelf { get; set; } = new();   // pocoes prontas
    public List<string> Bag { get; set; } = new();                // pocoes que vao na proxima partida
    public string LastDrop { get; set; } = "";                    // combate do ultimo sorteio, para nao repetir ao recarregar
    public string LastMarked { get; set; } = "";
    public bool Gift { get; set; }
}

public sealed record Plant(string Key, string Name, string Seed, int Runs, int Tier);
public sealed record Recipe(string Key, Func<PotionModel> Model, params (string item, int n)[] Needs);

/// <summary>Horta e alquimia: sementes caem dos combates, crescem com as partidas e viram ingredientes de pocao.</summary>
public static class Farm
{
    private static FarmData D => Store.Data.Farm;
    private static int Now => Store.Data.Camp.Runs;
    private static readonly Random Rng = new();

    public static readonly Plant[] Plants =
    {
        new("erva", "Erva Rubra", "Semente rubra", 1, 0), new("gelo", "Folha de Gelo", "Semente gelada", 2, 0), new("cogumelo", "Cogumelo Dourado", "Esporo dourado", 2, 0),
        new("raiz", "Raiz de Fogo", "Semente ardente", 3, 1), new("lirio", "Lírio da Lua", "Bulbo lunar", 3, 1), new("dragao", "Flor do Dragão", "Semente do dragão", 4, 2),
    };
    public static Plant Of(string key) => Plants.FirstOrDefault(p => p.Key == key);

    public static readonly Recipe[] Recipes =
    {
        new("bloqueio", () => ModelDb.Potion<BlockPotion>(), ("gelo", 2), ("cogumelo", 1)),
        new("agilidade", () => ModelDb.Potion<SwiftPotion>(), ("gelo", 1), ("erva", 1), ("cogumelo", 1)),
        new("energia", () => ModelDb.Potion<EnergyPotion>(), ("cogumelo", 2), ("erva", 1)),
        new("fraqueza", () => ModelDb.Potion<WeakPotion>(), ("gelo", 1), ("erva", 2)),
        new("fogo", () => ModelDb.Potion<FirePotion>(), ("raiz", 1), ("erva", 2)),
        new("forca", () => ModelDb.Potion<StrengthPotion>(), ("raiz", 1), ("erva", 1), ("cogumelo", 1)),
        new("explosiva", () => ModelDb.Potion<ExplosiveAmpoule>(), ("raiz", 2), ("cogumelo", 1)),
        new("sangue", () => ModelDb.Potion<BloodPotion>(), ("lirio", 1), ("erva", 2)),
        new("destreza", () => ModelDb.Potion<DexterityPotion>(), ("lirio", 1), ("gelo", 1), ("erva", 1)),
        new("regeneracao", () => ModelDb.Potion<RegenPotion>(), ("lirio", 2), ("gelo", 1)),
        new("bronze", () => ModelDb.Potion<LiquidBronze>(), ("dragao", 1), ("raiz", 1), ("gelo", 1)),
        new("copia", () => ModelDb.Potion<Duplicator>(), ("dragao", 1), ("lirio", 1), ("cogumelo", 1)),
    };

    public static int PlotCount => new[] { 3, 4, 6 }[Works.Level(7) - 1];
    public static int BagSize => Works.Level(11);
    public static int Total(Dictionary<string, int> d) => d.Values.Sum();
    private static void Add(Dictionary<string, int> d, string k, int n) { d[k] = d.GetValueOrDefault(k) + n; if (d[k] <= 0) d.Remove(k); }

    public static void Migrate(SaveData d)
    {
        d.Farm ??= new(); var f = d.Farm;
        f.Plots ??= new(); f.Seeds ??= new(); f.Items ??= new(); f.Shelf ??= new(); f.Bag ??= new();
        if (!f.Gift) { f.Gift = true; Add(f.Seeds, "erva", 2); Add(f.Seeds, "gelo", 1); Add(f.Seeds, "cogumelo", 1); } // para comecar
        if (d.Camp.PlantedAt >= 0) { d.Camp.PlantedAt = -1; d.Camp.Potions++; } // o canteiro antigo vira a pocao que renderia
    }

    // ---------- Horta ----------
    /// <summary>Avanca as plantas ate a partida atual. A cada partida pode surgir sede ou praga.</summary>
    public static void Tick()
    {
        while (D.Plots.Count < PlotCount) D.Plots.Add(new Plot());
        var changed = false;
        foreach (var p in D.Plots.Where(p => p.Seed != "" && p.Seen < Now))
        {
            for (; p.Seen < Now; p.Seen++)
            {
                if (p.Need != 0) p.Missed++;
                p.Need = Left(p, p.Seen + 1) <= 0 ? 0 : Rng.Next(10) switch { < 5 => 1, < 8 => 2, _ => 0 };
            }
            changed = true;
        }
        if (changed) Store.Save();
    }
    private static int Left(Plot p, int now) => Of(p.Seed) is { } plant ? plant.Runs - (now - p.At) : 0;
    public static int Left(Plot p) => Math.Max(0, Left(p, Now));
    public static bool Ripe(Plot p) => p.Seed != "" && Left(p) == 0;
    public static int Yield(Plot p) => Math.Max(1, 3 - p.Missed);

    public static bool Sow(Plot p, string seed)
    {
        if (p.Seed != "" || D.Seeds.GetValueOrDefault(seed) < 1) return false;
        Add(D.Seeds, seed, -1); p.Seed = seed; p.At = p.Seen = Now; p.Need = 1; p.Missed = 0;
        return true;
    }
    public static bool Care(Plot p) { if (p.Need == 0) return false; p.Need = 0; return true; }
    public static int Harvest(Plot p)
    {
        if (!Ripe(p)) return 0;
        var n = Yield(p); Add(D.Items, p.Seed, n); p.Seed = ""; p.Need = p.Missed = 0; return n;
    }
    public static void GiveSeed(string key, int n = 1) => Add(D.Seeds, key, n);

    /// <summary>Semente sorteada apos o combate: 25% nos comuns, 60% nos elites, 100% nos chefes. Nulo = nao veio.</summary>
    public static Plant Roll(Random rng, bool elite, bool boss)
    {
        if (rng.Next(100) >= (boss ? 100 : elite ? 60 : 25)) return null;
        var roll = rng.Next(100); var tier = boss ? (roll < 30 ? 2 : roll < 75 ? 1 : 0) : elite ? (roll < 10 ? 2 : roll < 50 ? 1 : 0) : roll < 3 ? 2 : roll < 25 ? 1 : 0;
        var pool = Plants.Where(p => p.Tier == tier).ToList();
        return pool[rng.Next(pool.Count)];
    }

    // ---------- Alquimia ----------
    public static bool CanBrew(Recipe r) => r.Needs.All(n => D.Items.GetValueOrDefault(n.item) >= n.n);
    public static bool Brew(Recipe r)
    {
        if (!CanBrew(r)) return false;
        foreach (var (item, n) in r.Needs) Add(D.Items, item, -n);
        Add(D.Shelf, r.Key, 1);
        if (D.Bag.Count < BagSize) D.Bag.Add(r.Key); // ja separa para a proxima partida, se couber
        return true;
    }
    public static int Packed(string key) => D.Bag.Count(k => k == key);
    public static bool Pack(string key) { if (D.Bag.Count >= BagSize || Packed(key) >= D.Shelf.GetValueOrDefault(key)) return false; D.Bag.Add(key); return true; }
    public static bool Unpack(string key) => D.Bag.Remove(key);

    /// <summary>Entrega as pocoes separadas. As que nao couberem nos espacos do heroi continuam na prateleira.</summary>
    public static void Deliver(Player player, List<string> notes)
    {
        foreach (var key in D.Bag.ToList())
        {
            if (Recipes.FirstOrDefault(r => r.Key == key) is not { } r || D.Shelf.GetValueOrDefault(key) < 1) { D.Bag.Remove(key); continue; }
            if (!player.HasOpenPotionSlots) break;
            try { player.AddPotionInternal(r.Model().ToMutable(), -1, true); Add(D.Shelf, key, -1); D.Bag.Remove(key); notes.Add("poção " + key); }
            catch (Exception e) { ModEntry.Error("pocao " + key, e); }
        }
        D.Bag.RemoveAll(k => D.Shelf.GetValueOrDefault(k) < 1);
    }
}

internal sealed partial class LegacyScreen
{
    private Plot _sowing;
    private static HBoxContainer Bag(string title, Dictionary<string, int> have, string art, Func<Plant, string> name)
    {
        var row = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 18);
        row.AddChild(Ui.Text(title, 18, Ui.Gold));
        foreach (var p in Farm.Plants)
        {
            var n = have.GetValueOrDefault(p.Key);
            var one = Ui.Sep(new HBoxContainer { TooltipText = name(p), MouseFilter = Control.MouseFilterEnum.Stop }, 4); one.Modulate = n > 0 ? Colors.White : new Color(0.45f, 0.45f, 0.5f); row.AddChild(one);
            one.AddChild(Ui.Image(Ui.Art($"{art}_{p.Key}.png"), new Vector2(40, 40))); one.AddChild(Ui.Text($"x{n}", 18, Ui.Cream));
        }
        return row;
    }

    private void BuildGarden()
    {
        Farm.Tick();
        var d = Store.Data.Farm; var host = _pages[7]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer(), 18); center.AddChild(col);
        col.AddChild(Bag("Sementes", d.Seeds, "seed", p => p.Seed));
        col.AddChild(Bag("Colheita", d.Items, "ing", p => p.Name));
        if (_sowing != null && (_sowing.Seed != "" || Farm.Total(d.Seeds) == 0)) _sowing = null;
        if (_sowing != null)
        {
            col.AddChild(Ui.Text("O que plantar?", 24, Ui.Gold, true, Ui.TitleFont));
            var pick = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 14); col.AddChild(pick);
            foreach (var plant in Farm.Plants.Where(p => d.Seeds.GetValueOrDefault(p.Key) > 0))
            {
                var c = Tile(pick, Ui.Art($"ripe_{plant.Key}.png"), plant.Name, $"Colhe após {RunsText(plant.Runs)}\nVocê tem {d.Seeds[plant.Key]}", 200, 150);
                Act(c, "Plantar", true, () => { if (Farm.Sow(_sowing, plant.Key)) { _sowing = null; Done(7); CampScreen.Sfx("sts_sfx_shovel_v1.mp3", 0.6f); } }, 180);
            }
            var cancel = Ui.Btn("Cancelar", () => { _sowing = null; Show(7); }); cancel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; col.AddChild(cancel);
            return;
        }
        var grid = new GridContainer { Columns = d.Plots.Count == 4 ? 4 : 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; col.AddChild(grid);
        grid.AddThemeConstantOverride("h_separation", 16); grid.AddThemeConstantOverride("v_separation", 14);
        foreach (var plot in d.Plots) PlotTile(grid, plot);
        col.AddChild(Ui.Text("As sementes caem dos inimigos. Regue e tire as pragas entre as partidas: cuidada, a planta rende 3; cada descuido tira 1.", 17, Ui.Cream, true));
    }

    private void PlotTile(Container grid, Plot plot)
    {
        var ripe = Farm.Ripe(plot); var plant = Farm.Of(plot.Seed);
        var panel = Ui.Panel(12, 0.6f, ripe ? new Color(Ui.Gold, 0.9f) : plot.Need != 0 ? new Color(0.45f, 0.75f, 1f, 0.8f) : null); grid.AddChild(panel);
        var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(300, 0) }, 4); panel.AddChild(c);
        var bed = new Control { CustomMinimumSize = new Vector2(300, 150), MouseFilter = Control.MouseFilterEnum.Ignore, ClipContents = true }; c.AddChild(bed);
        void Layer(string art, float y) { var i = Ui.Image(Ui.Art(art), new Vector2(170, 170)); bed.AddChild(i); i.Size = new Vector2(170, 170); i.Position = new Vector2(65, y); i.PivotOffset = new Vector2(85, 126);
            if (!art.StartsWith("plant") && !art.StartsWith("ripe")) return;
            var t = i.CreateTween().SetLoops(); t.TweenProperty(i, "rotation", 0.035f, 1.3).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(i, "rotation", -0.035f, 1.3).SetTrans(Tween.TransitionType.Sine); }
        Layer("plot.png", -8);
        if (plant != null) Layer(ripe ? $"ripe_{plant.Key}.png" : Farm.Left(plot) * 2 > plant.Runs || plant.Runs == 1 ? "plant1.png" : "plant2.png", -14);
        c.AddChild(Ui.Text(plant == null ? "Canteiro livre" : plant.Name, 20, plant == null ? Ui.Muted : Ui.Gold, true, Ui.TitleFont));
        c.AddChild(Ui.Text(plant == null ? " " : ripe ? $"Pronta: rende {Farm.Yield(plot)}" : $"Falta{(Farm.Left(plot) == 1 ? "" : "m")} {RunsText(Farm.Left(plot))}" + (plot.Need == 1 ? ", com sede" : plot.Need == 2 ? ", com praga" : ""), 16, Ui.Cream, true));
        if (plant == null) Act(c, Farm.Total(Store.Data.Farm.Seeds) > 0 ? "Plantar" : "Sem sementes", Farm.Total(Store.Data.Farm.Seeds) > 0, () => { _sowing = plot; Show(7); }, 220);
        else if (ripe) Act(c, "Colher", true, () => { var n = Farm.Harvest(plot); if (n > 0) { Ui.Toast("Colheita", $"+{n} {plant.Name}"); Done(7); } }, 220);
        else Act(c, plot.Need == 1 ? "Regar" : plot.Need == 2 ? "Tirar praga" : "Bem cuidada", plot.Need != 0, () => { var water = plot.Need == 1; if (Farm.Care(plot)) { Done(7); CampScreen.Sfx(water ? "potion_slosh_1.mp3" : "slash_attack.mp3", 0.6f); } }, 220);
    }

    private void BuildAlchemy()
    {
        var d = Store.Data.Farm; var host = _pages[11]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer(), 14); center.AddChild(col);
        col.AddChild(Bag("Ingredientes", d.Items, "ing", p => p.Name));
        col.AddChild(Ui.Text($"Bolsa da próxima partida: {d.Bag.Count} de {Farm.BagSize}" + (Store.Data.Camp.Potions > 0 ? $". Poções surpresa guardadas: {Store.Data.Camp.Potions}, uma vai a cada partida" : ""), 18, Ui.Cream, true));
        var grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; col.AddChild(grid);
        grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12);
        foreach (var item in Farm.Recipes)
        {
            var r = item; PotionModel potion; string title, text;
            try { potion = r.Model(); title = potion.Title.GetFormattedText(); text = System.Text.RegularExpressions.Regex.Replace(Detail.Tags(potion.DynamicDescription.GetFormattedText()), @"\[[^\]]*\]", ""); }
            catch (Exception e) { ModEntry.Error("receita " + r.Key, e); continue; }
            var can = Farm.CanBrew(r); var have = d.Shelf.GetValueOrDefault(r.Key); var packed = Farm.Packed(r.Key);
            var panel = Ui.Panel(10, 0.62f, can ? new Color(Ui.Gold, 0.75f) : null); grid.AddChild(panel);
            var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(362, 178) }, 5); panel.AddChild(c);
            var head = Ui.Sep(new HBoxContainer(), 10); c.AddChild(head);
            head.AddChild(Ui.Image(potion.Image, new Vector2(62, 62)));
            var info = Ui.Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }, 0); head.AddChild(info);
            info.AddChild(Ui.Text(title, 18, Ui.Gold)); info.AddChild(Ui.Wrap(Ui.Text(text, 14, Ui.Cream), 270));
            c.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
            var needs = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 12); c.AddChild(needs);
            foreach (var (key, n) in r.Needs)
            {
                var own = d.Items.GetValueOrDefault(key); var one = Ui.Sep(new HBoxContainer { TooltipText = Farm.Of(key).Name, MouseFilter = Control.MouseFilterEnum.Stop }, 3); needs.AddChild(one);
                one.AddChild(Ui.Image(Ui.Art($"ing_{key}.png"), new Vector2(32, 32))); one.AddChild(Ui.Text($"{Math.Min(own, 99)}/{n}", 16, own >= n ? Ui.Level1 : new Color(1f, 0.55f, 0.45f)));
            }
            var foot = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 8); c.AddChild(foot);
            Act(foot, "Preparar", can, () => { if (Farm.Brew(r)) { Done(11); CampScreen.Sfx("gain_potion.mp3", 0.8f); } }, 120);
            foot.AddChild(Ui.Text($"Tem {have}", 16, have > 0 ? Ui.Cream : Ui.Muted));
            Act(foot, packed > 0 ? $"Tirar ({packed})" : "Levar", packed > 0 || have > 0 && d.Bag.Count < Farm.BagSize, () => { if (packed > 0 ? Farm.Unpack(r.Key) : Farm.Pack(r.Key)) Done(11); }, 120);
        }
    }
}
