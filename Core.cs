using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;

namespace SpireLegacy;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public static void Initialize()
    {
        Store.Load();
        var harmony = new Harmony("spirelegacy");
        // Um patch por vez: se uma atualizacao do jogo quebrar um, os demais continuam.
        try { SpireLegacySkills.Subscribe(); Log("habilidades ok"); } catch (Exception e) { Error("habilidades", e); }
        foreach (var t in new[] { typeof(EnergyPatch), typeof(DeckPatch), typeof(HpPatch), typeof(BankPatch), typeof(MenuPatch),
                                  typeof(CharOpenPatch), typeof(CharSelectPatch), typeof(GameOverPatch), typeof(MenuMissionsPatch), typeof(RivalMapPatch), typeof(HuntMapPatch), typeof(ReturnPatch), typeof(ProfileKeyPatch), typeof(ProfileKeyOffPatch), typeof(PackPatch), typeof(VictoryHeal), typeof(VictoryHealEnd),
                                  typeof(MaxUpgradePatch), typeof(UpgradablePatch), typeof(SecondUpgradePatch), typeof(TitlePatch), typeof(TitleColorPatch) })
        {
            try { harmony.CreateClassProcessor(t).Patch(); Log($"{t.Name} ok"); }
            catch (Exception e) { Error(t.Name, e); }
        }
    }

    public static void Log(string m) => GD.Print("[SpireLegacy] " + m);
    public static void Error(string where, Exception e) => GD.PrintErr($"[SpireLegacy] ERRO em {where}: {e}");
}

/// <summary>Precos e regras: tudo o que se ajusta para equilibrar fica aqui.</summary>
public static class Rules
{
    public static readonly int[] EnergyCosts = { 1500 }; // 3->4
    public const int OldSecondEnergy = 5000; // devolvido a quem comprou o segundo nivel, retirado na 0.12
    public const int MinFloor = 5;      // evita ganhos ao abandonar partidas recem-criadas
    public const int DeckSlots = 3;
    public static int MaxDeck => 20 + Works.Bonus(4, 2, 5);
    public const int BaseShare = 30;    // % do ouro arrecadado que vai para o cofre
    public const int MaxSame = 5;       // copias iguais em um deck, exceto cartas iniciais; a colecao nao tem limite
    public const int BasicPrice = 60;
    public const int Offers = 3;        // cartas em oferta por personagem, trocadas a cada partida

    /// <summary>Preco sobe com a raridade e, dentro dela, com o custo de energia; Poderes contam um passo a mais.</summary>
    public static int CardCost(CardModel c)
    {
        var step = c.EnergyCost.CostsX ? 2 : Math.Clamp(c.EnergyCost.Canonical, 0, 3);
        if (c.Type == CardType.Power) step = Math.Min(4, step + 1);
        return c.Rarity switch
        {
            CardRarity.Common or CardRarity.Basic => 100 + 25 * step, // 100 a 200; as iniciais so podem ser aprimoradas
            CardRarity.Uncommon => 250 + 50 * step, // 250 a 450
            _ => 600 + 100 * step                   // 600 a 1000
        };
    }
    public static int BuyCost(CardModel c) => c.Rarity == CardRarity.Basic ? BasicPrice : CardCost(c);
    public static int UpgradeCost(CardModel c) => CardCost(c) - CardCost(c) * Works.Bonus(5, 10, 20) / 100; // por copia

    /// <summary>Preco na loja: cada copia comprada da mesma carta custa 20% a mais que a anterior. As do deck inicial nao contam.</summary>
    public static int Price(CardModel c, CharacterModel ch, CharData data, int sale)
    {
        var copies = Math.Max(0, data.Owned.GetValueOrDefault(c.Id.Entry) - ch.StartingDeck.Count(s => s.Id.Entry == c.Id.Entry));
        var cost = (decimal)BuyCost(c);
        for (var i = 0; i < copies && cost < 100000; i++) cost *= 1.2m;
        return (int)Math.Ceiling(cost * (100 - sale) / 100m * (100 - Works.Bonus(3, 5, 10)) / 100m);
    }

    /// <summary>So pode ser comprada a carta que o jogador ja encontrou (a mesma lista da Biblioteca de Cartas do jogo).</summary>
    public static bool Found(CardModel c, CharData data)
    {
        if (data.Owned.ContainsKey(c.Id.Entry)) return true;
        try { return SaveManager.Instance.Progress.DiscoveredCards.Contains(c.Id); }
        catch (Exception e) { ModEntry.Error("cartas descobertas", e); return false; }
    }

    /// <summary>Ofertas atuais do personagem: carta e desconto de 10% a 50%.</summary>
    public static Dictionary<string, int> CurrentOffers(CharacterModel ch)
    {
        var data = Store.Char(ch);
        if (data.Offers != null) return data.Offers;
        var rng = new Random();
        data.Offers = ShopCards(ch).Where(c => c.Rarity != CardRarity.Basic && Found(c, data))
            .OrderBy(_ => rng.Next()).Take(Offers).ToDictionary(c => c.Id.Entry, _ => rng.Next(2, 11) * 5);
        Store.Save();
        return data.Offers;
    }

    /// <summary>So os personagens que o jogador ja liberou. Usado na vila, que so existe no menu, onde o jogo permite essa consulta.</summary>
    public static List<CharacterModel> Heroes()
    {
        try
        {
            var open = SaveManager.Instance.GenerateUnlockStateFromProgress().Characters.Select(c => c.Id.Entry).ToHashSet();
            var list = Characters().Where(c => open.Contains(c.Id.Entry)).ToList();
            if (list.Count > 0) return list;
        }
        catch (Exception e) { ModEntry.Error("personagens liberados", e); }
        return Characters();
    }

    public static List<CharacterModel> Characters() => ModelDb.AllCharacters.Where(c => c.IsPlayable).ToList();

    public static List<CardModel> ShopCards(CharacterModel ch) => ch.CardPool.AllCards
        .Where(c => c.Rarity is CardRarity.Basic or CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare)
        .Where(c => c.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly)
        .OrderBy(BuyCost).ThenBy(c => c.Title).ToList();

    public static int MinDeck(CharacterModel ch) => Math.Min(MaxDeck, ch.StartingDeck.Count());

    /// <summary>O que pode entrar no deck: as cartas iniciais e as copias da colecao, normais e aprimoradas em separado.</summary>
    public static IEnumerable<IGrouping<string, CardModel>> Starters(CharacterModel ch) => ch.StartingDeck.GroupBy(c => c.Id.Entry);

    /// <summary>Deck inicial com as copias aprimoradas que o jogador ja pagou.</summary>
    public static List<string> StartingIds(CharacterModel ch)
    {
        var data = Store.Char(ch);
        return Starters(ch).SelectMany(g =>
        {
            var n = g.Count(); var ups = Math.Min(n, data.Better(g.Key));
            return Enumerable.Repeat(g.Key + "+", ups).Concat(Enumerable.Repeat(g.Key, n - ups));
        }).ToList();
    }

    public static List<Stock> Available(CharacterModel ch)
    {
        var data = Store.Char(ch);
        var list = new List<Stock>();
        foreach (var c in Starters(ch).Select(g => g.First()).Concat(ShopCards(ch)).DistinctBy(c => c.Id.Entry))
        {
            var id = c.Id.Entry;
            if (data.Plain(id) > 0) list.Add(new Stock(id, c, 0, data.Plain(id)));
            if (data.Better(id) > 0) list.Add(new Stock(id + "+", c, 1, data.Better(id)));
        }
        return list;
    }

    /// <summary>Tres cartas distintas, sorteadas com 15% inicial, 45% comum, 30% incomum e 10% rara.</summary>
    public static List<CardModel> DrawReward(CharacterModel ch)
    {
        var rng = new Random();
        var pool = ShopCards(ch);
        var picks = new List<CardModel>();
        while (picks.Count < 3 && pool.Count > 0)
        {
            var roll = rng.Next(100);
            var rarity = roll < 15 ? CardRarity.Basic : roll < 60 ? CardRarity.Common : roll < 90 ? CardRarity.Uncommon : CardRarity.Rare;
            var options = pool.Where(c => c.Rarity == rarity).ToList();
            if (options.Count == 0) options = pool;
            var card = options[rng.Next(options.Count)];
            pool.Remove(card);
            picks.Add(card);
        }
        return picks;
    }
}

/// <summary>Uma linha do estoque; a chave termina em "+" quando a copia e aprimorada.</summary>
public sealed record Stock(string Key, CardModel Card, int Level, int Max);

public sealed class OldCard { public int Level { get; set; } public bool On { get; set; } }

public sealed class DeckData
{
    public string Name { get; set; } = "";
    public List<string> Cards { get; set; } = new();
}

public sealed class CharData
{
    public Dictionary<string, int> Owned { get; set; } = new(); // copias de cada carta
    public Dictionary<string, int> Ups { get; set; } = new();    // quantas dessas copias sao aprimoradas
    public HashSet<string> Upgraded { get; set; }                // formato das versoes 0.3 a 0.5

    private bool _seeded;
    /// <summary>As cartas do deck inicial contam como copias que o jogador ja tem.</summary>
    public void Seed(CharacterModel ch)
    {
        if (_seeded) return;
        foreach (var g in Rules.Starters(ch)) Owned[g.Key] = Math.Max(Owned.GetValueOrDefault(g.Key), g.Count());
        _seeded = true;
    }

    public int Better(string id) => Math.Min(Ups.GetValueOrDefault(id), Owned.GetValueOrDefault(id));
    public int Plain(string id) => Owned.GetValueOrDefault(id) - Better(id);

    /// <summary>Aprimora uma copia ja existente (o total nao muda) e ajusta os decks que dependiam dela.</summary>
    public bool UpgradeCopy(string id)
    {
        if (Plain(id) < 1) return false;
        Ups[id] = Better(id) + 1;
        foreach (var deck in Decks)
            while (deck != null && deck.Cards.Count(c => c == id) > Plain(id)) deck.Cards[deck.Cards.IndexOf(id)] = id + "+";
        return true;
    }
    public Dictionary<string, int> Offers { get; set; }          // null = sortear de novo
    public DeckData[] Decks { get; set; } = new DeckData[Rules.DeckSlots];
    public Dictionary<string, int> Skills { get; set; } = new(); // ate a 0.7; hoje a arvore geral fica em SaveData
    public HashSet<string> SkillsOff { get; set; } = new();
    public int Xp { get; set; }
    public Dictionary<string, int> ClassSkills { get; set; } = new(); // arvore exclusiva
    public HashSet<string> ClassOff { get; set; } = new();
    public List<Mission> NextMissions { get; set; }              // sorteadas para a proxima partida
    public List<Mission> RunMissions { get; set; }               // da partida em andamento
    public int Selected { get; set; } = -1;                     // -1 = deck inicial
}

public sealed class SaveData
{
    public int Version { get; set; }
    public int Gold { get; set; }
    public int EnergyOwned { get; set; }
    public bool[] EnergyOn { get; set; } = new bool[2];
    public long LastRun { get; set; }
    public Dictionary<string, int> Skills { get; set; } = new(); // arvore geral, para todos os personagens
    public HashSet<string> SkillsOff { get; set; } = new();
    public DailyData Daily { get; set; }
    public CampData Camp { get; set; } = new();
    public FarmData Farm { get; set; } = new();
    public Dictionary<int, int> Levels { get; set; } = new();     // nivel de cada lugar
    public Dictionary<string, bool> Deco { get; set; } = new();   // enfeites comprados; verdadeiro = na vila
    public HashSet<string> Backs { get; set; } = new();
    public string Back { get; set; } = "";
    public bool Quiet { get; set; }                                // sons da vila desligados
    public PartyData Party { get; set; } = new();
    public Dictionary<string, Rival> Rivals { get; set; } = new(); // no maximo um por elite ou chefe do jogo
    public Dictionary<string, CharData> Chars { get; set; } = new();
    public Dictionary<string, OldCard> Cards { get; set; } // formato da versao 0.1
}

public static class Store
{
    public static SaveData Data = new() { Version = 7 };
    private static string Dir => Path.Combine(OS.GetUserDataDir(), "SpireLegacy");
    private static string FilePath => Path.Combine(Dir, "legacy.json");

    public static CharData Char(CharacterModel ch)
    {
        if (!Data.Chars.TryGetValue(ch.Id.Entry, out var d)) Data.Chars[ch.Id.Entry] = d = new CharData();
        d.Seed(ch);
        return d;
    }

    public static int EnergyBonus
    {
        get
        {
            var n = 0;
            for (var i = 0; i < Data.EnergyOwned && i < Data.EnergyOn.Length; i++) if (Data.EnergyOn[i]) n++;
            return n;
        }
    }

    public static bool Spend(int cost)
    {
        if (Data.Gold < cost) return false;
        Data.Gold -= cost;
        return true;
    }

    public static void Load()
    {
        var damaged = false;
        foreach (var p in new[] { FilePath, FilePath + ".bak" })
        {
            if (!File.Exists(p)) continue;
            try
            {
                var d = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(p));
                if (d == null) continue;
                Normalize(d);
                Data = d;
                return;
            }
            catch (Exception e) { damaged = true; ModEntry.Error("leitura de " + p, e); }
        }
        if (damaged) try { File.Copy(FilePath, FilePath + ".corrompido", true); } catch { }
    }

    public static void Normalize(SaveData d)
    {
        d.Chars ??= new();
        if (d.EnergyOn is not { Length: 2 }) d.EnergyOn = new bool[2];
        foreach (var k in d.Chars.Keys.ToList())
        {
            var c = d.Chars[k] ??= new CharData();
            c.Owned ??= new(); c.Ups ??= new(); c.Skills ??= new(); c.SkillsOff ??= new(); c.ClassSkills ??= new(); c.ClassOff ??= new();
            var decks = c.Decks ?? Array.Empty<DeckData>();
            c.Decks = Enumerable.Range(0, Rules.DeckSlots).Select(i => i < decks.Length ? decks[i] : null).ToArray();
            foreach (var deck in c.Decks) if (deck != null) { deck.Cards ??= new(); deck.Name ??= ""; }
            if (c.Selected < -1 || c.Selected >= Rules.DeckSlots || (c.Selected >= 0 && c.Decks[c.Selected] == null)) c.Selected = -1;
        }
        if (d.Cards != null)
        {
        if (!d.Chars.TryGetValue("IRONCLAD", out var iron)) d.Chars["IRONCLAD"] = iron = new CharData();
        foreach (var (id, old) in d.Cards) if (old is { Level: > 0 }) iron.Owned.TryAdd(id, Math.Min(2, old.Level));
        d.Cards = null;
        }
        // Ate a versao 0.2, o valor 2 em Owned significava "melhorada", e nao duas copias.
        if (d.Version < 3)
            foreach (var c in d.Chars.Values)
                foreach (var (id, level) in c.Owned.ToList())
                {
                    if (level > 1) (c.Upgraded ??= new()).Add(id);
                    c.Owned[id] = 1;
                }
        // Ate a 0.5 a melhoria valia para todas as copias da carta; agora cada copia tem a sua.
        foreach (var c in d.Chars.Values)
        {
            foreach (var id in c.Upgraded ?? new()) while (c.UpgradeCopy(id)) { }
            c.Upgraded = null;
        }
        // Ate a 0.7 a arvore geral pertencia ao Ironclad.
        d.Skills ??= new(); d.SkillsOff ??= new();
        foreach (var c in d.Chars.Values)
        {
            foreach (var (k, v) in c.Skills) d.Skills[k] = Math.Max(v, d.Skills.GetValueOrDefault(k));
            d.SkillsOff.UnionWith(c.SkillsOff);
            c.Skills.Clear(); c.SkillsOff.Clear();
        }
        // Ate a 0.8 um bloco podia ser desligado; hoje o ponto e devolvido, entao tudo que esta comprado vale.
        d.SkillsOff.Clear(); foreach (var c in d.Chars.Values) c.ClassOff.Clear();
        d.Rivals ??= new();
        d.Camp ??= new(); d.Camp.Trips ??= new(); Party.Migrate(d); Farm.Migrate(d);
        d.Levels ??= new(); d.Deco ??= new(); d.Backs ??= new(); d.Back ??= "";
        if (d.EnergyOwned > Rules.EnergyCosts.Length) { d.Gold += Rules.OldSecondEnergy; d.EnergyOwned = Rules.EnergyCosts.Length; }
        d.Version = 7;
    }

    public static bool Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Data));
            if (File.Exists(FilePath)) File.Copy(FilePath, FilePath + ".bak", true);
            File.Move(tmp, FilePath, true);
            return true;
        }
        catch (Exception e) { ModEntry.Error("gravacao", e); return false; }
    }
}
