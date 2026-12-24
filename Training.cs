using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SpireLegacy;

/// <summary>Campo de Treino, aba Aventureiros: escolhe quem treina e mostra o treino no boneco.</summary>
internal sealed partial class LegacyScreen
{
    private bool _crew;
    private Adventurer _pupil;
    private string _news; // resultado do treino que acabou de terminar

    /// <summary>Troca de lugar sem fechar a janela.</summary>
    private void Go(int page) { CampScreen.Sfx("card_select.mp3", 0.6f); Show(page); }

    private void CrewTabs(Control page)
    {
        var tabs = Ui.Sep(new HBoxContainer(), 18); page.AddChild(tabs);
        foreach (var (text, on) in new[] { ("Heróis", false), ("Aventureiros", true) })
        {
            var b = Ui.Tab(text, () => { _crew = on; Go(1); }); Ui.TabMark(b, _crew == on); tabs.AddChild(b);
        }
    }

    private void BuildCrew(Control page)
    {
        Party.Tick();
        var all = Store.Data.Party.Members;
        if (all.Count == 0)
        {
            var empty = new CenterContainer(); page.AddChild(empty); Ui.Full(empty);
            var box = Ui.Sep(new VBoxContainer(), 16); empty.AddChild(box);
            box.AddChild(Ui.Text("Você ainda não contratou aventureiros.", 22, Ui.Cream, true)); Act(box, "Ir para Expedições", true, () => Go(8), 260);
            CrewTabs(page); return;
        }
        if (_pupil == null || !all.Contains(_pupil)) _pupil = all.FirstOrDefault(m => m.Drill != null) ?? all[0];
        var a = _pupil;

        var center = new CenterContainer(); page.AddChild(center); Ui.Full(center);
        var row = Ui.Sep(new HBoxContainer(), 18); center.AddChild(row);

        // Grupo
        var list = Ui.Sep(new VBoxContainer(), 10); row.AddChild(list);
        list.AddChild(new Control { CustomMinimumSize = new Vector2(0, 40) });
        var states = new List<(Adventurer who, Label text)>();
        foreach (var m in all)
        {
            var who = m; var p = Ui.Panel(10, 0.65f, m == a ? new Color(Ui.Gold, 0.9f) : null); list.AddChild(p);
            var line = Ui.Sep(new HBoxContainer { CustomMinimumSize = new Vector2(232, 76), MouseFilter = Control.MouseFilterEnum.Ignore }, 12); p.AddChild(line);
            line.AddChild(Ui.Image(Ui.Art(Party.Portrait(m)), new Vector2(70, 70)));
            var t = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore }, 0); line.AddChild(t);
            t.AddChild(Ui.Text(m.Name, 20, m == a ? Ui.Gold : Ui.Cream)); t.AddChild(Ui.Text($"{Party.Of(m).Name}, nível {m.Level}", 15, Ui.Muted));
            var state = Ui.Text("", 15, Ui.Cream); t.AddChild(state); states.Add((m, state));
            Ui.Hit(p, () => { _pupil = who; Go(1); });
        }

        // Patio e ficha
        var main = Ui.Sep(new VBoxContainer(), 14); row.AddChild(main);
        var upper = Ui.Sep(new HBoxContainer(), 14); main.AddChild(upper);
        var bar = Arena(upper, a, out var left);
        var sheet = Ui.Panel(16, 0.65f); upper.AddChild(sheet);
        var s = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(318, 0) }, 6); sheet.AddChild(s);
        s.AddChild(Ui.Text(a.Name, 25, Ui.Gold, true, Ui.TitleFont));
        s.AddChild(Ui.Text(a.Level >= Party.MaxLevel ? $"Nível {a.Level} (máximo)" : $"Nível {a.Level}   {a.Xp}/{Party.XpNeed(a.Level)} XP", 16, Ui.Cream, true));
        Center(s, Ui.Progress(a.Level >= Party.MaxLevel ? 1 : a.Xp, a.Level >= Party.MaxLevel ? 1 : Party.XpNeed(a.Level), Sky, 300, 7));
        s.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
        foreach (var t in Party.TraitsOf(a).OrderByDescending(t => t.Good))
        {
            var line = Ui.Sep(new HBoxContainer { CustomMinimumSize = new Vector2(0, 50) }, 8); s.AddChild(line);
            var text = Ui.Sep(new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center }, -4); line.AddChild(text);
            text.AddChild(Ui.Text(t.Name, 18, t.Good ? Ui.Level1 : Bad)); var about = Ui.Wrap(Ui.Text(t.Text, 14, Ui.Cream), 190); about.AddThemeConstantOverride("line_spacing", -5); text.AddChild(about);
            Course(line, a, "-" + t.Key, "Tirar", 112, 34);
        }
        s.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        s.AddChild(Ui.Text($"{a.Traits.Count} de {Party.MaxTraits} características", 15, Ui.Muted, true));
        Act(s, a.Traits.Count >= Party.MaxTraits ? "Limite atingido" : "Ensinar característica", Party.Idle(a) && a.Traits.Count < Party.MaxTraits, () => Teach(a), 290);

        // Treinos
        var courses = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 12); main.AddChild(courses);
        foreach (var (what, name, now, gain) in new[]
        {
            ("0", "Vida", $"{Party.MaxHp(a)}", "+4"), ("1", "Dano", $"{Party.Attack(a)}", "+2"), ("3", "Defesa", $"{Party.Defense(a)}", "+1"),
            ("2", "Coleta", $"+{Party.Loot(a)}%", "+5%"), ("xp", "Experiência", $"Nível {a.Level}", $"+{Party.LessonXp(a)} XP")
        })
        {
            var p = Ui.Panel(12, 0.65f); courses.AddChild(p); var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(196, 0) }, 4); p.AddChild(c);
            c.AddChild(Ui.Text(name, 20, Ui.Gold, true, Ui.TitleFont));
            var line = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 10); c.AddChild(line); line.AddChild(Ui.Text(now, 18, Ui.Cream)); line.AddChild(Ui.Text(gain, 18, Ui.Level1));
            var max = what == "xp" ? a.Level >= Party.MaxLevel : a.Ranks[what[0] - '0'] >= Party.MaxRank;
            c.AddChild(Ui.Text(what == "xp" ? $"{Party.Seconds(a, what)} segundos" : $"{Party.Seconds(a, what)} segundos, {a.Ranks[what[0] - '0']}/{Party.MaxRank}", 15, Ui.Muted, true));
            if (max) c.AddChild(Ui.Text("Máximo", 17, Ui.Gold, true)); else Course(c, a, what, "Treinar", 190, 38);
        }
        CrewTabs(page);

        // Relogio: atualiza os segundos e entrega o treino quando acaba
        void Clock()
        {
            foreach (var (who, text) in states)
            {
                text.Text = who.Drill != null ? $"Treinando: {Math.Ceiling(Party.SecondsLeft(who))} s" : who.Trip != null ? (Party.Returned(who) ? "Voltou da excursão" : "Em excursão") : Party.Coma(who) ? "Em coma" : Party.Resting(who) ? "Descansando" : "Disponível";
                text.AddThemeColorOverride("font_color", who.Drill != null ? Ui.Gold : Party.Idle(who) ? Ui.Level1 : Ui.Muted);
            }
            if (a.Drill != null) { bar.Value = a.Drill.Seconds - Party.SecondsLeft(a); left.Text = $"{Lesson(a.Drill.What)}: {Math.Ceiling(Party.SecondsLeft(a))} s"; }
            var done = Party.Finish(); if (done.Count == 0) return;
            Store.Save(); CampScreen.Sfx("relic_get.mp3", 0.8f);
            foreach (var (who, text) in done) { ModEntry.Log($"treino de {who.Name}: {text}"); if (who == a) _news = text; else Ui.Toast(who.Name, text); }
            Show(1);
        }
        Clock();
        var timer = page.GetChild(0).CreateTween().SetLoops(); timer.TweenInterval(0.1);
        timer.TweenCallback(Callable.From(() => { try { if (_page == 1 && _crew) Clock(); } catch (Exception e) { timer.Kill(); ModEntry.Error("treino", e); } }));
    }

    private static string Lesson(string what) => what switch
    {
        "0" => "Treinando vida", "1" => "Treinando dano", "2" => "Treinando coleta", "3" => "Treinando defesa", "xp" => "Ganhando experiência",
        _ => (what[0] == '+' ? "Aprendendo " : "Tirando ") + Party.TraitOf(what[1..])?.Name
    };

    private void Course(Container c, Adventurer a, string what, string verb, float width, float height, Action before = null)
    {
        var cost = Party.DrillCost(a, what); Button b = null;
        b = Ui.Btn($"{verb}: {cost}", () => Ui.Ask(b, true, () => { before?.Invoke(); if (Party.Start(a, what)) Done(1); }), width, height, height < 38 ? 15 : 17);
        b.Disabled = !Party.CanDrill(a, what) || Store.Data.Gold < cost; b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.AddChild(b);
    }

    private void Teach(Adventurer a)
    {
        CampScreen.Sfx("card_select.mp3", 0.6f);
        var c = Popup(700, out var close);
        c.AddChild(Ui.Text($"Ensinar {a.Name}", 30, Ui.Gold, true, Ui.TitleFont));
        c.AddChild(Ui.Text($"Cada característica leva {Party.Seconds(a, "+")} segundos de treino.", 17, Ui.Muted, true));
        foreach (var t in Party.Traits.Where(t => t.Good && !a.Traits.Contains(t.Key)))
        {
            var line = Ui.Sep(new HBoxContainer { CustomMinimumSize = new Vector2(0, 42) }, 14); c.AddChild(line);
            var name = Ui.Text(t.Name, 20, Ui.Level1); name.CustomMinimumSize = new Vector2(150, 0); line.AddChild(name);
            var text = Ui.Text(t.Text, 17, Ui.Cream); text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; line.AddChild(text);
            if (Party.Fits(a, t)) Course(line, a, "+" + t.Key, "Ensinar", 170, 38, close);
            else { var no = Ui.Text($"Tire {Party.TraitOf(t.Against).Name} antes", 16, Bad, true); no.CustomMinimumSize = new Vector2(170, 0); line.AddChild(no); }
        }
        Act(c, "Fechar", true, close, 200);
    }

    // ---------- Patio ----------
    private const float Ground = 296; // altura dos pes no patio

    /// <summary>Ritmo de cada classe: quadro, duracao e se acerta o boneco nesse quadro.</summary>
    private static (int frame, double time, bool hit)[] Moves(string kind) => kind switch
    {
        "assassino" => new[] { (0, .28, false), (1, .1, false), (2, .13, true), (3, .1, false), (4, .15, true), (5, .14, false) },
        "arqueiro" => new[] { (0, .3, false), (1, .16, false), (2, .2, false), (3, .4, false), (4, .3, true), (5, .22, false) },
        "mago" => new[] { (0, .35, false), (1, .2, false), (2, .38, false), (3, .16, true), (4, .22, false), (5, .2, false) },
        _ => new[] { (0, .3, false), (1, .12, false), (2, .2, false), (3, .1, true), (4, .2, false), (5, .16, false) }
    };

    private ProgressBar Arena(Container host, Adventurer a, out Label left)
    {
        var yard = new Control { CustomMinimumSize = new Vector2(800, 380), ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore }; host.AddChild(yard);
        var back = Ui.Image(Ui.Art("treino_patio.webp"), new Vector2(800, 380)); yard.AddChild(back);
        var far = a.Kind is "arqueiro" or "mago"; float hx = far ? 170 : a.Kind == "assassino" ? 290 : 262, dx = far ? 590 : 440;
        // O boneco balanca pela base
        var dummy = Ui.Image(Ui.Art("treino_boneco.webp"), new Vector2(300, 300)); dummy.Position = new Vector2(dx - 150, Ground - 270); dummy.PivotOffset = new Vector2(150, 270); yard.AddChild(dummy);
        var sheet = Ui.Art($"treino_{a.Kind}{a.Face}.webp");
        var hero = new Sprite2D { Texture = sheet, Hframes = 6, Centered = false, Offset = new Vector2(-130, -270), Position = new Vector2(hx, Ground), Visible = !(a.Trip != null || Party.Coma(a) || Party.Resting(a)) }; yard.AddChild(hero);

        var plate = Ui.Panel(10, 0.8f); plate.Position = new Vector2(250, 12); yard.AddChild(plate);
        var p = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(280, 0) }, 4); plate.AddChild(p);
        left = Ui.Text(hero.Visible ? "Escolha um treino" : a.Trip != null ? "Em excursão" : Party.Coma(a) ? "Em coma" : "Descansando", 18, Ui.Gold, true); p.AddChild(left);
        var bar = Ui.Progress(0, a.Drill?.Seconds ?? 1, Ui.Gold, 280, 10); bar.Visible = a.Drill != null; p.AddChild(bar);

        if (_news != null) { Float(yard, _news, new Vector2(hx, 60), 28, Ui.Level1, 2.2); _news = null; }
        if (!hero.Visible) return bar;
        var t = hero.CreateTween().SetLoops();
        if (a.Drill == null)
        {
            t.TweenProperty(hero, "scale", new Vector2(1.006f, 0.985f), 1.1).SetTrans(Tween.TransitionType.Sine); t.TweenProperty(hero, "scale", Vector2.One, 1.1).SetTrans(Tween.TransitionType.Sine);
            return bar;
        }
        foreach (var (frame, time, hit) in Moves(a.Kind))
        {
            t.TweenCallback(Callable.From(() => { hero.Frame = frame; if (hit) Strike(yard, dummy, a, hx, dx, far); }));
            t.TweenInterval(time);
        }
        return bar;
    }

    private static readonly Random Dice = new();

    private static void Strike(Control yard, Control dummy, Adventurer a, float hx, float dx, bool far)
    {
        if (!far) { Hit(yard, dummy, a, dx); return; }
        Shoot(yard, a, new Vector2(hx, Ground), new Vector2(dx - 34, Ground - 100), () => Hit(yard, dummy, a, dx));
    }

    /// <summary>Flecha ou bola de magia, dos pes do aventureiro ate o alvo.</summary>
    private static void Shoot(Control yard, Adventurer a, Vector2 feet, Vector2 target, Action landed, bool sound = true)
    {
        var arrow = a.Kind == "arqueiro"; var color = Orb(a);
        var shot = new Node2D { Position = feet + (arrow ? new Vector2(70, -111) : new Vector2(118, -172)) }; yard.AddChild(shot);
        if (arrow)
        {
            shot.AddChild(new Line2D { Points = new[] { new Vector2(-34, 0), new Vector2(14, 0) }, Width = 4, DefaultColor = new Color(0.5f, 0.32f, 0.18f) });
            shot.AddChild(new Polygon2D { Polygon = new[] { new Vector2(12, -6), new Vector2(26, 0), new Vector2(12, 6) }, Color = new Color(0.88f, 0.92f, 0.95f) });
            shot.AddChild(new Polygon2D { Polygon = new[] { new Vector2(-38, -6), new Vector2(-24, 0), new Vector2(-38, 6) }, Color = new Color(0.95f, 0.88f, 0.7f) });
        }
        else foreach (var (r, alpha) in new[] { (22f, 0.25f), (14f, 0.6f), (8f, 1f) }) shot.AddChild(new Polygon2D { Polygon = Disc(r), Color = r < 9 ? Colors.White : new Color(color, alpha) });
        if (sound) CampScreen.Sfx(arrow ? "dagger_throw.mp3" : "card_deal.mp3", 0.3f);
        shot.Rotation = arrow ? (target - shot.Position).Angle() : 0;
        var t = shot.CreateTween(); t.TweenProperty(shot, "position", target, arrow ? 0.16 : 0.3).SetTrans(arrow ? Tween.TransitionType.Linear : Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        t.TweenCallback(Callable.From(() => { shot.QueueFree(); landed(); }));
    }

    private static Color Orb(Adventurer a) => a.Kind != "mago" ? new Color(1f, 0.93f, 0.7f) : a.Face switch { 0 => new Color(0.56f, 0.89f, 1f), 1 => new Color(0.88f, 0.56f, 1f), _ => new Color(1f, 0.69f, 0.44f) };
    private static Vector2[] Disc(float r) => Enumerable.Range(0, 18).Select(i => new Vector2(Mathf.Cos(i * Mathf.Tau / 18), Mathf.Sin(i * Mathf.Tau / 18)) * r).ToArray();

    private static void Hit(Control yard, Control dummy, Adventurer a, float dx)
    {
        dummy.Rotation = 0; var t = dummy.CreateTween();
        foreach (var (angle, time) in new[] { (0.13f, 0.05), (-0.07f, 0.1), (0.035f, 0.1), (0f, 0.12) }) t.TweenProperty(dummy, "rotation", angle, time).SetTrans(Tween.TransitionType.Sine);
        var at = new Vector2(dx - 36, Ground - 100); Sparks(yard, a, at, Ground, new Color(0.86f, 0.66f, 0.3f), new Color(0.55f, 0.36f, 0.2f));
        var power = Party.Attack(a); Float(yard, $"{Math.Max(1, power + Dice.Next(-power / 5, power / 5 + 1))}", at + new Vector2(Dice.Next(0, 50), -60), 26, Ui.Cream, 0.7);
    }

    /// <summary>Som, clarao e lascas de um golpe.</summary>
    private static void Sparks(Control yard, Adventurer a, Vector2 at, float floor, Color one, Color two, bool sound = true)
    {
        if (sound) CampScreen.Sfx(a.Kind switch { "guerreiro" or "batedor" => "slash_attack.mp3", "assassino" => "dagger_throw.mp3", _ => "blunt_attack.mp3" }, 0.32f); var color = Orb(a);
        var star = new Polygon2D { Polygon = Enumerable.Range(0, 16).Select(i => new Vector2(Mathf.Cos(i * Mathf.Tau / 16), Mathf.Sin(i * Mathf.Tau / 16)) * (i % 2 == 0 ? 34 : 12)).ToArray(), Color = color, Position = at, Rotation = Dice.NextSingle() * 3, Scale = Vector2.One * 0.4f }; yard.AddChild(star);
        var f = star.CreateTween(); f.TweenProperty(star, "scale", Vector2.One * 1.15f, 0.08); f.TweenProperty(star, "modulate:a", 0f, 0.12); f.TweenCallback(Callable.From(star.QueueFree));
        for (var i = 0; i < 6; i++)
        {
            var chip = new Polygon2D { Polygon = new[] { new Vector2(-4, -2), new Vector2(4, -1), new Vector2(2, 3) }, Color = i % 2 == 0 ? one : two, Position = at }; yard.AddChild(chip);
            float vx = Dice.Next(-70, 90), up = Dice.Next(20, 70); var c = chip.CreateTween();
            c.TweenProperty(chip, "position", at + new Vector2(vx * 0.5f, -up), 0.16).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            c.TweenProperty(chip, "position", new Vector2(at.X + vx, floor + Dice.Next(-8, 12)), 0.26).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
            c.TweenProperty(chip, "modulate:a", 0f, 0.25); c.TweenCallback(Callable.From(chip.QueueFree));
        }
    }

    private static void Float(Control yard, string text, Vector2 at, int size, Color color, double time)
    {
        var l = Ui.Text(text, size, color, true, Ui.TitleFont); l.Size = new Vector2(300, 40); l.Position = at - new Vector2(150, 20); l.ZIndex = 1; yard.AddChild(l);
        var t = l.CreateTween(); t.TweenProperty(l, "position:y", l.Position.Y - 46, time).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        t.Parallel().TweenProperty(l, "modulate:a", 0f, time * 0.4).SetDelay(time * 0.6); t.TweenCallback(Callable.From(l.QueueFree));
    }
}
