using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SpireLegacy;

/// <summary>Paineis laterais da tela de fim de partida.</summary>
internal static class SidePanels
{
    private static VBoxContainer Place(Control root, bool left, string title)
    {
        var panel = Ui.Panel(16);
        panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(panel);
        panel.SetAnchorsPreset(left ? Control.LayoutPreset.BottomLeft : Control.LayoutPreset.BottomRight);
        panel.GrowVertical = Control.GrowDirection.Begin;
        panel.GrowHorizontal = left ? Control.GrowDirection.End : Control.GrowDirection.Begin;
        panel.OffsetLeft = left ? 40 : -440; panel.OffsetRight = left ? 440 : -40; panel.OffsetTop = -40; panel.OffsetBottom = -40;
        var col = Ui.Sep(new VBoxContainer(), 9); panel.AddChild(col);
        col.AddChild(Ui.Text(title, 21, Ui.Gold));
        return col;
    }

    /// <summary>Nivel do personagem com a barra enchendo, e as missoes da partida.</summary>
    public static void Hero(Control root, Summary sum)
    {
        var col = Place(root, true, "");
        var title = col.GetChild<Label>(0);
        var name = sum.Hero.Title.GetFormattedText();
        var line = Ui.Sep(new HBoxContainer(), 10); col.AddChild(line);
        var bar = Ui.Progress(0, 1, Ui.Gold, 250, 11); line.AddChild(bar);
        var info = Ui.Text("", 15, Ui.Muted); line.AddChild(info);
        void At(float xp)
        {
            var (level, into, need) = Levels.Of((int)xp);
            title.Text = $"{name}, nível {level}";
            bar.MaxValue = Math.Max(1, need); bar.Value = need == 0 ? 1 : into;
            info.Text = need == 0 ? "Nível máximo" : $"{into}/{need} XP";
        }
        At(sum.XpBefore);
        var up = Levels.Of(sum.XpBefore + sum.XpGain).level - Levels.Of(sum.XpBefore).level;
        var gain = Ui.Wrap(Ui.Text($"+{sum.XpGain} XP", 17, Ui.Cream)); col.AddChild(gain);
        var t = bar.CreateTween(); t.TweenInterval(0.8);
        t.TweenMethod(Callable.From<float>(At), (float)sum.XpBefore, (float)(sum.XpBefore + sum.XpGain), 1.6).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if (up > 0) t.TweenCallback(Callable.From(() => { gain.Text = $"+{sum.XpGain} XP. {(up == 1 ? "1 ponto" : up + " pontos")} para a árvore de {name}!"; gain.AddThemeColorOverride("font_color", Ui.Gold); }));
        foreach (var m in sum.Run) col.AddChild(Ui.MissionRow(m, false, out _));
        foreach (var n in sum.News)
        {
            var text = Ui.Text(n, 16, new Color(1f, 0.6f, 0.35f)); text.AutowrapMode = TextServer.AutowrapMode.WordSmart; text.CustomMinimumSize = new Vector2(360, 0); col.AddChild(text);
        }
    }

    public static void Daily(Control root)
    {
        var col = Place(root, false, "Missões diárias");
        foreach (var m in Missions.Today().Missions) col.AddChild(Ui.MissionRow(m, true, out _));
    }
}

/// <summary>Missoes do dia no menu principal, com resgate do ouro.</summary>
[HarmonyPatch(typeof(NMainMenu), nameof(NMainMenu._Ready))]
internal static class MenuMissionsPatch
{
    private const string Name = "SpireLegacyDaily";

    private static void Postfix(NMainMenu __instance)
    {
        try { Draw(__instance); } catch (Exception e) { ModEntry.Error("missoes no menu", e); }
    }

    public static void Draw(NMainMenu menu)
    {
        if (menu.GetNodeOrNull(Name) is { } old) { menu.RemoveChild(old); old.QueueFree(); }
        var panel = Ui.Panel(16, 0.8f); panel.Name = Name;
        menu.AddChild(panel);
        // Fica atras dos submenus, que sao desenhados depois do fundo desfocado.
        if (menu.GetNodeOrNull("BlurBackstop") is { } blur) menu.MoveChild(panel, blur.GetIndex());
        panel.SetAnchorsPreset(Control.LayoutPreset.CenterRight);
        panel.GrowHorizontal = Control.GrowDirection.Begin;
        panel.OffsetLeft = -430; panel.OffsetRight = -40; panel.OffsetTop = 40; panel.OffsetBottom = 40;
        var col = Ui.Sep(new VBoxContainer(), 10); panel.AddChild(col);
        col.AddChild(Ui.Text("Missões diárias", 21, Ui.Gold));
        foreach (var m in Missions.Today().Missions) col.AddChild(Claimable(m, () => Draw(menu)));
    }

    public static Control Claimable(Mission m, Action changed)
    {
        Control end = null;
        if (m.Claimed) end = Ui.Text("Feita", 16, Ui.Gold);
        else if (m.Done())
            end = Ui.Btn($"Resgatar {m.Reward}", () =>
            {
                if (!Missions.Claim(m)) return;
                try { MegaCrit.Sts2.Core.Commands.SfxCmd.Play("event:/sfx/ui/gold/gold_2", 1f); } catch { }
                changed();
            }, 124, 34, 15);
        var row = Ui.MissionRow(m, true, out _, end);
        if (m.Claimed) row.Modulate = new Color(0.55f, 0.55f, 0.55f);
        return row;
    }
}

/// <summary>Sorteio das missoes ao escolher o personagem.</summary>
internal static class MissionRoulette
{
    private const string Name = "SpireLegacyRunMissions";

    public static void Draw(NCharacterSelectScreen screen, CharacterModel ch)
    {
        if (screen.GetNodeOrNull(Name) is { } old) { screen.RemoveChild(old); old.QueueFree(); }
        if (ch == null || screen.Lobby == null || screen.Lobby.NetService.Type != NetGameType.Singleplayer) return;
        var data = Store.Char(ch);
        var list = Missions.ForNextRun(data, out var isNew);
        var (level, into, need) = Levels.Of(data.Xp);

        var panel = Ui.Panel(16, 0.8f); panel.Name = Name; panel.MouseFilter = Control.MouseFilterEnum.Ignore;
        screen.AddChild(panel);
        if (screen.GetNodeOrNull("ActDropdown") is { } acts) screen.MoveChild(panel, acts.GetIndex()); // a lista de atos abre por cima
        panel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        panel.GrowHorizontal = Control.GrowDirection.Begin;
        panel.OffsetLeft = -420; panel.OffsetRight = -30; panel.OffsetTop = 110; panel.OffsetBottom = 110;
        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 10); panel.AddChild(col);
        var head = Ui.Sep(new HBoxContainer(), 10); col.AddChild(head);
        head.AddChild(Ui.Text($"Nível {level}", 21, Ui.Gold));
        head.AddChild(Ui.Progress(need == 0 ? 1 : into, need, Ui.Gold, 150, 9));
        head.AddChild(Ui.Text(need == 0 ? "máximo" : $"{into}/{need} XP", 14, Ui.Muted));
        col.AddChild(Ui.Text("Missões desta partida", 17, Ui.Cream));
        var rng = new Random();
        for (var i = 0; i < list.Count; i++)
        {
            var m = list[i];
            var row = Ui.MissionRow(m, false, out var text); col.AddChild(row);
            if (!isNew) continue;
            // Roleta: os textos giram cada vez mais devagar ate parar na missao sorteada.
            var final = text.Text; var spins = 10 + i * 5; var t = row.CreateTween();
            for (var k = 0; k < spins; k++)
            {
                var other = Missions.All[rng.Next(Missions.All.Length)];
                var shown = other.Text(other.Run[0].goal); var last = k == spins - 1;
                t.TweenCallback(Callable.From(() =>
                {
                    text.Text = last ? final : shown;
                    text.AddThemeColorOverride("font_color", last ? Ui.Gold : Ui.Muted);
                    try { NDebugAudioManager.Instance?.Play(last ? "card_select.mp3" : "map_split_tick.mp3", last ? 0.8f : 0.3f); } catch { }
                }));
                t.TweenInterval(0.04 + 0.12 * k * k / (spins * spins));
            }
            t.TweenCallback(Callable.From(() => text.AddThemeColorOverride("font_color", Ui.Cream)));
        }
    }
}
