using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace SpireLegacy;

/// <summary>Pesquisa por nome ou texto da carta, sem diferenciar acentos nem maiusculas.</summary>
internal static class Search
{
    private static readonly Dictionary<string, string> Cache = new();

    public static string Plain(string s)
    {
        s = Regex.Replace(s ?? "", @"\[/?[^\]]*\]", "").ToLowerInvariant();
        try
        {
            var sb = new StringBuilder();
            foreach (var c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString();
        }
        catch { return s; }
    }

    public static bool Match(CardModel card, string query)
    {
        var q = Plain(query).Trim();
        if (q.Length == 0) return true;
        if (!Cache.TryGetValue(card.Id.Entry, out var text))
        {
            var d = "";
            try { d = card.GetDescriptionForPile(PileType.None); } catch { }
            Cache[card.Id.Entry] = text = Plain(card.Title + " " + d);
        }
        return q.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(text.Contains);
    }

    public static LineEdit Box(Action<string> changed, float width)
    {
        var e = Ui.Field("", width);
        e.PlaceholderText = "Pesquisar carta";
        e.ClearButtonEnabled = true;
        e.TextChanged += t => changed(t);
        return e;
    }
}

/// <summary>Explicacoes escritas: textos oficiais do jogo mais exemplos com numeros.</summary>
public static class Explain
{
    private static string Turns(int n) => n == 1 ? "1 turno" : $"{n} turnos";

    /// <summary>Exemplo para um efeito; n e a quantidade dada pela carta.</summary>
    public static string Power(string type, int n) => type switch
    {
        "StrengthPower" => $"com {n} de Força, um Ataque de 6 passa a causar {6 + n} por golpe.",
        "DexterityPower" => $"com {n} de Destreza, uma carta de 5 de Proteção passa a dar {5 + n}.",
        "VulnerablePower" => $"um Ataque de 10 em um alvo Vulnerável causa 15. Com {n}, dura {Turns(n)}.",
        "WeakPower" => $"um inimigo que causaria 12 de dano causa 9. Com {n}, dura {Turns(n)}.",
        "FrailPower" => "uma carta de 8 de Proteção dá só 6.",
        "PoisonPower" => n > 1 ? $"com {n} de Veneno, o alvo perde {n} PV, no turno seguinte {n - 1}, e assim até acabar." : "com 1 de Veneno, o alvo perde 1 PV e o efeito acaba.",
        "DoomPower" => $"com {n} de Ruína, um inimigo com {n} PV ou menos é destruído no final do turno dele.",
        "ThornsPower" => $"com {n} de Espinhos, quem ataca você sofre {n} de dano a cada golpe.",
        "PlatingPower" => n > 1 ? $"com {n} de Blindagem, você recebe {n} de Proteção neste turno, {n - 1} no próximo, e assim por diante." : "você recebe 1 de Proteção e o efeito acaba.",
        "RegenPower" => n > 1 ? $"com {n} de Regeneração, você cura {n} PV neste turno, {n - 1} no próximo, e assim por diante." : "você cura 1 PV e o efeito acaba.",
        "VigorPower" => $"com {n} de Vigor, o próximo Ataque de 6 causa {6 + n}. Depois disso, o Vigor acaba.",
        "IntangiblePower" => "um golpe de 40 tira apenas 1 PV.",
        "ArtifactPower" => "se tentarem aplicar Fraqueza em quem tem Artefato, nada acontece e 1 de Artefato é gasto.",
        "BufferPower" => "um golpe que tiraria 40 PV não tira nenhum e gasta 1 de Amortecedor.",
        "RitualPower" => $"com {n} de Ritual, são {n} de Força a mais a cada turno: {n}, {2 * n}, {3 * n}...",
        _ => null
    };

    /// <summary>Exemplo para palavras-chave, pelo nome em portugues.</summary>
    public static string Keyword(string title) => Search.Plain(title) switch
    {
        "exaurir" => "você usa a carta uma vez e ela só volta no próximo combate.",
        "eterea" => "se você terminar o turno sem jogá-la, ela sai do combate.",
        "inata" => "ela sempre vem na sua primeira mão.",
        "manter" => "se não jogar a carta agora, ela continua na mão no próximo turno.",
        "sagaz" => "se outra carta mandar descartar esta, ela é jogada sem gastar Energia.",
        "atordoamento" => "um inimigo que ia atacar perde a vez.",
        "letal" => "é preciso que o golpe desta carta seja o que derrota o inimigo.",
        _ => null
    };

    public static string Damage(int d)
    {
        var hp = Math.Max(40, d + 10);
        var guard = d > 1 ? $" Se ele tiver {(d + 1) / 2} de Proteção, perde só {d - (d + 1) / 2}." : "";
        return $"a cada golpe de {d}, um monstro com {hp} PV fica com {hp - d}.{guard}";
    }

    public static string Block(int b) => $"se um monstro atacar com {b + 4} de dano, a Proteção segura {b} e você perde só 4 PV.";
}

/// <summary>Carta ampliada com a explicacao ao lado.</summary>
internal static class Detail
{
    private const string GoldHex = "#efc851", BlueHex = "#87ceeb", ExampleHex = "#8fd0c8";

    /// <summary>changed: avisa a tela de baixo que uma copia foi comprada (false) ou aprimorada (true).</summary>
    public static void Open(Control root, CardModel card, int level, CharData data, Action<bool> changed)
    {
        try { Ui.CloseAsk(); Build(root, card, level, data, changed); }
        catch (Exception e) { ModEntry.Error("detalhe da carta", e); }
    }

    private static void Build(Control root, CardModel card, int level, CharData data, Action<bool> changed)
    {
        const float scale = 1.4f;
        var layer = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 20 };
        root.AddChild(layer); Ui.Full(layer);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.82f), MouseFilter = Control.MouseFilterEnum.Ignore };
        layer.AddChild(dim); Ui.Full(dim);
        Ui.Hit(layer, () => layer.QueueFree()).FocusMode = Control.FocusModeEnum.None; // clicar fora fecha

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(center); Ui.Full(center);
        var row = Ui.Sep(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 90); center.AddChild(row);

        var left = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore }, 20); row.AddChild(left);
        var frame = Ui.Frame(scale); frame.PivotOffset = NCard.defaultSize * scale / 2f; left.AddChild(frame);
        var toggle = Ui.Btn("", null, 330); toggle.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        toggle.Visible = card.MaxUpgradeLevel > 0; left.AddChild(toggle);

        // Copias do jogador e aprimoramento
        var id = card.Id.Entry;
        var own = Ui.Panel(16, 0.9f); own.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; own.CustomMinimumSize = new Vector2(390, 0); left.AddChild(own);
        var ownCol = Ui.Sep(new VBoxContainer(), 10); own.AddChild(ownCol);
        var counts = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 34); ownCol.AddChild(counts);
        Label Count(string caption)
        {
            var c = Ui.Sep(new VBoxContainer(), -4); counts.AddChild(c);
            var n = Ui.Text("", 28, Ui.Cream, true, Ui.TitleFont); c.AddChild(n); c.AddChild(Ui.Text(caption, 15, Ui.Muted, true));
            return n;
        }
        Label all = Count("Unidades"), plain = Count("Normais"), better = Count("Aprimoradas");
        var buy = Ui.Btn("", null, 330, 42, 18); buy.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; ownCol.AddChild(buy);
        var up1 = Ui.Btn("", null, 330, 42, 18); up1.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; ownCol.AddChild(up1);
        var purse = Ui.Text("", 15, Ui.Muted, true); ownCol.AddChild(purse);
        var cost = Rules.UpgradeCost(card);
        var sale = data.Offers?.GetValueOrDefault(id) ?? 0; var owner = Rules.Characters().FirstOrDefault(h => ReferenceEquals(Store.Char(h), data)) ?? Rules.Characters().First(); var price = 0;
        void Counts()
        {
            price = Rules.Price(card, owner, data, sale);
            var have = data.Owned.GetValueOrDefault(id);
            all.Text = have.ToString(); plain.Text = data.Plain(id).ToString(); better.Text = data.Better(id).ToString();
            better.AddThemeColorOverride("font_color", data.Better(id) > 0 ? Ui.Gold : Ui.Cream);
            var can = data.Plain(id) > 0 && card.MaxUpgradeLevel > 0;
            up1.Text = card.MaxUpgradeLevel == 0 ? "Esta carta não tem aprimoramento" : can ? $"Aprimorar 1 unidade: {cost} de ouro" : "Todas aprimoradas";
            up1.Disabled = !can || Store.Data.Gold < cost;
            up1.Visible = have > 0;
            buy.Text = sale > 0 ? $"Comprar 1: {price} de ouro (-{sale}%)" : $"Comprar 1: {price} de ouro";
            buy.Disabled = Store.Data.Gold < price;
            purse.Text = $"Seu ouro: {Store.Data.Gold}";
        }
        Counts();

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(760, 720), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        panel.AddThemeStyleboxOverride("panel", Ui.StonePanel(40)); row.AddChild(panel);
        var col = Ui.Sep(new VBoxContainer(), 12); panel.AddChild(col);
        var title = Ui.Text("", 44, Ui.Gold, false, Ui.TitleFont); col.AddChild(title);
        var text = new RichTextLabel { BbcodeEnabled = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SelectionEnabled = false };
        text.AddThemeFontSizeOverride("normal_font_size", 25); text.AddThemeFontSizeOverride("bold_font_size", 27);
        if (Ui.Res<Font>("res://themes/kreon_regular_shared.tres") is { } f) text.AddThemeFontOverride("normal_font", f);
        if (Ui.Res<Font>(Ui.BoldFont) is { } fb) text.AddThemeFontOverride("bold_font", fb);
        text.AddThemeColorOverride("default_color", Ui.Cream); text.AddThemeConstantOverride("line_separation", 3);
        col.AddChild(text);
        var close = Ui.Btn("Fechar", () => layer.QueueFree());
        col.AddChild(close); Ui.OnEscape(layer, () => layer.QueueFree());

        void Draw(int up)
        {
            Ui.Clear(frame);
            Ui.Card(frame, card, up, scale, true); // em verde, o que mudou no ultimo aprimoramento
            var model = Forge.At(card, up);
            title.Text = model.Title;
            text.Text = Describe(model);
            text.ScrollToLine(0);
            toggle.Text = up >= Math.Min(Forge.Max, card.MaxUpgradeLevel) ? "Ver normal" : up == 0 ? "Ver 1º aprimoramento" : "Ver 2º aprimoramento";
        }
        var now = level;
        up1.Pressed += () => Ui.Ask(up1, true, () =>
        {
            if (data.Plain(id) < 1 || !Store.Spend(cost)) return;
            data.UpgradeCopy(id); Store.Save();
            now = 1; Draw(1); Counts();
            frame.Scale = Vector2.One * 1.12f;
            frame.CreateTween().TweenProperty(frame, "scale", Vector2.One, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            Tell(true);
        });
        buy.Pressed += () => Ui.Ask(buy, true, () =>
        {
            var have = data.Owned.GetValueOrDefault(id);
            if (!Store.Spend(price)) return;
            data.Owned[id] = have + 1; Store.Save();
            Counts(); Tell(false);
        });
        void Tell(bool upgraded) { try { changed(upgraded); } catch (Exception e) { ModEntry.Error("tela de baixo", e); } }
        toggle.Pressed += () => { now = now >= Math.Min(Forge.Max, card.MaxUpgradeLevel) ? 0 : now + 1; Draw(now); };
        Draw(now);

        layer.Modulate = new Color(1, 1, 1, 0);
        layer.CreateTween().TweenProperty(layer, "modulate:a", 1f, 0.15);
        frame.Scale = Vector2.One * 0.6f;
        frame.CreateTween().TweenProperty(frame, "scale", Vector2.One, 0.25).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        close.GrabFocus();
    }

    private static string Describe(CardModel card)
    {
        var sb = new StringBuilder();
        void Part(string head, string body, string example)
        {
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append($"[b][color={GoldHex}]{head}[/color][/b]\n{Tags(body)}");
            if (example != null) sb.Append($"\n[color={ExampleHex}]Exemplo: {example}[/color]");
        }
        int? Var(string key)
        {
            try { return card.DynamicVars.Keys.Contains(key) ? card.DynamicVars[key].IntValue : null; } catch { return null; }
        }

        var type = card.Type switch { CardType.Attack => "Ataque", CardType.Skill => "Técnica", CardType.Power => "Poder", _ => "Carta" };
        var rarity = card.Rarity switch { CardRarity.Common => "comum", CardRarity.Uncommon => "incomum", CardRarity.Rare => "rara", _ => "inicial" };
        var cost = card.EnergyCost.CostsX ? "Gasta toda a sua Energia (X)" : $"Custa {card.EnergyCost.Canonical} de Energia";
        sb.Append($"{type}, {rarity}. {cost}.");

        string what = null;
        try { what = card.GetDescriptionForPile(PileType.None); } catch (Exception e) { ModEntry.Error("texto da carta", e); }
        if (!string.IsNullOrWhiteSpace(what)) Part("O que ela faz", what, null);

        if (card.Type == CardType.Attack && Var("Damage") is > 0 and var d) Part("Dano", "Tira PV do inimigo. A Proteção dele absorve antes.", Explain.Damage(d));
        if (card.Type != CardType.Power && card.GainsBlock && Var("Block") is > 0 and var b) Part("Proteção", "Absorve o dano que você receberia, até o seu próximo turno.", Explain.Block(b));

        var seen = new HashSet<string> { "Proteção" }; // ja explicada acima quando a carta a concede
        if (!sb.ToString().Contains("]Proteção[/color][/b]")) seen.Clear();
        try
        {
            foreach (var tip in card.HoverTips)
            {
                if (tip is HoverTip h)
                {
                    if (string.IsNullOrWhiteSpace(h.Title) || !seen.Add(h.Title)) continue;
                    var name = h.CanonicalModel?.GetType().Name;
                    var example = name != null ? Explain.Power(name, Math.Max(1, Var(name) ?? 2)) : null;
                    Part(h.Title, h.Description, example ?? Explain.Keyword(h.Title));
                }
                else if (tip is CardHoverTip k && k.Card != null && seen.Add(k.Card.Title))
                {
                    var t = "";
                    try { t = k.Card.GetDescriptionForPile(PileType.None); } catch { }
                    Part("Carta relacionada: " + k.Card.Title, t, null);
                }
            }
        }
        catch (Exception e) { ModEntry.Error("termos da carta", e); }
        return sb.ToString();
    }

    /// <summary>Converte as marcas de cor proprias do jogo em BBCode comum e descarta as demais.</summary>
    public static string Tags(string s)
    {
        s = Regex.Replace(s ?? "", @"\[(gold|blue|red|green|purple|orange|pink|aqua)\]", m => "[color=" + m.Groups[1].Value switch
        {
            "gold" => GoldHex, "blue" => BlueHex, "red" => "#ff6464", "green" => "#7fff00", "purple" => "#c89bff", "orange" => "#ffa500", "pink" => "#ff9ecb", _ => "#2aebbe"
        } + "]");
        s = Regex.Replace(s, @"\[/(gold|blue|red|green|purple|orange|pink|aqua)\]", "[/color]");
        return Regex.Replace(s, @"\[/?(?!/?(?:color|img|b|i|u)\b)[a-z_]+[^\]]*\]", "");
    }
}
