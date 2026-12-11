using System;
using Server.Mobiles;

namespace Server.Items
{
    public class LorekeeperTitleDeed : BaseRewardTitleDeed
    {
        public override TextDefinition Title => "Хранитель Древних Знаний";

        [Constructable]
        public LorekeeperTitleDeed()
        {
        }

        public LorekeeperTitleDeed(Serial serial)
            : base(serial)
        {
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }
}
