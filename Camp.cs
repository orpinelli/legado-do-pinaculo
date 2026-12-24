using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SpireLegacy;

/// <summary>Acampamento: vila clicavel que da acesso a cada parte do mod. Toda a arte e propria.</summary>
internal sealed partial class CampScreen
{
    public const string Title = "Acampamento";
    private static readonly Vector2 Base = new(1920, 1080);

    // At e o ponto em que o lugar toca o chao; Label, a altura da placa. A cena e um modelo 3D visto de cima (art/vila).
    private sealed record Place(int Page, Func<string> Art, Vector2 At, Func<string> Badge, Func<bool> Here = null, float Label = 0);

    private static CampData Data => Store.Data.Camp;
    private const int Gate = -1;
    private static readonly Place[] Places =
    {
        new(Gate, () => "gate", new(1640, 905), () => ""),
        new(3, () => "shop", new(632, 345), () => ""),
        new(6, () => "kitchen", new(1290, 345), () => Data.Meal != "" ? "refeição pronta" : ""),
        new(1, () => "train", new(1600, 372), () => Plural(Rules.Heroes().Sum(c => Math.Max(0, ClassTree.For(c) == null ? 0 : ClassTree.Points(Store.Char(c)))), "ponto livre", "pontos livres")),
        new(5, () => "forge", new(330, 372), () => Plural(Rules.Heroes().Sum(Smith.Fusions), "fusão possível", "fusões possíveis")),
        new(10, () => "visitor", new(838, 706), () => "tem uma proposta", () => Data.Visitor >= 0),
        new(0, () => "fire", new(960, 610), () => Plural(Tree.Free(), "ponto livre", "pontos livres")),
        new(7, () => $"garden{(Crops.Any(Farm.Ripe) ? 3 : Crops.Any() ? 2 : 0)}", new(262, 672), () => Plural(Crops.Count(Farm.Ripe), "planta pronta", "plantas prontas") is { Length: > 0 } ripe ? ripe : Plural(Crops.Count(p => p.Need != 0), "planta pede cuidado", "plantas pedem cuidado"), Label: 676),
        new(9, () => "merchant", new(1252, 922), () => Data.Relic != "" ? "relíquia guardada" : "só hoje", () => Data.Offer != "" || Data.Relic != ""),
        new(2, () => "board", new(690, 912), () => Plural(Missions.Today().Missions.Count(m => m.Done() && !m.Claimed), "prêmio a resgatar", "prêmios a resgatar")),
        new(8, () => "wagon", new(335, 935), () => Plural(Store.Data.Party.Members.Count(Party.Returned), "aventureiro voltou", "aventureiros voltaram") is { Length: > 0 } back ? back : Party.Out > 0 ? $"{Party.Out} em excursão" : ""),
        new(4, () => "decks", new(960, 332), () => ""),
        new(11, () => "alchemy", new(1662, 665), () => Plural(Farm.Recipes.Count(Farm.CanBrew), "poção possível", "poções possíveis"), Label: 696),
    };
    private static IEnumerable<Plot> Crops => Store.Data.Farm.Plots.Where(p => p.Seed != "");
    private static string Plural(int n, string one, string many) => n <= 0 ? "" : $"{n} {(n == 1 ? one : many)}";

    private readonly Control _root = new() { Name = "SpireLegacyCamp", MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true };
    private readonly Control _scene = new() { Size = Base, MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _signs = new() { MouseFilter = Control.MouseFilterEnum.Ignore }; // placas: acima da vila e abaixo das janelas
    private readonly List<Action> _refresh = new();
    private readonly Label _gold = Ui.Text("", 27, Ui.Gold);

    public static void Open(NMainMenu menu)
    {
        try { if (menu.GetNodeOrNull("SpireLegacyCamp") is { } old && !old.IsQueuedForDeletion()) return; _ = new CampScreen(menu); }
        catch (Exception e) { ModEntry.Error("acampamento", e); }
    }

    private CampScreen(NMainMenu menu)
    {
        menu.AddChild(_root); Ui.Full(_root);
        _root.AddChild(_scene);
        // O cenario cobre a tela em qualquer proporcao.
        void Fit()
        {
            var k = Math.Max(_root.Size.X / Base.X, _root.Size.Y / Base.Y);
            if (k <= 0) return;
            _scene.Scale = Vector2.One * k; _scene.Position = (_root.Size - Base * k) / 2f;
        }
        _root.Resized += Fit; Fit();

        _scene.AddChild(_world);
        SetTime();
        Piece(_world, "base");
        Village.Tick(); Farm.Tick();
        var stage = Village.Stage(Village.Score());
        // Desenha do fundo para a frente: lugares, enfeites, melhorias da vila e herois.
        var things = new List<(float y, Action draw)>();
        foreach (var (from, art, y) in new[] { (1, "grow_banners", 488f), (2, "grow_wall", 100f), (3, "grow_tents", 950f), (4, "grow_tower", 400f) })
            if (stage >= from) things.Add((y, () => Piece(_world, art)));
        foreach (var p in Places) things.Add((p.At.Y, () => Add(p, menu)));
        foreach (var o in Works.Decorations.Where(o => Works.Shown(o.Key))) foreach (var at in o.At) things.Add((at.Y, () => Ornament(o, at)));
        var cast = Rules.Heroes();
        for (var i = 0; i < Math.Min(cast.Count, Seats.Length); i++) { var n = i; things.Add((Seats[n].Y, () => Hero(cast[n], Seats[n], n))); }
        foreach (var (_, draw) in things.OrderBy(t => t.y)) draw();
        Glow(new Vector2(960, 600), 620, new Color(1f, 0.5f, 0.18f, 0.1f + 0.22f * _night), 0.8);
        Particles(new Vector2(960, 590), 16, 2f, new Color(1f, 0.62f, 0.22f, 0.95f), 60, 2.2f, null, new Vector2(16, 5)); // fagulhas
        var smoke = new Color(0.62f, 0.6f, 0.66f, 0.2f);
        Particles(new Vector2(263, 132), 12, 5f, smoke, 24, 0.3f, Soft(), new Vector2(8, 3)); // chamines da forja e da cozinha
        Particles(new Vector2(1367, 114), 10, 5f, smoke, 20, 0.24f, Soft(), new Vector2(8, 3));
        Particles(new Vector2(1375, 358), 7, 2.4f, new Color(1f, 0.95f, 0.85f, 0.16f), 18, 0.16f, Soft(), new Vector2(8, 2));
        Particles(new Vector2(1594, 668), 9, 2.2f, new Color(0.45f, 1f, 0.7f, 0.7f), 26, 2.6f, null, new Vector2(12, 2)); // caldeirao da alquimia
        if (_night > 0.5f) Particles(new Vector2(960, 640), 34, 6f, new Color(1f, 0.9f, 0.45f, 0.7f), 9, 2.4f, null, new Vector2(860, 330)); // vaga-lumes
        Piece(_world, "front");

        DrawWeather();
        _scene.AddChild(_signs);
        var title = Ui.Text(Title, 50, Ui.Gold, false, Ui.TitleFont); _root.AddChild(title); title.Position = new Vector2(52, 22);
        var growth = Ui.Text(Village.Progress(), 17, Ui.Cream); _root.AddChild(growth); growth.Position = new Vector2(56, 86);

        // Canto superior direito: opcoes e ouro. O inferior fica livre para o botao de jogar.
        void Leave() { _root.QueueFree(); try { MenuMissionsPatch.Draw(menu); } catch (Exception e) { ModEntry.Error("missoes no menu", e); } }
        var bar = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End }, 10); _root.AddChild(bar);
        bar.SetAnchorsPreset(Control.LayoutPreset.TopRight); bar.GrowHorizontal = Control.GrowDirection.Begin;
        bar.OffsetLeft = bar.OffsetRight = -44; bar.OffsetTop = 28;
        bar.AddChild(Ui.Btn("Menu do jogo", Leave));
        bar.AddChild(Ui.Btn("Decorar", () => _ = new LegacyScreen(_root, 12, () => { _root.QueueFree(); Open(menu); }), 140));
        Button sound = null; sound = Ui.Btn("", () => { Store.Data.Quiet = !Store.Data.Quiet; Store.Save(); Mute(); Label(); }, 140); bar.AddChild(sound);
        void Label() => sound.Text = Store.Data.Quiet ? "Som: não" : "Som: sim";
        Label(); StartSounds();
        var purse = Ui.Panel(10, 0.8f); purse.MouseFilter = Control.MouseFilterEnum.Ignore; bar.AddChild(purse);
        var money = Ui.Sep(new HBoxContainer(), 10); purse.AddChild(money);
        money.AddChild(Ui.Image(Ui.Coin, new Vector2(30, 30))); money.AddChild(_gold);
        Ui.OnEscape(_root, Leave);
        // Avisa quando alguem volta de excursao com a vila aberta
        var home = Store.Data.Party.Members.Count(Party.Returned);
        var watch = _root.CreateTween().SetLoops(); watch.TweenInterval(1);
        watch.TweenCallback(Callable.From(() =>
        {
            var now = Store.Data.Party.Members.Where(Party.Returned).ToList(); if (now.Count == home) return;
            if (now.Count > home) { Ui.Toast("Excursão concluída", string.Join(", ", now.Select(a => a.Name)) + (now.Count == 1 ? " voltou" : " voltaram")); Sfx("relic_get.mp3", 0.6f); }
            home = now.Count; Refresh();
        }));
        var first = PlayButton(menu);

        Refresh();
        _root.Modulate = new Color(1, 1, 1, 0);
        _root.CreateTween().TweenProperty(_root, "modulate:a", 1f, 0.3);
        first?.GrabFocus();
    }

    private void Refresh() { _gold.Text = Store.Data.Gold.ToString(); foreach (var r in _refresh) try { r(); } catch (Exception e) { ModEntry.Error("aviso do acampamento", e); } }

    // ---------- Pecas do cenario ----------
    /// <summary>Peca renderizada do modelo 3D, no lugar exato da cena. A versao noturna entra por cima conforme a hora.</summary>
    private Control Piece(Control into, string name, Vector2 shift = default)
    {
        var (x, y, w, h, _, _, _, _) = Vila.Box[name];
        var size = new Vector2(w, h);
        var c = new Control { Position = new Vector2(x, y) + shift, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        into.AddChild(c); Paint(c, name, size); return c;
    }
    private void Paint(Control c, string name, Vector2 size)
    {
        foreach (var old in c.GetChildren().OfType<TextureRect>()) { c.RemoveChild(old); old.QueueFree(); }
        void Layer(string kind, float alpha) { var i = Ui.Image(Ui.Art($"v_{name}_{kind}.webp"), size); i.StretchMode = TextureRect.StretchModeEnum.Scale; i.Modulate = new Color(1, 1, 1, alpha); c.AddChild(i); c.MoveChild(i, kind == "d" ? 0 : Math.Min(1, c.GetChildCount() - 1)); }
        if (_night < 0.99f) Layer("d", 1);
        if (_night > 0.01f) Layer("n", _night < 0.99f ? _night : 1);
    }

    private void Ornament(Decoration o, Vector2 at)
    {
        Piece(_world, "deco_" + o.Key, at - o.At[0]);
        if (o.Key == "torch") Glow(at - new Vector2(0, 58), 170, new Color(1f, 0.55f, 0.2f, 0.12f + 0.3f * _night), 0.5);
    }

    private static Action _unlit; // so um lugar fica destacado por vez

    private void Add(Place p, NMainMenu menu)
    {
        Control spot; Vector2 low; Rect2 solid;
        if (p.Page == 10)
        {
            var size = new Vector2(78, 85); spot = new Control { Position = p.At - new Vector2(39, 85), Size = size, MouseFilter = Control.MouseFilterEnum.Ignore }; _world.AddChild(spot);
            var shade = new Sprite2D { Texture = Soft(), Position = new Vector2(39, 82), Scale = new Vector2(0.55f, 0.16f), Modulate = new Color(0, 0, 0, 0.5f) }; spot.AddChild(shade);
            var picture = Ui.Image(Ui.Art("camp_visitor.png"), size); picture.Modulate = Shade; spot.AddChild(picture); solid = new Rect2(Vector2.Zero, size); low = p.At;
        }
        else
        {
            spot = Piece(_world, p.Art()); var b = Vila.Box[p.Art()];
            solid = new Rect2(b.sx - b.x, b.sy - b.y, b.sw, b.sh); low = new Vector2(p.At.X, b.sy + b.sh);
        }
        spot.PivotOffset = p.At - spot.Position;
        if (p.Page == 0) Flames(new Vector2(960, 618), 0.5f);

        var hit = Ui.Hit(spot, null); hit.SetAnchorsPreset(Control.LayoutPreset.TopLeft); hit.Position = solid.Position; hit.Size = solid.Size;
        PanelContainer sign = null; Label name = null, note = null;
        if (p.Page != Gate)
        {
            // Placa com o nome, logo abaixo da construcao, e um aviso quando houver
            sign = Ui.Panel(4, 0.9f, new Color(0.55f, 0.42f, 0.24f, 0.9f)); sign.MouseFilter = Control.MouseFilterEnum.Ignore; _signs.AddChild(sign);
            var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, -4); sign.AddChild(col);
            name = Ui.Text(LegacyScreen.Names[p.Page], 16, Ui.Cream, true, Ui.TitleFont); col.AddChild(name);
            note = Ui.Text("", 13, Ui.Gold, true); col.AddChild(note);
            sign.CustomMinimumSize = new Vector2(112, 0);
            void Place() => sign.Position = new Vector2(p.At.X - sign.Size.X / 2, p.Label > 0 ? p.Label : low.Y + 3);
            sign.Resized += Place;
            var shown = p.Art();
            _refresh.Add(() =>
            {
                spot.Visible = sign.Visible = p.Here == null || p.Here();
                if (p.Page != 10 && p.Art() != shown) { shown = p.Art(); Paint(spot, shown, spot.Size); } // os estados da Horta tem o mesmo tamanho
                note.Text = p.Badge(); if (Works.Effects.ContainsKey(p.Page)) name.Text = LegacyScreen.Names[p.Page] + Works.Level(p.Page) switch { 2 => " II", 3 => " III", _ => "" };
                note.Visible = note.Text != ""; sign.ResetSize(); Place();
            });
        }

        void Light(bool on)
        {
            if (on) { if (_unlit != null) _unlit(); _unlit = () => Light(false); } else _unlit = null;
            if (!GodotObject.IsInstanceValid(spot) || !spot.IsInsideTree()) return;
            var t = spot.CreateTween().SetParallel();
            t.TweenProperty(spot, "scale", Vector2.One * (on ? 1.03f : 1f), 0.14).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            t.TweenProperty(spot, "modulate", on ? new Color(1.2f, 1.17f, 1.1f) : Colors.White, 0.14);
            name?.AddThemeColorOverride("font_color", on ? Ui.Gold : Ui.Cream);
        }
        hit.Pressed += () => { if (_leaving) return; if (p.Page == Gate) { Depart(menu); return; } try { _ = new LegacyScreen(_root, p.Page, () => { Refresh(); if (spot.Visible) hit.GrabFocus(); }); } catch (Exception e) { ModEntry.Error("lugar " + p.Page, e); } };
        hit.MouseEntered += () => { Light(true); Sfx("map_hover.mp3", 0.5f); }; hit.MouseExited += () => Light(false);
        hit.FocusEntered += () => Light(true); hit.FocusExited += () => Light(false);
    }

    /// <summary>Botao principal, grande e isolado no canto inferior direito.</summary>
    private Button PlayButton(NMainMenu menu)
    {
        const float w = 372, h = 86;
        var holder = new Control { Size = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Ignore }; _root.AddChild(holder);
        holder.SetAnchorsPreset(Control.LayoutPreset.BottomRight); holder.OffsetLeft = -44 - w; holder.OffsetRight = -44; holder.OffsetTop = -36 - h; holder.OffsetBottom = -36;
        var halo = new Sprite2D { Texture = Soft(), Position = new Vector2(w / 2, h / 2), Scale = new Vector2(5.2f, 1.9f), Modulate = new Color(1f, 0.72f, 0.25f, 0.45f), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } }; holder.AddChild(halo);
        var pulse = halo.CreateTween().SetLoops(); pulse.TweenProperty(halo, "modulate:a", 0.2f, 1.1).SetTrans(Tween.TransitionType.Sine); pulse.TweenProperty(halo, "modulate:a", 0.5f, 1.1).SetTrans(Tween.TransitionType.Sine);
        var b = Ui.Btn(Going(menu) ? "Continuar partida" : "Iniciar partida", null, w, h, 32); holder.AddChild(b); b.Size = new Vector2(w, h); b.PivotOffset = b.Size / 2;
        b.AddThemeFontOverride("font", Ui.Res<Font>(Ui.TitleFont)); b.AddThemeColorOverride("font_color", Ui.Gold); b.AddThemeColorOverride("font_focus_color", Ui.Gold); b.AddThemeColorOverride("font_hover_color", Colors.White);
        void Grow(bool on) => b.CreateTween().TweenProperty(b, "scale", Vector2.One * (on ? 1.05f : 1f), 0.12);
        b.MouseEntered += () => { Grow(true); Sfx("map_hover.mp3", 0.6f); }; b.MouseExited += () => Grow(false);
        b.Pressed += () => { Sfx("ui_click.wav", 0.8f); Depart(menu); };
        return b;
    }

    private void Flames(Vector2 at, float k)
    {
        var rng = new Random();
        for (var i = 0; i < 3; i++)
        {
            var size = new Vector2(160, 208) * k; var f = Ui.Image(Ui.Art($"flame{i}.png"), size); _world.AddChild(f);
            f.Position = at - new Vector2(size.X / 2, size.Y * 0.96f); f.PivotOffset = new Vector2(size.X / 2, size.Y * 0.96f);
            var t = f.CreateTween().SetLoops();
            for (var n = 0; n < 6; n++)
            {
                var time = 0.16 + rng.NextDouble() * 0.16;
                t.TweenProperty(f, "scale", new Vector2(0.92f + (float)rng.NextDouble() * 0.16f, 0.86f + (float)rng.NextDouble() * 0.26f), time).SetTrans(Tween.TransitionType.Sine);
                t.Parallel().TweenProperty(f, "rotation", (float)(rng.NextDouble() - 0.5) * 0.1f, time).SetTrans(Tween.TransitionType.Sine);
            }
        }
    }

    private static GradientTexture2D Soft() => new()
    {
        Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { Colors.White, new Color(1, 1, 1, 0) } }
    };

    private void Glow(Vector2 at, float size, Color color, double time)
    {
        var g = new Sprite2D { Texture = Soft(), Position = at, Scale = new Vector2(size, size * 0.5f) / 128f, Modulate = color, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
        _world.AddChild(g);
        var t = g.CreateTween().SetLoops();
        t.TweenProperty(g, "modulate:a", color.A * 0.65f, time).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(g, "modulate:a", color.A, time * 0.7).SetTrans(Tween.TransitionType.Sine);
    }

    private void Particles(Vector2 at, int amount, float life, Color color, float speed, float scale, Texture2D tex, Vector2 area)
    {
        var p = new CpuParticles2D
        {
            Position = at, Amount = amount, Lifetime = life, Preprocess = life, Texture = tex, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, EmissionRectExtents = area,
            Direction = Vector2.Up, Spread = tex == null && speed < 20 ? 180 : 18, Gravity = Vector2.Zero, InitialVelocityMin = speed * 0.5f, InitialVelocityMax = speed, ScaleAmountMin = scale * 0.6f, ScaleAmountMax = scale,
            ColorRamp = new Gradient { Offsets = new[] { 0f, 0.25f, 1f }, Colors = new[] { new Color(color, 0), color, new Color(color, 0) } }
        };
        _world.AddChild(p);
    }

    public static void Sfx(string file, float volume) { try { NDebugAudioManager.Instance?.Play(file, volume); } catch { } }
}

/// <summary>Mostra uma carta recebida, com luz na cor da raridade.</summary>
internal static class CardReveal
{
    public static void Show(Control root, CardModel card, string title, string text, Action closed, int level = 0)
    {
        const float scale = 1.05f;
        var color = card.Rarity switch { CardRarity.Rare => new Color(1f, 0.78f, 0.2f), CardRarity.Uncommon => new Color(0.25f, 0.7f, 1f), _ => new Color(0.85f, 0.92f, 1f) };
        var layer = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 25 }; root.AddChild(layer); Ui.Full(layer);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.85f), MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(dim); Ui.Full(dim);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 22); center.AddChild(col);
        col.AddChild(Ui.Text(title, 42, color, true, Ui.TitleFont));
        var size = NCard.defaultSize * scale;
        var frame = Ui.Frame(scale); frame.PivotOffset = size / 2; col.AddChild(frame);
        var rays = new Sprite2D { Texture = Ui.Art("rays.png"), Position = size / 2, Modulate = new Color(color, 0), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
        frame.AddChild(rays);
        Ui.Card(frame, card, level, scale);
        col.AddChild(Ui.Text(text, 22, Ui.Cream, true));
        void Close() { layer.QueueFree(); closed(); }
        var ok = Ui.Btn("Continuar", Close); ok.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; col.AddChild(ok);
        Ui.OnEscape(layer, Close); ok.GrabFocus();

        CampScreen.Sfx("card_smith.mp3", 1f);
        rays.CreateTween().TweenProperty(rays, "modulate:a", card.Rarity == CardRarity.Rare ? 0.9f : 0.5f, 0.5);
        rays.CreateTween().SetLoops().TweenProperty(rays, "rotation", Mathf.Tau, 24).AsRelative();
        frame.Scale = new Vector2(0, 1.2f);
        var t = frame.CreateTween(); t.TweenInterval(0.35);
        t.TweenCallback(Callable.From(() => CampScreen.Sfx(card.Rarity == CardRarity.Rare ? "character_unlock.mp3" : "relic_get.mp3", 1f)));
        t.TweenProperty(frame, "scale", Vector2.One, 0.4).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }
}
