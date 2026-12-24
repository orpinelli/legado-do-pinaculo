using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace SpireLegacy;

/// <summary>Vida da vila: hora do dia, clima, sons, herois em volta da fogueira e inicio da partida.</summary>
internal sealed partial class CampScreen
{
    private enum Sky { Clear, Rain, Fog }
    private readonly Control _world = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private float _night; // 0 = dia, 1 = noite
    private Color Shade => Colors.White.Lerp(new Color(0.8f, 0.7f, 0.76f), _night); // personagens acompanham a luz
    private Sky _sky;
    private bool _leaving;

    // ---------- Hora e clima ----------
    private static float Mix(float hour, params (float h, float v)[] keys)
    {
        for (var i = 1; i < keys.Length; i++)
            if (hour <= keys[i].h) return Mathf.Lerp(keys[i - 1].v, keys[i].v, (hour - keys[i - 1].h) / (keys[i].h - keys[i - 1].h));
        return keys[^1].v;
    }

    private void SetTime()
    {
        var now = DateTime.Now; var hour = now.Hour + now.Minute / 60f;
        _night = 1 - Mix(hour, (0, 0), (5, 0), (7, 1), (17, 1), (19.5f, 0), (24, 0));
        var warm = Mix(hour, (0, 0), (5, 0), (6.2f, 1), (8, 0), (16, 0), (17.8f, 1), (19.5f, 0), (24, 0)); // amanhecer e por do sol
        // O tempo muda a cada 4 horas e e o mesmo para quem abrir a vila no mesmo periodo.
        var roll = Hunt.Hash($"{now:yyyy-MM-dd}|{now.Hour / 4}") % 100;
        _sky = roll < 25 ? Sky.Rain : roll < 40 ? Sky.Fog : Sky.Clear;
        var tint = Colors.White.Lerp(new Color(1.12f, 0.9f, 0.78f), warm);
        if (_sky == Sky.Rain) tint *= new Color(0.78f, 0.84f, 0.95f);
        _world.Modulate = tint;
    }

    private void DrawWeather()
    {
        if (_sky == Sky.Rain)
        {
            var drop = new GradientTexture2D { Width = 3, Height = 46, FillFrom = Vector2.Zero, FillTo = new Vector2(0, 1), Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color(0.7f, 0.82f, 1f, 0), new Color(0.75f, 0.86f, 1f, 0.55f) } } };
            _scene.AddChild(new CpuParticles2D
            {
                Position = new Vector2(1030, -40), Amount = 260, Lifetime = 0.85f, Preprocess = 1, Texture = drop, EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, EmissionRectExtents = new Vector2(1120, 20),
                Direction = new Vector2(-0.16f, 1), Spread = 1, Gravity = Vector2.Zero, InitialVelocityMin = 1250, InitialVelocityMax = 1500, AngleMin = 9, AngleMax = 9, ScaleAmountMin = 0.7f, ScaleAmountMax = 1.2f
            });
        }
        if (_sky != Sky.Fog) return;
        for (var i = 0; i < 6; i++)
        {
            var f = new Sprite2D { Texture = Soft(), Position = new Vector2(-300 + i * 420, 560 + i % 3 * 130), Scale = new Vector2(11, 2.6f), Modulate = new Color(0.72f, 0.78f, 0.88f, 0.2f) };
            _scene.AddChild(f);
            var t = f.CreateTween().SetLoops(); var x = f.Position.X;
            t.TweenProperty(f, "position:x", x + 260, 14 + i * 2).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(f, "position:x", x, 14 + i * 2).SetTrans(Tween.TransitionType.Sine);
        }
    }

    // ---------- Sons ----------
    private static readonly Dictionary<string, AudioStreamWav> Sounds = new();
    private readonly List<AudioStreamPlayer> _players = new();

    private static AudioStreamWav Sound(string name, bool loop)
    {
        if (Sounds.TryGetValue(name, out var s) && GodotObject.IsInstanceValid(s)) return s;
        using var stream = typeof(CampScreen).Assembly.GetManifestResourceStream(name + ".pcm");
        if (stream == null) return null;
        var bytes = new byte[stream.Length]; stream.ReadExactly(bytes);
        var wav = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = 22050, Data = bytes };
        if (loop) { wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopEnd = bytes.Length / 2; }
        return Sounds[name] = wav;
    }

    private void StartSounds()
    {
        try
        {
            var bus = new[] { "SFX", "Sfx", "sfx" }.FirstOrDefault(b => AudioServer.GetBusIndex(b) >= 0) ?? "Master";
            AudioStreamPlayer Make(string name, bool loop, float db)
            {
                var p = new AudioStreamPlayer { Stream = Sound(name, loop), VolumeDb = db, Bus = bus }; _root.AddChild(p); _players.Add(p);
                if (loop) p.Play();
                return p;
            }
            Make("som_fogo", true, -13); Make("som_vento", true, _sky == Sky.Clear ? -22 : -16);
            if (_sky == Sky.Rain) Make("som_chuva", true, -15);
            var anvil = Make("som_bigorna", false, -21);
            var timer = new Timer { WaitTime = 4, Autostart = true }; _root.AddChild(timer);
            var hits = 0; var rng = new Random();
            timer.Timeout += () => // tres batidas seguidas e uma pausa longa
            {
                if (!Store.Data.Quiet) { anvil.PitchScale = 0.94f + (float)rng.NextDouble() * 0.1f; anvil.Play(); }
                hits = (hits + 1) % 3; timer.Start(hits == 0 ? 9 + rng.Next(8) : 0.75);
            };
            Mute();
        }
        catch (Exception e) { ModEntry.Error("sons da vila", e); }
    }
    private void Mute() { foreach (var p in _players) p.StreamPaused = Store.Data.Quiet; }

    // ---------- Herois ----------
    private static readonly Vector2[] Seats = { new(806, 612), new(1112, 612), new(862, 540), new(1056, 540), new(1096, 696) };

    private const float HeroScale = 0.17f; // um pouco mais altos que as portas, como nos RPGs vistos de cima

    /// <summary>Usa a pose de descanso que o jogo mostra na loja.</summary>
    private void Hero(CharacterModel ch, Vector2 at, int order)
    {
        var holder = new Node2D { Position = at }; _world.AddChild(holder);
        // Um por vez, para a vila abrir sem travar.
        _root.GetTree().CreateTimer(0.1 + order * 0.08).Timeout += () => { if (GodotObject.IsInstanceValid(holder) && holder.IsInsideTree()) Embody(ch, holder, at); };
    }

    private void Embody(CharacterModel ch, Node2D holder, Vector2 at)
    {
        try
        {
            if (ResourceLoader.Load<PackedScene>(ch.MerchantAnimPath)?.Instantiate() is not Node2D body) return;
            var shade = new Sprite2D { Texture = Soft(), Scale = new Vector2(0.42f, 0.13f), Modulate = new Color(0, 0, 0, 0.5f) }; holder.AddChild(shade);
            body.Scale = new Vector2(at.X > 960 ? -HeroScale : HeroScale, HeroScale); body.Modulate = Shade; body.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps; holder.AddChild(body);
            if (body is NMerchantCharacter m) { m.PlayAnimation("relaxed_loop", true); Gesture(holder, m, new Random(ch.Id.Entry.Length * 31 + (int)Time.GetTicksMsec()), true); }
            Breathe(body);
            holder.Modulate = new Color(1, 1, 1, 0); holder.CreateTween().TweenProperty(holder, "modulate:a", 1f, 0.3);
        }
        catch (Exception e) { ModEntry.Error("heroi na vila: " + ch.Id.Entry, e); }
    }

    /// <summary>Respiracao leve, a partir dos pes: de longe, a do proprio modelo quase nao se nota.</summary>
    private static void Breathe(Node2D body)
    {
        var rest = body.Scale; var full = new Vector2(rest.X * 0.985f, rest.Y * 1.035f); var time = 1.2 + new Random().NextDouble() * 0.5;
        var t = body.CreateTween().SetLoops();
        t.TweenProperty(body, "scale", full, time).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(body, "scale", rest, time * 1.15).SetTrans(Tween.TransitionType.Sine);
    }

    /// <summary>De tempos em tempos, o heroi entra em guarda, treina um golpe ou magia e volta a descansar.</summary>
    private static void Gesture(Node2D holder, NMerchantCharacter hero, Random rng, bool first)
    {
        var t = holder.CreateTween();
        void Play(string name, bool loop) { try { if (GodotObject.IsInstanceValid(hero)) hero.PlayAnimation(name, loop); } catch (Exception e) { ModEntry.Error("animacao na vila", e); } }
        t.TweenInterval((first ? 2 : 7) + rng.NextDouble() * 8);
        t.TweenCallback(Callable.From(() => Play("idle_loop", true)));
        t.TweenInterval(1.4 + rng.NextDouble());
        t.TweenCallback(Callable.From(() => Play(rng.Next(2) == 0 ? "attack" : "cast", false)));
        t.TweenInterval(1.3);
        t.TweenCallback(Callable.From(() => Play("idle_loop", true)));
        t.TweenInterval(1.2 + rng.NextDouble());
        t.TweenCallback(Callable.From(() => { Play("relaxed_loop", true); Gesture(holder, hero, rng, false); }));
    }

    // ---------- Portao ----------
    private static bool _throughGate;
    /// <summary>Ha uma partida salva em andamento.</summary>
    private static bool Going(NMainMenu menu) => AccessTools.Field(typeof(NMainMenu), "_continueButton")?.GetValue(menu) is Control { Visible: true };

    // ---------- ESC no menu do jogo ----------
    private static ulong _stackAt;
    /// <summary>No menu do jogo, sem outra tela aberta, ESC volta para a vila.</summary>
    public static void BindEscape(NMainMenu menu)
    {
        var keys = NHotkeyManager.Instance; var names = new[] { MegaInput.pauseAndBack, MegaInput.cancel, MegaInput.back };
        Action escape = () =>
        {
            if (!GodotObject.IsInstanceValid(menu) || !menu.IsInsideTree() || menu.SubmenuStack is { SubmenusOpen: true } || Time.GetTicksMsec() - _stackAt < 250 || !Ui.EscapeFree()) return;
            Open(menu);
        };
        foreach (var n in names) keys.PushHotkeyReleasedBinding(n, escape);
        menu.TreeExiting += () => { try { foreach (var n in names) keys.RemoveHotkeyReleasedBinding(n, escape); } catch (Exception e) { ModEntry.Error("liberar ESC do menu", e); } };
    }
    public static void StackChanged() => _stackAt = Time.GetTicksMsec();

    private void Depart(NMainMenu menu)
    {
        if (_leaving) return;
        _leaving = true;
        var going = Going(menu);
        var t = _root.CreateTween();
        t.TweenProperty(_root, "modulate", new Color(0, 0, 0, 0), 0.3);
        t.TweenCallback(Callable.From(() =>
        {
            _root.QueueFree();
            try
            {
                var (button, method) = going ? ("_continueButton", "OnContinueButtonPressed") : ("_singleplayerButton", "SingleplayerButtonPressed");
                _throughGate = !going;
                AccessTools.Method(typeof(NMainMenu), method).Invoke(menu, new[] { AccessTools.Field(typeof(NMainMenu), button).GetValue(menu) });
            }
            catch (Exception e) { ModEntry.Error("portao", e); }
        }));
    }

    /// <summary>A partida revelou uma memoria: o menu vai abrir a Linha do Tempo antes da vila.</summary>
    public static bool Timeline;

    /// <summary>A vila e a primeira tela. Quem volta da escolha de partida retorna a ela.</summary>
    public static void AtMenu(NMainMenu menu, bool ready)
    {
        try
        {
            if (!GodotObject.IsInstanceValid(menu) || !menu.IsInsideTree()) return;
            if (menu.SubmenuStack is { SubmenusOpen: true })
            {
                // O jogo abriu uma tela sozinho (ex.: memoria nova na Linha do Tempo): a vila sai da frente e volta quando ela fechar.
                if (menu.GetNodeOrNull("SpireLegacyCamp") is { } camp && !camp.IsQueuedForDeletion()) { camp.QueueFree(); _throughGate = true; }
                return;
            }
            if (ready && Timeline)
            {
                Timeline = false; _throughGate = true;
                // Se por algum motivo a Linha do Tempo nao abrir, a vila aparece mesmo assim.
                menu.GetTree().CreateTimer(4).Timeout += () => AtMenu(menu, false);
                return;
            }
            if (!ready && !_throughGate) return;
            _throughGate = false; Open(menu);
        }
        catch (Exception e) { ModEntry.Error("vila no inicio", e); }
    }
}

[HarmonyPatch(typeof(NMainMenu), "OnSubmenuStackChanged")]
internal static class ReturnPatch
{
    private static void Postfix(NMainMenu __instance) { CampScreen.StackChanged(); Return(__instance); }
    private static void Return(NMainMenu __instance) => Callable.From(() => CampScreen.AtMenu(__instance, false)).CallDeferred();
}

/// <summary>O perfil abria com ESC no menu; agora so abre com clique, e ESC alterna entre o menu e a vila.</summary>
[HarmonyPatch(typeof(NButton), "RegisterHotkeys")]
internal static class ProfileKeyPatch
{
    private static bool Prefix(NButton __instance) => __instance is not NOpenProfileScreenButton;
}
[HarmonyPatch(typeof(NButton), "UnregisterHotkeys")]
internal static class ProfileKeyOffPatch
{
    private static bool Prefix(NButton __instance) => __instance is not NOpenProfileScreenButton;
}
