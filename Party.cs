using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace SpireLegacy;

/// <summary>Resultado de uma excursao. E sorteado na partida do aventureiro, para que reabrir o jogo nao mude nada.</summary>
public sealed class Journey
{
    public int Quest { get; set; }
    public long Until { get; set; }   // hora da volta (milissegundos desde 1970); 0 = viagem anterior a 0.21, ja terminada
    public int Seconds { get; set; }
    public int Damage { get; set; }
    public int Gold { get; set; }
    public bool Loot { get; set; }
}

/// <summary>Treino em andamento. O fim e uma hora do relogio: continua com a janela fechada e termina mesmo com o jogo fechado.</summary>
public sealed class Drill
{
    public string What { get; set; } = "";    // 0 a 3: atributo; "xp"; "+chave": aprender; "-chave": remover
    public long Until { get; set; }           // milissegundos desde 1970
    public int Seconds { get; set; }
}

public sealed class Adventurer
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public int Face { get; set; }                       // aparencia: 0 a 2
    public int[] Gift { get; set; } = new int[4];       // variacao de nascenca: vida %, dano %, coleta, defesa
    public List<string> Traits { get; set; } = new();
    public Drill Drill { get; set; }
    public int Level { get; set; } = 1;
    public int Xp { get; set; }
    public int Hp { get; set; }
    public int[] Ranks { get; set; } = new int[4]; // vida, dano, coleta, defesa
    public long Rest { get; set; }                      // hora em que termina de descansar; 0 = nao esta descansando
    public Journey Trip { get; set; }
}

public sealed class PartyData
{
    public List<Adventurer> Members { get; set; } = new();
    public int Slots { get; set; } = 1;
    public int Cleared { get; set; }          // maior excursao vencida
    public List<Adventurer> Recruits { get; set; } = new(); // sempre tres candidatos
    public int RecruitsAt { get; set; } = -1; // partida em que foram sorteados
}

public sealed record Kind(string Key, string Name, string Text, int Hp, int HpUp, int Atk, int AtkUp, int Loot, int Def, int DefTen); // DefTen: defesa ganha a cada 10 niveis
/// <summary>Caracteristica. Value: peso no preco de contratacao. Cost: preco para aprender (boas).</summary>
public sealed record Trait(string Key, string Name, string Text, bool Good, int Value, int Cost, string Against = "",
    int Hp = 0, int Atk = 0, int Def = 0, int Gold = 0, int Risk = 0, int Item = 0, int Xp = 0, int Hurt = 0, int Fast = 0);
/// <summary>Rec: nivel indicado. Life e Atk: vida e dano dos inimigos.</summary>
public sealed record Quest(int Level, string Name, int Gold, int Rec, int Life, int Atk, int Seconds, int Xp, int Item, string Foe, string FoeName);
public sealed record Outcome(Quest Quest, bool Won, int Gold, int Damage, int Xp, int Levels, string Prize, CardModel Card, CharacterModel Hero);

/// <summary>
/// Aventureiros contratados: exploram por minutos de relogio, mesmo com o jogo fechado. Nunca morrem: quem cai fica em coma por alguns minutos ou ate o jogador pagar.
/// So os candidatos a contratacao mudam por partida.
/// </summary>
public static class Party
{
    public const int MaxMembers = 5, MaxSlots = 3, MaxLevel = 20, MaxRank = 10;
    public const int MaxTraits = 4, Candidates = 3, DropCost = 150;
    private static readonly int[] SlotCosts = { 400, 900 };
    private static readonly Random Rng = new();
    private static PartyData D => Store.Data.Party;
    private static int Now => Store.Data.Camp.Runs;

    public static readonly Kind[] Kinds =
    {
        new("guerreiro", "Guerreiro", "Aguenta muito dano", 40, 6, 8, 1, 0, 4, 8),
        new("assassino", "Assassino", "Muito dano, pouca vida", 26, 4, 12, 2, 10, 1, 5),
        new("arqueiro", "Arqueiro", "Equilibrado", 30, 5, 10, 2, 5, 2, 6),
        new("mago", "Mago", "O maior dano, frágil", 22, 3, 15, 3, 0, 0, 4),
        new("batedor", "Batedor", "Traz mais ouro e itens", 28, 4, 8, 1, 25, 2, 7),
    };
    public static readonly Quest[] Quests =
    {
        new(1, "Trilha do Vale", 10, 1, 20, 0, 1 * 60, 8, 2, "gosma", "Gosma"),
        new(2, "Bosque Sombrio", 18, 2, 45, 7, 2 * 60, 14, 3, "aranha", "Aranha"),
        new(3, "Mina Abandonada", 26, 4, 65, 9, 3 * 60, 20, 4, "golem", "Golem"),
        new(4, "Pântano Verde", 40, 6, 90, 11, 5 * 60, 30, 6, "sapo", "Sapo gigante"),
        new(5, "Ruínas Antigas", 54, 8, 115, 13, 7 * 60, 40, 8, "esqueleto", "Esqueleto"),
        new(6, "Cripta Assombrada", 75, 10, 145, 16, 10 * 60, 54, 10, "fantasma", "Fantasma"),
        new(7, "Deserto do Sol", 90, 12, 175, 18, 12 * 60, 64, 12, "escorpiao", "Escorpião"),
        new(8, "Pico de Gelo", 110, 14, 215, 21, 15 * 60, 78, 15, "yeti", "Yeti"),
        new(9, "Monte de Fogo", 145, 17, 260, 24, 20 * 60, 100, 18, "fogo", "Elemental de fogo"),
        new(10, "Covil do Dragão", 200, 20, 320, 28, 30 * 60, 140, 24, "dragao", "Dragão"),
    };

    public static readonly Trait[] Traits =
    {
        new("forte", "Forte", "+20% de dano", true, 20, 300, "fraco", Atk: 20),
        new("vigoroso", "Vigoroso", "+20% de vida", true, 15, 250, "fragil", Hp: 20),
        new("couracado", "Couraçado", "+2 de defesa", true, 18, 300, Def: 2),
        new("cascagrossa", "Casca-grossa", "Sofre 15% menos dano", true, 14, 250, "distraido", Hurt: -15),
        new("agil", "Ágil", "10% menos chance de ser ferido", true, 12, 250, "desastrado", Risk: -10),
        new("ganancioso", "Ganancioso", "+20% de ouro nas excursões", true, 15, 300, "esbanjador", Gold: 20),
        new("sortudo", "Sortudo", "+10% de chance de item", true, 10, 200, "azarado", Item: 10),
        new("estudioso", "Estudioso", "+25% de XP", true, 10, 200, "preguicoso", Xp: 25),
        new("andarilho", "Andarilho", "Excursões 25% mais rápidas", true, 15, 300, Fast: 25),
        new("fraco", "Fraco", "-15% de dano", false, -15, 0, "forte", Atk: -15),
        new("fragil", "Frágil", "-15% de vida", false, -12, 0, "vigoroso", Hp: -15),
        new("distraido", "Distraído", "Sofre 15% mais dano", false, -10, 0, "cascagrossa", Hurt: 15),
        new("desastrado", "Desastrado", "10% mais chance de ser ferido", false, -10, 0, "agil", Risk: 10),
        new("esbanjador", "Esbanjador", "-15% de ouro nas excursões", false, -10, 0, "ganancioso", Gold: -15),
        new("azarado", "Azarado", "-8% de chance de item", false, -6, 0, "sortudo", Item: -8),
        new("preguicoso", "Preguiçoso", "-20% de XP", false, -8, 0, "estudioso", Xp: -20),
    };
    private static readonly string[] Names =
    {
        "Aldo", "Bento", "Brás", "Caio", "Cosme", "Dário", "Davi", "Élio", "Fausto", "Gael", "Galeno", "Heitor", "Hugo", "Ícaro", "Ivo", "Jonas", "Lauro", "Leto",
        "Luca", "Magno", "Marcel", "Milo", "Nilo", "Noel", "Orfeu", "Osmar", "Otto", "Pascoal", "Raul", "Remo", "Romeu", "Rufo", "Silas", "Tadeu", "Teo", "Tito", "Ulisses", "Vasco", "Vito", "Zeno"
    };

    public static Trait TraitOf(string key) => Traits.FirstOrDefault(t => t.Key == key);
    public static IEnumerable<Trait> TraitsOf(Adventurer a) => a.Traits.Select(TraitOf).Where(t => t != null);
    private static int Sum(Adventurer a, Func<Trait, int> f) => TraitsOf(a).Sum(f);
    /// <summary>Aplica uma porcentagem positiva ou negativa, sempre arredondando para cima.</summary>
    private static int Scale(int value, int percent) => Math.Max(0, (int)Math.Ceiling(value * (100 + percent) / 100m));
    public static string Portrait(Adventurer a) => $"adv_{a.Kind}{a.Face}.png";

    public static Kind Of(Adventurer a) => Kinds.First(k => k.Key == a.Kind);
    public static int MaxHp(Adventurer a) => Math.Max(1, Scale(Of(a).Hp + Of(a).HpUp * (a.Level - 1), a.Gift[0] + Sum(a, t => t.Hp)) + 4 * a.Ranks[0]);
    public static int Attack(Adventurer a) => Math.Max(1, Scale(Of(a).Atk + Of(a).AtkUp * (a.Level - 1), a.Gift[1] + Sum(a, t => t.Atk)) + 2 * a.Ranks[1]);
    public static int Loot(Adventurer a) => Math.Max(0, Of(a).Loot + a.Gift[2] + 2 * (a.Level - 1) + 5 * a.Ranks[2]);
    public static int Defense(Adventurer a) => Math.Max(0, Of(a).Def + a.Gift[3] + Of(a).DefTen * (a.Level - 1) / 10 + a.Ranks[3] + Sum(a, t => t.Def));
    public static int XpNeed(int level) => 30 + 20 * (level - 1);
    public static int RankCost(Adventurer a, int stat) => 40 + 30 * a.Ranks[stat];

    public const int ReviveCost = 100, RestSeconds = 120, ComaSeconds = 300;
    public static bool Coma(Adventurer a) => a.Trip == null && a.Hp <= 0;
    public static bool Resting(Adventurer a) => a.Rest > 0;
    public static bool Free(Adventurer a) => a.Trip == null && a.Drill == null && !Resting(a) && a.Hp > 0;
    /// <summary>Segundos ate voltar.</summary>
    public static double Left(Adventurer a) => a.Trip == null ? 0 : Math.Clamp((a.Trip.Until - Clock) / 1000.0, 0, Math.Max(0, a.Trip.Seconds));
    public static double RestLeft(Adventurer a) => Math.Clamp((a.Rest - Clock) / 1000.0, 0, ComaSeconds);
    public static bool Returned(Adventurer a) => a.Trip != null && Left(a) <= 0;
    public static int Out => D.Members.Count(a => a.Trip != null);
    public static bool Open(Quest q) => q.Level <= D.Cleared + 1;

    // ---------- Contratar ----------
    public static int SlotCost => D.Slots < MaxSlots ? SlotCosts[D.Slots - 1] : 0;

    /// <summary>A cada partida chegam tres candidatos novos. Quem estava descansando se recupera e os treinos vencidos terminam.</summary>
    public static void Tick()
    {
        var save = Finish().Count > 0 | Recover();
        if (D.RecruitsAt != Now) { D.Recruits.Clear(); D.RecruitsAt = Now; }
        while (D.Recruits.Count < Candidates) { D.Recruits.Add(Roll()); save = true; }
        if (save) Store.Save();
    }

    /// <summary>Levanta quem terminou de descansar ou de se recuperar da coma.</summary>
    public static bool Recover()
    {
        var any = false;
        foreach (var a in D.Members.Where(a => Coma(a) && !Resting(a))) { a.Rest = Clock + ComaSeconds * 1000L; any = true; }
        foreach (var a in D.Members.Where(a => Resting(a) && Clock >= a.Rest)) { a.Hp = MaxHp(a); a.Rest = 0; any = true; }
        return any;
    }

    public static Adventurer Roll()
    {
        var kinds = Kinds.Where(k => D.Recruits.All(r => r.Kind != k.Key)).ToArray(); // tres classes diferentes por vez
        var luck = Rng.Next(100);
        var a = new Adventurer
        {
            Kind = kinds[Rng.Next(kinds.Length)].Key, Face = Rng.Next(3), Name = NewName(D),
            Level = luck < 45 ? Rng.Next(1, 3) : luck < 75 ? Rng.Next(3, 6) : luck < 92 ? Rng.Next(6, 10) : Rng.Next(10, 13),
            Gift = new[] { Rng.Next(-12, 16), Rng.Next(-12, 16), Rng.Next(-4, 7), Rng.Next(-1, 2) }
        };
        for (var n = Rng.Next(100) < 35 ? 2 : 1; n > 0; n--) Give(a, true);
        if (Rng.Next(100) < 70) Give(a, false);
        a.Hp = MaxHp(a); return a;
    }
    private static void Give(Adventurer a, bool good)
    {
        var pool = Traits.Where(t => t.Good == good && Fits(a, t)).ToList();
        if (pool.Count > 0) a.Traits.Add(pool[Rng.Next(pool.Count)].Key);
    }
    /// <summary>Nao repete e nao junta opostas (Forte e Fraco, por exemplo).</summary>
    public static bool Fits(Adventurer a, Trait t) => !a.Traits.Contains(t.Key) && (t.Against == "" || !a.Traits.Contains(t.Against));
    private static string NewName(PartyData d)
    {
        var free = Names.Where(n => d.Members.Concat(d.Recruits).All(a => a.Name != n)).ToList();
        return free[Rng.Next(free.Count)];
    }

    /// <summary>O preco acompanha o nivel, os atributos e as caracteristicas.</summary>
    public static int Price(Adventurer a)
    {
        var worth = 100 + a.Gift[0] * 0.6 + a.Gift[1] * 0.8 + a.Gift[2] * 1.2 + a.Gift[3] * 6 + Sum(a, t => t.Value);
        return Math.Max(40, (int)Math.Ceiling((80 + 45 * Math.Pow(a.Level - 1, 1.25)) * worth / 500) * 5);
    }

    public static bool Hire(Adventurer a)
    {
        if (!D.Recruits.Contains(a) || D.Members.Count >= MaxMembers || !Store.Spend(Price(a))) return false;
        D.Recruits.Remove(a); D.Members.Add(a); return true;
    }
    public static bool Dismiss(Adventurer a) => a.Trip == null && a.Drill == null && D.Members.Remove(a);
    public static bool BuySlot() { if (D.Slots >= MaxSlots || !Store.Spend(SlotCost)) return false; D.Slots++; return true; }

    // ---------- Treinar ----------
    private static long Clock => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    /// <summary>10 a 20 segundos, conforme o nivel. Caracteristicas levam o dobro.</summary>
    public static int Seconds(Adventurer a, string what) => (10 + a.Level / 2) * (what[0] is '+' or '-' ? 2 : 1);
    public static double SecondsLeft(Adventurer a) => a.Drill == null ? 0 : Math.Clamp((a.Drill.Until - Clock) / 1000.0, 0, a.Drill.Seconds);
    public static int LessonXp(Adventurer a) => Learned(a, Percent.Up(XpNeed(a.Level), 40));
    private static int Learned(Adventurer a, int xp) => Scale(xp, Sum(a, t => t.Xp));
    public static int DrillCost(Adventurer a, string what) => what == "xp" ? 30 + 15 * a.Level : what[0] == '+' ? TraitOf(what[1..]).Cost : what[0] == '-' ? DropCost : RankCost(a, what[0] - '0');
    public static bool Idle(Adventurer a) => a.Drill == null && Free(a);
    public static bool CanDrill(Adventurer a, string what) => Idle(a) && (what == "xp" ? a.Level < MaxLevel
        : what[0] == '+' ? a.Traits.Count < MaxTraits && Fits(a, TraitOf(what[1..])) : what[0] == '-' ? a.Traits.Contains(what[1..]) : a.Ranks[what[0] - '0'] < MaxRank);

    public static bool Start(Adventurer a, string what)
    {
        if (!CanDrill(a, what) || !Store.Spend(DrillCost(a, what))) return false;
        var s = Seconds(a, what); a.Drill = new Drill { What = what, Seconds = s, Until = Clock + s * 1000L };
        return true;
    }

    /// <summary>Entrega os treinos que terminaram. Quem chama salva se a lista nao vier vazia.</summary>
    public static List<(Adventurer who, string text)> Finish()
    {
        var done = new List<(Adventurer, string)>();
        foreach (var a in D.Members.Where(a => a.Drill != null && Clock >= a.Drill.Until))
        {
            var what = a.Drill.What; a.Drill = null; var full = MaxHp(a); string text;
            if (what == "xp") { var xp = LessonXp(a); var up = Gain(a, xp); text = up > 0 ? $"Nível {a.Level}!" : $"+{xp} XP"; }
            else if (what[0] == '+') { a.Traits.Add(what[1..]); text = $"Aprendeu: {TraitOf(what[1..])?.Name}"; }
            else if (what[0] == '-') { a.Traits.Remove(what[1..]); text = $"Perdeu: {TraitOf(what[1..])?.Name}"; }
            else { var i = what[0] - '0'; a.Ranks[i]++; text = new[] { "+4 de vida", "+2 de dano", "+5% de coleta", "+1 de defesa" }[i]; }
            a.Hp = Math.Clamp(a.Hp + MaxHp(a) - full, 1, MaxHp(a));
            done.Add((a, text));
        }
        return done;
    }
    private static int Gain(Adventurer a, int xp)
    {
        var before = a.Level;
        if (a.Level < MaxLevel) a.Xp += xp;
        while (a.Level < MaxLevel && a.Xp >= XpNeed(a.Level)) { a.Xp -= XpNeed(a.Level); a.Level++; }
        if (a.Level == MaxLevel) a.Xp = 0;
        return a.Level - before;
    }

    // ---------- Descansar ----------
    public static bool Rest(Adventurer a)
    {
        if (a.Trip != null || a.Drill != null || Resting(a) || a.Hp >= MaxHp(a)) return false;
        a.Rest = Clock + RestSeconds * 1000L; return true;
    }

    public static bool Revive(Adventurer a)
    {
        if (!Coma(a) || !Store.Spend(ReviveCost)) return false;
        a.Hp = MaxHp(a); a.Rest = 0; return true;
    }

    // ---------- Excursoes ----------
    /// <summary>
    /// Combate da excursao. Turnos = vida dos inimigos / dano do aventureiro; cada turno tira (dano dos inimigos - defesa).
    /// O total varia 30% para mais ou para menos. Com defesa suficiente, o dano e zero.
    /// </summary>
    public static (int min, int max) Harm(Adventurer a, Quest q)
    {
        var turns = (q.Life + Attack(a) - 1) / Attack(a); var total = Math.Max(0, q.Atk - Defense(a)) * turns;
        var hurt = Sum(a, t => t.Hurt);
        return ((int)Math.Ceiling(total * (100 + hurt) * 0.7m / 100), (int)Math.Ceiling(total * (100 + hurt) * 1.3m / 100));
    }
    /// <summary>Chance de ser ferido: 50% no nivel indicado, 9 pontos a menos (ou a mais) por nivel de diferenca.</summary>
    public static int Risk(Adventurer a, Quest q) => Harm(a, q).max == 0 ? 0 : Math.Clamp(50 + 9 * (q.Rec - a.Level) + Sum(a, t => t.Risk), 1, 100);
    /// <summary>Chance de voltar de pe: so cai quem e ferido e sofre dano maior ou igual a vida atual.</summary>
    public static int Success(Adventurer a, Quest q)
    {
        var (min, max) = Harm(a, q); if (max < a.Hp) return 100;
        var fatal = (max - Math.Max(min, a.Hp) + 1) / (double)(max - min + 1);
        return Math.Clamp((int)Math.Floor(100 - Risk(a, q) * fatal), 0, 99);
    }
    public static int GoldFor(Adventurer a, Quest q) => Scale(q.Gold, Loot(a) + Works.Bonus(8, 10, 20) + Sum(a, t => t.Gold));
    public static int XpFor(Adventurer a, Quest q) => Learned(a, q.Xp);
    public static int Duration(Adventurer a, Quest q) => Scale(q.Seconds, -Sum(a, t => t.Fast));
    public static int LootChance(Adventurer a, Quest q) => Math.Clamp(q.Item + Percent.Up(Loot(a), 20) + Sum(a, t => t.Item), 1, 50);

    // ---------- Viagem em andamento ----------
    public static Quest QuestOf(Adventurer a) => Quests[Math.Clamp(a.Trip.Quest, 1, Quests.Length) - 1];
    public static int Wound(Adventurer a) => a.Trip == null ? 0 : Math.Min(a.Hp, a.Trip.Damage);
    public static int Purse(Adventurer a) => a.Trip == null ? 0 : a.Trip.Gold;
    /// <summary>Quanto da viagem ja passou, de 0 a 1.</summary>
    public static double Progress(Adventurer a) => a.Trip == null || a.Trip.Seconds <= 0 ? 1 : 1 - Left(a) / a.Trip.Seconds;

    public static bool Send(Adventurer a, Quest q)
    {
        if (!Free(a) || !Open(q) || Out >= D.Slots) return false;
        var (min, max) = Harm(a, q); var time = Duration(a, q);
        a.Trip = new Journey
        {
            Quest = q.Level, Seconds = time, Until = Clock + time * 1000L, Damage = Rng.Next(100) < Risk(a, q) ? Rng.Next(min, max + 1) : 0,
            Gold = GoldFor(a, q), Loot = Rng.Next(100) < LootChance(a, q)
        };
        return true;
    }

    public static Outcome Collect(Adventurer a)
    {
        if (!Returned(a)) return null;
        var t = a.Trip; var q = QuestOf(a); var harm = Wound(a); var gold = Purse(a); a.Trip = null;
        a.Hp -= harm; var won = a.Hp > 0;
        var xp = won ? XpFor(a, q) : Percent.Up(XpFor(a, q), 50); var before = a.Level;
        var full = MaxHp(a); Gain(a, xp);
        if (won) { a.Hp += MaxHp(a) - full; Store.Data.Gold += gold; D.Cleared = Math.Max(D.Cleared, q.Level); }
        string prize = null; CardModel card = null; CharacterModel hero = null;
        if (won && t.Loot)
        {
            if (q.Level >= 5) (card, hero) = Card(q.Level >= 8 ? CardRarity.Rare : CardRarity.Uncommon);
            if (card != null) prize = $"carta {card.Title}"; else { Store.Data.Camp.Potions++; prize = "1 poção"; }
        }
        if (!won) a.Rest = Clock + ComaSeconds * 1000L; // coma
        return new Outcome(q, won, won ? gold : 0, harm, a.Level == MaxLevel && before == MaxLevel ? 0 : xp, a.Level - before, prize, card, hero);
    }

    private static (CardModel, CharacterModel) Card(CardRarity rarity)
    {
        try
        {
            var heroes = Rules.Heroes(); var hero = heroes[Rng.Next(heroes.Count)];
            var pool = Rules.ShopCards(hero).Where(c => c.Rarity == rarity).ToList();
            var card = pool[Rng.Next(pool.Count)]; var data = Store.Char(hero);
            data.Owned[card.Id.Entry] = data.Owned.GetValueOrDefault(card.Id.Entry) + 1;
            return (card, hero);
        }
        catch (Exception e) { ModEntry.Error("carta da excursao", e); return (null, null); }
    }

    /// <summary>Ate a 0.15 quem viajava eram os personagens jogaveis: paga o que estava em andamento.</summary>
    public static void Migrate(SaveData d)
    {
        d.Party ??= new(); d.Party.Members ??= new();
        d.Party.Members.RemoveAll(a => a == null || Kinds.All(k => k.Key != a.Kind));
        foreach (var a in d.Party.Members) if (a.Ranks is not { Length: 4 }) a.Ranks = (a.Ranks ?? new int[0]).Concat(new int[4]).Take(4).ToArray(); // a defesa entrou na 0.19
        d.Party.Recruits ??= new(); d.Party.Recruits.RemoveAll(a => a == null || Kinds.All(k => k.Key != a.Kind));
        foreach (var a in d.Party.Members.Concat(d.Party.Recruits))
        {
            a.Traits ??= new(); a.Traits.RemoveAll(t => TraitOf(t) == null); if (a.Gift is not { Length: 4 }) a.Gift = new int[4];
            if (a.Ranks is not { Length: 4 }) a.Ranks = new int[4];
            a.Face = Math.Clamp(a.Face, 0, 2); if (a.Drill?.What is null or "") a.Drill = null;
            if (string.IsNullOrEmpty(a.Name)) { a.Name = NewName(d.Party); Give(a, true); a.Hp = Math.Min(a.Hp, MaxHp(a)); } // contratado antes da 0.20: ganha nome e uma caracteristica boa
        }
        d.Party.Slots = Math.Clamp(d.Party.Slots, 1, MaxSlots);
        foreach (var (hero, t) in d.Camp.Trips)
            if (t.Gold) d.Gold += t.Reward;
            else { if (!d.Chars.TryGetValue(hero, out var c)) d.Chars[hero] = c = new CharData(); c.Xp += t.Reward; }
        d.Camp.Trips.Clear();
    }
}

internal sealed partial class LegacyScreen
{
    private static readonly Color Red = new(0.8f, 0.27f, 0.22f), Sky = new(0.35f, 0.62f, 0.9f);
    private static string RunsText(int n) => n == 1 ? "1 partida" : $"{n} partidas"; // Horta
    /// <summary>Contagem regressiva: 4:07.</summary>
    private static string Countdown(double seconds) { var s = (int)Math.Ceiling(seconds); return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}"; }
    private static string Span(int seconds) => seconds < 60 ? $"{seconds} s" : seconds % 60 == 0 ? $"{seconds / 60} min" : $"{seconds / 60} min {seconds % 60} s";
    private readonly List<Action> _clocks = new(); // textos e barras que andam com o relogio
    private Adventurer _sending;

    private void BuildTrips()
    {
        Party.Tick();
        if (_sending != null && (!Party.Free(_sending) || !Store.Data.Party.Members.Contains(_sending))) _sending = null;
        _clocks.Clear();
        if (_watching != null && (_watching.Trip == null || !Store.Data.Party.Members.Contains(_watching))) _watching = null;
        if (_watching != null) { BuildVoyage(_watching); return; }
        if (_sending != null) { BuildQuests(_sending); return; }
        var d = Store.Data.Party; var gold = Store.Data.Gold;
        var host = _pages[8]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer(), 18); center.AddChild(col);

        // Viagens e quem procura trabalho
        var top = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 14); col.AddChild(top);
        var away = d.Members.Where(a => a.Trip != null).ToList();
        for (var i = 0; i < Party.MaxSlots; i++)
        {
            var a = i < away.Count ? away[i] : null; var back = a != null && Party.Returned(a);
            var p = Ui.Panel(14, 0.65f, back ? new Color(Ui.Gold, 0.9f) : null); top.AddChild(p);
            var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(252, 150), Alignment = BoxContainer.AlignmentMode.Center }, 8); p.AddChild(c);
            if (a != null)
            {
                var q = Party.QuestOf(a);
                if (back)
                {
                    var line = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 12); c.AddChild(line);
                    line.AddChild(Ui.Image(Ui.Art(Party.Portrait(a)), new Vector2(62, 62)));
                    var text = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 2); line.AddChild(text);
                    text.AddChild(Ui.Text(a.Name, 20, Ui.Gold)); text.AddChild(Ui.Text(q.Name, 15, Ui.Cream)); text.AddChild(Ui.Text("Voltou!", 16, Ui.Gold));
                    Act(c, "Ver resultado", true, () => Collected(a), 220); continue;
                }
                // Miniatura ao vivo: clicar abre a cena grande
                Ui.Sep(c, 5);
                var info = Ui.Sep(new HBoxContainer(), 8); c.AddChild(info);
                var name = Ui.Text(a.Name, 18, Ui.Gold); name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; info.AddChild(name);
                var when = Ui.Text("", 16, Ui.Cream); info.AddChild(when);
                var stage = new VoyageStage(a, q, true); c.AddChild(stage.Frame);
                var tag = Ui.Text("Ver de perto", 14, Ui.Cream); tag.Position = new Vector2(8, 4); stage.Frame.AddChild(tag);
                Ui.Hit(stage.Frame, () => { _watching = a; Go(8); });
                var life = Ui.Progress(a.Hp, Party.MaxHp(a), Red, 252, 7); c.AddChild(life);
                var bar = Ui.Progress(0, Math.Max(1, a.Trip.Seconds), Ui.Gold, 252, 7); c.AddChild(bar);
                Drive(stage, a, () => life.Value = stage.Hp);
                _clocks.Add(() => { when.Text = Countdown(Party.Left(a)); bar.Value = a.Trip == null ? 0 : a.Trip.Seconds - Party.Left(a); });
            }
            else if (i < d.Slots) { c.AddChild(Ui.Text($"Viagem {i + 1}", 20, Ui.Gold, true)); c.AddChild(Ui.Text("Livre", 17, Ui.Cream, true)); }
            else
            {
                p.Modulate = new Color(1, 1, 1, i == d.Slots ? 1f : 0.45f);
                c.AddChild(Ui.Text($"Viagem {i + 1}", 20, Ui.Muted, true));
                if (i == d.Slots) Pay(c, $"Liberar: {Party.SlotCost}", Party.SlotCost, true, () => { if (Party.BuySlot()) Done(8); });
                else c.AddChild(Ui.Text("Bloqueada", 17, Ui.Muted, true));
            }
        }
        var hire = Ui.Panel(14, 0.65f, new Color(Ui.Gold, 0.6f)); top.AddChild(hire);
        var h = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(500, 150), Alignment = BoxContainer.AlignmentMode.Center }, 8); hire.AddChild(h);
        h.AddChild(Ui.Text(d.Members.Count >= Party.MaxMembers ? "Procurando trabalho (grupo completo)" : "Procurando trabalho", 18, Ui.Gold, true));
        var faces = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 34); h.AddChild(faces);
        foreach (var r in d.Recruits)
        {
            var who = r; var cell = new Control { CustomMinimumSize = new Vector2(130, 120) }; faces.AddChild(cell);
            var img = Ui.Image(Ui.Art(Party.Portrait(r)), new Vector2(90, 90)); img.Position = new Vector2(20, 0); img.PivotOffset = new Vector2(45, 45); cell.AddChild(img);
            var name = Ui.Text(r.Name, 19, Ui.Cream, true); name.Position = new Vector2(0, 92); name.Size = new Vector2(130, 28); cell.AddChild(name);
            var hit = Ui.Hit(cell, () => Profile(who, true));
            void Grow(bool on) { img.CreateTween().TweenProperty(img, "scale", Vector2.One * (on ? 1.1f : 1f), 0.1); name.AddThemeColorOverride("font_color", on ? Ui.Gold : Ui.Cream); }
            hit.MouseEntered += () => { Grow(true); CampScreen.Sfx("map_hover.mp3", 0.5f); }; hit.MouseExited += () => Grow(false);
        }

        // Grupo
        var row = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 14); col.AddChild(row);
        for (var i = 0; i < Party.MaxMembers; i++)
        {
            if (i < d.Members.Count) { Member(row, d.Members[i]); continue; }
            var p = Ui.Panel(16, 0.35f); p.Modulate = new Color(1, 1, 1, 0.55f); row.AddChild(p);
            var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(248, 420), Alignment = BoxContainer.AlignmentMode.Center }, 6); p.AddChild(c);
            c.AddChild(Ui.Text("Vaga", 22, Ui.Muted, true, Ui.TitleFont)); c.AddChild(Ui.Text("Contrate um aventureiro", 16, Ui.Muted, true));
        }

        // Relogio da pagina: atualiza as contagens e redesenha quando alguem volta ou se recupera
        var home = d.Members.Count(Party.Returned);
        void Beat()
        {
            foreach (var step in _clocks) step();
            var up = Party.Recover(); if (up) Store.Save();
            if (up || d.Members.Count(Party.Returned) != home) Show(8);
        }
        foreach (var step in _clocks) step();
        var timer = center.CreateTween().SetLoops(); timer.TweenInterval(0.25);
        timer.TweenCallback(Callable.From(() => { try { if (_page == 8) Beat(); } catch (Exception e) { timer.Kill(); ModEntry.Error("relogio das excursoes", e); } }));
    }

    private static readonly Color Bad = new(1f, 0.5f, 0.42f);

    private void Member(Container row, Adventurer a)
    {
        var away = a.Trip != null; var rest = Party.Resting(a); var max = Party.MaxHp(a);
        var p = Ui.Panel(16, 0.65f); row.AddChild(p);
        var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(248, 420) }, 7); p.AddChild(c);
        var face = Ui.Image(Ui.Art(Party.Portrait(a)), new Vector2(100, 100)); c.AddChild(face); face.MouseFilter = Control.MouseFilterEnum.Pass; Ui.Hit(face, () => Profile(a, false));
        if (away || rest) face.Modulate = new Color(0.5f, 0.5f, 0.55f);
        c.AddChild(Ui.Text(a.Name, 24, Ui.Gold, true, Ui.TitleFont));
        c.AddChild(Ui.Text($"{Party.Of(a).Name}, nível {a.Level}", 16, Ui.Cream, true));
        Center(c, Ui.Progress(a.Level >= Party.MaxLevel ? 1 : a.Xp, a.Level >= Party.MaxLevel ? 1 : Party.XpNeed(a.Level), Sky, 236, 7));
        c.AddChild(Ui.Text($"Vida {a.Hp}/{max}", 16, a.Hp * 3 <= max ? Bad : Ui.Cream, true));
        Center(c, Ui.Progress(a.Hp, max, Red, 236, 11));
        c.AddChild(Ui.Text($"Dano {Party.Attack(a)}   Defesa {Party.Defense(a)}   Coleta +{Party.Loot(a)}%", 15, Ui.Cream, true));
        var marks = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; marks.AddThemeConstantOverride("h_separation", 14); marks.AddThemeConstantOverride("v_separation", 0); c.AddChild(marks);
        foreach (var t in Party.TraitsOf(a)) marks.AddChild(Ui.Text(t.Name, 16, t.Good ? Ui.Level1 : Bad, true));
        c.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        if (away) c.AddChild(Ui.Text(Party.Returned(a) ? "Voltou da excursão" : "Em excursão", 18, Ui.Gold, true));
        else if (Party.Coma(a))
        {
            c.AddChild(Ui.Text("Em coma", 20, Bad, true)); var wake = Ui.Text("", 16, Ui.Cream, true); c.AddChild(wake); _clocks.Add(() => wake.Text = $"Acorda em {Countdown(Party.RestLeft(a))}");
            Pay(c, $"Reanimar agora: {Party.ReviveCost}", Party.ReviveCost, true, () => { if (Party.Revive(a)) Done(8); }, 236);
        }
        else if (rest) { c.AddChild(Ui.Text("Descansando", 18, Ui.Gold, true)); var ready = Ui.Text("", 16, Ui.Cream, true); c.AddChild(ready); _clocks.Add(() => ready.Text = $"Pronto em {Countdown(Party.RestLeft(a))}"); }
        else if (a.Drill != null) { c.AddChild(Ui.Text("Treinando", 18, Ui.Gold, true)); Act(c, "Ver treino", true, () => { _pupil = a; _crew = true; Go(1); }, 236); }
        else
        {
            var full = Party.Out >= Store.Data.Party.Slots;
            Act(c, full ? "Sem viagem livre" : "Enviar", !full, () => { _sending = a; Show(8); }, 236);
            var pair = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 8); c.AddChild(pair);
            Act(pair, a.Hp >= max ? "Vida cheia" : "Descansar", a.Hp < max, () => { if (Party.Rest(a)) Done(8); }, 114);
            Act(pair, "Treinar", true, () => { _pupil = a; _crew = true; Go(1); }, 114);
        }
        Act(c, "Ver detalhes", true, () => Profile(a, false), 236);
    }

    /// <summary>Janela pequena por cima da pagina.</summary>
    private VBoxContainer Popup(float width, out Action close)
    {
        Ui.CloseAsk();
        var layer = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 20 }; _root.AddChild(layer); Ui.Full(layer);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.7f), MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(dim); Ui.Full(dim);
        void Close() { Ui.CloseAsk(); if (GodotObject.IsInstanceValid(layer)) layer.QueueFree(); }
        Ui.Hit(layer, Close); // clicar fora fecha
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(center); Ui.Full(center);
        var p = Ui.Panel(26, 0.98f, new Color(Ui.Gold, 0.8f)); p.MouseFilter = Control.MouseFilterEnum.Stop; center.AddChild(p);
        var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) }, 12); p.AddChild(c);
        layer.Modulate = new Color(1, 1, 1, 0); layer.CreateTween().TweenProperty(layer, "modulate:a", 1f, 0.12f);
        Ui.OnEscape(layer, Close); close = Close; return c;
    }

    private void Profile(Adventurer a, bool recruit)
    {
        CampScreen.Sfx("card_select.mp3", 0.6f);
        var c = Popup(560, out var close); var d = Store.Data.Party;
        var head = Ui.Sep(new HBoxContainer(), 20); c.AddChild(head);
        head.AddChild(Ui.Image(Ui.Art(Party.Portrait(a)), new Vector2(136, 136)));
        var side = Ui.Sep(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 2); head.AddChild(side);
        side.AddChild(Ui.Text(a.Name, 34, Ui.Gold, false, Ui.TitleFont)); side.AddChild(Ui.Text($"{Party.Of(a).Name}, nível {a.Level}", 21, Ui.Cream)); side.AddChild(Ui.Text(Party.Of(a).Text, 17, Ui.Muted));
        if (!recruit && a.Level < Party.MaxLevel) side.AddChild(Ui.Text($"{a.Xp}/{Party.XpNeed(a.Level)} XP", 17, Ui.Muted));
        var stats = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 12); c.AddChild(stats);
        foreach (var (name, value) in new[] { ("Vida", $"{Party.MaxHp(a)}"), ("Dano", $"{Party.Attack(a)}"), ("Defesa", $"{Party.Defense(a)}"), ("Coleta", $"+{Party.Loot(a)}%") })
        {
            var box = Ui.Panel(8, 0.6f); stats.AddChild(box); var cell = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(112, 0) }, 0); box.AddChild(cell);
            cell.AddChild(Ui.Text(value, 26, Ui.Cream, true, Ui.TitleFont)); cell.AddChild(Ui.Text(name, 16, Ui.Muted, true));
        }
        foreach (var t in Party.TraitsOf(a).OrderByDescending(t => t.Good))
        {
            var line = Ui.Sep(new HBoxContainer(), 14); c.AddChild(line);
            var name = Ui.Text(t.Name, 20, t.Good ? Ui.Level1 : Bad); name.CustomMinimumSize = new Vector2(150, 0); line.AddChild(name); line.AddChild(Ui.Text(t.Text, 18, Ui.Cream));
        }
        c.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        var foot = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 16); c.AddChild(foot);
        if (recruit)
        {
            var full = d.Members.Count >= Party.MaxMembers; var price = Party.Price(a);
            if (full) { var note = Ui.Text("Grupo completo: dispense alguém antes de contratar.", 17, Bad, true); c.AddChild(note); c.MoveChild(note, foot.GetIndex()); }
            Pay(foot, $"Contratar: {price}", price, !full, () => { if (Party.Hire(a)) { close(); ModEntry.Log($"contratou {a.Name} ({a.Kind}, nivel {a.Level}) por {price}"); Done(8); } }, 240);
        }
        else
        {
            Button b = null; b = Act(foot, "Dispensar", a.Trip == null && a.Drill == null, () => Ui.Ask(b, true, () => { if (Party.Dismiss(a)) { close(); Done(8); } }), 200);
        }
        Act(foot, "Fechar", true, close, 200);
    }
    private static void Center(Container c, Control x) { x.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.AddChild(x); }

    private void BuildQuests(Adventurer a)
    {
        var host = _pages[8]; Ui.Clear(host);
        var center = new CenterContainer(); host.AddChild(center); Ui.Full(center);
        var col = Ui.Sep(new VBoxContainer(), 16); center.AddChild(col);
        var head = Ui.Sep(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }, 16); col.AddChild(head);
        head.AddChild(Ui.Image(Ui.Art(Party.Portrait(a)), new Vector2(64, 64)));
        head.AddChild(Ui.Text($"{a.Name}, {Party.Of(a).Name.ToLower()} nível {a.Level}", 25, Ui.Gold, false, Ui.TitleFont));
        head.AddChild(Ui.Text($"Vida {a.Hp}/{Party.MaxHp(a)}   Dano {Party.Attack(a)}   Defesa {Party.Defense(a)}   Coleta +{Party.Loot(a)}%", 19, Ui.Cream));
        head.AddChild(Ui.Btn("Outro aventureiro", () => { _sending = null; Show(8); }, 220, 40, 17));
        var grid = new GridContainer { Columns = 5, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter }; col.AddChild(grid);
        grid.AddThemeConstantOverride("h_separation", 14); grid.AddThemeConstantOverride("v_separation", 14);
        foreach (var item in Party.Quests)
        {
            var q = item; var open = Party.Open(q);
            var p = Ui.Panel(12, 0.65f, open && q.Level == Store.Data.Party.Cleared + 1 ? new Color(Ui.Gold, 0.7f) : null); grid.AddChild(p);
            var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(262, 0) }, 5); p.AddChild(c);
            var art = Ui.Image(Ui.Art($"quest{q.Level}.png"), new Vector2(262, 90)); c.AddChild(art);
            c.AddChild(Ui.Text($"{q.Level}. {q.Name}", 19, open ? Ui.Gold : Ui.Muted, true, Ui.TitleFont));
            if (!open)
            {
                art.Modulate = new Color(0.2f, 0.2f, 0.25f);
                c.AddChild(Ui.Wrap(Ui.Text($"Vença a excursão {q.Level - 1} para liberar.", 16, Ui.Muted, true), 250));
                continue;
            }
            var (min, max) = Party.Harm(a, q); var risk = Party.Risk(a, q); var success = Party.Success(a, q);
            var bad = new Color(1f, 0.5f, 0.42f);
            c.AddChild(Ui.Text($"{Party.GoldFor(a, q)} de ouro, {Party.XpFor(a, q)} XP", 17, Ui.Cream, true));
            c.AddChild(Ui.Text($"Item: {Party.LootChance(a, q)}%   Duração: {Span(Party.Duration(a, q))}", 15, Ui.Cream, true));
            c.AddChild(Ui.Text($"{q.FoeName} nível {q.Rec}: vida {q.Life}, dano {q.Atk}", 15, a.Level >= q.Rec ? Ui.Muted : Ui.Gold, true));
            c.AddChild(Ui.Text(risk == 0 ? "Não sofre dano" : $"{risk}% de sofrer {min} a {max} de dano", 15, risk == 0 ? Ui.Level1 : max >= a.Hp ? bad : Ui.Cream, true));
            c.AddChild(Ui.Text($"Sucesso: {success}%", 17, success >= 90 ? Ui.Level1 : success >= 60 ? Ui.Gold : bad, true));
            Act(c, "Enviar", true, () => { if (Party.Send(a, q)) { _sending = null; Done(8); } }, 200);
        }
    }

    private void Collected(Adventurer a)
    {
        if (Party.Collect(a) is not { } r) return;
        Store.Save(); if (r.Card != null) { _shopFor = null; Seen(r.Card); }
        ModEntry.Log($"excursao {r.Quest.Level} ({a.Kind}): {(r.Won ? "venceu" : "caiu")}, +{r.Gold} ouro, -{r.Damage} PV, {r.Prize ?? "sem item"}");
        var layer = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ZIndex = 20 }; _root.AddChild(layer); Ui.Full(layer);
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.8f), MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(dim); Ui.Full(dim);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; layer.AddChild(center); Ui.Full(center);
        var p = Ui.Panel(30, 0.97f, new Color(r.Won ? Ui.Gold : Red, 0.9f)); center.AddChild(p);
        var c = Ui.Sep(new VBoxContainer { CustomMinimumSize = new Vector2(520, 0) }, 12); p.AddChild(c);
        c.AddChild(Ui.Image(Ui.Art($"quest{r.Quest.Level}.png"), new Vector2(520, 208)));
        c.AddChild(Ui.Text(r.Won ? $"{a.Name} venceu: {r.Quest.Name}" : $"{a.Name} caiu: {r.Quest.Name}", 28, r.Won ? Ui.Gold : new Color(1f, 0.5f, 0.42f), true, Ui.TitleFont));
        c.AddChild(Ui.Text(r.Won ? $"+{r.Gold} de ouro" : $"Voltou sem nada e está em coma por {Span(Party.ComaSeconds)}", 22, Ui.Cream, true));
        if (r.Xp > 0) c.AddChild(Ui.Text($"+{r.Xp} XP", 20, Ui.Cream, true));
        c.AddChild(Ui.Text(r.Damage == 0 ? "Não sofreu dano" : $"Sofreu {r.Damage} de dano", 20, Ui.Cream, true));
        if (r.Levels > 0) c.AddChild(Ui.Text($"Subiu para o nível {a.Level}!", 22, Ui.Level1, true));
        if (r.Prize != null) c.AddChild(Ui.Text($"Encontrou: {r.Prize}", 22, Ui.Level2, true));
        void Close()
        {
            layer.QueueFree();
            if (r.Card == null) { Show(8); return; }
            CardReveal.Show(_root, r.Card, "Encontrada na excursão", $"{r.Card.Title} entrou na coleção de {r.Hero.Title.GetFormattedText()}.", () => Show(8));
        }
        var ok = Ui.Btn("Continuar", Close); ok.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; c.AddChild(ok);
        Ui.OnEscape(layer, Close); ok.GrabFocus();
        try { if (r.Won) MegaCrit.Sts2.Core.Commands.SfxCmd.Play("event:/sfx/ui/gold/gold_2", 1f); } catch { }
    }
}
