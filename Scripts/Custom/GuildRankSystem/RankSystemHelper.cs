using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Server;
using Server.Commands;
using Server.Mobiles;

namespace Server.Engines.Quests
{
    public class MonsterRankEntry
    {
        public int Level { get; set; }
        public int MinThreat { get; set; }
        public int Points { get; set; }
    }

    public static class RankSystemHelper
    {
        private static readonly string ConfigPath = Path.Combine(Core.BaseDirectory, "Config", "Rank.cfg");

        public static int MaxWeakRankDiff { get; private set; } = 5;
        public static double FeluccaPointsMultiplier { get; private set; } = 1.5;

        public static List<MonsterRankEntry> MonsterRanks { get; private set; } = new List<MonsterRankEntry>();
        public static Dictionary<int, int> PlayerRankRequirements { get; private set; } = new Dictionary<int, int>();

        public static void Configure()
        {
            CommandSystem.Register("ReloadRankConfig", AccessLevel.Administrator, e =>
            {
                LoadConfig();
                e.Mobile.SendMessage(0x35, "Конфигурация Config/Rank.cfg успешно перезагружена.");
            });

            CommandSystem.Register("TestMonsterRanks", AccessLevel.Administrator, e =>
            {
                RunBalanceDiagnostics();
                e.Mobile.SendMessage(0x59, "Диагностика рангов монстров выведена в консоль сервера.");
            });

            LoadConfig();
        }

        public static void LoadConfig()
        {
            LoadDefaults();

            if (!File.Exists(ConfigPath))
            {
                Console.WriteLine($"[GuildRankSystem] Файл {ConfigPath} не найден! Используются значения по умолчанию.");
                return;
            }

            try
            {
                Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (string rawLine in File.ReadAllLines(ConfigPath))
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith("//"))
                        continue;

                    int eqIndex = line.IndexOf('=');
                    if (eqIndex <= 0)
                        continue;

                    string key = line.Substring(0, eqIndex).Trim();
                    string val = line.Substring(eqIndex + 1).Trim();
                    values[key] = val;
                }

                if (values.TryGetValue("MaxWeakRankDiff", out string weakDiffStr) && int.TryParse(weakDiffStr, out int weakDiff))
                    MaxWeakRankDiff = weakDiff;

                if (values.TryGetValue("FeluccaPointsMultiplier", out string felMultStr) &&
                    double.TryParse(felMultStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double felMult))
                {
                    FeluccaPointsMultiplier = felMult;
                }

                for (int level = 1; level <= 10; level++)
                {
                    var entry = MonsterRanks.FirstOrDefault(r => r.Level == level);
                    if (entry == null)
                    {
                        entry = new MonsterRankEntry { Level = level };
                        MonsterRanks.Add(entry);
                    }

                    if (values.TryGetValue($"MonsterRank.{level}.MinThreat", out string threatStr) && int.TryParse(threatStr, out int threat))
                        entry.MinThreat = threat;

                    if (values.TryGetValue($"MonsterRank.{level}.Points", out string ptsStr) && int.TryParse(ptsStr, out int pts))
                        entry.Points = pts;
                }

                MonsterRanks = MonsterRanks.OrderBy(r => r.Level).ToList();

                for (int fromRank = 2; fromRank <= 11; fromRank++)
                {
                    if (values.TryGetValue($"PlayerRank.{fromRank}.RequiredPoints", out string reqStr) && int.TryParse(reqStr, out int req))
                        PlayerRankRequirements[fromRank] = req;
                }

                Console.WriteLine("[GuildRankSystem] Настройки успешно загружены из Config/Rank.cfg.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GuildRankSystem] Ошибка чтения Config/Rank.cfg: {ex.Message}");
            }
        }

        private static void LoadDefaults()
        {
            MaxWeakRankDiff = 5;
            FeluccaPointsMultiplier = 1.5;

            MonsterRanks = new List<MonsterRankEntry>
            {
                new MonsterRankEntry { Level = 1,  MinThreat = 65000, Points = 650 },
                new MonsterRankEntry { Level = 2,  MinThreat = 42000, Points = 400 },
                new MonsterRankEntry { Level = 3,  MinThreat = 28000, Points = 250 },
                new MonsterRankEntry { Level = 4,  MinThreat = 19000, Points = 160 },
                new MonsterRankEntry { Level = 5,  MinThreat = 13000, Points = 100 },
                new MonsterRankEntry { Level = 6,  MinThreat = 8500,  Points = 65 },
                new MonsterRankEntry { Level = 7,  MinThreat = 5500,  Points = 40 },
                new MonsterRankEntry { Level = 8,  MinThreat = 3200,  Points = 25 },
                new MonsterRankEntry { Level = 9,  MinThreat = 1500,  Points = 15 },
                new MonsterRankEntry { Level = 10, MinThreat = 400,   Points = 10 }
            };

            PlayerRankRequirements = new Dictionary<int, int>
            {
                { 11, 5000 }, { 10, 8000 }, { 9, 12000 }, { 8, 18000 }, { 7, 25000 },
                { 6, 35000 }, { 5, 48000 }, { 4, 62000 }, { 3, 80000 }, { 2, 100000 }
            };
        }

        public static int CalculateThreatScore(BaseCreature bc)
        {
	        if (bc == null || bc.Summoned || bc.Controlled)
		        return 0;

	        if (bc.Fame == 0 && bc.Karma >= 0 && bc.DamageMax <= 3)
		        return 0;

	        // 1. Здоровье (главный показатель живучести: x5)
	        int hpScore = bc.HitsMax * 5;

	        // 2. Слава и небольшой бонус за отрицательную карму
	        int fameScore = bc.Fame;
	        int karmaBonus = bc.Karma < 0 ? Math.Abs(bc.Karma) / 10 : 0;

	        // 3. Средний базовый урон (x80)
	        int avgDamage = (bc.DamageMin + bc.DamageMax) / 2;
	        int damageScore = avgDamage * 80;

	        // 4. Умеренный вклад резистов и основного боевого навыка
	        int totalResists = Math.Max(0, bc.PhysicalResistance + bc.FireResistance + bc.ColdResistance + bc.PoisonResistance + bc.EnergyResistance);
	        int resistScore = totalResists * 6;

	        double mainCombatSkill = Math.Max(
		        Math.Max(bc.Skills[SkillName.Wrestling].Value, bc.Skills[SkillName.Magery].Value),
		        Math.Max(bc.Skills[SkillName.Necromancy].Value, bc.Skills[SkillName.Chivalry].Value)
	        );
	        int skillScore = (int)(mainCombatSkill * 15);

	        int baseThreat = hpScore + fameScore + karmaBonus + damageScore + resistScore + skillScore;

	        // 5. Умеренный процентный бонус за статус Босса (+15%) или Парагона (+20%)
	        // Теперь слабый чемпион из Despise не прыгнет в 1-й ранг, а займет 3-й или 4-й
	        if (bc is BaseChampion || bc is BasePeerless)
	        {
		        baseThreat = (int)(baseThreat * 1.15);
	        }
	        else if (bc.IsParagon)
	        {
		        baseThreat = (int)(baseThreat * 1.20);
	        }

	        return baseThreat;
        }


        public static int GetMonsterRank(BaseCreature bc)
        {
            int totalThreat = CalculateThreatScore(bc);
            if (totalThreat <= 0)
                return 0;

            foreach (var rank in MonsterRanks)
            {
                if (totalThreat >= rank.MinThreat)
                    return rank.Level;
            }

            return 0;
        }

        public static int GetBasePointsByMonsterRank(int monsterRank)
        {
            var entry = MonsterRanks.FirstOrDefault(r => r.Level == monsterRank);
            return entry != null ? entry.Points : 0;
        }

        public static int GetRequiredPointsForRank(int currentPlayerRank)
        {
            if (PlayerRankRequirements.TryGetValue(currentPlayerRank, out int points))
                return points;

            return 5000;
        }

        // Перегрузка с учетом карты (для бонуса в Felucca)
        public static int CalculateEarnedPoints(int playerRank, int monsterRank, bool isFelucca = false)
        {
            if (monsterRank <= 0)
                return 0;

            int targetRank = Math.Max(1, playerRank - 1);
            int rankDiff = targetRank - monsterRank;
            

            int basePoints = GetBasePointsByMonsterRank(monsterRank);
            double multiplier = 1.0;

            if (rankDiff > 0)
            {
                multiplier = Math.Min(3.0, 1.0 + (rankDiff * 0.25));
            }
            else if (rankDiff < 0)
            {
                switch (rankDiff)
                {
                    case -1: multiplier = 0.75; break;
                    case -2: multiplier = 0.55; break;
                    case -3: multiplier = 0.35; break;
                    case -4: multiplier = 0.20; break;
                    case -5: multiplier = 0.10; break;
                    default: multiplier = 0.05; break;
                }
            }

            if (isFelucca && FeluccaPointsMultiplier > 1.0)
            {
                multiplier *= FeluccaPointsMultiplier;
            }

            return Math.Max(1, (int)Math.Round(basePoints * multiplier));
        }

        private static void RunBalanceDiagnostics()
        {
            Type[] sampleTypes = new Type[]
            {
                typeof(Mongbat), typeof(Skeleton), typeof(Orc), typeof(Troll), typeof(Ettin),
                typeof(EarthElemental), typeof(Lich), typeof(Daemon), typeof(OgreLord),
                typeof(Dragon), typeof(LichLord), typeof(WhiteWyrm), typeof(Balron), typeof(AncientWyrm)
            };
            Console.WriteLine("=== ДИАГНОСТИКА РАНГОВ МОНСТРОВ ===");
            foreach (Type t in sampleTypes)
            {
	            if (Activator.CreateInstance(t) is BaseCreature bc)
	            {
		            int score = CalculateThreatScore(bc);
		            int rank = GetMonsterRank(bc);
		            Console.WriteLine($"{t.Name,-18} | HP: {bc.HitsMax,-5} | Threat: {score,-7} | Ранг: {rank}");
		            bc.Delete();
	            }
            }
        }
    }
}
