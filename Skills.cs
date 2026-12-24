using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.ValueProps;

namespace SpireLegacy;

public sealed record SkillNode(string Label, int Value, bool Percent);
public sealed record SkillColumn(string Key, string Title, string Icon, SkillNode[] Nodes, int Cost = 1);

/// <summary>
/// Arvore de habilidades. Cada bloco custa 1 ponto e libera o de cima. Cada epoca revelada na Linha do Tempo
/// vale 1 ponto, e os pontos sao uma reserva unica para todos os personagens.
/// </summary>
public static class Tree
{
    private const string Bar = "res://images/atlases/ui_atlas.sprites/top_bar/";

    private static SkillNode[] N(string text, bool percent, params int[] v) => v.Select(x => new SkillNode(string.Format(text, x), x, percent)).ToArray();

    /// <summary>Arvore geral: vale para todos os personagens.</summary>
    public static readonly SkillColumn[] Columns =
    {
        new("vida", "Vida", Bar + "top_bar_heart.tres", N("+{0} de vida", false, 1, 1, 1, 1, 2, 2, 3)),
        new("forca", "Dano", "res://images/atlases/power_atlas.sprites/strength_power.tres", N("+{0}% de dano", true, 1, 1, 1, 2, 2, 3)),
        new("escudo", "Escudo", "res://images/atlases/power_atlas.sprites/dexterity_power.tres", N("+{0}% de Proteção", true, 1, 2)),
        new("ouro", "Ouro", Bar + "top_bar_gold.tres", N("+{0}% de ouro", true, 1, 1, 2, 3)),
        new("cofre", "Cofre", "res://images/ui/reward_screen/reward_icon_money.png", N("+{0}% para o cofre", true, 1, 2, 3, 4, 5, 6)),
        new("forja", "Forja", "res://images/atlases/ui_atlas.sprites/map/icons/map_rest.tres", N("2 cartas por fogueira", false, 1), 3),
        new("descanso", "Descanso", "res://images/atlases/power_atlas.sprites/regen_power.tres", N("+{0}% ao descansar", true, 2, 3, 5))
    };

    /// <summary>Soma dos blocos escolhidos.</summary>
    public static int Bonus(string column, bool percent)
    {
        var nodes = Columns.First(c => c.Key == column).Nodes;
        var sum = 0;
        for (var i = 0; i < Math.Min(nodes.Length, Store.Data.Skills.GetValueOrDefault(column)); i++)
            if (nodes[i].Percent == percent) sum += nodes[i].Value;
        return sum;
    }

    /// <summary>Parte do ouro arrecadado que vai para o cofre global.</summary>
    public static int Share() => Rules.BaseShare + Bonus("cofre", true);

    public static int Epochs()
    {
        try { return SaveManager.Instance.Progress.Epochs.Count(e => e.State == EpochState.Revealed); }
        catch (Exception e) { ModEntry.Error("linha do tempo", e); return 0; }
    }

    public static int Spent() => Columns.Sum(c => c.Cost * Store.Data.Skills.GetValueOrDefault(c.Key));
    public static int Free() => Math.Max(0, Epochs() - Spent());

    /// <summary>Devolve o ponto do bloco e dos que dependem dele.</summary>
    public static void Return(string column, int i) => Store.Data.Skills[column] = Math.Min(i, Store.Data.Skills.GetValueOrDefault(column));

    public static bool Buy(string column, int i, int free)
    {
        if (free < Columns.First(c => c.Key == column).Cost || Store.Data.Skills.GetValueOrDefault(column) != i) return false;
        Store.Data.Skills[column] = i + 1;
        return true;
    }

    public static CharData Active(Player player)
    {
        if (player?.Character == null) return null;
        var run = player.RunState;
        return run == null || run.Players.Count != 1 || run.GameMode == GameMode.Daily ? null : Store.Char(player.Character);
    }
}

/// <summary>Entra na lista oficial de modificadores do jogo, para que dano previsto e dano real coincidam.</summary>
public sealed class SpireLegacySkills : SingletonModel
{
    public override bool ShouldReceiveCombatHooks => true;

    public static void Subscribe()
    {
        ModHelper.SubscribeForRunStateHooks("SpireLegacy", _ => Get<SpireLegacySkills>());
        ModHelper.SubscribeForCombatStateHooks("SpireLegacyMeter", _ => Get<SpireLegacyMeter>());
    }

    private static IEnumerable<AbstractModel> Get<T>() where T : SingletonModel
    {
        try { return new AbstractModel[] { ModelDb.Singleton<T>() }; }
        catch (Exception e) { ModEntry.Error("habilidades", e); return Array.Empty<AbstractModel>(); }
    }

    public static CharData Attack(ValueProp props, Creature dealer, CardModel card) =>
        card?.Type == CardType.Attack && dealer?.Player != null && props.IsPoweredAttack() ? Tree.Active(dealer.Player) : null;

    private static bool _logged;
    public override decimal ModifyDamageAdditive(Creature target, decimal amount, ValueProp props, Creature dealer, CardModel cardSource, CardPlay cardPlay)
    {
        if (Attack(props, dealer, cardSource) == null) return 0m;
        if (!_logged) { _logged = true; ModEntry.Log("bonus de dano em uso"); }
        return Percent.Up(amount, Tree.Bonus("forca", true));
    }

    public override decimal ModifyGoldGained(Player player, decimal amount)
    {
        if (amount <= 0 || Tree.Active(player) is null) return amount;
        return amount + Percent.Up(amount, Tree.Bonus("ouro", true));
    }

    /// <summary>Antes das curas do jogo: guarda a cura da arvore para sair somada a delas.</summary>
    public override Task AfterCombatVictoryEarly(CombatRoom room)
    {
        VictoryHeal.Pending = 0; Bonus.Won(room);
        try
        {
            var player = SpireLegacyMeter.Current;
            if (player != null && Tree.Active(player) is { } d && player.Creature.IsAlive)
            {
                VictoryHeal.Who = player.Creature;
                VictoryHeal.Pending = ClassTree.Active(player.Character, d).GetValueOrDefault(Perk.Heal);
            }
        }
        catch (Exception e) { ModEntry.Error("cura apos a vitoria", e); }
        return Task.CompletedTask;
    }

    public override bool TryModifyRewards(Player player, List<MegaCrit.Sts2.Core.Rewards.Reward> rewards, AbstractRoom room) => Bonus.AddRewards(player, rewards, room);

    /// <summary>Descanso: cura extra, em % da vida maxima.</summary>
    public override decimal ModifyRestSiteHealAmount(Creature creature, decimal amount)
    {
        if (creature?.Player == null || Tree.Active(creature.Player) == null) return amount;
        return amount + Percent.Up(creature.MaxHp, Tree.Bonus("descanso", true));
    }

    /// <summary>Forja: aprimora duas cartas por fogueira, se houver pelo menos duas.</summary>
    public override bool TryModifyRestSiteOptions(Player player, ICollection<MegaCrit.Sts2.Core.Entities.RestSite.RestSiteOption> options)
    {
        try
        {
            if (Tree.Active(player) == null || Tree.Bonus("forja", false) == 0 || player.Deck.Cards.Count(c => c.IsUpgradable) < 2) return false;
            var smith = options.OfType<MegaCrit.Sts2.Core.Entities.RestSite.SmithRestSiteOption>().FirstOrDefault();
            if (smith == null) return false;
            smith.SmithCount = Math.Max(smith.SmithCount, 2);
            ModEntry.Log("fogueira: 2 cartas");
            return true;
        }
        catch (Exception e) { ModEntry.Error("forja", e); return false; }
    }
}

/// <summary>Toda porcentagem do mod arredonda para cima: 1% de 6 vale 1; 12% de 10 vale 2.</summary>
public static class Percent
{
    public static int Up(decimal amount, int percent) => amount <= 0 || percent <= 0 ? 0 : (int)Math.Ceiling(amount * percent / 100m);
}

public sealed class SpireLegacyMeter : SingletonModel
{
    public override bool ShouldReceiveCombatHooks => true;
    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature dealer, DamageResult result, ValueProp props, Creature target, CardModel cardSource)
    {
        try
        {
            // Roubo de vida: conta so o que o inimigo perdeu de PV, sem Protecao nem dano excedente.
            if (result.UnblockedDamage <= 0 || SpireLegacySkills.Attack(props, dealer, cardSource) is not { } d) return;
            var percent = ClassTree.Active(dealer.Player.Character, d).GetValueOrDefault(Perk.Lifesteal);
            if (percent == 0) return;
            var heal = Percent.Up(result.UnblockedDamage, percent);
            if (heal > 0 && dealer.IsAlive && dealer.CurrentHp < dealer.MaxHp) await CreatureCmd.Heal(dealer, heal);
        }
        catch (Exception e) { ModEntry.Error("roubo de vida", e); }
    }

    private static object _combat;
    /// <summary>Jogador do combate atual, para a cura depois da vitoria.</summary>
    public static Player Current { get; private set; }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (Tree.Active(player) == null) return;
        var combat = player.Creature.CombatState;
        if (combat == null) return;
        if (ReferenceEquals(combat, _combat) || combat.RoundNumber > 1) { await Hunt.Turn(player, false); return; }
        _combat = combat; Current = player;
        await Rivals.Empower(choiceContext, player);
        await Hunt.Turn(player, true);
        await ClassTree.OnCombatStart(choiceContext, player, this);
    }

    private static CharData Guard(Creature who, ValueProp props, CardModel card) =>
        card != null && who?.Player != null && props.IsPoweredCardOrMonsterMoveBlock() ? Tree.Active(who.Player) : null;

    public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel cardSource, CardPlay cardPlay) =>
        Guard(target, props, cardSource) == null ? 0m : Percent.Up(block, Tree.Bonus("escudo", true));
}

[HarmonyPatch(typeof(RunState), nameof(RunState.CreateForNewRun))]
internal static class HpPatch
{
    private static void Prefix(IReadOnlyList<Player> players, GameMode gameMode)
    {
        try
        {
            if (players.Count != 1 || gameMode == GameMode.Daily) return;
            var bonus = Tree.Bonus("vida", false) + Works.Bonus(0, 3, 6);
            if (bonus == 0) return;
            var c = players[0].Creature;
            var hp = c.CurrentHp;
            c.SetMaxHpInternal(c.MaxHp + bonus);
            c.SetCurrentHpInternal(hp + bonus);
            ModEntry.Log($"+{bonus} de vida: {c.CurrentHp}/{c.MaxHp}");
        }
        catch (Exception e) { ModEntry.Error("vida", e); }
    }
}

/// <summary>
/// Cura unica depois da vitoria: a da arvore entra na primeira cura do jogo (ex.: Sangue Ardente 6 + 2 = um so numero, 8).
/// Se nenhuma reliquia curar, ela sai sozinha no final.
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal), typeof(Creature), typeof(decimal), typeof(bool))]
internal static class VictoryHeal
{
    public static int Pending;
    public static Creature Who;

    private static void Prefix(Creature __0, ref decimal __1)
    {
        if (Pending <= 0 || __1 <= 0 || !ReferenceEquals(__0, Who)) return;
        ModEntry.Log($"cura somada: {__1} + {Pending}");
        __1 += Pending; Pending = 0;
    }
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Hooks.Hook), nameof(MegaCrit.Sts2.Core.Hooks.Hook.AfterCombatVictory))]
internal static class VictoryHealEnd
{
    private static void Postfix(ref Task __result) => __result = Finish(__result);

    private static async Task Finish(Task game)
    {
        await game;
        var left = VictoryHeal.Pending; VictoryHeal.Pending = 0;
        if (left <= 0) return;
        try { if (VictoryHeal.Who.IsAlive) await CreatureCmd.Heal(VictoryHeal.Who, left); }
        catch (Exception e) { ModEntry.Error("cura apos a vitoria", e); }
    }
}
