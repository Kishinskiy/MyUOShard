using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VirtueQuests
{
    public class AncientLoreTome : Item
    {
        private bool m_IsDecoded;
        private string m_LoreTitle;
        private string m_LoreText;
        private Timer m_StudyTimer;
        private readonly List<string> m_UnlockedEntries = new List<string>();

        [CommandProperty(AccessLevel.GameMaster)]
        public bool IsDecoded
        {
            get => m_IsDecoded;
            set { m_IsDecoded = value; UpdateAppearance(); InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreText
        {
            get => m_LoreText;
            set { m_LoreText = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreTitle
        {
            get => m_LoreTitle;
            set { m_LoreTitle = value; InvalidateProperties(); }
        }

        /// <summary>
        /// Количество открытых свитками записей (не считая основного текста фолианта).
        /// </summary>
        public int UnlockedEntryCount => m_UnlockedEntries.Count;

        public List<string> GetUnlockedEntries()
        {
            return new List<string>(m_UnlockedEntries);
        }

        public bool HasEntry(string entryId)
        {
            if (string.IsNullOrEmpty(entryId))
                return false;

            for (int i = 0; i < m_UnlockedEntries.Count; i++)
            {
                if (string.Equals(m_UnlockedEntries[i], entryId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Добавляет в фолиант запись из реестра AncientLoreEntries.
        /// Возвращает false, если запись неизвестна или уже открыта.
        /// </summary>
        public bool UnlockEntry(string entryId)
        {
            if (!AncientLoreEntries.Contains(entryId) || HasEntry(entryId))
                return false;

            m_UnlockedEntries.Add(entryId);
            InvalidateProperties();
            return true;
        }

        public static AncientLoreTome FindInPack(Mobile from)
        {
            if (from == null || from.Backpack == null)
                return null;

            return from.Backpack.FindItemByType<AncientLoreTome>();
        }

        [Constructable]
        public AncientLoreTome() : base(0x2254) // Графика древнего фолианта
        {
            Weight = 2.0;
            UpdateAppearance();
        }

        public AncientLoreTome(Serial serial) : base(serial)
        {
        }

        private void UpdateAppearance()
        {
            if (m_IsDecoded)
            {
                Name = "Расшифрованный фолиант древних знаний";
                Hue = 1153; // Светло-голубой/магический оттенок изученной книги
            }
            else
            {
                Name = "Древний неизученный фолиант";
                Hue = 2418; // Старый бронзовый/пыльный оттенок
            }
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);

            if (m_IsDecoded)
            {
                list.Add(1060658, "Статус\tРасшифрован (Готов к чтению)");
                if (!string.IsNullOrEmpty(m_LoreTitle))
                    list.Add(1060659, "Раздел\t{0}", m_LoreTitle);
            }
            else
            {
                list.Add(1060658, "Статус\tЗапечатан древними рунами");
                list.Add(1060659, "Требование\tEvaluating Intelligence (от 40.0)");
            }

            if (m_UnlockedEntries.Count > 0)
                list.Add(1060658, "Открыто записей\t{0}", m_UnlockedEntries.Count);
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // Книга должна находиться в вашем рюкзаке.
                return;
            }

            // Если книга уже изучена или в неё добавлены записи — открываем оглавление.
            if (m_IsDecoded || m_UnlockedEntries.Count > 0)
            {
                from.PlaySound(0x55); // Звук перелистывания страниц
                from.CloseGump(typeof(AncientLoreTomeGump));
                from.SendGump(new AncientLoreTomeGump(this, from));
                return;
            }

            // Если еще не изучена — запускаем процесс расшифровки
            StartStudying(from);
        }

        public void StartStudying(Mobile from)
        {
            if (m_StudyTimer != null && m_StudyTimer.Running)
            {
                from.SendMessage(0x22, "Вы уже сосредоточены на изучении этой книги!");
                return;
            }

            double evalSkill = from.Skills[SkillName.EvalInt].Value;

            if (evalSkill < 40.0)
            {
                from.SendMessage(0x22, "Ваш навык Evaluating Intelligence слишком низок (требуется минимум 40.0), чтобы понять эти руны.");
                return;
            }

            // Расчет скорости изучения: от 12 секунд (на 40 навыка) до 3 секунд (на 120 навыка)
            double delaySeconds = Math.Max(3.0, 15.0 - (evalSkill / 10.0));

            from.SendMessage(0x35, $"Вы начинаете расшифровывать древние символы... (Время изучения: {delaySeconds:F1} сек.)");
            from.PlaySound(0x249);
            from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);

            // Запускаем таймер исследования
            m_StudyTimer = Timer.DelayCall(TimeSpan.FromSeconds(delaySeconds), () => CompleteStudy(from));
        }

        private void CompleteStudy(Mobile from)
        {
            m_StudyTimer = null;

            if (from == null || from.Deleted || !from.Alive || Deleted)
                return;

            if (!IsChildOf(from.Backpack))
            {
                from.SendMessage(0x22, "Вы прервали изучение, убрав книгу из рюкзака.");
                return;
            }

            double evalSkill = from.Skills[SkillName.EvalInt].Value;

            // Прокачка навыка EvalInt при попытке изучения
            from.CheckSkill(SkillName.EvalInt, 40.0, 120.0);

            // Расчет шанса успеха: 25% на 40 навыка -> 65% на 100 навыка -> 85% на 120 навыка
            double successChance = Math.Max(0.20, Math.Min(0.90, (evalSkill - 15.0) / 120.0));

            if (Utility.RandomDouble() <= successChance)
            {
                // Получаем текст из вашего VirtueLoreResearchMod
                string fullLore = VirtueLoreResearchMod.GetSeparatedLoreMessage(evalSkill);

                // Выделяем заголовок из первой строки для красивого отображения
                int lineBreak = fullLore.IndexOf('\n');
                m_LoreTitle = lineBreak > 0 ? fullLore.Substring(0, lineBreak).Trim() : "Тайное знание";
                m_LoreText = fullLore;
                m_IsDecoded = true;

                UpdateAppearance();
                InvalidateProperties();

                from.PlaySound(0x1F7);
                from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
                from.SendMessage(0x44, $"Успех! Вы расшифровали фолиант (Шанс был: {(successChance * 100):F0}%).");

                // Сразу открываем расшифрованную книгу
                from.CloseGump(typeof(AncientLoreTomeGump));
                from.SendGump(new AncientLoreTomeGump(this, from, AncientLoreTomeGump.CoreEntryId));
            }
            else
            {
                from.PlaySound(0x5C); // Звук неудачи (fizzle)
                from.SendMessage(0x22, $"Вам не удалось сложить смысл рун воедино. Попробуйте снова (Шанс успеха: {(successChance * 100):F0}%).");
            }
        }

        public override void OnDelete()
        {
            if (m_StudyTimer != null)
            {
                m_StudyTimer.Stop();
                m_StudyTimer = null;
            }

            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(1);

            writer.Write(m_IsDecoded);
            writer.Write(m_LoreTitle);
            writer.Write(m_LoreText);

            writer.Write(m_UnlockedEntries.Count);
            for (int i = 0; i < m_UnlockedEntries.Count; i++)
                writer.Write(m_UnlockedEntries[i]);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_IsDecoded = reader.ReadBool();
            m_LoreTitle = reader.ReadString();
            m_LoreText = reader.ReadString();

            if (version >= 1)
            {
                int count = reader.ReadInt();
                for (int i = 0; i < count; i++)
                {
                    string id = reader.ReadString();

                    if (AncientLoreEntries.Contains(id) && !HasEntry(id))
                        m_UnlockedEntries.Add(id);
                }
            }

            UpdateAppearance();
        }
    }
}
