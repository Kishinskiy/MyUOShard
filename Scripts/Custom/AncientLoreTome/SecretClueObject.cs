using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Custom.VirtueQuests;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Универсальная улика окружения. Может прикидываться надгробием,
    /// шкафом, урной или статуей. Успешное расследование выдаёт свиток
    /// для AncientLoreTome и (если настроено) открывает тайный проход.
    /// </summary>
    public class SecretClueObject : Item, IInvestigatable
    {
        public static readonly List<SecretClueObject> Instances = new List<SecretClueObject>();

        private static readonly double DefaultRequiredSkill = Config.Get("AncientLoreTome.ClueRequiredSkill", 60.0);
        private static readonly TimeSpan DefaultCooldown = TimeSpan.FromMinutes(Config.Get("AncientLoreTome.ClueCooldownMinutes", 15.0));

        private double m_RequiredSkill;
        private string m_ClueId;
        private string m_ClueText;
        private string m_LoreEntryId;
        private string m_PrerequisiteLoreEntryId;
        private Point3D m_SecretDestination;
        private Map m_SecretMap;
        private TimeSpan m_Cooldown;
        private bool m_PassageOpen;

        // Время, когда игрок снова сможет забрать свиток с этой улики.
        private Dictionary<Serial, DateTime> m_PlayerCooldowns = new Dictionary<Serial, DateTime>();

        [CommandProperty(AccessLevel.GameMaster)]
        public double RequiredSkill
        {
            get => m_RequiredSkill;
            set => m_RequiredSkill = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string ClueId
        {
            get => m_ClueId;
            set => m_ClueId = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string ClueText
        {
            get => m_ClueText;
            set => m_ClueText = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreEntryId
        {
            get => m_LoreEntryId;
            set => m_LoreEntryId = value;
        }

        /// <summary>
        /// Запись, которая уже должна быть в фолианте, иначе улика не поддаётся.
        /// </summary>
        [CommandProperty(AccessLevel.GameMaster)]
        public string PrerequisiteLoreEntryId
        {
            get => m_PrerequisiteLoreEntryId;
            set => m_PrerequisiteLoreEntryId = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D SecretDestination
        {
            get => m_SecretDestination;
            set => m_SecretDestination = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Map SecretMap
        {
            get => m_SecretMap;
            set => m_SecretMap = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public TimeSpan Cooldown
        {
            get => m_Cooldown;
            set => m_Cooldown = value;
        }

        [Constructable]
        public SecretClueObject()
            : base(0x1165) // По умолчанию ID надгробия
        {
            Name = "древнее треснувшее надгробие";
            Movable = false;
            m_RequiredSkill = DefaultRequiredSkill;
            m_ClueText = "Вы замечаете свежие царапины у основания плиты. Нажав на скрытый выступ, вы слышите скрежет механизма!";
            m_Cooldown = DefaultCooldown;
            m_ClueId = string.Empty;
            m_LoreEntryId = string.Empty;
            m_PrerequisiteLoreEntryId = string.Empty;

            Instances.Add(this);
        }

        public SecretClueObject(Serial serial)
            : base(serial)
        {
        }

        public void OnInvestigate(Mobile from, SkillName skillUsed)
        {
            if (from == null || from.Deleted || Deleted || from.Map == null)
                return;

            if (!from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            double skillValue = from.Skills[skillUsed].Value;

            if (skillValue < m_RequiredSkill)
            {
                from.SendMessage(0x22, "Вы осмотрели объект, но ваших знаний недостаточно, чтобы заметить детали.");
                return;
            }

            if (!string.IsNullOrEmpty(m_PrerequisiteLoreEntryId))
            {
                AncientLoreTome tome = AncientLoreTome.FindInPack(from);

                if (tome == null || !tome.HasEntry(m_PrerequisiteLoreEntryId))
                {
                    from.SendMessage(0x22, "Руны слишком древни. Сначала соберите больше знаний в свой фолиант.");
                    return;
                }
            }

            if (!from.CheckSkill(skillUsed, m_RequiredSkill - 15.0, m_RequiredSkill + 15.0))
            {
                from.SendMessage(0x3B2, "Вам не удалось найти ничего необычного. Попробуйте еще раз.");
                return;
            }

            // Успешное расследование
            if (!string.IsNullOrEmpty(m_ClueText))
                from.SendMessage(0x59, m_ClueText);

            from.PlaySound(0x249); // Звук шелеста/механизма
            from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);

            GiveLoreScrollIfReady(from);

            if (m_SecretDestination != Point3D.Zero && !m_PassageOpen)
                OpenSecretPassage(from);

            AncientLoreQuestHelper.NotifyInvestigated(from, this);
        }

        private void GiveLoreScrollIfReady(Mobile from)
        {
            if (string.IsNullOrEmpty(m_LoreEntryId))
                return;

            DateTime now = DateTime.UtcNow;

            if (m_PlayerCooldowns.TryGetValue(from.Serial, out DateTime nextAvailable))
            {
                if (now < nextAvailable)
                {
                    from.SendMessage(0x3B2, "Тайник со свитком пуст — вы уже забирали эту запись недавно.");
                    return;
                }

                m_PlayerCooldowns.Remove(from.Serial);
            }

            AncientLoreTome tome = AncientLoreTome.FindInPack(from);

            if (tome != null && tome.HasEntry(m_LoreEntryId))
            {
                from.SendMessage(0x3B2, "Эта запись уже открыта в вашем фолианте.");
                return;
            }

            if (!AncientLoreEntries.Contains(m_LoreEntryId))
            {
                from.SendMessage(0x22, "Запись на этом тайнике не поддаётся расшифровке.");
                return;
            }

            Item scroll = new AncientLoreClueScroll(m_LoreEntryId);

            if (from.AddToBackpack(scroll))
            {
                m_PlayerCooldowns[from.Serial] = now + m_Cooldown;
                from.SendMessage(0x44, "Вы извлекли из тайника древний свиток знаний!");
            }
            else
            {
                scroll.Delete();
                from.SendMessage(0x22, "В вашем рюкзаке недостаточно места для свитка.");
            }
        }

        private void OpenSecretPassage(Mobile from)
        {
            if (Map == null)
                return;

            m_PassageOpen = true;

            Map targetMap = m_SecretMap ?? Map;
            SecretPassageEntrance entrance = new SecretPassageEntrance(m_SecretDestination, targetMap);
            entrance.MoveToWorld(new Point3D(X, Y + 1, Z), Map);

            Effects.PlaySound(Location, Map, 0x1F8);
            PublicOverheadMessage(MessageType.Regular, 0x3B2, false, "*Плита со скрежетом отъезжает в сторону, открывая лаз вниз*");

            Timer.DelayCall(TimeSpan.FromSeconds(20.0), () =>
            {
                if (entrance != null && !entrance.Deleted)
                    entrance.Delete();

                m_PassageOpen = false;
            });
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version

            writer.Write(m_RequiredSkill);
            writer.Write(m_ClueId);
            writer.Write(m_ClueText);
            writer.Write(m_LoreEntryId);
            writer.Write(m_PrerequisiteLoreEntryId);
            writer.Write(m_SecretDestination);
            writer.Write(m_SecretMap);
            writer.Write(m_Cooldown);

            writer.Write(m_PlayerCooldowns.Count);

            foreach (KeyValuePair<Serial, DateTime> kvp in m_PlayerCooldowns)
            {
                writer.Write(kvp.Key);
                writer.Write(kvp.Value);
            }
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_RequiredSkill = reader.ReadDouble();
            m_ClueId = reader.ReadString();
            m_ClueText = reader.ReadString();
            m_LoreEntryId = reader.ReadString();
            m_PrerequisiteLoreEntryId = reader.ReadString();
            m_SecretDestination = reader.ReadPoint3D();
            m_SecretMap = reader.ReadMap();
            m_Cooldown = reader.ReadTimeSpan();

            int count = reader.ReadInt();
            m_PlayerCooldowns = new Dictionary<Serial, DateTime>(count);

            for (int i = 0; i < count; i++)
            {
                Serial serial = (Serial)reader.ReadInt();
                DateTime available = reader.ReadDateTime();

                if (DateTime.UtcNow < available)
                    m_PlayerCooldowns[serial] = available;
            }

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }
}
