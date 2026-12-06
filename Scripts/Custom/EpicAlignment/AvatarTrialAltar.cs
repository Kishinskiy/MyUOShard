using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VirtueQuests
{
    public class AvatarTrialAltar : Item
    {
        
        // Настройка 4 уровней волн монстров (можете менять состав на любой свой)
        private static readonly Type[][] WaveTypes = new Type[][]
        {
            new Type[] { typeof(Daemon), typeof(ChaosDaemon) },           // Уровень 1 (черепа 0-4)
            new Type[] { typeof(Gargoyle), typeof(ArcaneDaemon) },        // Уровень 2 (черепа 5-9)
            new Type[] { typeof(PitFiend), typeof(Moloch) },              // Уровень 3 (черепа 10-13)
            new Type[] { typeof(ArchDaemon), typeof(ShadowWyrm) }      // Уровень 4 (черепа 14-15)
        };

        // Класс финального босса
        private static readonly Type BossType = typeof(DarkLord);

        private bool m_Active;
        private int m_Level;      // 0..16 (16 = выход босса)
        private int m_Kills;
        private int m_SpawnRadius = 12;
        private Mobile m_Boss;
        private List<Mobile> m_Creatures = new List<Mobile>();
        private List<Item> m_Skulls = new List<Item>();
        private Timer m_Timer;

        [CommandProperty(AccessLevel.GameMaster)]
        public bool Active
        {
            get { return m_Active; }
            set
            {
                if (value && !m_Active)
                    Start();
                else if (!value && m_Active)
                    Stop();
            }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int Level
        {
            get { return m_Level; }
            set { m_Level = Math.Max(0, Math.Min(16, value)); UpdateSkulls(); InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int Kills
        {
            get { return m_Kills; }
            set { m_Kills = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int SpawnRadius
        {
            get { return m_SpawnRadius; }
            set { m_SpawnRadius = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Mobile Boss
        {
            get { return m_Boss; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public PlayerMobile Initiator { get; set; }

        [Constructable]
        public AvatarTrialAltar() : base(0x1F18) // Внешний вид камня алтаря чемпиона
        {
            Name = "Алтарь Испытания Аватара";
            Movable = false;
            Hue = 1153;
        }

        public AvatarTrialAltar(Serial serial) : base(serial)
        {
        }

        public int MaxKillsForCurrentLevel()
        {
            if (m_Level < 5) return 32;  // Уровень 1
            if (m_Level < 10) return 24; // Уровень 2
            if (m_Level < 14) return 16; // Уровень 3
            return 10;                   // Уровень 4
        }

        public int MaxMobsForCurrentLevel()
        {
            if (m_Level < 5) return 16;
            if (m_Level < 10) return 12;
            if (m_Level < 14) return 8;
            return 6;
        }

        public void Start()
        {
            if (Deleted || Map == null || Map == Map.Internal)
                return;

            ClearMonsters();
            ClearSkulls();

            m_Active = true;
            m_Level = 0;
            m_Kills = 0;
            m_Boss = null;

            PublicOverheadMessage(MessageType.Regular, 0x58, false, "*Древний алтарь пробуждается!*");
            Effects.PlaySound(Location, Map, 0x243);

            m_Timer?.Stop();
            m_Timer = Timer.DelayCall(TimeSpan.FromSeconds(2.0), TimeSpan.FromSeconds(3.0), OnTick);
            InvalidateProperties();
        }

        public void Stop()
        {
            m_Active = false;
            m_Timer?.Stop();
            m_Timer = null;

            ClearMonsters();
            ClearSkulls();

            m_Level = 0;
            m_Kills = 0;
            m_Boss = null;
            InvalidateProperties();
        }

        private void OnTick()
        {
            if (Deleted || !m_Active || Map == null || Map == Map.Internal)
            {
                Stop();
                return;
            }

            // 1. Проверяем убитых мобов текущей волны
            for (int i = m_Creatures.Count - 1; i >= 0; i--)
            {
                Mobile m = m_Creatures[i];
                if (m == null || m.Deleted || !m.Alive)
                {
                    m_Creatures.RemoveAt(i);
                    m_Kills++;
                }
            }

            // 2. Если идет фаза финального босса (уровень 16)
            if (m_Level >= 16)
            {
                if (m_Boss == null || m_Boss.Deleted || !m_Boss.Alive)
                {
                    OnBossDefeated();
                }
                return;
            }

            // 3. Проверяем переход на следующий красный череп
            int reqKills = MaxKillsForCurrentLevel();
            if (m_Kills >= reqKills)
            {
                m_Kills = 0;
                m_Level++;
                UpdateSkulls();

                if (m_Level >= 16)
                {
                    ClearMonsters();
                    SpawnBoss();
                    return;
                }
            }

            // 4. Доспавниваем мобов текущей волны до лимита
            int maxMobs = MaxMobsForCurrentLevel();
            while (m_Creatures.Count < maxMobs)
            {
                Mobile mob = CreateWaveMonster();
                if (mob == null)
                    break;

                Point3D loc = GetRandomSpawnLocation();
                mob.MoveToWorld(loc, Map);
                if (mob is BaseCreature bc)
                {
                    bc.Home = Location;
                    bc.RangeHome = m_SpawnRadius;
                }

                Effects.SendLocationEffect(loc, Map, 0x3728, 10, 10, Hue, 0);
                m_Creatures.Add(mob);
            }

            InvalidateProperties();
        }

        private Mobile CreateWaveMonster()
        {   
            int tier = 0;
            if (m_Level >= 14) tier = 3;
            else if (m_Level >= 10) tier = 2;
            else if (m_Level >= 5) tier = 1;

            Type[] pool = WaveTypes[tier];
            Type chosen = pool[Utility.Random(pool.Length)];

            try
            {
                return Activator.CreateInstance(chosen) as Mobile;
            }
            catch
            {
                return null;
            }
        }

        private void SpawnBoss()
        {
            try
            {
                m_Boss = Activator.CreateInstance(BossType) as Mobile;
                if (m_Boss != null)
                {
                    Point3D loc = GetRandomSpawnLocation();
                    m_Boss.MoveToWorld(loc, Map);
                    if (m_Boss is DarkLord darkLord)
                    {
                        darkLord.Initiator = Initiator;
                    }

                    if (m_Boss is BaseCreature bc)
                    {
                        bc.Home = Location;
                        bc.RangeHome = m_SpawnRadius;
                    }

                    PublicOverheadMessage(MessageType.Regular, 0x22, false, "*Владыка испытания явился!*");
                    Effects.PlaySound(loc, Map, 0x165);
                    Effects.SendLocationEffect(loc, Map, 0x3709, 30, 10, Hue, 0);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AvatarTrialAltar] Ошибка создания босса: {ex.Message}");
            }
        }

        private void OnBossDefeated()
        {
            PublicOverheadMessage(MessageType.Regular, 0x58, false, "*Испытание Аватара пройдено!*");
            Effects.PlaySound(Location, Map, 0x2E6);

            // Золотой дождь вокруг алтаря
            for (int i = 0; i < 30; i++)
            {
                Point3D goldLoc = GetRandomSpawnLocation();
                Gold gold = new Gold(Utility.RandomMinMax(2000, 3500));
                gold.MoveToWorld(goldLoc, Map);
                Effects.SendLocationEffect(goldLoc, Map, 0x376A, 10, 10, 1153, 0);
            }

            Stop();
        }

        private Point3D GetRandomSpawnLocation()
        {
            for (int i = 0; i < 20; i++)
            {
                int x = X + Utility.RandomMinMax(-m_SpawnRadius, m_SpawnRadius);
                int y = Y + Utility.RandomMinMax(-m_SpawnRadius, m_SpawnRadius);
                int z = Map.GetAverageZ(x, y);

                if (Map.CanSpawnMobile(x, y, z))
                    return new Point3D(x, y, z);
            }

            return Location;
        }

        private void UpdateSkulls()
        {
            ClearSkulls();
            if (Map == null || Map == Map.Internal)
                return;

            // Расставляем красные черепа вокруг центра алтаря по числу пройденных уровней
            int count = Math.Min(m_Level, 16);
            for (int i = 0; i < count; i++)
            {
                double angle = (2 * Math.PI * i) / 16.0;
                int sx = X + (int)Math.Round(Math.Cos(angle) * 2);
                int sy = Y + (int)Math.Round(Math.Sin(angle) * 2);

                Item skull = new Item(0x1854); // Красный череп
                skull.Name = "Череп Испытания";
                skull.Hue = 0x26;
                skull.Movable = false;
                skull.MoveToWorld(new Point3D(sx, sy, Z), Map);
                m_Skulls.Add(skull);
            }
        }

        private void ClearMonsters()
        {
            foreach (Mobile m in m_Creatures)
            {
                if (m != null && !m.Deleted)
                    m.Delete();
            }
            m_Creatures.Clear();

            if (m_Boss != null && !m_Boss.Deleted)
                m_Boss.Delete();
            m_Boss = null;
        }

        private void ClearSkulls()
        {
            foreach (Item s in m_Skulls)
            {
                if (s != null && !s.Deleted)
                    s.Delete();
            }
            m_Skulls.Clear();
        }
        public override void OnDoubleClick(Mobile from)
        {
            if (!from.InRange(GetWorldLocation(), 4))
            {
                from.SendLocalizedMessage(500446);
                return;
            }
            if (!m_Active)
            {
                from.SendMessage(0x3B2, "Алтарь безмолвен. Проведите ритуал на пентаграмме, чтобы пробудить его.");
            }
            else if (m_Level >= 16)
            {
                from.SendMessage(0x22, "Финальный хранитель испытания уже призван!");
            }
            else
            {
                from.SendMessage(0x58, $"Испытание идет: Уровень {m_Level + 1} из 16 (Убито: {m_Kills}/{MaxKillsForCurrentLevel()}).");
            }
        }
        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, m_Active ? $"Активен\tУровень {m_Level}/16" : "Состояние\tСпит");
        }
        public override void OnAfterDelete()
        {
            base.OnAfterDelete();
            Stop();
        }
        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
            writer.Write(m_Active);
            writer.Write(m_Level);
            writer.Write(m_Kills);
            writer.Write(m_SpawnRadius);
            writer.Write(m_Boss);
            writer.WriteMobileList(m_Creatures, true);
            writer.WriteItemList(m_Skulls, true);
            writer.Write(Initiator);
        }
        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_Active = reader.ReadBool();
            m_Level = reader.ReadInt();
            m_Kills = reader.ReadInt();
            m_SpawnRadius = reader.ReadInt();
            m_Boss = reader.ReadMobile();
            m_Creatures = reader.ReadStrongMobileList();
            m_Skulls = reader.ReadStrongItemList();
            if (version >= 1)
                Initiator = reader.ReadMobile() as PlayerMobile;
                
            if (m_Active)
            {
                m_Timer = Timer.DelayCall(TimeSpan.FromSeconds(2.0), TimeSpan.FromSeconds(3.0), OnTick);
            }
        }
    }
}
