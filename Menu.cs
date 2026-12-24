using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SpireLegacy;

[HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
internal static class MenuPatch
{
    private const string Name = "SpireLegacyButton";

    private static void Prefix(NMainMenu __instance)
    {
        try { CampScreen.Timeline = AccessTools.Field(typeof(NMainMenu), "_openTimeline")?.GetValue(__instance) is true; } catch (Exception e) { ModEntry.Error("linha do tempo", e); }
        try
        {
            var settings = __instance.GetNodeOrNull<NMainMenuTextButton>("MainMenuTextButtons/SettingsButton");
            if (settings == null) { ModEntry.Log("botao de configuracoes nao encontrado"); return; }
            var b = (NMainMenuTextButton)settings.Duplicate();
            b.Name = Name;
            b.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => CampScreen.Open(__instance)));
            settings.AddSibling(b);
        }
        catch (Exception e) { ModEntry.Error("menu", e); }
    }

    private static void Postfix(NMainMenu __instance)
    {
        Forge.Report();
        try { CampScreen.BindEscape(__instance); } catch (Exception e) { ModEntry.Error("ESC do menu", e); }
        SetText(__instance);
        Callable.From(() => { if (GodotObject.IsInstanceValid(__instance)) { SetText(__instance); CampScreen.AtMenu(__instance, true); } }).CallDeferred();
    }

    private static void SetText(NMainMenu menu)
    {
        try
        {
            var b = menu.GetNodeOrNull<NMainMenuTextButton>("MainMenuTextButtons/" + Name);
            if (b?.label != null) b.label.Text = CampScreen.Title;
        }
        catch (Exception e) { ModEntry.Error("texto do menu", e); }
    }
}

/// <summary>Colecao e decks do Acampamento (o restante esta em Pages.cs).</summary>
internal sealed partial class LegacyScreen
{
    // ---------- Colecao ----------
    private void BuildShop()
    {
        var page = _pages[3];
        Ui.Clear(page); _shopRefresh.Clear();
        var slots = new List<(CardModel model, Control slot, bool plus)>();
        var data = Store.Char(_char);
        var offers = Rules.CurrentOffers(_char);
        var col = Ui.Sep(new VBoxContainer(), 14); page.AddChild(col); Ui.Full(col);
        var filters = Ui.Sep(new HBoxContainer(), 8); col.AddChild(filters);
        var filterButtons = new List<Button>();
        Func<CardModel, bool> rule = _ => true; var query = ""; var mine = false;
        void Apply() { foreach (var (m, s, plus) in slots) s.Visible = rule(m) && (plus ? data.Better(m.Id.Entry) > 0 : !mine || data.Plain(m.Id.Entry) > 0) && (query.Trim().Length == 0 || (Rules.Found(m, data) && Search.Match(m, query))); }
        filters.AddChild(Search.Box(q => { query = q; Apply(); }, 240));
        void F(string t, Func<CardModel, bool> ok)
        {
            Button b = null;
            b = Ui.Btn(t, () =>
            {
                rule = ok; mine = t == "Minhas"; Apply();
                foreach (var o in filterButtons) Ui.Mark(o, o == b);
            }, 116, 36, 16);
            filterButtons.Add(b); filters.AddChild(b); Ui.Mark(b, filterButtons.Count == 1);
        }
        F("Todas", _ => true);
        F("Iniciais", c => c.Rarity == CardRarity.Basic);
        F("Comuns", c => c.Rarity == CardRarity.Common);
        F("Incomuns", c => c.Rarity == CardRarity.Uncommon);
        F("Raras", c => c.Rarity == CardRarity.Rare);
        F("Ofertas", c => offers.ContainsKey(c.Id.Entry));
        F("Descobertas", c => Rules.Found(c, data));
        F("Minhas", c => data.Owned.ContainsKey(c.Id.Entry));

        var grid = new GridContainer { Columns = 8 };
        grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 16);
        col.AddChild(Ui.Scroll(grid));
        foreach (var m in Rules.ShopCards(_char))
        {
            try { slots.Add((m, ShopCard(grid, m, data, offers, plus => slots.Add((m, plus, true))), false)); }
            catch (Exception e) { ModEntry.Error("carta " + m.Id.Entry, e); }
        }
        _shopRefresh.Add(Apply);
    }

    private Control ShopCard(GridContainer grid, CardModel model, CharData data, Dictionary<string, int> offers, Action<Control> added)
    {
        const float scale = 0.54f;
        var id = model.Id.Entry;
        var found = Rules.Found(model, data);
        var slot = Ui.Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }, 5);
        slot.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
        var frame = Ui.Frame(scale); slot.AddChild(frame);
        if (found) Ui.Hit(frame, () => Detail.Open(_root, model, 0, data, _ => Refresh()));
        var stock = Ui.Text("", 16, Ui.Cream, true); slot.AddChild(stock);
        var buy = Ui.Btn("", null, 160, 34, 16); var up = Ui.Btn("", null, 160, 34, 16);
        foreach (var b in new[] { buy, up }) { b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; slot.AddChild(b); }
        grid.AddChild(slot);

        if (!found)
        {
            // Carta ainda nao encontrada: aparece como na biblioteca do jogo, sem nome, preco nem compra.
            Ui.Card(frame, model, 0, scale, false, false);
            frame.Modulate = new Color(0.6f, 0.6f, 0.6f);
            stock.Text = "Encontre em uma partida"; stock.AddThemeColorOverride("font_color", Ui.Muted);
            buy.Text = "Não descoberta"; buy.Disabled = true; up.Visible = false;
            return slot;
        }

        int Full() => Rules.Price(model, _char, data, 0);
        var sale = offers.GetValueOrDefault(id);
        int Price() => Rules.Price(model, _char, data, sale);
        if (sale > 0)
        {
            // Etiqueta de oferta no canto da carta, sobre o desenho.
            var tag = new PanelContainer { ZIndex = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
            var box = new StyleBoxFlat { BgColor = new Color(0.72f, 0.16f, 0.12f), BorderColor = Ui.Gold };
            box.SetBorderWidthAll(2); box.SetCornerRadiusAll(6); box.SetContentMarginAll(5);
            tag.AddThemeStyleboxOverride("panel", box);
            tag.AddChild(Ui.Text($"-{sale}%", 18, Ui.Cream, true));
            frame.AddChild(tag);
            tag.Position = new Vector2(NCard.defaultSize.X * scale - 48, -6);
            buy.AddThemeColorOverride("font_color", Ui.Gold);
        }

        var art = Ui.Card(frame, model, 0, scale); if (art != null) frame.MoveChild(art, 0); // a etiqueta fica por cima
        Label plusStock = null; // pilha separada das aprimoradas, criada quando houver a primeira
        buy.Pressed += () => Ui.Ask(buy, true, () =>
        {
            var have = data.Owned.GetValueOrDefault(id);
            if (Store.Spend(Price())) { data.Owned[id] = have + 1; Store.Save(); }
            Refresh();
        });
        up.Pressed += () => Ui.Ask(up, true, () =>
        {
            if (data.Plain(id) > 0 && Store.Spend(Rules.UpgradeCost(model))) { data.UpgradeCopy(id); Store.Save(); }
            Refresh();
        });
        _shopRefresh.Add(() =>
        {
            var have = data.Owned.GetValueOrDefault(id);
            var ups = data.Better(id); var plain = have - ups;
            if (ups > 0 && plusStock == null)
            {
                var plus = Ui.Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }, 5);
                plus.AddChild(new Control { CustomMinimumSize = new Vector2(0, 12) });
                var plusFrame = Ui.Frame(scale); plus.AddChild(plusFrame);
                Ui.Card(plusFrame, model, 1, scale); Ui.Level(plusFrame, 1);
                Ui.Hit(plusFrame, () => Detail.Open(_root, model, 1, data, _ => Refresh()));
                plusStock = Ui.Text("", 16, Ui.Level1, true); plus.AddChild(plusStock);
                grid.AddChild(plus); grid.MoveChild(plus, slot.GetIndex() + 1); added(plus);
            }
            if (plusStock != null) plusStock.Text = ups == 1 ? "1 aprimorada" : $"{ups} aprimoradas";
            if (art is CanvasItem face) face.Modulate = plain > 0 ? Colors.White : new Color(0.8f, 0.8f, 0.8f);
            stock.Text = (plain == 0 ? "Nenhuma normal" : plain == 1 ? "1 normal" : $"{plain} normais") + (sale > 0 ? $", antes {Full()}" : "");
            stock.AddThemeColorOverride("font_color", plain > 0 ? Ui.Cream : Ui.Muted);
            buy.Text = sale > 0 ? $"Oferta: {Price()}" : $"Comprar: {Price()}";
            buy.Disabled = Store.Data.Gold < Price();
            up.Visible = plain > 0 && model.MaxUpgradeLevel > 0;
            up.Text = $"Aprimorar 1: {Rules.UpgradeCost(model)}";
            up.Disabled = Store.Data.Gold < Rules.UpgradeCost(model);
        });
        return slot;
    }

    // ---------- Decks ----------
    private void BuildDecks()
    {
        var page = _pages[4];
        Ui.Clear(page);
        var data = Store.Char(_char);
        var center = new CenterContainer(); page.AddChild(center); Ui.Full(center);
        var row = Ui.Sep(new HBoxContainer(), 34); center.AddChild(row);
        for (var i = 0; i < Rules.DeckSlots; i++)
        {
            var n = i;
            var deck = data.Decks[i];
            var size = new Vector2(270, 364);
            var panel = Ui.Image(Ui.Parchment, size); // o pergaminho dos submenus do jogo
            panel.StretchMode = TextureRect.StretchModeEnum.Scale;
            if (deck == null) panel.SelfModulate = new Color(0.55f, 0.55f, 0.55f);
            row.AddChild(panel);
            var col = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 9);
            panel.AddChild(col); Ui.Full(col);
            col.OffsetLeft = 26; col.OffsetRight = -34; col.OffsetTop = 26; col.OffsetBottom = -30;
            var name = Ui.Text(deck == null ? $"Espaço {n + 1}" : deck.Name, 24, deck == null ? Ui.Cream : Ui.Gold, true);
            name.ClipText = true; name.CustomMinimumSize = new Vector2(0, 32); col.AddChild(name);
            col.AddChild(deck != null && Works.Back() is { } sleeve ? Ui.Image(sleeve, new Vector2(66, 93)) : Ui.Image(_char.IconTexture, new Vector2(84, 84)));
            col.AddChild(Ui.Text(deck == null ? "Vazio" : $"{deck.Cards.Count} cartas", 18, Ui.Cream, true));
            var plusCount = deck?.Cards.Count(c => c.EndsWith('+')) ?? 0;
            if (plusCount > 0) col.AddChild(Ui.Text(plusCount == 1 ? "1 aprimorada" : $"{plusCount} aprimoradas", 16, Ui.Level1, true));
            var edit = Ui.Btn(deck == null ? "Criar deck" : "Editar", () => EditDeck(n));
            edit.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; col.AddChild(edit);
            if (deck == null) continue;
            var del = Ui.Btn("Excluir", null); del.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; col.AddChild(del);
            del.Icon = Ui.Res<Texture2D>(Ui.Trash); del.ExpandIcon = true;
            del.Pressed += () => Ui.Ask(del, true, () =>
            {
                data.Decks[n] = null;
                if (data.Selected == n) data.Selected = -1;
                Store.Save(); BuildDecks();
            });
        }
    }

    private void EditDeck(int slot, List<string> draft = null, string draftName = null, string query = "")
    {
        var page = _pages[4];
        Ui.Clear(page);
        var ch = _char;
        var data = Store.Char(ch);
        var available = Rules.Available(ch).OrderBy(a => CostOf(a.Card)).ThenBy(a => a.Card.Title).ThenBy(a => a.Level).ToList(); // por custo, como em um baralho
        var source = draft ?? data.Decks[slot]?.Cards ?? Rules.StartingIds(ch);
        var count = available.ToDictionary(a => a.Key, a => Math.Min(a.Max, source.Count(s => s == a.Key)));
        var min = Rules.MinDeck(ch);
        List<string> Current() => available.SelectMany(a => Enumerable.Repeat(a.Key, count[a.Key])).ToList();

        var col = Ui.Sep(new VBoxContainer(), 12); page.AddChild(col); Ui.Full(col);
        var top = Ui.Sep(new HBoxContainer(), 14); col.AddChild(top);
        var name = Ui.Field(draftName ?? data.Decks[slot]?.Name ?? $"Deck {slot + 1}", 280); name.MaxLength = 18; top.AddChild(name);
        var refresh = new List<Action>();
        var search = Search.Box(q => { query = q; foreach (var r in refresh) r(); }, 330); search.Text = query; top.AddChild(search);
        top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        var total = Ui.Text("", 19, Ui.Cream); var curve = new List<(ColorRect bar, Label n, Func<CardModel, bool> has)>();
        var save = Ui.Btn("Salvar", () =>
        {
            var ids = Current();
            var label = name.Text.Trim();
            data.Decks[slot] = new DeckData { Name = label.Length > 0 ? label : $"Deck {slot + 1}", Cards = ids };
            Store.Save(); BuildDecks();
        });
        top.AddChild(save);
        top.AddChild(Ui.Btn("Cancelar", BuildDecks));

        var halves = Ui.Sep(new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill }, 18); col.AddChild(halves);
        void Update()
        {
            var sum = count.Values.Sum();
            total.Text = sum < min ? $"{sum}/{Rules.MaxDeck}, faltam {min - sum}" : $"{sum}/{Rules.MaxDeck} cartas";
            total.AddThemeColorOverride("font_color", sum < min ? new Color(1f, 0.39f, 0.39f) : Ui.Cream);
            save.Disabled = sum < min || sum > Rules.MaxDeck;
            foreach (var r in refresh) r();
            var tops = curve.Select(c => available.Where(a => c.has(a.Card)).Sum(a => count[a.Key])).ToList();
            for (var i = 0; i < curve.Count; i++)
            {
                curve[i].bar.CustomMinimumSize = new Vector2(22, tops[i] == 0 ? 2 : 4 + 24f * tops[i] / Math.Max(1, tops.Max()));
                curve[i].bar.Color = tops[i] == 0 ? new Color(1, 1, 1, 0.15f) : new Color(0.35f, 0.7f, 0.78f);
                curve[i].n.Text = tops[i] == 0 ? "" : tops[i].ToString();
            }
        }
        void Side(string caption, bool inDeck)
        {
            // Deck em destaque (4 por fileira, contorno dourado); disponiveis em painel menor e mais discreto (3 por fileira).
            var panel = inDeck ? Ui.Panel(16, 0.95f, new Color(Ui.Gold, 0.6f)) : Ui.Panel(16, 0.35f);
            panel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
            if (inDeck) panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            halves.AddChild(panel);
            var side = Ui.Sep(new VBoxContainer(), 8); panel.AddChild(side);
            var head = Ui.Sep(new HBoxContainer { CustomMinimumSize = new Vector2(0, 62) }, 14); side.AddChild(head);
            head.AddChild(Ui.Text(caption, inDeck ? 27 : 21, inDeck ? Ui.Gold : Ui.Cream, false, Ui.TitleFont));
            if (inDeck)
            {
                head.AddChild(total);
                head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
                head.AddChild(Ui.Text("Custo", 15, Ui.Muted));
                foreach (var (tag, has) in new (string, Func<CardModel, bool>)[] { ("0", c => CostOf(c) == 0), ("1", c => CostOf(c) == 1), ("2", c => CostOf(c) == 2), ("3+", c => CostOf(c) is >= 3 and < 90), ("X", c => CostOf(c) >= 90) })
                {
                    var stack = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, CustomMinimumSize = new Vector2(24, 62) }, 0); head.AddChild(stack);
                    var n = Ui.Text("", 13, Ui.Cream, true); stack.AddChild(n);
                    var bar = new ColorRect { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore }; stack.AddChild(bar);
                    stack.AddChild(Ui.Text(tag, 13, Ui.Muted, true));
                    curve.Add((bar, n, has));
                }
            }
            const float scale = 0.5f, cellWidth = 190;
            var columns = inDeck ? 4 : 3;
            var grid = new GridContainer { Columns = columns };
            grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 20);
            var area = Ui.Scroll(grid); area.CustomMinimumSize = new Vector2(columns * cellWidth + (columns - 1) * 10 + 14, 0); area.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; side.AddChild(area);
            var none = Ui.Text(inDeck ? "Nenhuma carta no deck." : "Nenhuma carta disponível.", 17, Ui.Muted, true); side.AddChild(none); side.MoveChild(none, 1);
            var cells = new List<Control>();
            foreach (var (id, card, level, max) in available)
            {
                var cell = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(cellWidth, 0) }, 6); cells.Add(cell);
                cell.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
                var frame = Ui.Frame(scale); cell.AddChild(frame); grid.AddChild(cell);
                Ui.Card(frame, card, level, scale); Ui.Level(frame, level);
                // Quantidade em uma etiqueta sobre a carta
                var badge = Ui.Panel(4, 0.96f, Ui.Gold); badge.MouseFilter = Control.MouseFilterEnum.Ignore; badge.ZIndex = 2; frame.AddChild(badge);
                var amount = Ui.Text("", 18, Ui.Gold, true); badge.AddChild(amount);
                badge.CustomMinimumSize = new Vector2(38, 0); badge.Position = new Vector2(NCard.defaultSize.X * scale - 32, -4);
                Ui.Hit(frame, () => { List<string> ids = null; var label = ""; Detail.Open(_root, card, level, data, upgraded =>
                {
                    if (ids == null) { ids = Current(); label = name.Text; } // a tela de baixo e refeita a cada mudanca
                    // Uma copia mudou de normal para aprimorada: se a carta foi aberta pelo deck, e a copia dele que muda.
                    var plain = card.Id.Entry;
                    if (upgraded && ids.Contains(plain) && (inDeck || ids.Count(x => x == plain) > data.Plain(plain))) ids[ids.IndexOf(plain)] = plain + "+";
                    if (upgraded && inDeck && data.Decks[slot] is { } saved && saved.Cards.Contains(plain) && saved.Cards.Count(x => x == plain + "+") < data.Better(plain)) { saved.Cards[saved.Cards.IndexOf(plain)] = plain + "+"; Store.Save(); }
                    EditDeck(slot, ids, label, query); Refresh();
                }); });
                bool Full() => card.Rarity != CardRarity.Basic && available.Where(a => a.Card.Id == card.Id).Sum(a => count[a.Key]) >= Rules.MaxSame;
                var move = Ui.Btn(inDeck ? "Tirar" : "Incluir", () =>
                {
                    if (inDeck) { if (count[id] > 0) count[id]--; }
                    else if (count[id] < max && count.Values.Sum() < Rules.MaxDeck && !Full()) count[id]++;
                    Update();
                }, 130, 34, 16);
                cell.AddChild(Ui.Text(level > 0 ? $"Aprimorada +{level}" : "Normal", 15, Ui.LevelColor(level), true));
                move.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; cell.AddChild(move);
                refresh.Add(() =>
                {
                    var n = inDeck ? count[id] : max - count[id];
                    cell.Visible = n > 0 && Search.Match(card, query);
                    amount.Text = $"x{n}"; badge.Visible = n > 1;
                    if (!inDeck) { move.Disabled = Full() || count.Values.Sum() >= Rules.MaxDeck; move.Text = Full() ? $"Limite: {Rules.MaxSame}" : "Incluir"; }
                });
            }
            refresh.Add(() => none.Visible = cells.All(c => !c.Visible));
        }
        // Como no Hearthstone: a colecao a esquerda e o deck em montagem a direita, com uma barra entre os dois.
        Side("Disponíveis", false);
        halves.AddChild(new ColorRect { Color = new Color(Ui.Gold, 0.55f), CustomMinimumSize = new Vector2(3, 0), MouseFilter = Control.MouseFilterEnum.Ignore });
        Side("No deck", true);
        Update();
    }

    /// <summary>Custo para ordenar; X vai para o fim.</summary>
    private static int CostOf(CardModel c) => c.EnergyCost.CostsX ? 99 : Math.Max(0, c.EnergyCost.Canonical);
}
