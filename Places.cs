using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

/// <summary>Janelas dos lugares da vila: Ferreiro, Cozinha, Horta, Expedicoes, Mercador e Visitante.</summary>
internal sealed partial class LegacyScreen
{
    private void Done(int page) { Store.Save(); _shopFor = null; CampScreen.Sfx("card_select.mp3", 0.8f); Show(page); }

    private HBoxContainer Shelf(int page, string note, out VBoxContainer col)
    {
        var host = _pages[page]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        col = Ui.Sep(new VBoxContainer(), 24); center.AddChild(col);
        if (note != "") col.AddChild(Ui.Text(note, 19, Ui.Cream, true));
        var row = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 20); col.AddChild(row);
        return row;
    }

    /// <summary>Cartao padrao: imagem, titulo, texto e botoes.</summary>
    private static VBoxContainer Tile(Container row, Texture2D icon, string title, string text, float width, float iconSize = 76, bool lit = false)
    {
        var p = Ui.Panel(20, 0.65f, lit ? new Color(Ui.Gold, 0.8f) : null); row.AddChild(p);
        var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) }, 10); p.AddChild(c);
        if (icon != null) c.AddChild(Ui.Image(icon, new Vector2(iconSize, iconSize)));
        c.AddChild(Ui.Text(title, 23, Ui.Gold, true, Ui.TitleFont));
        c.AddChild(Ui.Wrap(Ui.Text(text, 17, Ui.Cream, true), width));
        return c;
    }

    private static Button Act(Container c, string text, bool enabled, Action click, float width = 210)
    {
        var b = Ui.Btn(text, click, width, 38, 17); b.Disabled = !enabled; b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.AddChild(b); return b;
    }
    private static Button Pay(Container c, string text, int cost, bool enabled, Action yes, float width = 210)
    {
        Button b = null; b = Act(c, text, enabled && Store.Data.Gold >= cost, () => Ui.Ask(b, true, yes), width); return b;
    }

    // ---------- Cozinha ----------
    private void BuildKitchen()
    {
        var ready = Village.Meals.FirstOrDefault(m => m.Key == Store.Data.Camp.Meal);
        var row = Shelf(6, ready == null ? "Escolha uma refeição para a próxima partida." : $"Pronto para a próxima partida: {ready.Name}.", out _);
        foreach (var m in Village.Meals)
        {
            var c = Tile(row, Ui.Res<Texture2D>(m.Icon), m.Name, m.Text, 270, 76, m == ready);
            if (m == ready) c.AddChild(Ui.Text("Servida", 18, Ui.Gold, true));
            else Pay(c, $"Preparar: {Village.MealCost(m)}", Village.MealCost(m), ready == null, () => { if (Village.Cook(m)) Done(6); });
        }
    }

    // ---------- Mercador ----------
    private void BuildMerchant()
    {
        var camp = Store.Data.Camp;
        var bought = camp.Relic != ""; var relic = Village.Relic(bought ? camp.Relic : camp.Offer);
        var row = Shelf(9, bought ? "Guardada para a próxima partida." : relic == null ? "O mercador já vendeu tudo por hoje." : "Só hoje. A relíquia vale apenas na próxima partida.", out _);
        if (relic == null) return;
        var text = ""; try { text = Detail.Tags(relic.DynamicDescription.GetFormattedText()); } catch (Exception e) { ModEntry.Error("texto da reliquia", e); }
        text = System.Text.RegularExpressions.Regex.Replace(text, @"\[[^\]]*\]", "");
        var c = Tile(row, relic.BigIcon ?? relic.Icon, relic.Title.GetFormattedText(), text, 420, 170, bought);
        if (!bought) Pay(c, $"Comprar: {Village.RelicCost}", Village.RelicCost, true, () => { if (Village.BuyRelic()) Done(9); });
    }

    // ---------- Visitante ----------
    private void BuildVisitor()
    {
        var v = Village.Current();
        var row = Shelf(10, v == null ? "O visitante seguiu viagem." : "", out _);
        if (v == null) return;
        row.AddChild(Ui.Image(Ui.Art("camp_visitor.png"), new Vector2(315, 345)));
        var c = Tile(row, null, $"“{v.Speech}”", $"Você dá: {v.Give}\nVocê recebe: {v.Get}", 460); c.Alignment = BoxContainer.AlignmentMode.Center;
        var pair = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 14); c.AddChild(pair);
        Act(pair, "Aceitar", Store.Data.Gold >= v.Cost, () =>
        {
            var hero = Village.VisitorHero();
            if (!Village.Accept(out var card)) return;
            if (card == null) { Done(10); return; }
            Store.Save(); _shopFor = null; Seen(card);
            CardReveal.Show(_root, card, "Presente do visitante", $"{card.Title} entrou na coleção de {hero.Title.GetFormattedText()}.", () => Show(10));
        }, 170);
        Act(pair, "Recusar", true, () => { Village.Dismiss(); Done(10); }, 170);
        c.AddChild(Ui.Text("Ele vai embora depois da sua resposta.", 16, Ui.Muted, true));
    }

    private static void Seen(CardModel card) { try { SaveManager.Instance.MarkCardAsSeen(card); } catch (Exception e) { ModEntry.Error("registrar descoberta", e); } }

    // ---------- Ferreiro ----------
    private readonly List<string> _picks = new();
    private string _picksFor; private CardRarity? _smithFilter;

    private void BuildSmith()
    {
        if (_picksFor != _char.Id.Entry) { _picks.Clear(); _picksFor = _char.Id.Entry; }
        var page = _pages[5]; Ui.Clear(page);
        var data = Store.Char(_char); var ch = _char;
        var stock = Smith.Stock(ch, data);
        _picks.RemoveAll(k => stock.All(s => s.Key != k));

        var halves = Ui.Sep(new HBoxContainer(), 22); page.AddChild(halves); Ui.Full(halves);
        var left = Ui.Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }, 12); halves.AddChild(left);
        var chips = Ui.Sep(new HBoxContainer(), 8); left.AddChild(chips);
        var refresh = new List<Action>();
        var chipButtons = new List<(Button b, CardRarity? r)>();
        void Filter() { foreach (var (b, r) in chipButtons) Ui.Mark(b, r == _smithFilter); foreach (var r in refresh) r(); }
        foreach (var (text, r) in new (string, CardRarity?)[] { ("Todas", null), ("Iniciais", CardRarity.Basic), ("Comuns", CardRarity.Common), ("Incomuns", CardRarity.Uncommon), ("Raras", CardRarity.Rare) })
        {
            var b = Ui.Btn(text, () => { _smithFilter = r; Filter(); }, 122, 36, 16); chips.AddChild(b); chipButtons.Add((b, r));
        }
        if (stock.Count == 0) left.AddChild(Ui.Text("Nenhuma carta livre. As dos decks salvos e as do deck inicial ficam protegidas.", 19, Ui.Gold));
        const float scale = 0.46f;
        var grid = new GridContainer { Columns = 5 };
        grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 18);
        left.AddChild(Ui.Scroll(grid));

        halves.AddChild(new ColorRect { Color = new Color(Ui.Gold, 0.5f), CustomMinimumSize = new Vector2(3, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        var bench = Ui.Panel(20, 0.8f, new Color(Ui.Gold, 0.6f)); halves.AddChild(bench);
        var col = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(500, 0) }, 14); bench.AddChild(col);
        col.AddChild(Ui.Text("Bancada", 27, Ui.Gold, true, Ui.TitleFont));
        var slots = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 14); col.AddChild(slots);
        var info = Ui.Wrap(Ui.Text("", 18, Ui.Cream, true), 480); col.AddChild(info);
        var fuse = Act(col, "Fundir", false, null, 300); var sell = Act(col, "Vender", false, null, 300); var clear = Act(col, "Limpar", false, null, 300);
        col.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        col.AddChild(Ui.Wrap(Ui.Text("Fundir: 3 cartas da mesma raridade viram 1 da raridade seguinte. Três raras viram outra rara. Três aprimoradas geram uma aprimorada.\nVender: metade do preço de compra.", 16, Ui.Muted, true), 480));

        void Bench()
        {
            Ui.CloseAsk(); Ui.Clear(slots);
            for (var i = 0; i < 3; i++)
            {
                var frame = Ui.Frame(0.48f); slots.AddChild(frame);
                var empty = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
                var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.35f), BorderColor = new Color(1, 1, 1, 0.22f) }; box.SetBorderWidthAll(2); box.SetCornerRadiusAll(10);
                empty.AddThemeStyleboxOverride("panel", box); frame.AddChild(empty); Ui.Full(empty);
                if (i >= _picks.Count) continue;
                var k = _picks[i]; var s = stock.First(x => x.Key == k);
                Ui.Card(frame, s.Card, s.Level, 0.48f);
                Ui.Hit(frame, () => { _picks.Remove(k); Bench(); });
            }
            var chosen = _picks.Select(k => stock.First(s => s.Key == k)).ToList();
            var same = chosen.Count == Smith.Need && chosen.All(s => s.Card.Rarity == chosen[0].Card.Rarity);
            var value = chosen.Sum(s => Smith.Price(s.Card, s.Level));
            info.Text = chosen.Count == 0 ? "Clique nas cartas para colocá-las aqui." : chosen.Count > 3 ? $"{chosen.Count} cartas escolhidas. Para fundir, escolha só 3." :
                chosen.Count == 3 && !same ? "As 3 cartas precisam ser da mesma raridade para fundir." : same ? $"Resultado: 1 carta {Smith.Name(Smith.Next(chosen[0].Card.Rarity))} aleatória." : $"{chosen.Count} de 3 para fundir.";
            fuse.Disabled = !same; sell.Disabled = chosen.Count == 0; clear.Disabled = chosen.Count == 0;
            sell.Text = chosen.Count == 0 ? "Vender" : $"Vender por {value}";
            foreach (var r in refresh) r();
        }
        clear.Pressed += () => { _picks.Clear(); Bench(); };
        sell.Pressed += () => Ui.Ask(sell, true, () =>
        {
            var total = Smith.Sell(ch, _picks); if (total <= 0) return;
            _picks.Clear(); try { MegaCrit.Sts2.Core.Commands.SfxCmd.Play("event:/sfx/ui/gold/gold_2", 1f); } catch { }
            Done(5);
        });
        fuse.Pressed += () => Ui.Ask(fuse, true, () =>
        {
            var pool = Smith.Pool(ch, _picks);
            if (Smith.Fuse(ch, _picks, new Random(), out var level) is not { } prize) return;
            _picks.Clear(); Store.Save(); _shopFor = null; Seen(prize); // a carta ja esta garantida antes da animacao
            Roulette.Spin(_root, pool, prize, level, () => CardReveal.Show(_root, prize, "O Ferreiro forjou", $"{prize.Title}{(level > 0 ? "+" : "")}: você tem {data.Owned.GetValueOrDefault(prize.Id.Entry)}.", () => Show(5), level));
        });

        foreach (var item in stock)
        {
            var s = item;
            var cell = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(186, 0) }, 4); grid.AddChild(cell);
            cell.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
            var frame = Ui.Frame(scale); cell.AddChild(frame); Ui.Card(frame, s.Card, s.Level, scale); Ui.Level(frame, s.Level);
            Ui.Hit(frame, () => { if (_picks.Count(k => k == s.Key) < s.Max) { _picks.Add(s.Key); CampScreen.Sfx("card_deal.mp3", 0.6f); Bench(); } });
            var note = Ui.Text("", 16, Ui.Cream, true); cell.AddChild(note);
            refresh.Add(() =>
            {
                var used = _picks.Count(k => k == s.Key);
                cell.Visible = _smithFilter == null || s.Card.Rarity == _smithFilter;
                frame.Modulate = used >= s.Max ? new Color(0.4f, 0.4f, 0.4f) : Colors.White;
                note.Text = $"x{s.Max - used}, vale {Smith.Price(s.Card, s.Level)}";
            });
        }
        Filter(); Bench();
    }
}

/// <summary>Ferreiro: 3 cartas da mesma raridade viram 1 da seguinte; qualquer carta livre pode ser vendida.</summary>
public static class Smith
{
    public const int Need = 3;

    /// <summary>Cartas livres: fora dos decks salvos e alem das do deck inicial.</summary>
    public static List<Stock> Stock(CharacterModel ch, CharData data)
    {
        int Used(string key) => data.Decks.Where(d => d != null).Select(d => d.Cards.Count(c => c == key)).DefaultIfEmpty(0).Max();
        var keep = Rules.Starters(ch).ToDictionary(g => g.Key, g => g.Count());
        var list = new List<Stock>();
        foreach (var c in Rules.ShopCards(ch))
        {
            var id = c.Id.Entry; var spare = data.Owned.GetValueOrDefault(id) - keep.GetValueOrDefault(id);
            var plain = Math.Max(0, Math.Min(data.Plain(id) - Used(id), spare));
            var better = Math.Max(0, Math.Min(data.Better(id) - Used(id + "+"), spare - plain));
            if (plain > 0) list.Add(new Stock(id, c, 0, plain));
            if (better > 0) list.Add(new Stock(id + "+", c, 1, better));
        }
        return list;
    }

    public static int Fusions(CharacterModel ch) => Stock(ch, Store.Char(ch)).GroupBy(s => s.Card.Rarity).Sum(g => g.Sum(s => s.Max) / Need);
    public static CardRarity Next(CardRarity r) => r switch { CardRarity.Basic => CardRarity.Common, CardRarity.Common => CardRarity.Uncommon, _ => CardRarity.Rare };
    public static string Name(CardRarity r) => r switch { CardRarity.Basic => "inicial", CardRarity.Common => "comum", CardRarity.Uncommon => "incomum", _ => "rara" };

    /// <summary>Metade do que a carta custa sem oferta (mais o aprimoramento), para baixo, em multiplos de 5.</summary>
    public static int Price(CardModel c, int level) => (Rules.BuyCost(c) + (level > 0 ? Rules.UpgradeCost(c) : 0)) / 10 * 5;

    private static List<Stock> Check(CharacterModel ch, List<string> keys)
    {
        var stock = Stock(ch, Store.Char(ch)); var found = new List<Stock>();
        foreach (var g in keys.GroupBy(k => k))
        {
            var s = stock.FirstOrDefault(x => x.Key == g.Key);
            if (s == null || s.Max < g.Count()) return null;
            found.AddRange(Enumerable.Repeat(s, g.Count()));
        }
        return found;
    }
    private static void Take(CharData data, Stock s)
    {
        var id = s.Card.Id.Entry;
        if (s.Level > 0) data.Ups[id] = data.Better(id) - 1;
        if (--data.Owned[id] <= 0) { data.Owned.Remove(id); data.Ups.Remove(id); }
    }

    public static int Sell(CharacterModel ch, List<string> keys)
    {
        if (Check(ch, keys) is not { Count: > 0 } cards) return 0;
        var total = cards.Sum(s => Price(s.Card, s.Level));
        foreach (var s in cards) Take(Store.Char(ch), s);
        Store.Data.Gold += total;
        return total;
    }

    public static List<CardModel> Pool(CharacterModel ch, List<string> keys)
    {
        var used = keys.Select(k => k.TrimEnd('+')).ToHashSet(); var all = Rules.ShopCards(ch);
        var from = all.First(c => c.Id.Entry == used.First()).Rarity;
        return all.Where(c => c.Rarity == Next(from) && !used.Contains(c.Id.Entry)).ToList();
    }

    public static CardModel Fuse(CharacterModel ch, List<string> keys, Random rng, out int level)
    {
        level = 0;
        if (keys.Count != Need || Check(ch, keys) is not { } cards || cards.Any(s => s.Card.Rarity != cards[0].Card.Rarity)) return null;
        var pool = Pool(ch, keys); if (pool.Count == 0) return null;
        var prize = pool[rng.Next(pool.Count)]; var data = Store.Char(ch); var id = prize.Id.Entry;
        if (cards.All(s => s.Level > 0) && prize.MaxUpgradeLevel > 0) level = 1;
        foreach (var s in cards) Take(data, s);
        var ups = data.Better(id);
        data.Owned[id] = data.Owned.GetValueOrDefault(id) + 1;
        if (level > 0) data.Ups[id] = ups + 1;
        return prize;
    }
}

/// <summary>Fita de cartas que gira, desacelera e para na sorteada.</summary>
internal static class Roulette
{
    public static void Spin(Control root, List<CardModel> pool, CardModel prize, int level, Action done)
    {
        const float scale = 0.55f, step = 190; const int count = 26, target = 21;
        var rng = new Random();
        var layer = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 25 }; root.AddChild(layer); Ui.Full(layer);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.86f), MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(dim); Ui.Full(dim);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(center); Ui.Full(center);
        var size = NCard.defaultSize * scale; var width = step * 7;
        var window = new Control { CustomMinimumSize = new Vector2(width, size.Y + 50), ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore }; center.AddChild(window);
        var strip = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; window.AddChild(strip);
        for (var i = 0; i < count; i++)
        {
            var frame = new Control { Size = size, Position = new Vector2(i * step + (step - size.X) / 2, 25), MouseFilter = Control.MouseFilterEnum.Ignore }; strip.AddChild(frame);
            Ui.Card(frame, i == target ? prize : pool[rng.Next(pool.Count)], level, scale);
        }
        var marker = new ColorRect { Color = Ui.Gold, Size = new Vector2(4, size.Y + 50), Position = new Vector2(width / 2 - 2, 0), MouseFilter = Control.MouseFilterEnum.Ignore }; window.AddChild(marker);
        foreach (var x in new[] { 0f, width - 160 }) window.AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.45f), Position = new Vector2(x, 0), Size = new Vector2(160, size.Y + 50), MouseFilter = Control.MouseFilterEnum.Ignore });

        var end = target * step + step / 2 - width / 2; var last = -1;
        var stop = end + (float)(rng.NextDouble() - 0.5) * step * 0.6f;
        void At(float x)
        {
            strip.Position = new Vector2(-x, 0);
            var now = (int)((x + width / 2) / step);
            if (now != last) { last = now; CampScreen.Sfx("map_hover.mp3", 0.7f); }
        }
        At(0);
        Ui.OnEscape(layer, () => { }); // nao interrompe o sorteio
        var t = layer.CreateTween();
        t.TweenMethod(Callable.From<float>(At), 0f, stop, 4.2).SetTrans(Tween.TransitionType.Quart).SetEase(Tween.EaseType.Out);
        t.TweenMethod(Callable.From<float>(At), stop, end, 0.3).SetTrans(Tween.TransitionType.Sine);
        t.TweenInterval(0.4);
        t.TweenCallback(Callable.From(() => { layer.QueueFree(); done(); }));
    }
}
