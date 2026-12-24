using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SpireLegacy;

/// <summary>
/// Viagem ao vivo, so para assistir: o aventureiro caminha, derrota inimigos, abre baus, toma dano e enfrenta o chefe no fim.
/// A cena acompanha o resultado sorteado no envio: a vida e o ouro mostrados chegam ao valor final junto com o relogio.
/// </summary>
internal sealed partial class LegacyScreen
{
    private Adventurer _watching;

    /// <summary>Um passo por quadro, enquanto a pagina estiver aberta. Para sozinho se algo der errado.</summary>
    private void Drive(VoyageStage stage, Adventurer a, Action after)
    {
        var last = Time.GetTicksUsec(); var clock = stage.Frame.CreateTween().SetLoops();
        clock.TweenMethod(Callable.From<float>(_ =>
        {
            var now = Time.GetTicksUsec(); var dt = Math.Min(0.1, (now - last) / 1e6); last = now;
            try { if (_page == 8 && a.Trip != null) { stage.Step((float)dt); after(); } } catch (Exception e) { clock.Kill(); ModEntry.Error("viagem", e); }
        }), 0f, 1f, 1.0);
    }

    private void BuildVoyage(Adventurer a)
    {
        var host = _pages[8]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer(), 12); center.AddChild(col);
        var q = Party.QuestOf(a);

        // Cabecalho: quem, onde, vida, ouro e tempo
        var head = Ui.Sep(new HBoxContainer(), 24); col.AddChild(head);
        head.AddChild(Ui.Image(Ui.Art(Party.Portrait(a)), new Vector2(70, 70)));
        var who = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }, 0); head.AddChild(who);
        who.AddChild(Ui.Text($"{a.Name}, {Party.Of(a).Name.ToLower()} nível {a.Level}", 24, Ui.Gold, false, Ui.TitleFont)); who.AddChild(Ui.Text(q.Name, 17, Ui.Cream));
        (Label, ProgressBar) Gauge(float max, Color color)
        {
            var box = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 5); head.AddChild(box);
            var text = Ui.Text("", 17, Ui.Cream, true); box.AddChild(text); var bar = Ui.Progress(0, max, color, 230, 11); box.AddChild(bar); return (text, bar);
        }
        var (life, lifeBar) = Gauge(Party.MaxHp(a), Red);
        var (gold, goldBar) = Gauge(Math.Max(1, Party.Purse(a)), Ui.Gold);
        var (time, timeBar) = Gauge(Math.Max(1, a.Trip.Seconds), Sky);
        foreach (var o in Store.Data.Party.Members.Where(m => m.Trip != null && m != a))
        {
            var next = o; var face = Ui.Image(Ui.Art(Party.Portrait(o)), new Vector2(54, 54)); face.MouseFilter = Control.MouseFilterEnum.Pass; face.Modulate = new Color(0.75f, 0.75f, 0.8f); head.AddChild(face);
            Ui.Hit(face, () => { _watching = next; Go(8); });
        }

        var stage = new VoyageStage(a, q, false); col.AddChild(stage.Frame);

        var foot = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 20); col.AddChild(foot);
        Act(foot, "Todas as viagens", true, () => { _watching = null; Go(8); }, 220);
        var news = Ui.Text("", 19, Ui.Cream, true); news.CustomMinimumSize = new Vector2(820, 44); foot.AddChild(news);
        var result = Act(foot, "Ver resultado", false, () => { _watching = null; Collected(a); }, 220);

        void Panel()
        {
            if (a.Trip == null) return;
            var left = Party.Left(a);
            life.Text = $"Vida {stage.Hp}/{Party.MaxHp(a)}"; lifeBar.Value = stage.Hp;
            gold.Text = $"{stage.Gold} de ouro"; goldBar.Value = stage.Gold;
            time.Text = left <= 0 ? "Viagem concluída" : $"Volta em {Countdown(left)}"; timeBar.Value = a.Trip.Seconds - left;
            result.Disabled = left > 0; news.Text = stage.News;
        }
        Panel(); Drive(stage, a, Panel);
    }

    /// <summary>O palco da viagem, em coordenadas proprias de 1250 x 420. Mini: recorte pequeno e sem som, para a lista de viagens.</summary>
    private sealed class VoyageStage
    {
        private const float W = 1250, H = 420, Floor = 330, Tile = 1560, HeroX = 330, Speed = 175;
        private enum Mode { Walk, Fight, Pause, End }
        // Por inimigo, na ordem das excursoes: distancia extra para lutar e altura da barra de vida
        private static readonly float[] Bulk = { 25, 40, 20, 35, 0, 0, 60, 45, 10, 45 }, Tall = { 150, 205, 225, 160, 230, 220, 235, 245, 225, 300 };

        public readonly Control Frame;
        public string News = "";
        public int Hp, Gold;
        private readonly Control _in;
        private readonly TextureRect[] _sky, _land;
        private readonly Sprite2D _hero, _foe;
        private readonly Texture2D _walk, _act;
        private readonly ProgressBar _foeLife;
        private readonly Label _boss;
        private readonly Adventurer _a; private readonly Quest _q; private readonly bool _far, _mini;
        private Mode _mode = Mode.Walk;
        private TextureRect _chest;
        private int _kind, _blows, _moveAt;
        private bool _last; // luta com o chefe
        private float _x, _t, _wait = 0.5f, _strike, _lunge = -1, _foeX, _stop, _size, _moveLeft, _bossTime;

        public VoyageStage(Adventurer a, Quest q, bool mini)
        {
            _a = a; _q = q; _mini = mini; _far = a.Kind is "arqueiro" or "mago";
            var k = mini ? 0.36f : 1.2f;
            Frame = new Control { CustomMinimumSize = mini ? new Vector2(252, 108) : new Vector2(W, H) * k, ClipContents = true, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            _in = new Control { Size = new Vector2(W, H), Scale = Vector2.One * k, Position = mini ? new Vector2(-190, -78) * k : Vector2.Zero, MouseFilter = Control.MouseFilterEnum.Ignore }; Frame.AddChild(_in);
            _sky = Strip($"ceu{q.Level}.webp"); _land = Strip($"faixa{q.Level}.webp");
            _foe = Actor($"bicho_{q.Foe}.webp", 1, new Vector2(-260, -380)); _foe.Visible = false;
            _walk = Ui.Art($"andar_{a.Kind}{a.Face}.webp"); _act = Ui.Art($"treino_{a.Kind}{a.Face}.webp");
            _hero = Actor($"andar_{a.Kind}{a.Face}.webp", 4, new Vector2(-130, -270)); _hero.Position = new Vector2(HeroX, Floor);
            _foeLife = Ui.Progress(1, 1, Red, 120, 9); _in.AddChild(_foeLife); _foeLife.Size = new Vector2(120, 9); _foeLife.Visible = false;
            _boss = Ui.Text($"Chefe: {q.FoeName}", 22, Bad, true, Ui.TitleFont); _boss.Size = new Vector2(400, 30); _boss.Visible = false; _in.AddChild(_boss);
            _x = Dice.Next(0, (int)Tile); Scroll(0);
            Hp = Expected; Gold = Found; News = $"{a.Name} segue pelo caminho.";
        }

        // O que o relogio diz que ja aconteceu
        private double Done => Party.Progress(_a);
        private int Expected => Math.Max(1, _a.Hp - (int)Math.Floor(Party.Wound(_a) * Done));
        private int Found => (int)Math.Floor(Party.Purse(_a) * Done);
        private float Edge => _mini ? 1060 : W + 150;
        private void Sound(string file, float volume) { if (!_mini) CampScreen.Sfx(file, volume); }
        private void Say(string text, Vector2 at, int size, Color color, double time) => Float(_in, text, at, _mini ? size + 22 : size, color, time);

        private TextureRect[] Strip(string art) => Enumerable.Range(0, 2).Select(i =>
        {
            var t = new TextureRect { Texture = Ui.Art(art), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Size = new Vector2(Tile + 1, H), MouseFilter = Control.MouseFilterEnum.Ignore };
            _in.AddChild(t); return t;
        }).ToArray();
        private Sprite2D Actor(string art, int frames, Vector2 offset)
        {
            var s = new Sprite2D { Texture = Ui.Art(art), Hframes = frames, Centered = false, Offset = offset }; _in.AddChild(s); return s;
        }
        private void Scroll(float dx)
        {
            _x += dx;
            foreach (var (strip, pace) in new[] { (_sky, 0.18f), (_land, 1f) })
            {
                var at = -Mathf.PosMod(_x * pace, Tile); strip[0].Position = new Vector2(at, 0); strip[1].Position = new Vector2(at + Tile, 0);
            }
            if (_chest == null) return;
            _chest.Position -= new Vector2(dx, 0); if (_chest.Position.X < -240) { _chest.QueueFree(); _chest = null; }
        }

        public void Step(float dt)
        {
            if (_mode == Mode.End) return;
            if (Party.Returned(_a)) { Finish(); return; }
            _t += dt;
            switch (_mode)
            {
                case Mode.Walk:
                    _hero.Texture = _walk; _hero.Hframes = 4; _hero.Frame = (int)(_t * 7f) % 4; Scroll(Speed * dt);
                    if (_foe.Visible) { _foeX -= (Speed + 230) * dt; Place(); if (_foeX <= _stop) Engage(); break; }
                    if (_chest != null && _chest.HasMeta("cheio")) { if (_chest.Position.X + 110 <= HeroX + 150) OpenChest(); break; }
                    _wait -= dt; if (_wait > 0) break;
                    var left = Party.Left(_a);
                    if (left < 13) Meet(true); else if (Dice.Next(100) < 16 && _chest == null) DropChest(); else Meet(false);
                    break;
                case Mode.Fight:
                    if (_last) _foeLife.Value = Math.Max(0.06, Party.Left(_a) / _bossTime) * _foeLife.MaxValue;
                    Swing(dt); if (_mode == Mode.Fight) { Attack(dt); Place(); }
                    break;
                case Mode.Pause:
                    _hero.Texture = _walk; _hero.Hframes = 4; _hero.Frame = 1; Place();
                    _wait -= dt; if (_wait <= 0) { _mode = Mode.Walk; _wait = 0.3f + Dice.NextSingle() * 0.9f; }
                    break;
            }
        }

        // ---------- Encontros ----------
        private void Meet(bool boss)
        {
            // Quase sempre o inimigo do lugar; as vezes, um de excursoes anteriores
            _last = boss; _kind = boss || Dice.Next(100) < 65 ? _q.Level : Dice.Next(1, _q.Level + 1); var foe = Party.Quests[_kind - 1];
            _size = boss ? (_kind == 10 ? 1.12f : 1.3f) : (_kind == 10 ? 0.62f : 0.72f + Dice.NextSingle() * 0.18f);
            _foe.Texture = Ui.Art($"bicho_{foe.Foe}.webp"); _foe.Modulate = Colors.White; _foe.Rotation = 0; _foe.Visible = true; _foeX = Edge;
            _stop = HeroX + (_far ? 390 : (_a.Kind == "assassino" ? 180 : 215) + Bulk[_kind - 1] * _size + (_size - 0.8f) * 60);
            _blows = boss ? int.MaxValue : _kind < _q.Level ? 1 + Dice.Next(2) : 2 + Dice.Next(2); _lunge = -1; Place();
            News = boss ? $"O chefe apareceu: {foe.FoeName}!" : $"{_a.Name} encontrou: {foe.FoeName}.";
            if (boss) Sound("map_split_tick.mp3", 0.6f);
        }
        private Vector2 Chest => new(_foeX - 20 * _size, Floor - 0.42f * Tall[_kind - 1] * _size);
        private void Place()
        {
            if (!_foe.Visible || _mode == Mode.Pause) return;
            var push = _lunge is > 0 and < 0.34f ? Mathf.Sin(_lunge / 0.34f * Mathf.Pi) : 0; var hover = Party.Quests[_kind - 1].Foe == "fantasma" ? 9 * Mathf.Sin(_t * 2.4f) : 0;
            var reach = _far ? _foeX - HeroX - 130 : 40; // contra arqueiro e mago, o bote vai ate eles
            _foe.Position = new Vector2(_foeX - push * reach, Floor + 2 + hover); _foe.Rotation = -0.12f * push;
            _foe.Scale = new Vector2(1 - 0.012f * Mathf.Sin(_t * 4), 1 + 0.02f * Mathf.Sin(_t * 4)) * _size;
            var top = Floor - Tall[_kind - 1] * _size - 14; _foeLife.Position = new Vector2(_foeX - 60, Math.Max(_mini ? 92 : 40, top)); _boss.Position = new Vector2(_foeX - 200, _foeLife.Position.Y - 34);
        }
        private void Engage()
        {
            _mode = Mode.Fight; _foeX = _stop; _moveAt = 1; _moveLeft = 0; _strike = _last ? 0.7f : 0.5f + Dice.NextSingle() * 0.5f;
            _foeLife.MaxValue = _last ? 100 : _blows; _foeLife.Value = _foeLife.MaxValue; _foeLife.Visible = true; _boss.Visible = _last && !_mini; _bossTime = (float)Math.Max(1, Party.Left(_a));
        }

        /// <summary>Golpes do aventureiro, no ritmo da classe.</summary>
        private void Swing(float dt)
        {
            _hero.Texture = _act; _hero.Hframes = 6; _moveLeft -= dt; if (_moveLeft > 0) return;
            var moves = Moves(_a.Kind); var (frame, time, hit) = moves[_moveAt % moves.Length]; _moveAt++; _hero.Frame = frame; _moveLeft = (float)time * 0.85f;
            if (hit) Land(Dice.Next(100) < 12);
        }
        private void Land(bool critical)
        {
            void Hit()
            {
                if (_mode != Mode.Fight) return;
                Sparks(_in, _a, Chest, Floor, new Color(1f, 0.95f, 0.8f), critical ? Ui.Gold : new Color(0.7f, 0.7f, 0.75f), !_mini);
                var power = Party.Attack(_a) * (critical ? 2 : 1); Say(critical ? $"{power}!" : $"{Math.Max(1, power + Dice.Next(-power / 5, power / 5 + 1))}", Chest + new Vector2(Dice.Next(0, 50), -60), critical ? 34 : 25, critical ? Ui.Gold : Ui.Cream, 0.7);
                _foe.Modulate = new Color(1.8f, 1.5f, 1.4f); _foe.CreateTween().TweenProperty(_foe, "modulate", Colors.White, 0.16);
                if (_last) return;
                _blows -= critical ? 2 : 1; _foeLife.Value = Math.Max(0, _blows); if (_blows <= 0) Slain();
            }
            if (_far) Shoot(_in, _a, new Vector2(HeroX, Floor), Chest, Hit, !_mini); else Hit();
        }

        /// <summary>Golpes do inimigo. O dano mostrado e o que falta para alcancar a vida prevista; sem dano previsto, o aventureiro defende.</summary>
        private void Attack(float dt)
        {
            if (_lunge >= 0)
            {
                var before = _lunge; _lunge += dt; if (before < 0.17f && _lunge >= 0.17f) Bite(Hp - Expected);
                if (_lunge > 0.34f) { _lunge = -1; _strike = 0.9f + Dice.NextSingle() * 0.7f; }
                return;
            }
            _strike -= dt; if (_strike <= 0) _lunge = 0;
        }
        private void Bite(int damage)
        {
            var foe = Party.Quests[_kind - 1].FoeName;
            if (damage <= 0) { Say(_a.Kind is "guerreiro" or "batedor" ? "Defendeu" : "Esquivou", new Vector2(HeroX, 105), 22, Ui.Level2, 0.7); Sound("map_hover.mp3", 0.5f); return; }
            Hp -= damage; Say($"-{damage}", new Vector2(HeroX, 105), 34, Bad, 0.9); News = $"{foe} feriu {_a.Name}: -{damage} de vida."; Sound("blunt_attack.mp3", 0.35f);
            _hero.Modulate = new Color(1.7f, 0.55f, 0.5f); _hero.CreateTween().TweenProperty(_hero, "modulate", Colors.White, 0.28);
            _hero.Position = new Vector2(HeroX - 16, Floor); _hero.CreateTween().TweenProperty(_hero, "position:x", HeroX, 0.2);
        }

        private void Vanish()
        {
            _foeLife.Visible = _boss.Visible = false; var t = _foe.CreateTween().SetParallel();
            t.TweenProperty(_foe, "modulate:a", 0f, 0.3); t.TweenProperty(_foe, "rotation", 0.6f, 0.3); t.TweenProperty(_foe, "position", _foe.Position + new Vector2(50, 20), 0.3);
            t.Chain().TweenCallback(Callable.From(() => _foe.Visible = false));
        }
        private void Slain()
        {
            Vanish(); _mode = Mode.Pause; _wait = 0.45f; var gain = Collect(Chest);
            News = $"{_a.Name} derrotou: {Party.Quests[_kind - 1].FoeName}" + (gain > 0 ? $" (+{gain} de ouro)." : ".");
        }

        // ---------- Ouro ----------
        /// <summary>Moedas saltam do inimigo ou do bau. O valor e o que falta para o ouro previsto ate agora.</summary>
        private int Collect(Vector2 at)
        {
            var gain = Math.Max(0, Found - Gold); if (gain == 0) return 0;
            Gold += gain; Say($"+{gain}", at + new Vector2(0, -90), 26, Ui.Gold, 1.0); Sound("card_deal.mp3", 0.4f);
            for (var i = 0; i < Math.Min(5, 1 + gain); i++)
            {
                var c = Ui.Image(Ui.Coin, new Vector2(32, 32)); c.Position = at - new Vector2(16, 16); c.MouseFilter = Control.MouseFilterEnum.Ignore; _in.AddChild(c);
                var t = c.CreateTween(); t.TweenProperty(c, "position", c.Position + new Vector2(Dice.Next(-60, 70), Dice.Next(-90, -40)), 0.22).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
                t.TweenProperty(c, "position", new Vector2(HeroX - 10, Floor - 110), 0.28).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); t.TweenCallback(Callable.From(c.QueueFree));
            }
            return gain;
        }
        private void DropChest()
        {
            _chest = Ui.Image(Ui.Art("bau0.webp"), new Vector2(220, 200)); _chest.Position = new Vector2(Edge - 110, Floor - 160); _chest.MouseFilter = Control.MouseFilterEnum.Ignore; _chest.SetMeta("cheio", true);
            _in.AddChild(_chest); _in.MoveChild(_chest, _hero.GetIndex()); News = $"{_a.Name} avistou um baú.";
        }
        private void OpenChest()
        {
            _chest.RemoveMeta("cheio"); _chest.Texture = Ui.Art("bau1.webp"); _mode = Mode.Pause; _wait = 0.7f; Sound("relic_get.mp3", 0.4f);
            var gain = Collect(_chest.Position + new Vector2(110, 90)); News = gain > 0 ? $"{_a.Name} abriu um baú (+{gain} de ouro)." : $"{_a.Name} abriu um baú.";
        }

        // ---------- Chegada ----------
        private void Finish()
        {
            var fell = Party.Wound(_a) >= _a.Hp; _mode = Mode.End; Hp = Math.Max(0, _a.Hp - Party.Wound(_a));
            _hero.Texture = _walk; _hero.Hframes = 4; _hero.Frame = 1; _hero.Modulate = Colors.White; _hero.Position = new Vector2(HeroX, Floor);
            if (fell)
            {
                _foeLife.Visible = _boss.Visible = false; News = $"{_a.Name} não aguentou e caiu."; Sound("blunt_attack.mp3", 0.5f);
                var d = _hero.CreateTween().SetParallel(); d.TweenProperty(_hero, "rotation", -1.4f, 0.35).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); d.TweenProperty(_hero, "position", new Vector2(HeroX - 40, Floor + 6), 0.35); d.TweenProperty(_hero, "modulate", new Color(0.6f, 0.6f, 0.7f), 0.5);
                return;
            }
            if (_foe.Visible) Vanish();
            Collect(new Vector2(HeroX + 200, Floor - 90)); Gold = Party.Purse(_a);
            _chest?.QueueFree(); _chest = Ui.Image(Ui.Art("bau1.webp"), new Vector2(220, 200)); _chest.Position = new Vector2(HeroX + 110, Floor - 160); _chest.MouseFilter = Control.MouseFilterEnum.Ignore; _in.AddChild(_chest);
            News = $"{_a.Name} venceu: {_q.Name}!"; Sound("relic_get.mp3", 0.6f);
            var t = _hero.CreateTween().SetLoops(); t.TweenProperty(_hero, "position:y", Floor - 26, 0.22).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad); t.TweenProperty(_hero, "position:y", Floor, 0.2).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); t.TweenInterval(0.5);
        }
    }
}
