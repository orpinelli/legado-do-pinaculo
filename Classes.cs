using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace SpireLegacy;

public enum Perk { Vigor, Strength, Dexterity, Focus, Plating, Accuracy, Poison, Doom, Block, Heal, Stars, Forge, Summon, Lightning, Frost, Lifesteal }
public sealed record ClassNode(Perk Perk, int Value);
public sealed record ClassColumn(string Key, string Title, string Icon, ClassNode[] Nodes);

/// <summary>Arvores exclusivas: 1 ponto por nivel do personagem. Os efeitos valem no inicio de cada combate, salvo a cura e o roubo de vida.</summary>
public static class ClassTree
{
    private static string P(string n) => $"res://images/atlases/power_atlas.sprites/{n}_power.tres";
    private static string R(string n) => $"res://images/atlases/relic_atlas.sprites/{n}.tres";
    private static ClassNode[] N(params (Perk p, int v)[] nodes) => nodes.Select(x => new ClassNode(x.p, x.v)).ToArray();

    private static readonly ClassColumn[] Ironclad =
    {
        new("furia", "Fúria", P("vigor"), N((Perk.Vigor, 1), (Perk.Vigor, 1), (Perk.Vigor, 2), (Perk.Strength, 1))),
        new("sangue", "Sangue", R("burning_blood"), N((Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 2))),
        new("muralha", "Muralha", P("plating"), N((Perk.Block, 2), (Perk.Block, 2), (Perk.Plating, 1), (Perk.Plating, 2))),
        new("vampiro", "Roubo de vida", P("suck"), N((Perk.Lifesteal, 1), (Perk.Lifesteal, 3), (Perk.Lifesteal, 5))),
    };
    private static readonly ClassColumn[] Silent =
    {
        new("toxina", "Toxina", P("poison"), N((Perk.Poison, 1), (Perk.Poison, 1), (Perk.Poison, 1), (Perk.Poison, 1))),
        new("laminas", "Lâminas", P("accuracy"), N((Perk.Accuracy, 1), (Perk.Accuracy, 1), (Perk.Accuracy, 1), (Perk.Accuracy, 2))),
        new("agilidade", "Agilidade", P("dexterity"), N((Perk.Block, 2), (Perk.Block, 2), (Perk.Block, 3), (Perk.Dexterity, 1))),
    };
    private static readonly ClassColumn[] Defect =
    {
        new("raio", "Raio", P("storm"), N((Perk.Vigor, 1), (Perk.Vigor, 1), (Perk.Vigor, 2), (Perk.Lightning, 1))),
        new("nucleo", "Núcleo", P("focus"), N((Perk.Block, 2), (Perk.Block, 2), (Perk.Frost, 1), (Perk.Focus, 1))),
        new("reparo", "Reparo", R("cracked_core"), N((Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 2))),
    };
    private static readonly ClassColumn[] Regent =
    {
        new("estrelas", "Constelação", P("child_of_the_stars"), N((Perk.Block, 2), (Perk.Stars, 1), (Perk.Block, 3), (Perk.Stars, 1))),
        new("forja", "Forja", P("furnace"), N((Perk.Forge, 1), (Perk.Forge, 1), (Perk.Forge, 2), (Perk.Forge, 3))),
        new("realeza", "Realeza", R("divine_right"), N((Perk.Vigor, 1), (Perk.Vigor, 1), (Perk.Plating, 1), (Perk.Plating, 2))),
    };
    private static readonly ClassColumn[] Necrobinder =
    {
        new("ostheo", "Ostheo", P("summon_next_turn"), N((Perk.Summon, 1), (Perk.Summon, 1), (Perk.Summon, 2), (Perk.Summon, 2))),
        new("ruina", "Ruína", P("doom"), N((Perk.Doom, 1), (Perk.Doom, 1), (Perk.Doom, 2), (Perk.Doom, 3))),
        new("alma", "Alma", R("bound_phylactery"), N((Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 1), (Perk.Heal, 2))),
    };

    public static ClassColumn[] For(CharacterModel ch) => ch switch
    {
        MegaCrit.Sts2.Core.Models.Characters.Ironclad => Ironclad,
        MegaCrit.Sts2.Core.Models.Characters.Silent => Silent,
        MegaCrit.Sts2.Core.Models.Characters.Defect => Defect,
        MegaCrit.Sts2.Core.Models.Characters.Regent => Regent,
        MegaCrit.Sts2.Core.Models.Characters.Necrobinder => Necrobinder,
        _ => null
    };

    public static string Label(ClassNode n) => n.Perk switch
    {
        Perk.Vigor => $"+{n.Value} de Vigor", Perk.Strength => $"+{n.Value} de Força", Perk.Dexterity => $"+{n.Value} de Destreza",
        Perk.Focus => $"+{n.Value} de Foco", Perk.Plating => $"+{n.Value} de Blindagem", Perk.Accuracy => $"+{n.Value} de Pontaria",
        Perk.Poison => $"{n.Value} de Veneno em todos", Perk.Doom => $"{n.Value} de Ruína em todos", Perk.Block => $"+{n.Value} de Proteção",
        Perk.Heal => $"Cura {n.Value} PV após vencer", Perk.Stars => $"+{n.Value} Estrela", Perk.Forge => $"Forja {n.Value}",
        Perk.Summon => $"Ostheo com +{n.Value} PV", Perk.Lightning => $"{n.Value} orbe de Raio", Perk.Lifesteal => $"+{n.Value}% de roubo de vida", _ => $"{n.Value} orbe de Gelo"
    };

    public static int Points(CharData d) => Levels.Of(d.Xp).level - d.ClassSkills.Values.Sum();

    /// <summary>Devolve o ponto do bloco e dos que dependem dele.</summary>
    public static void Return(CharData d, string column, int i) => d.ClassSkills[column] = Math.Min(i, d.ClassSkills.GetValueOrDefault(column));

    public static bool Buy(CharData d, string column, int i)
    {
        if (Points(d) < 1 || d.ClassSkills.GetValueOrDefault(column) != i) return false;
        d.ClassSkills[column] = i + 1;
        return true;
    }

    /// <summary>Soma por efeito dos blocos escolhidos.</summary>
    public static Dictionary<Perk, int> Active(CharacterModel ch, CharData d)
    {
        var sum = new Dictionary<Perk, int>();
        foreach (var c in For(ch) ?? Array.Empty<ClassColumn>())
            for (var i = 0; i < Math.Min(c.Nodes.Length, d.ClassSkills.GetValueOrDefault(c.Key)); i++)
                sum[c.Nodes[i].Perk] = sum.GetValueOrDefault(c.Nodes[i].Perk) + c.Nodes[i].Value;
        return sum;
    }

    public static async Task OnCombatStart(PlayerChoiceContext ctx, Player player, AbstractModel source)
    {
        var me = player.Creature;
        foreach (var (perk, n) in Active(player.Character, Store.Char(player.Character)))
        {
            try
            {
                var foes = me.CombatState.HittableEnemies;
                switch (perk)
                {
                    case Perk.Vigor: await PowerCmd.Apply<VigorPower>(ctx, me, n, me, null); break;
                    case Perk.Strength: await PowerCmd.Apply<StrengthPower>(ctx, me, n, me, null); break;
                    case Perk.Dexterity: await PowerCmd.Apply<DexterityPower>(ctx, me, n, me, null); break;
                    case Perk.Focus: await PowerCmd.Apply<FocusPower>(ctx, me, n, me, null); break;
                    case Perk.Plating: await PowerCmd.Apply<PlatingPower>(ctx, me, n, me, null); break;
                    case Perk.Accuracy: await PowerCmd.Apply<AccuracyPower>(ctx, me, n, me, null); break;
                    case Perk.Poison: await PowerCmd.Apply<PoisonPower>(ctx, foes, n, me, null); break;
                    case Perk.Doom: await PowerCmd.Apply<DoomPower>(ctx, foes, n, me, null); break;
                    case Perk.Block: await CreatureCmd.GainBlock(me, n, ValueProp.Unpowered, null); break;
                    case Perk.Stars: await PlayerCmd.GainStars(n, player); break;
                    case Perk.Forge: await ForgeCmd.Forge(n, player, source); break;
                    case Perk.Summon: await OstyCmd.Summon(ctx, player, n, source); break;
                    case Perk.Lightning: for (var i = 0; i < n; i++) await OrbCmd.Channel<LightningOrb>(ctx, player); break;
                    case Perk.Frost: for (var i = 0; i < n; i++) await OrbCmd.Channel<FrostOrb>(ctx, player); break;
                }
            }
            catch (Exception e) { ModEntry.Error("habilidade " + perk, e); }
        }
    }
}
