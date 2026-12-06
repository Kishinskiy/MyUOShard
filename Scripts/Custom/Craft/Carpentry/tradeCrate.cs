using System;
using Server;
using Server.Engines.Craft;
using Server.Items;
using Server.Custom.Farms;


namespace Server.Items{
    public abstract class BaseTradeCrate : Container
    {
        public abstract int MaxCapacity { get; }

        public BaseTradeCrate(int itemID) : base(itemID)
        {
            Weight = 5.0;
        }

        public BaseTradeCrate(Serial serial) : base(serial)
        {
        }

        public override int DefaultMaxWeight => 1600;
        public override int DefaultMaxItems => MaxCapacity;

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);
            list.Add(1060658, $"Вместимость\t{TotalItems} / {MaxCapacity} шт.");
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            reader.ReadInt();
        }
    }

    public class SmallTradeCrate : BaseTradeCrate
    {
        public override int MaxCapacity => 50;

        [Constructable]
        public SmallTradeCrate() : base(0x0E3F)
        {
            Name = "Малый торговый ящик (50 шт.)";
        }

        public SmallTradeCrate(Serial serial) : base(serial)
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
            reader.ReadInt();
        }
    }

    public class MediumTradeCrate : BaseTradeCrate
    {
        public override int MaxCapacity => 100;

        [Constructable]
        public MediumTradeCrate() : base(0x0E3D)
        {
            Name = "Средний торговый ящик (100 шт.)";
        }

        public MediumTradeCrate(Serial serial) : base(serial)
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
            reader.ReadInt();
        }
    }

    public class LargeTradeCrate : BaseTradeCrate
    {
        public override int MaxCapacity => 200;

        [Constructable]
        public LargeTradeCrate() : base(0x0E3C)
        {
            Name = "Большой торговый ящик (200 шт.)";
        }

        public LargeTradeCrate(Serial serial) : base(serial)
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
            reader.ReadInt();
        }
    }
}