using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

/// <summary>
/// Fim de partida: ouro caindo no pote e tres cartas viradas para o jogador revelar uma.
/// So aparece quando o jogador sai da primeira pagina (a mensagem do Arquiteto ou a da derrota); depois dela vem a pontuacao do jogo.
/// </summary>
[HarmonyPatch]
internal static class GameOverPatch
{
    private static bool _open;

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods() => new[]
    {
        AccessTools.Method(typeof(NGameOverScreen), "OpenSummaryScreen"),
        AccessTools.Method(typeof(NGameOverScreen), "OnMainMenuButtonPressed") // garantia, se a pontuacao for pulada
    };

    private static bool Prefix(NGameOverScreen __instance, NButton __0, System.Reflection.MethodBase __originalMethod)
    {
        if (_open) return false; // a recompensa esta na tela
        var sum = BankPatch.Pending; BankPatch.Pending = null;
        if (sum == null) return true;
        try
        {
            _open = true;
            var name = __originalMethod.Name;
            _ = new RewardScreen(__instance, sum, () =>
            {
                _open = false;
                try { AccessTools.Method(typeof(NGameOverScreen), name).Invoke(__instance, new object[] { __0 }); } catch (Exception e) { ModEntry.Error("seguir apos a recompensa", e); }
            });
            __instance.TreeExiting += () => _open = false;
            return false;
        }
        catch (Exception e) { _open = false; ModEntry.Error("recompensa", e); return true; }
    }
}

internal sealed class RewardScreen
{
    // Mesmas medidas da tela "Escolha uma Carta" do jogo.
    private const float Scale = 0.8f;
    private const int Gap = 110;

    /// <summary>Quanto mais rara a carta, maior o espetaculo.</summary>
    private sealed record Show(Color Color, float Charge, float Shake, float Rays, int Sparks, string ChargeSfx, string[] RevealSfx);

    private static Show For(CardRarity r) => r switch
    {
        CardRarity.Common or CardRarity.Basic => new(new Color(0.85f, 0.92f, 1f), 0.35f, 3, 0.35f, 8, "card_deal.mp3", new[] { "card_select.mp3" }),
        CardRarity.Uncommon => new(new Color(0.25f, 0.7f, 1f), 0.75f, 6, 0.7f, 18, "character_unlock_charge.mp3", new[] { "relic_get.mp3" }),
        _ => new(new Color(1f, 0.78f, 0.2f), 1.25f, 11, 1f, 38, "character_unlock_charge.mp3", new[] { "character_unlock.mp3", "relic_get.mp3" })
    };

    private readonly Control _root = new() { Name = "SpireLegacyReward", MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 50 };
    private readonly HBoxContainer _row = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, Gap);
    private readonly CharacterModel _char;
    private readonly Vector2 _size = NCard.defaultSize * Scale;
    private readonly Label _title, _message;
    private readonly Button _done;
    private readonly Random _rng = new();
    private bool _chosen;
    private readonly List<(CardModel card, Control frame, Control body, Control back)> _cards = new();

    public RewardScreen(NGameOverScreen screen, Summary sum, Action closed)
    {
        _char = sum.Hero;
        var cards = sum.Cards ? Rules.DrawReward(sum.Hero) : new List<CardModel>();
        screen.AddChild(_root); Ui.Full(_root);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.84f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(dim); Ui.Full(dim);

        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 22);
        _root.AddChild(col); Ui.Full(col); col.OffsetTop = 28;
        col.AddChild(Ui.BannerTitle(cards.Count > 0 ? "Escolha uma Carta" : "Fim da Partida", out _title));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });
        col.AddChild(_row);
        _message = Ui.Text(cards.Count > 0 ? "Uma delas entrará na sua coleção." : $"Chegue ao {Rules.MinFloor}º andar para ganhar uma carta.", 28, Ui.Cream, true); _message.CustomMinimumSize = new Vector2(0, 44); col.AddChild(_message);
        _done = Ui.Btn("Continuar", () => { if (_root.IsQueuedForDeletion()) return; _root.QueueFree(); closed(); }, 260);
        _done.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _done.Modulate = new Color(1, 1, 1, 0); _done.Disabled = true; col.AddChild(_done);

        Button first = null;
        foreach (var card in cards) { var b = AddBack(card); first ??= b; }
        if (cards.Count == 0) { _done.Disabled = false; _done.Modulate = Colors.White; first = _done; _row.CustomMinimumSize = _size; }
        BuildPot(sum);
        SidePanels.Hero(_root, sum);
        SidePanels.Daily(_root);

        _root.Modulate = new Color(1, 1, 1, 0);
        _root.CreateTween().TweenProperty(_root, "modulate:a", 1f, 0.3);
        first?.GrabFocus();
    }

    // ---------- Cartas ----------
    private Button AddBack(CardModel card)
    {
        var frame = new Control { CustomMinimumSize = _size, Size = _size };
        _row.AddChild(frame);
        var fx = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; frame.AddChild(fx); // luzes, atras da carta
        var body = new Control { Size = _size, PivotOffset = _size / 2f, MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddChild(body);
        var sleeve = Works.Back(); // verso escolhido pelo jogador
        var back = sleeve != null ? Ui.Image(sleeve, _size) : Ui.Image(Ui.Parchment, _size); back.StretchMode = TextureRect.StretchModeEnum.Scale;
        back.SelfModulate = sleeve != null ? Colors.White : new Color(0.62f, 0.55f, 0.55f); body.AddChild(back);
        var icon = Ui.Image(_char.IconTexture, new Vector2(110, 110));
        icon.Visible = sleeve == null; back.AddChild(icon); icon.Position = (_size - icon.Size) / 2f;

        _cards.Add((card, frame, body, back));
        void Lift(bool up) { if (!_chosen) body.CreateTween().TweenProperty(body, "scale", Vector2.One * (up ? 1.08f : 1f), 0.1); }
        var hit = Ui.Hit(frame, () => Choose(card, frame, fx, body, back));
        hit.MouseEntered += () => { Lift(true); if (!_chosen) Sfx("map_hover.mp3", 0.6f); };
        hit.MouseExited += () => Lift(false);
        hit.FocusEntered += () => Lift(true); hit.FocusExited += () => Lift(false);
        return hit;
    }

    private void Choose(CardModel card, Control frame, Control fx, Control body, Control back)
    {
        if (_chosen) return;
        _chosen = true;
        var data = Store.Char(_char);
        var isNew = !data.Owned.ContainsKey(card.Id.Entry);
        try { SaveManager.Instance.MarkCardAsSeen(card); } catch (Exception e) { ModEntry.Error("registrar descoberta", e); }
        var have = data.Owned[card.Id.Entry] = data.Owned.GetValueOrDefault(card.Id.Entry) + 1; Store.Save(); // garante a carta antes da animacao

        var show = For(card.Rarity);
        frame.ZIndex = 5;
        foreach (var other in _row.GetChildren().OfType<Control>())
            if (other != frame) other.CreateTween().TweenProperty(other, "modulate", new Color(0.25f, 0.25f, 0.25f), 0.3);

        var center = _size / 2f;
        var rays = Light(Ui.Art("rays.png"), show.Color, center, 1f); rays.Scale = Vector2.One * 0.3f; fx.AddChild(rays);
        var glow = Light(Ui.Art("glow.png"), show.Color, center, 1f); body.AddChild(glow); body.MoveChild(glow, 0);
        glow.Scale = _size / new Vector2(210, 295.4f);

        Sfx(show.ChargeSfx, 1f);
        var t = body.CreateTween();
        // 1. A carta treme cada vez mais e a borda acende na cor da raridade.
        t.TweenMethod(Callable.From<float>(p =>
        {
            var k = show.Shake * p;
            body.Position = new Vector2(((float)_rng.NextDouble() - 0.5f) * 2f * k, ((float)_rng.NextDouble() - 0.5f) * 2f * k);
            body.RotationDegrees = ((float)_rng.NextDouble() - 0.5f) * k * 0.5f;
            body.Scale = Vector2.One * (1.08f + 0.1f * p);
            glow.Modulate = new Color(show.Color, p);
            rays.Modulate = new Color(show.Color, 0.35f * p * show.Rays);
        }), 0f, 1f, show.Charge);
        // 2. Vira.
        t.TweenCallback(Callable.From(() => { body.Position = Vector2.Zero; body.RotationDegrees = 0; }));
        t.TweenProperty(body, "scale", new Vector2(0f, 1.25f), 0.12).SetEase(Tween.EaseType.In);
        t.TweenCallback(Callable.From(() =>
        {
            try { back.Visible = false; Ui.Card(body, card, 0, Scale); }
            catch (Exception e) { ModEntry.Error("revelar carta", e); }
            foreach (var s in show.RevealSfx) Sfx(s, 1f);
            Burst(frame, fx, rays, show);
        }));
        // 3. Abre com um pequeno salto.
        t.TweenProperty(body, "scale", Vector2.One * 1.1f, 0.4).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        t.TweenCallback(Callable.From(() =>
        {
            _title.Text = isNew ? "Carta nova!" : "Mais uma cópia!";
            _message.Text = isNew ? $"{card.Title} entrou na sua coleção." : $"Agora você tem {have} unidades de {card.Title}.";
            _message.AddThemeColorOverride("font_color", show.Color);
            _done.Disabled = false; _done.GrabFocus();
            var pulse = glow.CreateTween().SetLoops();
            pulse.TweenProperty(glow, "modulate:a", 0.45f, 0.9); pulse.TweenProperty(glow, "modulate:a", 1f, 0.9);
            foreach (var o in _cards) if (o.frame != frame) RevealAndExhaust(o.card, o.frame, o.body, o.back);
        }));
        t.TweenProperty(_done, "modulate:a", 1f, 0.25);
    }

    /// <summary>Vira uma carta nao escolhida, mostra o que era e a desfaz com o efeito de Exaurir do jogo.</summary>
    private void RevealAndExhaust(CardModel card, Control frame, Control body, Control back)
    {
        SubViewportContainer view = null;
        var t = body.CreateTween();
        t.TweenInterval(0.5);
        t.TweenProperty(body, "scale", new Vector2(0f, 1.05f), 0.13).SetEase(Tween.EaseType.In);
        t.TweenCallback(Callable.From(() =>
        {
            back.Visible = false;
            frame.CreateTween().TweenProperty(frame, "modulate", new Color(0.8f, 0.8f, 0.8f), 0.15);
            Sfx("card_deal.mp3", 0.8f);
            try
            {
                // A carta e desenhada em uma imagem a parte para que o efeito a desfaca por inteiro.
                view = new SubViewportContainer { Size = new Vector2(512, 512), Position = _size / 2f - new Vector2(256, 256), MouseFilter = Control.MouseFilterEnum.Ignore };
                var port = new SubViewport { Size = new Vector2I(512, 512), TransparentBg = true, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
                var holder = new Control { Position = new Vector2(256, 256) - _size / 2f };
                view.AddChild(port); port.AddChild(holder); body.AddChild(view);
                Ui.Card(holder, card, 0, Scale);
            }
            catch (Exception e) { ModEntry.Error("revelar outras cartas", e); }
        }));
        t.TweenProperty(body, "scale", Vector2.One, 0.18).SetEase(Tween.EaseType.Out);
        t.TweenInterval(1.6);
        t.TweenCallback(Callable.From(() =>
        {
            Sfx("card_exhaust.mp3", 0.8f);
            if (view == null) { body.Visible = false; return; }
            var mat = Ui.Res<Material>("res://materials/vfx/ui/card/vfx_card_exhaust_dissolve.tres");
            var burn = view.CreateTween();
            if (mat != null)
            {
                view.Material = mat;
                view.SetInstanceShaderParameter("erosion_texture_x_offset", (float)_rng.NextDouble());
                view.SetInstanceShaderParameter("erosion_base", -0.2f);
                burn.TweenMethod(Callable.From<float>(v => view.SetInstanceShaderParameter("erosion_base", v)), -0.2f, 1f, 1.1);
            }
            else burn.TweenProperty(view, "modulate:a", 0f, 0.8);
            burn.TweenCallback(Callable.From(() => { body.Visible = false; }));
            for (var i = 0; i < 16; i++)
            {
                var s = Spark(new Color(1f, 0.4f, 0.75f)); frame.AddChild(s);
                s.Position = new Vector2((float)_rng.NextDouble() * _size.X, (float)_rng.NextDouble() * _size.Y);
                var wait = _rng.NextDouble() * 0.6; s.Visible = false;
                var up = s.CreateTween();
                up.TweenInterval(wait); up.TweenCallback(Callable.From(() => { s.Visible = true; }));
                up.TweenProperty(s, "position", s.Position + new Vector2(_rng.Next(-25, 25), -90 - _rng.Next(80)), 0.8);
                up.Parallel().TweenProperty(s, "modulate:a", 0f, 0.8);
                up.TweenCallback(Callable.From(s.QueueFree));
            }
        }));
    }

    private void Burst(Control frame, Control fx, Sprite2D rays, Show show)
    {
        var center = _size / 2f;
        rays.CreateTween().TweenProperty(rays, "scale", Vector2.One * (0.8f + 0.55f * show.Rays), 0.45).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        var fade = rays.CreateTween();
        fade.TweenProperty(rays, "modulate:a", show.Rays, 0.12); fade.TweenProperty(rays, "modulate:a", show.Rays * 0.45f, 1.2);
        rays.CreateTween().SetLoops().TweenProperty(rays, "rotation", Mathf.Tau, 24).AsRelative();

        // Clarao curto sobre a tela, forte so nas raras.
        var flash = new ColorRect { Color = new Color(show.Color, 0.32f * show.Rays), MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(flash); Ui.Full(flash);
        var ft = flash.CreateTween(); ft.TweenProperty(flash, "modulate:a", 0f, 0.45); ft.TweenCallback(Callable.From(flash.QueueFree));

        for (var i = 0; i < show.Sparks; i++)
        {
            var s = Spark(show.Color); frame.AddChild(s);
            var angle = _rng.NextDouble() * Math.Tau;
            var dir = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
            s.Position = center + dir * new Vector2(95, 140);
            var life = 0.6 + _rng.NextDouble() * 0.7;
            var move = s.CreateTween().SetParallel();
            move.TweenProperty(s, "position", s.Position + dir * (70 + (float)_rng.NextDouble() * 190), life).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            move.TweenProperty(s, "modulate:a", 0f, life).SetEase(Tween.EaseType.In);
            move.TweenProperty(s, "rotation", (float)(_rng.NextDouble() * 3 - 1.5), life);
            move.Chain().TweenCallback(Callable.From(s.QueueFree));
        }
    }

    // ---------- Pote de ouro ----------
    private void BuildPot(Summary info)
    {
        var gold = info.Banked;
        var stage = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(stage);
        stage.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        stage.OffsetLeft = -500; stage.OffsetRight = 500; stage.OffsetTop = -285; stage.OffsetBottom = -15;
        stage.PivotOffset = new Vector2(500, 270); stage.Scale = Vector2.One * 0.82f;

        var pot = new Control { Position = new Vector2(350, 0), Size = new Vector2(300, 270), PivotOffset = new Vector2(150, 250), MouseFilter = Control.MouseFilterEnum.Ignore };
        stage.AddChild(pot);
        var potSize = new Vector2(300, 270);
        pot.AddChild(Ui.Image(Ui.Art("pot_back.png"), potSize));
        var coins = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; pot.AddChild(coins); // entre o fundo e a frente
        pot.AddChild(Ui.Image(Ui.Art("pot_front.png"), potSize));

        Label Counter(string caption, float x)
        {
            var box = Ui.Sep(new VBoxContainer { Position = new Vector2(x, 96), Size = new Vector2(320, 110), MouseFilter = Control.MouseFilterEnum.Ignore }, 0);
            stage.AddChild(box);
            var n = Ui.Text("", 48, Ui.Gold, true); box.AddChild(n);
            box.AddChild(Ui.Text(caption, 24, Ui.Cream, true));
            return n;
        }
        var run = Counter($"{info.Share}% de {info.Earned} arrecadados", 10);
        var total = Counter("Total no cofre", 670);
        var before = Store.Data.Gold - gold;
        run.Text = gold.ToString(); total.Text = before.ToString();
        if (gold <= 0) return;

        var amount = Math.Clamp(gold / 9, 8, 30);
        var landed = 0;
        for (var i = 0; i < amount; i++)
        {
            var coin = new Sprite2D { Texture = Ui.Res<Texture2D>("res://images/packed/vfx/coin_flip_anim.png"), Hframes = 4, Vframes = 3, Visible = false };
            coins.AddChild(coin);
            // Coordenadas do pote: sai do contador a esquerda, faz um arco e cai pela boca.
            var from = new Vector2(-180 + _rng.Next(-40, 40), 120 + _rng.Next(-20, 20));
            var to = new Vector2(150 + _rng.Next(-40, 40), 95);
            var top = new Vector2((from.X + to.X) / 2f + 30, -150 - _rng.Next(0, 70));
            var spin = _rng.Next(11);
            var t = coin.CreateTween();
            t.TweenInterval(0.6 + i * 0.075);
            t.TweenCallback(Callable.From(() => { coin.Visible = true; }));
            t.TweenMethod(Callable.From<float>(p =>
            {
                coin.Position = from.Lerp(top, p).Lerp(top.Lerp(to, p), p);
                coin.Frame = (spin + (int)(p * 16)) % 11;
            }), 0f, 1f, 0.65);
            t.TweenCallback(Callable.From(() =>
            {
                landed++;
                var sum = (int)((long)gold * landed / amount);
                run.Text = (gold - sum).ToString(); total.Text = (before + sum).ToString();
                if (landed % 3 == 1) Gold(1, 0.8f);
                if (landed == amount) Gold(gold >= 200 ? 3 : 2, 1f);
                var bounce = pot.CreateTween();
                bounce.TweenProperty(pot, "scale", new Vector2(1.05f, 0.95f), 0.05); bounce.TweenProperty(pot, "scale", Vector2.One, 0.09);
                var s = Spark(Ui.Gold); s.Position = new Vector2(to.X, 45); pot.AddChild(s);
                var st = s.CreateTween().SetParallel();
                st.TweenProperty(s, "position", s.Position + new Vector2(_rng.Next(-45, 45), -50 - _rng.Next(50)), 0.45);
                st.TweenProperty(s, "modulate:a", 0f, 0.45);
                st.Chain().TweenCallback(Callable.From(s.QueueFree));
                coin.QueueFree();
            }));
        }
    }

    // ---------- Pecas ----------
    private static CanvasItemMaterial Additive() => new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    private static Sprite2D Light(Texture2D tex, Color color, Vector2 at, float scale) =>
        new() { Texture = tex, Position = at, Scale = Vector2.One * scale, Modulate = new Color(color, 0f), Material = Additive() };

    private Sprite2D Spark(Color color) => new()
    {
        Texture = Ui.Res<Texture2D>("res://images/vfx/vfx_coin_explosion/coin_explosion_sparkles.png"), Hframes = 3, Frame = _rng.Next(3),
        Modulate = color, Scale = Vector2.One * (0.4f + (float)_rng.NextDouble() * 0.6f), Material = Additive()
    };

    private static void Sfx(string file, float volume)
    {
        try { NDebugAudioManager.Instance?.Play(file, volume); } catch (Exception e) { ModEntry.Error("som " + file, e); }
    }

    private static void Gold(int size, float volume)
    {
        try { SfxCmd.Play($"event:/sfx/ui/gold/gold_{size}", volume); } catch (Exception e) { ModEntry.Error("som de ouro", e); }
    }
}
