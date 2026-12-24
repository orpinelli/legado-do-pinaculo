using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;

namespace SpireLegacy;

/// <summary>Escolha do deck na tela de selecao de personagem, logo abaixo do painel de informacoes.</summary>
internal static class DeckPicker
{
    private const string Name = "SpireLegacyDecks";

    public static void Draw(NCharacterSelectScreen screen, CharacterModel ch)
    {
        var old = screen.GetNodeOrNull<Control>(Name);
        if (old != null) { screen.RemoveChild(old); old.QueueFree(); }
        if (ch == null || screen.Lobby == null || screen.Lobby.NetService.Type != NetGameType.Singleplayer) return;

        var data = Store.Char(ch);
        var root = new Control { Name = Name, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(root);
        root.SetAnchorsPreset(Control.LayoutPreset.Center);
        root.OffsetLeft = -751; root.OffsetTop = 190; root.OffsetRight = -51; root.OffsetBottom = 306;
        var col = Ui.Sep(new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 6); root.AddChild(col); Ui.Full(col);

        Button Add(BoxContainer to, string text, int index, float width)
        {
            var b = Ui.Btn(text, () => { data.Selected = index; Store.Save(); Draw(screen, ch); }, width, 42, 18);
            b.FocusMode = Control.FocusModeEnum.None; // nao interfere na navegacao original da tela
            Ui.Mark(b, data.Selected == index);
            to.AddChild(b);
            return b;
        }
        var first = Ui.Sep(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 8); col.AddChild(first);
        Add(first, "Deck inicial", -1, 180);
        var second = Ui.Sep(new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }, 8); col.AddChild(second);
        for (var i = 0; i < data.Decks.Length; i++)
            if (data.Decks[i] is { } d) Add(second, d.Name, i, 180);
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
internal static class CharSelectPatch
{
    public static CharacterModel Last;

    private static void Postfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
    {
        try
        {
            Last = charSelectButton.IsLocked || charSelectButton.IsRandom ? null : charSelectButton.Character;
            DeckPicker.Draw(__instance, Last);
            MissionRoulette.Draw(__instance, Last);
        }
        catch (Exception e) { ModEntry.Error("escolha de deck", e); }
    }
}

[HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuOpened))]
internal static class CharOpenPatch
{
    private static void Prefix() => CharSelectPatch.Last = null;

    private static void Postfix(NCharacterSelectScreen __instance)
    {
        try { DeckPicker.Draw(__instance, CharSelectPatch.Last); MissionRoulette.Draw(__instance, CharSelectPatch.Last); }
        catch (Exception e) { ModEntry.Error("abertura da escolha de deck", e); }
    }
}
