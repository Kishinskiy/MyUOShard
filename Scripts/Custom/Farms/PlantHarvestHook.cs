using System;
using System.Collections.Generic;
using System.Reflection;
using Server.Engines.Plants;
using Server.Items;

namespace Server.Custom.Farms
{
    internal static class PlantHarvestHook
    {
        [CallPriority(Int32.MinValue)]
        public static void Configure()
        {
            RegisterAllCustomResources();
        }

        private static void RegisterAllCustomResources()
        {
            FieldInfo field = typeof(PlantResourceInfo).GetField("m_ResourceList", BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null)
            {
                Console.WriteLine("[PlantHarvestHook] Ошибка: поле m_ResourceList не найдено в PlantResourceInfo.");
                return;
            }

            PlantResourceInfo[] oldList = field.GetValue(null) as PlantResourceInfo[];
            if (oldList == null)
                return;

            List<PlantResourceInfo> newList = new List<PlantResourceInfo>(oldList);

            // Добавляем все 18 кастомных культур (тип растения, оттенок, тип собираемого ресурса)
            AddEntry(newList, CustomPlantTypes.Onion, typeof(Onion));
            AddEntry(newList, CustomPlantTypes.Potato, typeof(Potato)); // Если класса Potato нет, замените на typeof(Onion) или создайте класс Potato
            AddEntry(newList, CustomPlantTypes.Cabbage, typeof(Cabbage));
            AddEntry(newList, CustomPlantTypes.Carrot, typeof(Carrot));
            AddEntry(newList, CustomPlantTypes.Lettuce, typeof(Lettuce));
            AddEntry(newList, CustomPlantTypes.Pumpkin, typeof(Pumpkin));
            AddEntry(newList, CustomPlantTypes.Turnip, typeof(Turnip));
            AddEntry(newList, CustomPlantTypes.Grapes, typeof(Grapes));
            AddEntry(newList, CustomPlantTypes.Watermelon, typeof(Watermelon));
            AddEntry(newList, CustomPlantTypes.Wheat, typeof(WheatSheaf));
            AddEntry(newList, CustomPlantTypes.Apple, typeof(Apple));
            AddEntry(newList, CustomPlantTypes.Peach, typeof(Peach));
            AddEntry(newList, CustomPlantTypes.Pear, typeof(Pear));
            AddEntry(newList, CustomPlantTypes.Banana, typeof(Banana));
            AddEntry(newList, CustomPlantTypes.Lemon, typeof(Lemon));
            AddEntry(newList, CustomPlantTypes.Lime, typeof(Lime));
            AddEntry(newList, CustomPlantTypes.Coconut, typeof(Coconut));
            AddEntry(newList, CustomPlantTypes.Dates, typeof(Dates));

            field.SetValue(null, newList.ToArray());
        }

        private static void AddEntry(List<PlantResourceInfo> list, PlantType plantType, Type resourceType)
        {
            PlantResourceInfo entry = (PlantResourceInfo)Activator.CreateInstance(
                typeof(PlantResourceInfo),
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                null,
                new object[] { plantType, PlantHue.Plain, resourceType },
                null
            );

            if (entry != null)
            {
                list.Add(entry);
            }
        }
    }

    public class Potato : Food
    {
        [Constructable]
        public Potato() : this(1) { }
    
        [Constructable]
        public Potato(int amount) : base(amount, 0x1814)
        {
            Name = "Potato";
            Weight = 1.0;
            FillFactor = 2;
        }
    
        public Potato(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); reader.ReadInt(); }
    }
}
