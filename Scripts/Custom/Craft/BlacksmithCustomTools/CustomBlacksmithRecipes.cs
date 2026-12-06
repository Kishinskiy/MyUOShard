using System;
using Server;
using Server.Engines.Craft;
using Server.Items;
using Server.Mobiles;
using Server.Custom.ItemSockets;

namespace Server.Custom.BlacksmithTools
{
    public enum CustomSmithRecipes
    {
        SocketChisel = 2001,        // Ювелирное зубило кузнеца
        MasterTemperHammer = 2002,  // Молот глубокой закалки
        RunicHammer = 2003          // Рунный кузнечный молот
    }

    // Обёртка над стандартным RunicHammer с пустым конструктором для системы крафта
    public class CraftableVeriteRunicHammer : RunicHammer
    {
        [Constructable]
        public CraftableVeriteRunicHammer() : base(CraftResource.Verite, 15)
        {
            Name = "Рунный кузнечный молот (Verite)";
        }

        public CraftableVeriteRunicHammer(Serial serial) : base(serial)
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

    public static class CustomBlacksmithMod
    {
        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.FromSeconds(1.0), RegisterRecipes);
            EventSink.CreatureDeath += CustomRecipeLoot.OnCreatureDeath;
        }

        private static void RegisterRecipes()
        {
            CraftSystem cs = DefBlacksmithy.CraftSystem;
            if (cs == null)
                return;

            // =========================================================================
            // 1. БАЗОВЫЕ ИНСТРУМЕНТЫ КУЗНЕЦА (Доступны с самого начала игры без рецептов)
            // =========================================================================

            // Железные гвозди (доступны с самого начала игры, 1 слиток = 10 гвоздей)
            int idxNails = cs.AddCraft(
                typeof(CraftNails),
                1011173,               // Категория "Tools" / "Misc"
                "Железные гвозди (10 шт.)",
                0.0,                   // Мин. навык Blacksmithy
                40.0,                  // Макс. навык для прокачки
                typeof(IronIngot),     // Требуемый ресурс
                1044036,               // Локализация "Iron Ingot"
                1,                     // Количество слитков
                1044037                // Сообщение при нехватке слитков
            );
            ForceNonExceptional(cs, idxNails);
            
            cs.AddCraft(
                typeof(Tongs),
                1011173,
                1024028,
                0.0,
                50.0,
                typeof(IronIngot),
                1044036,
                2,
                1044037
            );

            cs.AddCraft(
                typeof(SmithyHammer),
                1011173,
                1025091,
                10.0,
                60.0,
                typeof(IronIngot),
                1044036,
                4,
                1044037
            );

            // =========================================================================
            // 2. МАСТЕРСКИЕ ИНСТРУМЕНТЫ (Упрощенные требования для соло-игры)
            // =========================================================================

            // Ювелирное зубило кузнеца (с 15.0 навыка)
            int idx1 = cs.AddCraft(
                typeof(SocketChisel),
                1011173,
                "Ювелирное зубило кузнеца",
                15.0,
                45.0,
                typeof(IronIngot),
                1044036,
                10,
                1044037
            );
            cs.AddRes(idx1, typeof(Sapphire), 1023857, 1, 1044240);
            cs.AddRecipe(idx1, (int)CustomSmithRecipes.SocketChisel);
            ForceNonExceptional(cs, idx1);

            // Рунный кузнечный молот (с 25.0 навыка)
            int idx3 = cs.AddCraft(
                typeof(CraftableVeriteRunicHammer),
                1011173,
                "Рунный кузнечный молот",
                25.0,
                55.0,
                typeof(BronzeIngot),
                1044026,
                10,
                1044037
            );
            cs.AddRes(idx3, typeof(Ruby), 1023859, 1, 1044240);
            cs.AddRecipe(idx3, (int)CustomSmithRecipes.RunicHammer);
            ForceNonExceptional(cs, idx3);

            // Молот глубокой закалки (с 30.0 навыка)
            int idx2 = cs.AddCraft(
                typeof(MasterTemperHammer),
                1011173,
                "Молот глубокой закалки",
                30.0,
                65.0,
                typeof(GoldIngot),
                1044027,
                10,
                1044037
            );
            cs.AddRes(idx2, typeof(Diamond), 1023878, 1, 1044240);
            cs.AddRecipe(idx2, (int)CustomSmithRecipes.MasterTemperHammer);
            ForceNonExceptional(cs, idx2);
        }

        private static void ForceNonExceptional(CraftSystem cs, int index)
        {
            CraftItem item = cs.CraftItems.GetAt(index);
            if (item != null)
                item.ForceNonExceptional = true;
        }
    }
}
