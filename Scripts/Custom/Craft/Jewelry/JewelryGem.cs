using System;
using Server;
using Server.Items;
using Server.Custom.ItemSockets;

namespace Server.Custom.JewelryCrafting
{
    public class JewelryGem : Item
    {
        private string m_GemEffect;
        private double m_GemQuality = 1.0;
        private int m_Tier = 1;
        private string m_MetalName = "Железо";
        private bool m_HasResonance = false;

        [CommandProperty(AccessLevel.GameMaster)]
        public string GemEffect
        {
            get => m_GemEffect;
            set { m_GemEffect = value; UpdateGemNameAndTier(); InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public double GemQuality
        {
            get => m_GemQuality;
            set { m_GemQuality = value; UpdateGemNameAndTier(); InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int Tier
        {
            get => m_Tier;
            set { m_Tier = Math.Max(1, Math.Min(4, value)); UpdateGemNameAndTier(); InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string MetalName
        {
            get => m_MetalName;
            set { m_MetalName = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public bool HasResonance
        {
            get => m_HasResonance;
            set { m_HasResonance = value; InvalidateProperties(); }
        }

        [Constructable]
        public JewelryGem(string gemEffect, double quality, int itemID, int hue, int tier = 1, string metalName = "Железо", bool hasResonance = false) : base(itemID)
        {
            Weight = 0.1;
            m_GemEffect = gemEffect;
            m_GemQuality = quality;
            m_Tier = Math.Max(1, Math.Min(4, tier));
            m_MetalName = metalName ?? "Железо";
            m_HasResonance = hasResonance;
            Hue = hue;

            UpdateGemNameAndTier();
        }

        private void UpdateGemNameAndTier()
        {
            string romanTier = m_Tier == 4 ? "[Тир IV]" :
                               m_Tier == 3 ? "[Тир III]" :
                               m_Tier == 2 ? "[Тир II]" : "[Тир I]";

            string qualityPrefix = "Обычный";
            if (m_GemQuality >= 3.0) qualityPrefix = "Легендарный";
            else if (m_GemQuality >= 2.0) qualityPrefix = "Совершенный";
            else if (m_GemQuality >= 1.5) qualityPrefix = "Безупречный";
            else if (m_GemQuality < 1.0) qualityPrefix = "Треснувший";

            Name = $"{romanTier} {qualityPrefix} {GetGemBaseName(m_GemEffect)}";
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);

            int percent = (int)Math.Round(m_GemQuality * 100);
            list.Add($"Чистота и сила огранки: {percent}%");

            if (m_HasResonance)
                list.Add(1060658, $"<BASEFONT COLOR=#00FF7F>Оправа\t{m_MetalName} [Магический Резонанс]<BASEFONT COLOR=#FFFFFF>");
            else
                list.Add(1060658, $"Оправа\t{m_MetalName}");

            list.Add(0x35, $"Эффект: {GetGemBonusDescription(m_GemEffect, m_GemQuality)}");

            if (m_Tier < 4)
                list.Add(1060659, $"Синтез\tСоберите 3 шт. для улучшения до Тира {m_Tier + 1}");
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001);
                return;
            }

            SocketChisel chisel = from.Backpack.FindItemByType<SocketChisel>();
            if (chisel == null || chisel.Deleted || chisel.UsesRemaining <= 0)
            {
                from.SendMessage(0x22, "Для инкрустации этого камня вам необходимо иметь в рюкзаке Ювелирное зубило кузнеца (SocketChisel) и стоять у кузницы.");
                return;
            }

            from.SendMessage(0x59, $"Выберите оружие, броню или украшение в рюкзаке, чтобы вставить [{Name}]:");
            from.Target = new SocketChisel.SelectEquipmentTarget(chisel, this);
        }

        private string GetGemBaseName(string effect)
        {
            switch (effect)
            {
                case "sapphire": return "Сапфир Разума";
                case "emerald": return "Изумруд Точности";
                case "diamond": return "Алмаз Защиты";
                case "citrine": return "Цитрин Выносливости";
                case "amber": return "Янтарь Снабжения";
                case "ruby": return "Рубин Урона";
                case "amethyst": return "Аметист Экономии";
                case "tourmaline": return "Турмалин Скорости";
                case "starsapphire": return "Звёздный Сапфир Жизни";
                case "perfectemerald": return "Совершенный Изумруд Регенерации";
                case "darksapphire": return "Тёмный Сапфир Потока";
                case "bluediamond": return "Голубой Алмаз Времени";
                case "turquoise": return "Бирюза Грома";
                case "ecrucitrine": return "Экру-Цитрин Знахаря";
                case "whitepearl": return "Белая Жемчужина Стремительности";
                case "brilliantamber": return "Сияющий Янтарь Чародея";
                case "vamp_shard": return "Осколок Вампиризма";
                case "firerubyslayer": return "Огненный Рубин Истребителя";
                case "physical_resist": return "Жемчужина Физической Стойкости";
                case "fire_resist": return "Огненный Рубин Стойкости";
                case "cold_resist": return "Сапфир Ледяной Стойкости";
                case "poison_resist": return "Изумруд Ядовитой Стойкости";
                case "energy_resist": return "Бирюза Энергетической Стойкости";
                default: return "Драгоценный Камень";
            }
        }

        private string GetGemBonusDescription(string effect, double quality)
        {
            switch (effect)
            {
                case "sapphire": return $"+{(int)Math.Round(8.0 * quality)} Макс. Мана (Mana)";
                case "emerald": return $"+{(int)Math.Round(5.0 * quality)}% HCI (Шанс попадания)";
                case "diamond": return $"+{(int)Math.Round(5.0 * quality)}% DCI (Шанс защиты)";
                case "citrine": return $"+{(int)Math.Round(5.0 * quality)} Стамина-Реген и +{(int)Math.Round(30.0 * quality)} Luck";
                case "amber": return $"+{(int)Math.Round(10.0 * quality)}% LRC (Экономия реагентов)";
                case "ruby": return $"+{(int)Math.Round(15.0 * quality)}% DI (Увеличение урона)";
                case "amethyst": return $"-{(int)Math.Round(5.0 * quality)}% LMC (Снижение расхода маны)";
                case "tourmaline": return $"+{(int)Math.Round(5.0 * quality)}% SSI (Скорость атаки)";
                case "starsapphire": return $"+{(int)Math.Round(8.0 * quality)} Макс. Здоровье (Hits)";
                case "perfectemerald": return $"+{(int)Math.Round(3.0 * quality)} ХП-Реген (Regen Hits)";
                case "darksapphire": return $"+{(int)Math.Round(3.0 * quality)} Мана-Реген (Regen Mana)";
                case "bluediamond": return $"+{(int)Math.Round(1.0 * quality)} Faster Casting (FC)";
                case "turquoise": return $"+{(int)Math.Round(35.0 * quality)}% Шанс удара молнией (или +SDI)";
                case "ecrucitrine": return $"+{(int)Math.Round(50.0 * quality)}% Усиление лечебных зелий";
                case "whitepearl": return $"+{(int)Math.Round(10.0 * quality)}% SSI (Высшая скорость атаки)";
                case "brilliantamber": return $"+{(int)Math.Round(1.0 * quality)} FCR и +{(int)Math.Round(10.0 * quality)}% SDI (Урон заклинаний)";
                case "vamp_shard": return $"+{(int)Math.Round(20.0 * quality)}% Вампиризм (или ХП-Реген)";
                case "firerubyslayer": return $"+{(int)Math.Round(20.0 * quality)}% DI (Урон) и +{(int)Math.Round(10.0 * quality)}% HCI (Точность)";
                case "physical_resist": return $"+{(int)Math.Max(1, Math.Round(4.0 * quality))}% Физический резист";
                case "fire_resist": return $"+{(int)Math.Max(1, Math.Round(4.0 * quality))}% Огненный резист";
                case "cold_resist": return $"+{(int)Math.Max(1, Math.Round(4.0 * quality))}% Резист холода";
                case "poison_resist": return $"+{(int)Math.Max(1, Math.Round(4.0 * quality))}% Ядовитый резист";
                case "energy_resist": return $"+{(int)Math.Max(1, Math.Round(4.0 * quality))}% Энергетический резист";
                default: return "Магический резонанс не настроен";
            }
        }

        public JewelryGem(Serial serial) : base(serial) { }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(1); // Версия 1 с поддержкой тиров и оправы
            writer.Write(m_GemEffect);
            writer.Write(m_GemQuality);
            writer.Write(m_Tier);
            writer.Write(m_MetalName);
            writer.Write(m_HasResonance);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_GemEffect = reader.ReadString();
            m_GemQuality = reader.ReadDouble();

            if (version >= 1)
            {
                m_Tier = reader.ReadInt();
                m_MetalName = reader.ReadString();
                m_HasResonance = reader.ReadBool();
            }

            UpdateGemNameAndTier();
        }
    }
}
