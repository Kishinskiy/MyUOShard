using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Bestiary
{
    public class BestiaryBook : Item
    {
        private static readonly string[] DefaultMonsterPool = new string[]
        {
            "Skeleton", "Zombie", "Orc", "Troll", "Ettin", "Lizardman", "Ratman",
            "Gargoyle", "EarthElemental", "AirElemental", "FireElemental", "WaterElemental",
            "Lich", "LichLord", "Daemon", "OgreLord", "Titan", "Cyclops", "DreadSpider",
            "Wyvern", "Drake", "Dragon", "WhiteWyrm", "Balron", "AncientWyrm"
        };

        private string m_TargetMonsterType;
        private string m_TargetMonsterDisplayName;
        private double m_KnowledgeBonus;
        private HashSet<Serial> m_Readers = new HashSet<Serial>();

        [CommandProperty(AccessLevel.GameMaster)]
        public string TargetMonsterType
        {
            get => m_TargetMonsterType;
            set { m_TargetMonsterType = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string TargetMonsterDisplayName
        {
            get => m_TargetMonsterDisplayName;
            set { m_TargetMonsterDisplayName = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double KnowledgeBonus
        {
            get => m_KnowledgeBonus;
            set { m_KnowledgeBonus = value; InvalidateProperties(); }
        }

        [Constructable]
        public BestiaryBook() : this(null, null, 0.0)
        {
        }

        [Constructable]
        public BestiaryBook(string monsterType, string displayName, double bonus) : base(0x2252)
        {
            if (string.IsNullOrEmpty(monsterType))
            {
                monsterType = DefaultMonsterPool[Utility.Random(DefaultMonsterPool.Length)];
            }

            if (string.IsNullOrEmpty(displayName))
            {
                displayName = monsterType;
            }

            if (bonus <= 0.0)
            {
                bonus = Math.Round(Utility.RandomMinMax(50, 150) / 10.0, 1); // от 5.0% до 15.0%
            }

            m_TargetMonsterType = monsterType;
            m_TargetMonsterDisplayName = displayName;
            m_KnowledgeBonus = bonus;

            Name = $"Энциклопедия чудовищ: трактат о {m_TargetMonsterDisplayName}";
            Hue = 0x59B;
            Weight = 1.0;
            LootType = LootType.Regular; // Убрали Blessed, чтобы книгу можно было свободно продавать и передавать
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, "Раздел трактата\t{0} (+{1:F1}% знаний)", m_TargetMonsterDisplayName, m_KnowledgeBonus);
            list.Add(1060659, "Использование\tДвойной клик для изучения и чтения");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001);
                return;
            }

            if (from is PlayerMobile pm)
            {
                string pageToOpen = null;

                if (!string.IsNullOrEmpty(m_TargetMonsterType))
                {
                    // Всегда открываем раздел именно этого монстра, даже при повторном чтении
                    pageToOpen = m_TargetMonsterType;

                    // Бонус знаний выдаётся только при первом прочтении этой книги игроком
                    if (!m_Readers.Contains(pm.Serial))
                    {
                        m_Readers.Add(pm.Serial);

                        var knowledge = BestiarySystem.GetKnowledge(pm, m_TargetMonsterType, create: true);
                        if (knowledge != null)
                        {
                            double oldVal = knowledge.SkillValue;
                            knowledge.SkillValue = Math.Min(knowledge.SkillCap, Math.Round(knowledge.SkillValue + m_KnowledgeBonus, 1));
                            double gained = Math.Round(knowledge.SkillValue - oldVal, 1);

                            if (gained > 0)
                            {
                                pm.PlaySound(0x1F7);
                                pm.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
                                pm.SendMessage(0x44, $"[Бестиарий] Вы изучили заметки о существе [{m_TargetMonsterDisplayName}] (+{gained:F1}%)! Текущее знание: {knowledge.SkillValue:F1}%.");
                            }
                            else
                            {
                                pm.SendMessage(0x3B2, $"[Бестиарий] Вы пролистали трактат о [{m_TargetMonsterDisplayName}], но уже знаете об этом существе всё ({knowledge.SkillCap:F1}%).");
                            }
                        }
                    }
                }

                pm.CloseGump(typeof(BestiaryGump));
                pm.SendGump(new BestiaryGump(pm, 0, pageToOpen));
                pm.PlaySound(0x55);
            }
        }

        public BestiaryBook(Serial serial) : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(1); // Версия 1

            writer.Write(m_TargetMonsterType ?? string.Empty);
            writer.Write(m_TargetMonsterDisplayName ?? string.Empty);
            writer.Write(m_KnowledgeBonus);

            writer.Write(m_Readers.Count);
            foreach (Serial s in m_Readers)
            {
                writer.Write(s);
            }
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            if (version >= 1)
            {
                m_TargetMonsterType = reader.ReadString();
                m_TargetMonsterDisplayName = reader.ReadString();
                m_KnowledgeBonus = reader.ReadDouble();

                int count = reader.ReadInt();
                m_Readers = new HashSet<Serial>();
                for (int i = 0; i < count; i++)
                {
                    m_Readers.Add((Serial)reader.ReadInt());
                }
            }
            else
            {
                // Совместимость со старыми книгами до обновления
                m_TargetMonsterType = DefaultMonsterPool[Utility.Random(DefaultMonsterPool.Length)];
                m_TargetMonsterDisplayName = m_TargetMonsterType;
                m_KnowledgeBonus = 10.0;
                m_Readers = new HashSet<Serial>();
            }
        }
    }
}
