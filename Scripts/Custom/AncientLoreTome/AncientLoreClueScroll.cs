using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Custom.VirtueQuests;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Свиток, найденный при расследовании. При использовании переносит
    /// запись в AncientLoreTome, лежащий в рюкзаке игрока.
    /// </summary>
    public class AncientLoreClueScroll : Item
    {
        private string m_LoreEntryId;

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreEntryId
        {
            get => m_LoreEntryId;
            set => m_LoreEntryId = value;
        }

        [Constructable]
        public AncientLoreClueScroll()
            : this(null)
        {
        }

        [Constructable]
        public AncientLoreClueScroll(string loreId)
            : base(0x14ED)
        {
            Name = "запыленный свиток с тайными записями";
            Hue = 0x482;
            Weight = 1.0;
            m_LoreEntryId = loreId;
        }

        public AncientLoreClueScroll(Serial serial)
            : base(serial)
        {
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);

            AncientLoreEntry entry = AncientLoreEntries.Get(m_LoreEntryId);

            if (entry != null)
                list.Add(1060658, "Запись\t{0}", entry.Title);
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
                return;
            }

            if (string.IsNullOrEmpty(m_LoreEntryId))
            {
                from.SendMessage(0x22, "Руны на этом свитке стёрлись и ничего не сообщают.");
                return;
            }

            AncientLoreTome tome = AncientLoreTome.FindInPack(from);

            if (tome == null)
            {
                from.SendMessage(0x22, "Вам нужен Ancient Lore Tome в рюкзаке, чтобы сохранить эти знания.");
                return;
            }

            if (tome.HasEntry(m_LoreEntryId))
            {
                from.SendMessage(0x3B2, "Эта запись уже открыта в вашем фолианте.");
                Delete();
                return;
            }

            if (!tome.UnlockEntry(m_LoreEntryId))
            {
                from.SendMessage(0x22, "Свиток повреждён, и его знания невозможно восстановить.");
                return;
            }

            from.SendMessage(0x44, "Знания со свитка перенесены в ваш Ancient Lore Tome!");
            from.PlaySound(0x249);
            from.FixedParticles(0x375A, 9, 20, 5016, 2418, 0, EffectLayer.Head);

            AncientLoreQuestHelper.NotifyScrollUnlocked(from, m_LoreEntryId);

            Delete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
            writer.Write(m_LoreEntryId);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_LoreEntryId = reader.ReadString();
        }
    }
}
