using System;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace SpireLegacy;

/// <summary>Pecas visuais montadas com as imagens e fontes do proprio jogo, carregadas da instalacao.</summary>
internal static class Ui
{
    public static readonly Color Cream = new(1f, 0.965f, 0.886f), Gold = new(0.937f, 0.784f, 0.318f),
        Muted = new(0.68f, 0.66f, 0.6f), Dim = new(0.5f, 0.5f, 0.5f);

    private const string Common = "res://images/packed/common_ui/";
    public const string Parchment = Common + "submenu_panel_short.png", Stone = Common + "submenu_compendium_button.png",
        Skip = "res://images/ui/reward_screen/reward_skip_button.png", Banner = "res://images/ui/reward_screen/reward_banner.png",
        Trash = "res://images/packed/main_menu/delete_button.png", Coin = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_gold.tres",
        Fuzzy = "res://images/ui/fuzzy_nine_patch_char_select.png";
    public const string TitleFont = "res://themes/spectral_glphy_space_two.tres", BoldFont = "res://themes/kreon_bold_shared.tres";

    public static T Res<T>(string path) where T : Resource => ResourceLoader.Exists(path) ? ResourceLoader.Load<T>(path) : null;

    public static void Full(Control c) => c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

    public static void Font(Control c, int size, Color color, string font = BoldFont)
    {
        if (Res<Font>(font) is { } f) c.AddThemeFontOverride("font", f);
        c.AddThemeFontSizeOverride("font_size", size);
        c.AddThemeColorOverride("font_color", color);
        c.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.4f));
        c.AddThemeConstantOverride("outline_size", Math.Max(8, size / 4));
    }

    public static Label Text(string t, int size, Color color, bool center = false, string font = BoldFont)
    {
        var l = new Label { Text = t, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (center) l.HorizontalAlignment = HorizontalAlignment.Center;
        Font(l, size, color, font);
        return l;
    }

    public static TextureRect Image(string path, Vector2 size) => Image(Res<Texture2D>(path), size);
    // ExpandMode vem antes de Size: na ordem contraria o Godot impoe o tamanho original da imagem.
    public static TextureRect Image(Texture2D tex, Vector2 size) => new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        Texture = tex, CustomMinimumSize = size, Size = size,
        MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
    };

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Own = new();

    /// <summary>Imagem criada para o mod, embutida na DLL.</summary>
    public static Texture2D Art(string name)
    {
        if (Own.TryGetValue(name, out var t) && GodotObject.IsInstanceValid(t)) return t;
        using var stream = typeof(Ui).Assembly.GetManifestResourceStream(name);
        if (stream == null) return null;
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var img = new Godot.Image();
        return Own[name] = (name.EndsWith(".webp") ? img.LoadWebpFromBuffer(bytes) : img.LoadPngFromBuffer(bytes)) == Error.Ok ? ImageTexture.CreateFromImage(img) : null;
    }

    public static StyleBox Tex(string path, Color tint, int margin, int pad)
    {
        if (Res<Texture2D>(path) is not { } t)
        {
            var flat = new StyleBoxFlat { BgColor = new Color(0.16f, 0.3f, 0.34f) * tint };
            flat.SetCornerRadiusAll(8); flat.SetContentMarginAll(pad);
            return flat;
        }
        var s = new StyleBoxTexture { Texture = t, ModulateColor = tint };
        s.SetTextureMarginAll(margin); s.SetContentMarginAll(pad);
        return s;
    }

    public static StyleBox StonePanel(int pad) => Tex(Stone, new Color(0.62f, 0.78f, 1.15f), 46, pad);

    public static Button Btn(string text, Action click, float width = 170, float height = 42, int size = 19)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(width, height), ClipText = true, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        Font(b, size, Cream);
        b.AddThemeColorOverride("font_hover_color", Gold);
        b.AddThemeColorOverride("font_pressed_color", Gold);
        b.AddThemeColorOverride("font_focus_color", Cream);
        b.AddThemeColorOverride("font_disabled_color", Muted);
        b.AddThemeStyleboxOverride("normal", Tex(Skip, Colors.White, 0, 8));
        b.AddThemeStyleboxOverride("hover", Tex(Skip, new Color(1.25f, 1.25f, 1.25f), 0, 8));
        b.AddThemeStyleboxOverride("pressed", Tex(Skip, new Color(0.8f, 0.8f, 0.8f), 0, 8));
        b.AddThemeStyleboxOverride("disabled", Tex(Skip, new Color(0.45f, 0.45f, 0.45f), 0, 8));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        b.FocusEntered += () => b.SelfModulate = new Color(1.15f, 1.12f, 1f);
        b.FocusExited += () => b.SelfModulate = Colors.White;
        if (click != null) b.Pressed += click;
        return b;
    }

    private static Button Flat(string text, Color color, float width, float height, int size, Action click)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(width, height), MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        Font(b, size, Colors.White);
        foreach (var c in new[] { "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, Colors.White);
        foreach (var (state, k) in new[] { ("normal", 1f), ("hover", 1.25f), ("pressed", 0.8f), ("focus", 1f) })
        {
            var s = new StyleBoxFlat { BgColor = new Color(color.R * k, color.G * k, color.B * k), BorderColor = state == "focus" ? Cream : new Color(color.R * 1.5f, color.G * 1.5f, color.B * 1.5f) };
            s.SetBorderWidthAll(state == "focus" ? 2 : 1); s.SetCornerRadiusAll(7); s.SetContentMarginAll(3);
            b.AddThemeStyleboxOverride(state, s);
        }
        b.Pressed += click;
        return b;
    }

    /// <summary>Aviso curto a esquerda, por cima de qualquer tela.</summary>
    public static void Toast(string title, string text)
    {
        var box = Panel(16, 0.9f, Gold); box.MouseFilter = Control.MouseFilterEnum.Ignore; box.ZIndex = 100;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(box);
        var col = Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 0); box.AddChild(col);
        col.AddChild(Text(title, 25, Gold, false, TitleFont)); col.AddChild(Text(text, 18, Cream));
        box.Position = new Vector2(-60, 330); box.Modulate = Colors.Transparent;
        var t = box.CreateTween();
        t.TweenProperty(box, "modulate", Colors.White, 0.25); t.Parallel().TweenProperty(box, "position:x", 40f, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        t.TweenInterval(4.5); t.TweenProperty(box, "modulate", Colors.Transparent, 0.5); t.TweenCallback(Callable.From(box.QueueFree));
    }

    private static ulong _lastEscape;
    /// <summary>Evita que a mesma tecla feche uma tela e abra outra.</summary>
    public static bool EscapeFree() { if (Time.GetTicksMsec() - _lastEscape < 250) return false; _lastEscape = Time.GetTicksMsec(); return true; }
    /// <summary>
    /// ESC (ou voltar, no controle) fecha a janela. Usa o gerenciador de atalhos do jogo e bloqueia os atalhos das telas de baixo.
    /// Uma confirmacao aberta e cancelada antes.
    /// </summary>
    public static void OnEscape(Control window, Action close)
    {
        try
        {
            var keys = NHotkeyManager.Instance;
            var names = new[] { MegaInput.pauseAndBack, MegaInput.cancel, MegaInput.back };
            var guard = new Node { Name = "SpireLegacyGuard" };
            var tree = (SceneTree)Engine.GetMainLoop();
            tree.Root.AddChild(guard);
            Action escape = () =>
            {
                // A mesma tecla aciona mais de um atalho; so o primeiro conta.
                if (Time.GetTicksMsec() - _lastEscape < 150 || !GodotObject.IsInstanceValid(window) || window.IsQueuedForDeletion()) return;
                _lastEscape = Time.GetTicksMsec();
                if (_closeAsk != null) CloseAsk(); else close();
            };
            window.TreeExiting += CloseAsk;
            keys.AddBlockingScreen(guard);
            foreach (var n in names) keys.PushHotkeyReleasedBinding(n, escape);
            window.TreeExiting += () =>
                // Libera os atalhos do menu so depois que a tecla atual terminou de ser tratada.
                tree.CreateTimer(0.2).Timeout += () =>
                {
                    try
                    {
                        foreach (var n in names) keys.RemoveHotkeyReleasedBinding(n, escape);
                        keys.RemoveBlockingScreen(guard); guard.QueueFree();
                    }
                    catch (Exception e) { ModEntry.Error("liberar atalhos", e); }
                };
        }
        catch (Exception e) { ModEntry.Error("atalho de voltar", e); }
    }

    private static Action _closeAsk;
    public static void CloseAsk() { var c = _closeAsk; _closeAsk = null; c?.Invoke(); }

    /// <summary>Confirmacao: Sim em verde e Nao em vermelho, no lugar do botao (hide) ou logo abaixo dele. So uma fica aberta.</summary>
    public static void Ask(Control anchor, bool hide, Action yes)
    {
        CloseAsk();
        var size = anchor.CustomMinimumSize.X >= 100 ? anchor.CustomMinimumSize : new Vector2(180, 34);
        var box = Sep(new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, SizeFlagsVertical = anchor.SizeFlagsVertical }, 6);
        var parent = anchor.GetParent();
        var each = (size.X - 6) / 2; var font = size.Y < 38 ? 16 : 19;
        box.AddChild(Flat("Sim", new Color(0.16f, 0.5f, 0.22f), each, size.Y, font, () => { CloseAsk(); yes(); }));
        var no = Flat("Não", new Color(0.62f, 0.15f, 0.13f), each, size.Y, font, CloseAsk); box.AddChild(no);
        parent.AddChild(box); parent.MoveChild(box, anchor.GetIndex() + 1);
        if (hide) anchor.Visible = false;
        _closeAsk = () =>
        {
            if (GodotObject.IsInstanceValid(anchor)) anchor.Visible = true;
            if (GodotObject.IsInstanceValid(box)) box.QueueFree();
        };
        no.GrabFocus();
    }

    public static LineEdit Field(string text, float width)
    {
        var e = new LineEdit { Text = text, CustomMinimumSize = new Vector2(width, 38), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        Font(e, 18, Cream);
        e.AddThemeColorOverride("font_placeholder_color", Muted);
        foreach (var (state, border) in new[] { ("normal", new Color(1, 1, 1, 0.15f)), ("focus", Gold) })
        {
            var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.45f), BorderColor = border };
            box.SetBorderWidthAll(2); box.SetCornerRadiusAll(8); box.SetContentMarginAll(6);
            e.AddThemeStyleboxOverride(state, box);
        }
        return e;
    }

    /// <summary>Painel escuro de contorno fino, base do visual compacto.</summary>
    public static PanelContainer Panel(int pad = 18, float alpha = 0.92f, Color? border = null)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0.075f, 0.105f, 0.13f, alpha), BorderColor = border ?? new Color(0.36f, 0.44f, 0.47f, 0.7f), ShadowColor = new Color(0, 0, 0, 0.4f), ShadowSize = 8 };
        box.SetBorderWidthAll(1); box.SetCornerRadiusAll(10); box.SetContentMarginAll(pad);
        var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", box);
        return p;
    }

    /// <summary>Aba de texto com sublinhado dourado.</summary>
    public static Button Tab(string text, Action click)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 40), MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        Font(b, 21, Muted);
        b.AddThemeColorOverride("font_hover_color", Cream); b.AddThemeColorOverride("font_pressed_color", Gold);
        b.Pressed += click; TabMark(b, false);
        return b;
    }

    public static void TabMark(Button b, bool on)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "focus" })
        {
            var s = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = on ? Gold : Colors.Transparent, BorderWidthBottom = 3 };
            s.ContentMarginLeft = s.ContentMarginRight = 16; s.ContentMarginBottom = 6; s.ContentMarginTop = 4;
            b.AddThemeStyleboxOverride(state, s);
        }
        b.AddThemeColorOverride("font_color", on ? Gold : Muted); b.AddThemeColorOverride("font_focus_color", on ? Gold : Cream);
    }

    public static ProgressBar Progress(float value, float max, Color color, float width, float height = 10)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = Math.Max(1, max), Value = value, Step = 0.01, ShowPercentage = false, CustomMinimumSize = new Vector2(width, height), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var (name, c) in new[] { ("background", new Color(0, 0, 0, 0.5f)), ("fill", color) })
        {
            var s = new StyleBoxFlat { BgColor = c }; s.SetCornerRadiusAll((int)(height / 2)); bar.AddThemeStyleboxOverride(name, s);
        }
        return bar;
    }

    /// <summary>Texto que quebra a linha em vez de alargar o painel.</summary>
    public static Label Wrap(Label l, float min = 100)
    {
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(min, 0); l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return l;
    }

    /// <summary>Linha de missao: icone, texto, barra e recompensa (ou o que vier em end). Cabe sempre na largura do painel.</summary>
    public static HBoxContainer MissionRow(Mission m, bool gold, out Label text, Control end = null)
    {
        var row = Sep(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 10);
        row.AddChild(Image(Missions.Of(m)?.Icon ?? Coin, new Vector2(28, 28)));
        var col = Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore }, 2); row.AddChild(col);
        text = Wrap(Text(Missions.Text(m), 17, m.Done() ? Gold : Cream)); text.AddThemeConstantOverride("line_spacing", -4); col.AddChild(text);
        var line = Sep(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 8); col.AddChild(line);
        var bar = Progress(m.Progress, m.Goal, m.Done() ? Gold : new Color(0.3f, 0.65f, 0.7f), 60, 7); bar.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; line.AddChild(bar);
        line.AddChild(Text($"{m.Progress}/{m.Goal}", 14, Muted));
        if (end != null) { row.AddChild(end); return row; }
        row.AddChild(Text(gold ? $"+{m.Reward}" : $"+{m.Reward} XP", 17, Gold));
        if (gold) row.AddChild(Image(Coin, new Vector2(20, 20)));
        return row;
    }

    /// <summary>Marca um botao como escolhido.</summary>
    public static void Mark(Button b, bool on)
    {
        b.Modulate = on ? Colors.White : new Color(0.62f, 0.62f, 0.62f);
        b.AddThemeColorOverride("font_color", on ? Gold : Cream);
        b.AddThemeColorOverride("font_focus_color", on ? Gold : Cream);
    }

    /// <summary>Area clicavel invisivel sobre um desenho.</summary>
    public static Button Hit(Control over, Action click)
    {
        var b = new Button { Flat = true, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled", "focus" }) b.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
        over.AddChild(b); Full(b);
        if (click != null) b.Pressed += click;
        return b;
    }

    public static Control BannerTitle(string text, out Label label)
    {
        var banner = Image(Banner, new Vector2(654, 162));
        label = Text(text, 34, Cream, true);
        banner.AddChild(label); Full(label);
        label.OffsetLeft = 100; label.OffsetRight = -100; label.OffsetTop = 21; label.OffsetBottom = -56;
        return banner;
    }

    /// <summary>Carta real do jogo dentro de um quadro de tamanho fixo.</summary>
    public static readonly Color Level1 = new(0.5f, 0.92f, 0.3f), Level2 = new(0.42f, 0.8f, 1f), Level3 = new(1f, 0.74f, 0.2f);
    public static Color LevelColor(int level) => level >= 3 ? Level3 : level == 2 ? Level2 : level == 1 ? Level1 : Muted;

    /// <summary>Contorno e etiqueta "+1" para distinguir de longe a pilha aprimorada.</summary>
    public static void Level(Control frame, int level)
    {
        if (level <= 0) return;
        var color = LevelColor(level);
        var edge = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 1 };
        var box = new StyleBoxFlat { DrawCenter = false, BorderColor = color, ShadowColor = new Color(color, 0.35f), ShadowSize = 6 };
        box.SetBorderWidthAll(3); box.SetCornerRadiusAll(9); box.SetExpandMarginAll(4);
        edge.AddThemeStyleboxOverride("panel", box); frame.AddChild(edge); Full(edge);
        var tag = Panel(3, 0.97f, color); tag.MouseFilter = Control.MouseFilterEnum.Ignore; tag.ZIndex = 2; frame.AddChild(tag);
        tag.AddChild(Text($"+{level}", 18, color, true)); tag.CustomMinimumSize = new Vector2(38, 0);
        tag.Position = new Vector2(-8, frame.CustomMinimumSize.Y - 28);
    }

    public static NCard Card(Control frame, CardModel model, int level, float scale, bool highlight = false, bool found = true)
    {
        if (level > 0) model = Forge.At(model, level, highlight);
        var node = NCard.Create(model, found ? ModelVisibility.Visible : ModelVisibility.NotSeen);
        if (node == null) return null;
        frame.AddChild(node);
        node.Scale = Vector2.One * scale;
        node.Position = NCard.defaultSize * scale / 2f; // as cartas sao desenhadas a partir do centro
        node.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
        if (!found) HideArt(node);
        IgnoreMouse(node);
        return node;
    }

    /// <summary>
    /// O desfoque das cartas desconhecidas le a tela inteira e ignora o recorte da lista, deixando blocos pretos.
    /// No lugar dele entra um fundo liso com "?", na mesma posicao e ordem da ilustracao.
    /// </summary>
    private static void HideArt(NCard card)
    {
        var art = card.GetNodeOrNull<CanvasItem>("CardContainer/PortraitCanvasGroup");
        if (art == null) { ModEntry.Log("ilustracao da carta nao encontrada"); return; }
        art.Visible = false;
        var shade = new Gradient { Colors = new[] { new Color(0.17f, 0.2f, 0.24f), new Color(0.07f, 0.08f, 0.1f) }, Offsets = new[] { 0f, 1f } };
        var cover = Image(new GradientTexture2D { Gradient = shade, FillFrom = Vector2.Zero, FillTo = new Vector2(0, 1), Width = 32, Height = 64 }, new Vector2(250, 190));
        cover.StretchMode = TextureRect.StretchModeEnum.Scale;
        var mark = Text("?", 96, new Color(0.45f, 0.5f, 0.55f), true);
        cover.AddChild(mark); Full(mark);
        var parent = art.GetParent();
        parent.AddChild(cover); parent.MoveChild(cover, art.GetIndex() + 1);
        cover.Position = new Vector2(-125, -168);
    }

    public static Control Frame(float scale) => new()
    {
        CustomMinimumSize = NCard.defaultSize * scale, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore
    };

    public static ScrollContainer Scroll(Control content)
    {
        var s = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(content);
        return s;
    }

    public static void Clear(Node n)
    {
        foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
    }

    private static void IgnoreMouse(Node n)
    {
        if (n is Control c) c.MouseFilter = Control.MouseFilterEnum.Ignore;
        foreach (var k in n.GetChildren()) IgnoreMouse(k);
    }

    public static T Sep<T>(T box, int v) where T : BoxContainer { box.AddThemeConstantOverride("separation", v); return box; }
}
