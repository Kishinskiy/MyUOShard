using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Mobiles;
using Server.Items;
using Server.Services.Virtues;

namespace Server.Custom.KarmaVirtueSystem
{
    public static class KarmaVirtueManager
    {
        private static readonly TimeSpan PlayerBuffDuration =
            Config.Get("KarmaVirtue.PlayerBuffDuration", TimeSpan.FromHours(2.0));
        private static readonly TimeSpan ShrineEffectDuration =
            Config.Get("KarmaVirtue.ShrineEffectDuration", TimeSpan.FromHours(2.0));
        public static readonly double TownDevelopmentLightMultiplier =
            Config.Get("KarmaVirtue.TownDevelopmentLightMultiplier", 1.25);
        public static readonly double TownDevelopmentDarkMultiplier =
            Config.Get("KarmaVirtue.TownDevelopmentDarkMultiplier", 0.85);
        public static readonly double InvasionChanceLightMultiplier =
            Config.Get("KarmaVirtue.InvasionChanceLightMultiplier", 0.75);
        public static readonly double InvasionChanceDarkMultiplier =
            Config.Get("KarmaVirtue.InvasionChanceDarkMultiplier", 1.25);
        public static readonly double DungeonSpawnCountLightMultiplier =
            Config.Get("KarmaVirtue.DungeonSpawnCountLightMultiplier", 0.70);
        public static readonly double DungeonSpawnCountDarkMultiplier =
            Config.Get("KarmaVirtue.DungeonSpawnCountDarkMultiplier", 1.50);
        public static readonly double DungeonRespawnTimeLightMultiplier =
            Config.Get("KarmaVirtue.DungeonRespawnTimeLightMultiplier", 1.50);
        public static readonly double DungeonRespawnTimeDarkMultiplier =
            Config.Get("KarmaVirtue.DungeonRespawnTimeDarkMultiplier", 0.70);

        // Стоимость успешной активации алтаря в очках добродетели.
        // 10000 — переход с Follower на Knight; 0 — не списывать.
        private static readonly int ShrineActivationVirtueCost =
            Math.Max(0, Config.Get("KarmaVirtue.ShrineActivationVirtueCost", 10000));

        private static readonly string _savePath = Path.Combine(Core.BaseDirectory, "Saves/Custom/KarmaVirtueSystem.bin");
        private static Dictionary<Mobile, Dictionary<int, DateTime>> _shrineCooldowns = new Dictionary<Mobile, Dictionary<int, DateTime>>();
        private static readonly Dictionary<Mobile, Dictionary<int, ShrineBuffState>> _activeBuffs = new Dictionary<Mobile, Dictionary<int, ShrineBuffState>>();
        private static readonly Dictionary<int, int> _shrineWorldStates = new Dictionary<int, int>();
        private static readonly Dictionary<int, DateTime> _shrineWorldStateExpirations = new Dictionary<int, DateTime>();
        private static bool _applyingReflectedDamage;
        private static int _bandageHealDepth;

        public static readonly ShrineData[] Shrines = new ShrineData[]
        {
            new ShrineData(0, VirtueName.Valor,        "RA",   2491, 3930, Map.Felucca, "Jhelom",     "Destard"),
            new ShrineData(1, VirtueName.Spirituality, "OM",   1595, 2490, Map.Felucca, "Skara Brae", "Misc Dungeons"),
            new ShrineData(2, VirtueName.Honor,        "SUMM", 1726, 3527, Map.Felucca, "Trinsic",    "Shame"),
            new ShrineData(3, VirtueName.Sacrifice,    "CAH",  3354, 289,  Map.Felucca, "Minoc",      "Covetous"),
            new ShrineData(4, VirtueName.Justice,      "BEH",  1300, 633,  Map.Felucca, "Yew",        "Wrong"),
            new ShrineData(5, VirtueName.Honesty,      "AHM",  4208, 563,  Map.Felucca, "Moonglow",   "Deceit"),
            new ShrineData(6, VirtueName.Compassion,   "MU",   1857, 874,  Map.Felucca, "Britain",    "Despise"),
            new ShrineData(7, VirtueName.Humility,     "LUM",  4273, 3696, Map.Felucca, "Magincia",   "Hythloth")
        };

        public static void Initialize()
        {
            EventSink.Speech += OnSpeech;
            EventSink.WorldSave += e => Save();
            EventSink.Shutdown += e => Save();
            EventSink.ServerStarted += Load;
        }

        private static string ReverseString(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;

            char[] arr = s.ToCharArray();
            Array.Reverse(arr);
            return new string(arr);
        }

        private static void OnSpeech(SpeechEventArgs e)
        {
            Mobile from = e.Mobile;
            if (from == null || !from.Alive || from.Map == null)
                return;

            string speech = e.Speech.Trim().ToUpper();

            foreach (ShrineData shrine in Shrines)
            {
                bool isLightMantra = speech == shrine.Mantra;
                bool isDarkMantra = speech == ReverseString(shrine.Mantra);

                if (isLightMantra || isDarkMantra)
                {
                    if (shrine.IsAvailableOn(from.Map) && from.InRange(new Point2D(shrine.X, shrine.Y), 4))
                    {
                        e.Handled = true;
                        ProcessShrineActivation(from, shrine, isDarkMantra);
                        return;
                    }
                }
            }
        }

        private static void ProcessShrineActivation(Mobile from, ShrineData shrine, bool isDark)
        {
            int virtuePoints = (int)VirtueHelper.GetLevel(from, shrine.Virtue);
            if (virtuePoints < 3)
            {
                from.PlaySound(0x5C3);
                from.SendMessage(0x22, $"Алтарь безмолвен. Чтобы подчинить силу {shrine.Virtue}, вы должны достичь максимального уровня (Knight)!");
                return;
            }

            if (!_shrineCooldowns.ContainsKey(from))
                _shrineCooldowns[from] = new Dictionary<int, DateTime>();

            if (_shrineCooldowns[from].TryGetValue(shrine.ID, out DateTime nextUse))
            {
                if (DateTime.UtcNow < nextUse)
                {
                    TimeSpan rem = nextUse - DateTime.UtcNow;
                    from.SendMessage(0x22, $"Энергия баффа этого алтаря восстановится через {rem.Hours} ч. {rem.Minutes} мин.");
                    return;
                }
            }

            if (from.FindItemOnLayer(Layer.Neck) is AnkhPendant pendant)
            {
                pendant.ChargeFromShrine(from, shrine.Virtue, isDark);
            }

            if (isDark)
            {
                from.PlaySound(0x5A1);
                from.BoltEffect(0);
                Effects.SendLocationEffect(from.Location, from.Map, 0x3709, 30, 10, 0x497, 0);

                from.SendMessage(0x22, $"Вы осквернили алтарь {shrine.Virtue} обратной мантрой! Он вспыхнул ТЁМНОЙ энергией Хаоса.");
                _shrineWorldStates[shrine.ID] = 2;
                _shrineWorldStateExpirations[shrine.ID] = DateTime.UtcNow + ShrineEffectDuration;
                ApplyBuffInternal(from, shrine.ID, true);
            }
            else
            {
                from.PlaySound(0xF7);
                from.BoltEffect(0);
                Effects.SendLocationEffect(from.Location, from.Map, 0x375A, 9, 20, 0x5D, 0);

                from.SendMessage(0x5D, $"Вы очистили алтарь {shrine.Virtue}! Он озарился СВЕТОМ Небес.");
                _shrineWorldStates[shrine.ID] = 1;
                _shrineWorldStateExpirations[shrine.ID] = DateTime.UtcNow + ShrineEffectDuration;
                ApplyBuffInternal(from, shrine.ID, false);
            }

            _shrineCooldowns[from][shrine.ID] = DateTime.UtcNow + TimeSpan.FromHours(22.0);

            SpendVirtueForActivation(from, shrine);

            Save();
        }

        /// <summary>
        /// Списывает очки добродетели за успешную активацию алтаря.
        /// Стоимость задаётся в Config/KarmaVirtue.cfg.
        /// </summary>
        private static void SpendVirtueForActivation(Mobile from, ShrineData shrine)
        {
            if (ShrineActivationVirtueCost <= 0)
                return;

            int current = from.Virtues.GetValue((int)shrine.Virtue);
            int spent = Math.Min(current, ShrineActivationVirtueCost);

            if (spent <= 0)
                return;

            VirtueHelper.Atrophy(from, shrine.Virtue, spent);

            int left = from.Virtues.GetValue((int)shrine.Virtue);

            from.SendMessage(0x35, $"Алтарь {shrine.Virtue} забрал {spent} очков добродетели. Осталось: {left}.");
        }

        private static void ApplyBuffInternal(Mobile from, int shrineID, bool isDark)
        {
            if (!_activeBuffs.TryGetValue(from, out Dictionary<int, ShrineBuffState> buffs))
            {
                buffs = new Dictionary<int, ShrineBuffState>();
                _activeBuffs[from] = buffs;
            }

            DateTime expiresAt = DateTime.UtcNow + PlayerBuffDuration;
            ShrineData shrine = GetShrine(shrineID);
            buffs[shrineID] = new ShrineBuffState(shrineID, shrine.Virtue, isDark, expiresAt);

            from.Delta(MobileDelta.Attributes | MobileDelta.WeaponDamage | MobileDelta.Resistances);
        }

        public static bool HasBuffActive(Mobile m, int shrineID, bool isDark)
        {
            return TryGetBuff(m, shrineID, out ShrineBuffState state) && state.IsDark == isDark;
        }

        private static ShrineData GetShrine(int shrineID)
        {
            for (int i = 0; i < Shrines.Length; i++)
            {
                if (Shrines[i].ID == shrineID)
                    return Shrines[i];
            }

            throw new ArgumentOutOfRangeException(nameof(shrineID));
        }

        private static bool TryGetBuff(Mobile mobile, int shrineID, out ShrineBuffState state)
        {
            state = null;

            if (mobile == null || !_activeBuffs.TryGetValue(mobile, out Dictionary<int, ShrineBuffState> buffs) ||
                !buffs.TryGetValue(shrineID, out state))
                return false;

            if (DateTime.UtcNow >= state.ExpiresAt)
            {
                buffs.Remove(shrineID);
                if (buffs.Count == 0)
                    _activeBuffs.Remove(mobile);

                mobile.Delta(MobileDelta.Attributes | MobileDelta.WeaponDamage | MobileDelta.Resistances);

                if (mobile.NetState != null)
                    mobile.SendMessage(0x3B2, $"Благословение алтаря {state.Virtue} рассеялось.");

                state = null;
                return false;
            }

            return true;
        }

        public static int GetAosAttributeBonus(Mobile mobile, AosAttribute attribute)
        {
            if (mobile == null || !mobile.Player)
                return 0;

            int bonus = 0;

            for (int i = 0; i < Shrines.Length; i++)
            {
                ShrineData shrine = Shrines[i];
                if (!TryGetBuff(mobile, shrine.ID, out ShrineBuffState state))
                    continue;

                if (state.IsDark)
                {
                    if (shrine.Virtue == VirtueName.Honor && attribute == AosAttribute.DefendChance)
                        bonus -= 10;
                    else if (shrine.Virtue == VirtueName.Humility && attribute == AosAttribute.WeaponSpeed)
                        bonus += 15;
                }
                else
                {
                    if (shrine.Virtue == VirtueName.Spirituality &&
                    (attribute == AosAttribute.RegenHits || attribute == AosAttribute.RegenStam || attribute == AosAttribute.RegenMana))
                        bonus += 2;
                    else if (shrine.Virtue == VirtueName.Honor &&
                    (attribute == AosAttribute.AttackChance || attribute == AosAttribute.DefendChance))
                        bonus += 15;
                    else if (shrine.Virtue == VirtueName.Honesty && attribute == AosAttribute.Luck)
                        bonus += 150;
                }
            }
            return bonus;
        }
        // Бонус к резистам от светлого алтаря Справедливости (Justice, ID = 4)
        public static int GetResistanceBonus(Mobile mobile)
        {
            if (mobile == null || !mobile.Player)
                return 0;
            return HasBuffActive(mobile, 4, false) ? 15 : 0;
        }
        // Бонус к характеристикам (Str/Dex/Int) от светлого алтаря Смирения (Humility, ID = 7)
        public static int GetStatBonus(Mobile mobile)
        {
            if (mobile == null || !mobile.Player)
                return 0;
            return HasBuffActive(mobile, 7, false) ? 8 : 0;
        }
        public static int GetWeaponDamageBonus(Mobile attacker, Mobile defender)
        {
            if (attacker == null || !attacker.Player)
                return 0;
            int bonus = 0;
            for (int i = 0; i < Shrines.Length; i++)
            {
                ShrineData shrine = Shrines[i];
                if (!TryGetBuff(attacker, shrine.ID, out ShrineBuffState state))
                    continue;
                if (shrine.Virtue == VirtueName.Valor)
                {
                    if (state.IsDark || (defender != null && !defender.Player))
                        bonus += state.IsDark ? 20 : 15;
                }
                else if (shrine.Virtue == VirtueName.Honor && state.IsDark)
                {
                    bonus += 20;
                }
            }
            return bonus;
        }
        public static int GetSpellDamageBonus(Mobile caster)
        {
            return HasBuffActive(caster, 1, true) ? 15 : 0;
        }
        public static int ModifyIncomingDamage(Mobile defender, int damage)
        {
            if (defender == null || !defender.Player || damage <= 0)
                return damage;
            int modifier = 0;
            for (int i = 0; i < Shrines.Length; i++)
            {
                ShrineData shrine = Shrines[i];
                if (!TryGetBuff(defender, shrine.ID, out ShrineBuffState state) || !state.IsDark)
                    continue;
                if (shrine.Virtue == VirtueName.Valor)
                    modifier += 10;
                else if (shrine.Virtue == VirtueName.Compassion)
                    modifier -= 15;
            }
            return Math.Max(1, (int)Math.Round(damage * (100 + modifier) / 100.0));
        }
        public static int GetDamageReflection(Mobile defender, Mobile attacker, int damage)
        {
            return !_applyingReflectedDamage && attacker != null && defender != null && attacker != defender &&
            HasBuffActive(defender, 4, true) ? (int)Math.Floor(damage * 0.15) : 0;
        }
        public static bool IsApplyingReflectedDamage
        {
            get { return _applyingReflectedDamage; }
        }
        public static void ApplyReflectedDamage(Mobile defender, Mobile attacker, int damage)
        {
            if (damage <= 0 || defender == null || attacker == null)
                return;
            _applyingReflectedDamage = true;
            try
            {
                attacker.Damage(damage, defender, false, false);
            }
            finally
            {
                _applyingReflectedDamage = false;
            }
        }
        public static void OnDamageDealt(Mobile attacker, Mobile victim, int damage)
        {
            if (attacker == null || !attacker.Player || victim == null || attacker == victim || damage <= 0 ||
            !HasBuffActive(attacker, 3, true))
                return;
            int healing = Math.Max(1, (int)Math.Floor(damage * 0.08));
            attacker.Heal(healing, attacker, false);
        }
        public static int ModifyHealing(Mobile patient, Mobile healer, int amount)
        {
            if (_bandageHealDepth > 0 || !IsCompassionHealing(patient, healer) ||
            !HasBuffActive(healer, 6, false) || amount <= 0)
                return amount;
            return ScaleHealing(amount, 30);
        }
        public static int HealByBandage(Mobile patient, Mobile healer, int amount)
        {
            int bonus = 0;
            if (HasBuffActive(healer, 3, false))
                bonus += 30;
            if (IsCompassionHealing(patient, healer) && HasBuffActive(healer, 6, false))
                bonus += 30;
            _bandageHealDepth++;
            try
            {
                return patient.Heal(ScaleHealing(amount, bonus), healer, false);
            }
            finally
            {
                _bandageHealDepth--;
            }
        }
        private static int ScaleHealing(int amount, int bonus)
        {
            return bonus > 0 ? (int)Math.Ceiling(amount * (100 + bonus) / 100.0) : amount;
        }
        private static bool IsCompassionHealing(Mobile patient, Mobile healer)
        {
            if (patient == null || healer == null || !healer.Player || patient == healer)
                return false;
            if (patient.Player)
                return true;
            BaseCreature creature = patient as BaseCreature;
            if (creature == null)
                return false;
            Mobile master = creature.ControlMaster ?? creature.SummonMaster;
            return master != null && master.Player && master != healer;
        }
        // Проверяем прогресс по надетому на шею амулету Анкха
        public static int GetTotalActivatedShrinesCount(Mobile m)
        {
            if (m != null && m.FindItemOnLayer(Layer.Neck) is AnkhPendant pendant)
            {
                return pendant.GetChargedCount();
            }
            return 0;
        }
        public static void HandleMonsterLoot(Mobile victim, Container lootContainer)
        {
            if (victim == null || lootContainer == null) return;
            Mobile killer = victim.FindMostRecentDamager(false);
            if (killer is BaseCreature) killer = ((BaseCreature)killer).GetMaster();
            if (killer == null || !killer.Player) return;
            if (HasBuffActive(killer, 5, true))
            {
                List<Gold> goldPiles = new List<Gold>();
                foreach (Item item in lootContainer.Items) { if (item is Gold) goldPiles.Add((Gold)item); }
                foreach (Gold gold in goldPiles)
                    gold.Amount = (int)Math.Ceiling(gold.Amount * 1.30);
            }
        }
        // Проверяем готовность к ритуалу Аватара исключительно по надетому амулету
        public static bool CheckAvatarStatus(Mobile from, bool sendMessages)
        {
            if (from == null)
                return false;
            if (!(from.FindItemOnLayer(Layer.Neck) is AnkhPendant pendant))
            {
                if (sendMessages)
                    from.SendMessage(0x22, "Вы должны надеть Кулон Анкха, заряженный всеми 8 святилищами!");
                return false;
            }
            if (!pendant.IsAwakened())
            {
                if (sendMessages)
                {
                    int count = pendant.GetChargedCount();
                    from.SendMessage(0x22, $"Ваш Кулон Анкха заряжен только на {count} из 8 святилищ. Обойдите все алтари мантрой!");
                }
                return false;
            }
            return true;
        }
        public static int GetShrineWorldState(int shrineID)
        {
            if (!_shrineWorldStates.TryGetValue(shrineID, out int worldState) ||
            !_shrineWorldStateExpirations.TryGetValue(shrineID, out DateTime expiresAt) ||
            DateTime.UtcNow >= expiresAt)
                return 0;
            return worldState;
        }
        public static bool IsRegionWithin(Region region, string regionName)
        {
            if (region == null || String.IsNullOrEmpty(regionName))
                return false;
            for (Region current = region; current != null; current = current.Parent)
            {
                if (String.Equals(current.Name, regionName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        public static double GetTownInfluence(Region region)
        {
            if (region == null) return 1.0;
            double influence = 1.0;
            foreach (ShrineData shrine in Shrines)
            {
                if (IsRegionWithin(region, shrine.TownRegionName))
                {
                    int shrineState = GetShrineWorldState(shrine.ID);
                    if (shrineState == 1) // Алтарь очищен Светом
                    {
                        influence *= TownDevelopmentLightMultiplier;
                    }
                    if (shrineState == 2) // Алтарь осквернен Тьмой
                    {
                        influence *= TownDevelopmentDarkMultiplier;
                    }
                }
            }
            return influence;
        }
        public static double GetInvasionChanceModifier(Region region)
        {
            if (region == null) return 1.0;
            double modifier = 1.0;
            foreach (ShrineData shrine in Shrines)
            {
                if (!IsRegionWithin(region, shrine.TownRegionName))
                    continue;
                int shrineState = GetShrineWorldState(shrine.ID);
                if (shrineState == 1)
                    modifier *= InvasionChanceLightMultiplier;
                else if (shrineState == 2)
                    modifier *= InvasionChanceDarkMultiplier;
            }
            return modifier;
        }
        public static double GetDungeonSpawnRateModifier(Region region)
        {
            if (region == null) return 1.0;
            foreach (ShrineData shrine in Shrines)
            {
                if (IsRegionWithin(region, shrine.DungeonRegionName))
                {
                    int shrineState = GetShrineWorldState(shrine.ID);
                    if (shrineState == 1) // Светлый алтарь ослабляет подземелье-антагонист
                    {
                        return DungeonRespawnTimeLightMultiplier;
                    }
                    if (shrineState == 2) // Тёмный алтарь усиливает подземелье-антагонист
                    {
                        return DungeonRespawnTimeDarkMultiplier;
                    }
                    break;
                }
            }
            return 1.0;
        }
        public static double GetDungeonSpawnCountModifier(Region region)
        {
            if (region == null) return 1.0;
            foreach (ShrineData shrine in Shrines)
            {
                if (IsRegionWithin(region, shrine.DungeonRegionName))
                {
                    int shrineState = GetShrineWorldState(shrine.ID);
                    if (shrineState == 1) // Свет уменьшает количество монстров (0.70)
                        return DungeonSpawnCountLightMultiplier;
                    if (shrineState == 2) // Тьма увеличивает количество монстров (1.50)
                        return DungeonSpawnCountDarkMultiplier;
                    break;
                }
            }
            return 1.0;
        }
        public static void Save()
        {
            GenericWriter writer = null;
            try
            {
                string folder = Path.GetDirectoryName(_savePath);
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                writer = new BinaryFileWriter(_savePath, false);
                writer.Write((int)4);
                writer.Write(_shrineWorldStates.Count);
                foreach (var shrineKvp in _shrineWorldStates)
                {
                    writer.Write(shrineKvp.Key);
                    writer.Write(shrineKvp.Value);
                    writer.Write(_shrineWorldStateExpirations.TryGetValue(shrineKvp.Key, out DateTime expiresAt)
                    ? expiresAt
                    : DateTime.UtcNow);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[KarmaVirtue] Failed to save shrine data: {ex}");
            }
            finally { if (writer != null) writer.Close(); }
        }
        public static void Load()
        {
            if (!File.Exists(_savePath) || new FileInfo(_savePath).Length == 0) return;
            try
            {
                using (FileStream stream = new FileStream(_savePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    using (BinaryReader binReader = new BinaryReader(stream))
                    {
                        GenericReader reader = new BinaryFileReader(binReader);
                        int version = reader.ReadInt();
                        if (version < 1 || version > 4)
                            throw new InvalidDataException($"Unsupported shrine data version: {version}");
                        DateTime legacyExpiration = DateTime.UtcNow + ShrineEffectDuration;
                        if (version <= 3)
                        {
                            int mobCount = reader.ReadInt();
                            for (int i = 0; i < mobCount; i++)
                            {
                                Mobile m = reader.ReadMobile();
                                int count = reader.ReadInt();
                                for (int j = 0; j < count; j++)
                                {
                                    int id = reader.ReadInt();
                                    int side = reader.ReadInt();
                                    if (version < 2 && !_shrineWorldStates.ContainsKey(id))
                                    {
                                        _shrineWorldStates[id] = side;
                                        _shrineWorldStateExpirations[id] = legacyExpiration;
                                    }
                                }
                            }
                        }
                        if (version >= 2)
                        {
                            int shrineCount = reader.ReadInt();
                            for (int i = 0; i < shrineCount; i++)
                            {
                                int shrineID = reader.ReadInt();
                                _shrineWorldStates[shrineID] = reader.ReadInt();
                                _shrineWorldStateExpirations[shrineID] = version >= 3
                                ? reader.ReadDateTime()
                                : legacyExpiration;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[KarmaVirtue] Failed to load shrine data: {ex}");
            }
        }
    }
    internal sealed class ShrineBuffState
    {
        public int ShrineID { get; private set; }
        public VirtueName Virtue { get; private set; }
        public bool IsDark { get; private set; }
        public DateTime ExpiresAt { get; private set; }
        public ResistanceMod[] ResistanceMods { get; set; }
        public ShrineBuffState(int shrineID, VirtueName virtue, bool isDark, DateTime expiresAt)
        {
            ShrineID = shrineID;
            Virtue = virtue;
            IsDark = isDark;
            ExpiresAt = expiresAt;
        }
    }
    public class ShrineData
    {
        public int ID { get; private set; }
        public VirtueName Virtue { get; private set; }
        public string Mantra { get; private set; }
        public int X { get; private set; }
        public int Y { get; private set; }
        public Map Map { get; private set; }
        public string TownRegionName { get; private set; }
        public string DungeonRegionName { get; private set; }
        public bool IsAvailableOn(Map map)
        {
            return map == Map ||
            ((Map == Server.Map.Felucca || Map == Server.Map.Trammel) &&
            (map == Server.Map.Felucca || map == Server.Map.Trammel));
        }
        public ShrineData(int id, VirtueName virtue, string mantra, int x, int y, Map map, string townRegion, string dungeonRegion)
        {
            ID = id;
            Virtue = virtue;
            Mantra = mantra;
            X = x;
            Y = y;
            Map = map;
            TownRegionName = townRegion;
            DungeonRegionName = dungeonRegion;
        }
    }
}
