using System;
using Server.Network;

namespace Server.Items
{
    public class SkillCapScroll : Item
    {
        // Считывается напрямую из Config/PlayerCaps.cfg
        public static int MaxTotalSkillCap
        {
            get { return Config.Get("PlayerCaps.MaxTotalSkillCap", 69600); }
        }

        private int m_Bonus;

        [CommandProperty(AccessLevel.GameMaster)]
        public int Bonus
        {
            get { return m_Bonus; }
            set
            {
                m_Bonus = value;
                InvalidateProperties();
            }
        }

        [Constructable]
        public SkillCapScroll() : this(5)
        {
        }

        [Constructable]
        public SkillCapScroll(int bonus) : base(0x14F0)
        {
            m_Bonus = bonus;
            Weight = 1.0;
            LootType = LootType.Regular;

            switch (bonus)
            {
                case 5:
                    Hue = 0x59B; // Синий (Редкий)
                    break;
                case 10:
                    Hue = 0x489; // Зеленый (Очень редкий)
                    break;
                case 15:
                    Hue = 0x490; // Фиолетовый (Эпический)
                    break;
                case 20:
                    Hue = 0x481; // Золотой (Легендарный)
                    break;
                default:
                    Hue = 0x482;
                    break;
            }
        }

        public SkillCapScroll(Serial serial) : base(serial)
        {
        }

        public override void AddNameProperty(ObjectPropertyList list)
        {
            list.Add(string.Format("Свиток расширения пределов (+{0} к общему Skill Cap)", m_Bonus));
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, "Бонус к лимиту навыков\t+{0}.0", m_Bonus);
            list.Add(1060659, "Предел сервера\t{0:F1}", MaxTotalSkillCap / 10.0);
            list.Add("Увеличивает максимальный предел всех умений персонажа.");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // Это должно находиться в вашем рюкзаке.
                return;
            }

            int maxCap = MaxTotalSkillCap;

            if (from.SkillsCap >= maxCap)
            {
                from.SendMessage(0x22, "Вы уже достигли абсолютного предела развития в этом мире!");
                return;
            }

            int rawBonus = m_Bonus * 10;
            int newCap = from.SkillsCap + rawBonus;

            if (newCap > maxCap)
            {
                newCap = maxCap;
            }

            from.SkillsCap = newCap;

            from.SendMessage(0x44, string.Format(
                "Ваши границы сознания расширились! Новый общий предел навыков: {0:F1} / {1:F1}.",
                from.SkillsCap / 10.0,
                maxCap / 10.0));

            from.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
            from.PlaySound(0x1FD);

            Delete();
        }

        public static SkillCapScroll CreateRandomScroll()
        {
            return CreateRandomScroll(1);
        }

        public static SkillCapScroll CreateRandomScroll(int tier)
        {
            double roll = Utility.RandomDouble();

            // Тир 3: Рейдовые боссы и Чемпионы (только +15 и +20)
            if (tier >= 3)
            {
                if (roll < 0.45) // 45% шанс -> +20
                    return new SkillCapScroll(20);

                return new SkillCapScroll(15); // 55% шанс -> +15
            }

            // Тир 2: Парагоны и Мини-боссы (+10, +15 и +20)
            if (tier == 2)
            {
                if (roll < 0.15) // 15% шанс -> +20
                    return new SkillCapScroll(20);
                if (roll < 0.50) // 35% шанс -> +15
                    return new SkillCapScroll(15);

                return new SkillCapScroll(10); // 50% шанс -> +10
            }

            // Тир 1: Обычные монстры и сундуки (+5, +10 и редко +15)
            if (roll < 0.10) // 10% шанс -> +15
                return new SkillCapScroll(15);
            if (roll < 0.35) // 25% шанс -> +10
                return new SkillCapScroll(10);

            return new SkillCapScroll(5); // 65% шанс -> +5
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0);
            writer.Write((int)m_Bonus);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_Bonus = reader.ReadInt();
        }
    }
}
