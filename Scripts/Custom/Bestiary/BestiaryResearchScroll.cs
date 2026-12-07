using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Bestiary
{
    public class BestiaryResearchScroll : Item
    {
        private string m_MonsterType;
        private double m_Bonus;

        [CommandProperty(AccessLevel.GameMaster)]
        public string MonsterType
        {
            get => m_MonsterType;
            set { m_MonsterType = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double Bonus
        {
            get => m_Bonus;
            set { m_Bonus = value; InvalidateProperties(); }
        }

        [Constructable]
        public BestiaryResearchScroll() : this("Skeleton", 5.0)
        {
        }

        [Constructable]
        public BestiaryResearchScroll(string monsterType, double bonus) : base(0x14F0)
        {
            m_MonsterType = monsterType;
            m_Bonus = bonus;

            Name = $"Трактат бестиария: {monsterType} (+{bonus:F1}%)";
            Hue = 0x59B;
            Weight = 1.0;
        }

        public BestiaryResearchScroll(Serial serial) : base(serial)
        {
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, "Изучаемый вид\t{0}", m_MonsterType);
            list.Add(1060659, "Прибавка знаний\t+{0:F1}%", m_Bonus);
            list.Add("Двойной клик для изучения записей.");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001);
                return;
            }

            if (string.IsNullOrEmpty(m_MonsterType))
                return;

            var knowledge = BestiarySystem.GetKnowledge(from, m_MonsterType, create: true);
            if (knowledge == null)
                return;

            if (knowledge.SkillValue >= knowledge.SkillCap)
            {
                from.SendMessage(0x22, $"Вы уже в совершенстве изучили существо [{m_MonsterType}] (100.0%)!");
                return;
            }

            double oldVal = knowledge.SkillValue;
            knowledge.SkillValue = Math.Min(knowledge.SkillCap, Math.Round(knowledge.SkillValue + m_Bonus, 1));
            double gained = Math.Round(knowledge.SkillValue - oldVal, 1);

            from.PlaySound(0x1F7);
            from.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
            from.SendMessage(0x44, $"[Бестиарий] Вы изучили рукопись о [{m_MonsterType}] (+{gained:F1}%)! Текущее знание: {knowledge.SkillValue:F1}%.");

            Delete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
            writer.Write(m_MonsterType ?? string.Empty);
            writer.Write(m_Bonus);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_MonsterType = reader.ReadString();
            m_Bonus = reader.ReadDouble();
        }
    }
}
