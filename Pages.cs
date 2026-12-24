using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SpireLegacy;

/// <summary>Janela de cada lugar do Acampamento: estrutura, arvore geral, arvore do personagem e missoes.</summary>
internal sealed partial class LegacyScreen
{
    public static readonly string[] Names = { "Fogueira", "Campo de Treino", "Quadro de Avisos", "Loja", "Mesa de Decks", "Ferreiro", "Cozinha", "Horta", "Expedições", "Mercador Viajante", "Visitante", "Casa de Alquimia", "Decoração" };
    private static string _lastChar;
    public static string LastChar => _lastChar;
    private readonly Control _root = new();
    private readonly Label _gold, _status, _title;
    private readonly HBoxContainer _chars = Ui.Sep(new HBoxContainer(), 8);
    private readonly Control[] _pages = Names.Select(_ => new Control()).ToArray();
    private readonly List<(CharacterModel ch, Button b)> _charButtons = new();
    private readonly List<Action> _treeRefresh = new(), _shopRefresh = new();
    private CharacterModel _char, _shopFor;
    private int _page;

    public LegacyScreen(Control parent, int page, Action closed)
    {
        _char = Rules.Heroes().FirstOrDefault(c => c.Id.Entry == _lastChar) ?? Rules.Heroes().First();
        _root.Name = "SpireLegacyScreen"; _root.MouseFilter = Control.MouseFilterEnum.Stop;
        parent.AddChild(_root); Ui.Full(_root);
        var dim = new ColorRect { Color = new Color(0.01f, 0.02f, 0.03f, 0.78f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(dim); Ui.Full(dim);

        var margin = new MarginContainer();
        foreach (var (side, v) in new[] { ("left", 130), ("right", 130), ("top", 60), ("bottom", 60) }) margin.AddThemeConstantOverride("margin_" + side, v);
        _root.AddChild(margin); Ui.Full(margin);
        var window = Ui.Panel(26, 0.95f); margin.AddChild(window);
        var col = Ui.Sep(new VBoxContainer(), 14); window.AddChild(col);

        var head = Ui.Sep(new HBoxContainer(), 8); col.AddChild(head);
        _title = Ui.Text(Names[page], 38, Ui.Gold, false, Ui.TitleFont); head.AddChild(_title);
        head.AddChild(new Control { CustomMinimumSize = new Vector2(12, 0) }); head.AddChild(_works);
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        head.AddChild(_chars);
        head.AddChild(new Control { CustomMinimumSize = new Vector2(18, 0) });
        head.AddChild(Ui.Image(Ui.Coin, new Vector2(30, 30)));
        _gold = Ui.Text("", 25, Ui.Gold); head.AddChild(_gold);
        foreach (var ch in Rules.Heroes())
        {
            var c = ch;
            var frame = new Control { CustomMinimumSize = new Vector2(42, 42), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            frame.AddChild(Ui.Image(ch.IconTexture, new Vector2(42, 42)));
            _charButtons.Add((ch, Ui.Hit(frame, () => { _char = c; _lastChar = c.Id.Entry; Show(_page); })));
            _chars.AddChild(frame);
        }
        col.AddChild(new ColorRect { Color = new Color(1, 1, 1, 0.1f), CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

        var body = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill }; col.AddChild(body);
        foreach (var p in _pages) { body.AddChild(p); Ui.Full(p); }

        var foot = Ui.Sep(new HBoxContainer(), 18); col.AddChild(foot);
        void Leave() { _root.QueueFree(); closed(); }
        Ui.OnEscape(_root, Leave);
        var back = Ui.Btn("Voltar", Leave); foot.AddChild(back);
        _status = Ui.Text("", 17, Ui.Muted); foot.AddChild(_status);

        Show(page);
        _root.Modulate = new Color(1, 1, 1, 0);
        _root.CreateTween().TweenProperty(_root, "modulate:a", 1f, 0.18f);
        back.GrabFocus();
    }

    private void Show(int page)
    {
        try
        {
            _page = page;
            if (page == 0) BuildGeneral();
            if (page == 1) BuildClass();
            if (page == 2) BuildMissions();
            if (page == 3 && _shopFor != _char) { _shopFor = _char; BuildShop(); }
            if (page == 4) BuildDecks();
            if (page == 5) BuildSmith();
            if (page == 6) BuildKitchen();
            if (page == 7) BuildGarden();
            if (page == 8) BuildTrips();
            if (page == 9) BuildMerchant();
            if (page == 10) BuildVisitor();
            if (page == 11) BuildAlchemy();
            if (page == 12) BuildDecor();
            for (var i = 0; i < _pages.Length; i++) _pages[i].Visible = i == page;
            _chars.Visible = page is 3 or 4 or 5 || page == 1 && !_crew; _title.Text = Names[page];
            foreach (var (ch, b) in _charButtons) b.GetParent<Control>().Modulate = ch == _char ? Colors.White : new Color(0.38f, 0.38f, 0.38f);
            Refresh();
        }
        catch (Exception e) { ModEntry.Error("aba " + page, e); }
    }

    private void Refresh()
    {
        Ui.CloseAsk();
        _gold.Text = Store.Data.Gold.ToString(); DrawWorks();
        var name = _char.Title.GetFormattedText(); var data = Store.Char(_char);
        _status.Text = _page switch
        {
            0 => "Vale para todos os personagens. Cada época revelada na Linha do Tempo dá 1 ponto. Clique de novo em um bloco para devolver o ponto.",
            1 when _crew => "O treino continua com a janela fechada. Enquanto treina, o aventureiro não pode ser enviado.",
            1 => $"Só para {name}. Cada nível dá 1 ponto. Clique de novo em um bloco para devolver o ponto.",
            2 => "As missões avançam ao fim de cada partida solo no modo padrão.",
            3 => $"{name}: {Rules.ShopCards(_char).Count(c => Rules.Found(c, data))} de {Rules.ShopCards(_char).Count} cartas descobertas, {Rules.ShopCards(_char).Count(c => data.Owned.ContainsKey(c.Id.Entry))} na coleção. Clique em uma carta para ver os detalhes.",
            5 => "As cartas dos decks salvos e as do deck inicial ficam protegidas.",
            12 => "Os enfeites e os versos são só visuais.",
            8 => "O tempo das excursões passa mesmo com o jogo fechado. Clique em uma viagem para vê-la de perto.",
            > 5 => "O tempo da vila passa a cada partida solo em que você chega ao 5º andar.",
            _ => $"{name}: clique em uma carta para ver os detalhes. O deck é escolhido na seleção de personagem."
        };
        foreach (var r in _page < 2 ? _treeRefresh : _page == 3 ? _shopRefresh : new List<Action>()) r();
    }

    // ---------- Arvores ----------
    private const float NodeSize = 46;

    private sealed record NodeView(string Label, Func<int> Bought, int Index, Func<bool> Off, Action Undo, Func<bool> CanBuy, Action Buy, string Price, bool Gold = false);

    private void BuildGeneral()
    {
        var page = _pages[0]; Ui.Clear(page); _treeRefresh.Clear();
        var center = new CenterContainer(); page.AddChild(center); Ui.Full(center);
        var stack = Ui.Sep(new VBoxContainer(), 18); center.AddChild(stack);
        stack.AddChild(Points("Pontos disponíveis", Tree.Free, () => Tree.Free() + Tree.Spent()));
        var row = Ui.Sep(new HBoxContainer(), 14); stack.AddChild(row);
        var d = Store.Data;
        var built = new Dictionary<string, Control>();
        foreach (var c in Tree.Columns)
        {
            var nodes = c.Nodes.Select((n, i) => new NodeView(n.Label, () => d.Skills.GetValueOrDefault(c.Key), i,
                () => false, () => Tree.Return(c.Key, i),
                () => Tree.Free() >= c.Cost, () => Tree.Buy(c.Key, i, Tree.Free()), c.Cost == 1 ? "1 ponto" : $"{c.Cost} pontos")).ToList();
            var pct = c.Nodes[0].Percent;
            Func<string> total = c.Key == "forja" ? () => Tree.Bonus("forja", false) > 0 ? "2 cartas" : "1 carta" : c.Key == "cofre" ? () => $"{Tree.Share()}% do arrecadado" : () => $"+{Tree.Bonus(c.Key, pct)}{(pct ? "%" : "")} de +{c.Nodes.Sum(n => n.Value)}{(pct ? "%" : "")}";
            built[c.Key] = Column(c.Title, c.Icon, total, nodes, 212);
        }
        var energy = Rules.EnergyCosts.Select((cost, i) => new NodeView("+1 de energia", () => d.EnergyOwned, i,
            () => !d.EnergyOn[i], () => d.EnergyOn[i] = !d.EnergyOn[i], () => d.Gold >= cost,
            () => { if (Store.Spend(cost)) { d.EnergyOwned = i + 1; d.EnergyOn[i] = true; } }, $"{cost} de ouro", true)).ToList();
        built["energia"] = Column("Energia", "res://images/atlases/ui_atlas.sprites/card/energy_ironclad.tres", () => $"{3 + Store.EnergyBonus} por turno", energy, 212);
        // Colunas curtas dividem o mesmo espaco para tudo caber na tela.
        foreach (var group in new[] { new[] { "vida" }, new[] { "forca" }, new[] { "cofre" }, new[] { "ouro" }, new[] { "forja", "escudo" }, new[] { "energia", "descanso" } })
        {
            var pile = Ui.Sep(new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd }, 14); row.AddChild(pile);
            foreach (var k in group) pile.AddChild(built[k]);
        }
    }

    /// <summary>Mostrador de pontos: numero grande e um marcador por ponto.</summary>
    private Control Points(string title, Func<int> free, Func<int> total)
    {
        var panel = Ui.Panel(14, 0.75f, new Color(Ui.Gold, 0.55f)); panel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        var row = Ui.Sep(new HBoxContainer(), 16); panel.AddChild(row);
        var number = Ui.Text("", 44, Ui.Gold, true, Ui.TitleFont); number.CustomMinimumSize = new Vector2(56, 0); row.AddChild(number);
        var col = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 2); row.AddChild(col);
        col.AddChild(Ui.Text(title, 20, Ui.Cream));
        var used = Ui.Text("", 16, Ui.Muted); col.AddChild(used);
        var pips = Ui.Sep(new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }, 5); row.AddChild(pips);
        _treeRefresh.Add(() =>
        {
            int f = free(), t = total();
            if (number.Text != "" && number.Text != f.ToString())
            {
                number.PivotOffset = number.Size / 2; number.Scale = Vector2.One * 1.35f;
                number.CreateTween().TweenProperty(number, "scale", Vector2.One, 0.25).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            }
            number.Text = f.ToString(); number.AddThemeColorOverride("font_color", f > 0 ? Ui.Gold : Ui.Muted);
            used.Text = $"{t - f} de {t} em uso";
            Ui.Clear(pips);
            for (var i = 0; i < Math.Min(t, 24); i++)
            {
                var box = new StyleBoxFlat { BgColor = i < f ? Ui.Gold : new Color(1, 1, 1, 0.12f) }; box.SetCornerRadiusAll(6);
                var pip = new Panel { CustomMinimumSize = new Vector2(12, 12), MouseFilter = Control.MouseFilterEnum.Ignore }; pip.AddThemeStyleboxOverride("panel", box); pips.AddChild(pip);
            }
        });
        return panel;
    }

    private void BuildClass()
    {
        var page = _pages[1]; Ui.Clear(page); _treeRefresh.Clear();
        if (_crew) { BuildCrew(page); return; }
        var data = Store.Char(_char);
        var center = new CenterContainer(); page.AddChild(center); Ui.Full(center);
        var stack = Ui.Sep(new VBoxContainer(), 18); center.AddChild(stack);
        stack.AddChild(Points($"Pontos de {_char.Title.GetFormattedText()}", () => ClassTree.Points(data), () => Levels.Of(data.Xp).level));
        var row = Ui.Sep(new HBoxContainer(), 22); stack.AddChild(row);

        var card = Ui.Panel(20, 0.6f); card.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd; row.AddChild(card);
        var info = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(250, 0) }, 10); card.AddChild(info);
        info.AddChild(Ui.Image(_char.CharacterSelectIcon, new Vector2(132, 195)));
        var (level, into, need) = Levels.Of(data.Xp);
        info.AddChild(Ui.Text(_char.Title.GetFormattedText(), 26, Ui.Gold, true, Ui.TitleFont));
        info.AddChild(Ui.Text($"Nível {level}", 20, Ui.Cream, true));
        info.AddChild(Ui.Progress(need == 0 ? 1 : into, need, Ui.Gold, 250, 10));
        info.AddChild(Ui.Text(need == 0 ? "Nível máximo" : $"{into} de {need} XP", 15, Ui.Muted, true));
        info.AddChild(Ui.Text("Andar 5 XP, elite 20, chefe 60,\nvitória 100, mais as missões.", 15, Ui.Muted, true));

        var columns = ClassTree.For(_char);
        if (columns == null) { row.AddChild(Ui.Text("Este personagem ainda não tem árvore exclusiva.", 20, Ui.Cream)); CrewTabs(page); return; }
        foreach (var c in columns)
        {
            var nodes = c.Nodes.Select((n, i) => new NodeView(ClassTree.Label(n), () => data.ClassSkills.GetValueOrDefault(c.Key), i,
                () => false, () => ClassTree.Return(data, c.Key, i),
                () => ClassTree.Points(data) > 0, () => ClassTree.Buy(data, c.Key, i), "1 ponto")).ToList();
            var when = c.Nodes[0].Perk switch { Perk.Heal => "Após cada vitória", Perk.Lifesteal => "Do dano dos Ataques", _ => "No início do combate" };
            row.AddChild(Column(c.Title, c.Icon, () => when, nodes, columns.Length > 3 ? 240 : 262));
        }
        CrewTabs(page);
    }

    /// <summary>Coluna em painel proprio: titulo e total em cima, blocos crescendo de baixo para cima.</summary>
    private Control Column(string title, string icon, Func<string> total, List<NodeView> nodes, float width)
    {
        var panel = Ui.Panel(16, 0.6f); panel.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        var col = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) }, 0); panel.AddChild(col);
        var head = Ui.Sep(new HBoxContainer(), 10); col.AddChild(head);
        head.AddChild(Ui.Image(icon, new Vector2(34, 34)));
        var names = Ui.Sep(new VBoxContainer(), -4); head.AddChild(names);
        names.AddChild(Ui.Text(title, 21, Ui.Gold));
        var sum = Ui.Text("", 15, Ui.Muted); names.AddChild(sum); _treeRefresh.Add(() => sum.Text = total());
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
        for (var i = nodes.Count - 1; i >= 0; i--)
        {
            col.AddChild(NodeRow(nodes[i], icon));
            if (i == 0) break;
            var holder = new Control { CustomMinimumSize = new Vector2(0, 14) };
            var line = new ColorRect { Position = new Vector2(NodeSize / 2 + 4.5f, 0), Size = new Vector2(3, 14) };
            holder.AddChild(line); col.AddChild(holder);
            var n = nodes[i];
            _treeRefresh.Add(() => line.Color = n.Bought() > n.Index ? Ui.Gold : new Color(1, 1, 1, 0.12f));
        }
        return panel;
    }

    /// <summary>
    /// Bloco em tres estados: escolhido (aceso, com marca), disponivel (meio apagado, contorno claro) e bloqueado (apagado).
    /// Clicar em um escolhido devolve o ponto. A energia, paga com ouro, e so ligada e desligada.
    /// </summary>
    private Control NodeRow(NodeView v, string icon)
    {
        var row = new PanelContainer();
        var line = Ui.Sep(new HBoxContainer(), 12); row.AddChild(line);
        var holder = new Control { CustomMinimumSize = new Vector2(NodeSize, NodeSize), PivotOffset = new Vector2(NodeSize, NodeSize) / 2 }; line.AddChild(holder);
        var disc = new Panel { Size = new Vector2(NodeSize, NodeSize), MouseFilter = Control.MouseFilterEnum.Ignore }; holder.AddChild(disc);
        var art = Ui.Image(icon, new Vector2(28, 28)); holder.AddChild(art); art.Position = new Vector2(9, 9);
        var badge = new Panel { Size = new Vector2(20, 20), Position = new Vector2(NodeSize - 15, -4), MouseFilter = Control.MouseFilterEnum.Ignore }; holder.AddChild(badge);
        var green = new StyleBoxFlat { BgColor = new Color(0.25f, 0.62f, 0.28f), BorderColor = Ui.Cream }; green.SetBorderWidthAll(1); green.SetCornerRadiusAll(10);
        badge.AddThemeStyleboxOverride("panel", green);
        badge.AddChild(new Line2D { Points = new[] { new Vector2(5.5f, 10.5f), new Vector2(8.8f, 14f), new Vector2(14.5f, 6.5f) }, Width = 2.4f, DefaultColor = Colors.White, Antialiased = true });
        var text = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, -5); line.AddChild(text);
        var label = Ui.Text(v.Label, 17, Ui.Cream); text.AddChild(label);
        var state = Ui.Text("", 14, Ui.Muted); text.AddChild(state);
        Ui.Hit(row, () =>
        {
            var bought = v.Bought();
            if (bought > v.Index) v.Undo();
            else if (bought < v.Index || !v.CanBuy()) return;
            else if (v.Gold) { Ui.Ask(row, false, () => { v.Buy(); Done(); }); return; }
            else v.Buy();
            Done();
        });
        void Done()
        {
            holder.Scale = Vector2.One * 1.25f;
            holder.CreateTween().TweenProperty(holder, "scale", Vector2.One, 0.3).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            Store.Save(); Refresh();
        }
        _treeRefresh.Add(() =>
        {
            var bought = v.Bought(); var own = bought > v.Index; var on = own && !v.Off(); var ready = own ? !on : bought == v.Index && v.CanBuy();
            var back = new StyleBoxFlat { BgColor = on ? new Color(0.95f, 0.72f, 0.25f, 0.16f) : Colors.Transparent }; back.SetCornerRadiusAll(26); back.SetContentMarginAll(6);
            row.AddThemeStyleboxOverride("panel", back);
            var box = new StyleBoxFlat { BgColor = on ? new Color(0.74f, 0.2f, 0.12f) : new Color(0.05f, 0.07f, 0.09f), BorderColor = on ? new Color(1f, 0.87f, 0.45f) : ready ? new Color(0.35f, 0.75f, 0.8f) : new Color(1, 1, 1, 0.3f) };
            box.SetBorderWidthAll(on ? 3 : ready ? 2 : 1); box.SetCornerRadiusAll((int)NodeSize / 2);
            if (on) { box.ShadowColor = new Color(1f, 0.7f, 0.2f, 0.55f); box.ShadowSize = 10; }
            disc.AddThemeStyleboxOverride("panel", box);
            badge.Visible = on;
            art.Modulate = on ? Colors.White : new Color(0.5f, 0.5f, 0.55f);
            line.Modulate = new Color(1, 1, 1, on ? 1f : ready ? 0.72f : 0.35f);
            label.AddThemeColorOverride("font_color", on ? Ui.Gold : Ui.Cream);
            state.Text = on ? "Ativo" : own ? "Desligado" : bought == v.Index ? v.Price : "Bloqueado";
            state.AddThemeColorOverride("font_color", on ? Ui.Cream : ready ? new Color(0.45f, 0.85f, 0.88f) : Ui.Muted);
        });
        return row;
    }

    // ---------- Missoes ----------
    private void BuildMissions()
    {
        var page = _pages[2]; Ui.Clear(page);
        var center = new CenterContainer(); page.AddChild(center); Ui.Full(center);
        var panel = Ui.Panel(24, 0.6f); center.AddChild(panel);
        var daily = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(520, 0) }, 16); panel.AddChild(daily);
        daily.AddChild(Ui.Text("Missões diárias", 25, Ui.Gold, false, Ui.TitleFont));
        daily.AddChild(Ui.Text("Três por dia, valem ouro. Trocam à meia-noite.", 16, Ui.Muted));
        foreach (var m in Missions.Today().Missions) daily.AddChild(MenuMissionsPatch.Claimable(m, () => Show(2)));
    }
}
