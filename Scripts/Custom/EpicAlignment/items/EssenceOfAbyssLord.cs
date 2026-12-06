using System;
using Server;
using Server.Engines.Quests;
using Server.Items;

namespace Server.Custom.EpicAlignment
{
    public class EssenceOfAbyssLord : BaseQuestItem
    {
        // public override Type[] Quests => new Type[] { typeof(DeliverHeartQuest) }; //TODO: при получении предмета активируется квест.
        public override int Lifespan => 0;

        [Constructable]
        public EssenceOfAbyssLord() : base(0x1F1C)
        {
            Name = "Сердце Малкора: Эссенция Бездны";
            Hue = 1175;
            Weight = 1.0;
            LootType = LootType.Blessed;
        }

        public EssenceOfAbyssLord(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
