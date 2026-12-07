using System;
using Server;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Custom.Shipbuilding
{
    public static class ShipbuildingCraftMod
    {
        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.FromSeconds(1.5), RegisterRecipes);
        }

        private static void RegisterRecipes()
        {
            CraftSystem cs = DefCarpentry.CraftSystem;
            if (cs == null)
                return;

            // Регистрируем в категорию "Other" (1044294) или создаём новую вкладку "Судостроение"
            string category = "Судостроение";

            // 1. Закладка малого шлюпа
            int idx1 = cs.AddCraft(
                typeof(SmallShipyardDeed),
                category,
                "Закладка верфи: Малый шлюп",
                60.0,
                85.0,
                typeof(Log),
                1044041,
                50,
                1044351
            );
            cs.AddRes(idx1, typeof(CraftNails), "Железные гвозди", 10, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx1, typeof(BlankScroll), "Чистый свиток", 1, "Требуется чистый свиток для чертежа.");
            ForceNonExceptional(cs, idx1);

            // 2. Закладка среднего корабля
            int idx2 = cs.AddCraft(
                typeof(MediumShipyardDeed),
                category,
                "Закладка верфи: Средний корабль",
                75.0,
                100.0,
                typeof(Log),
                1044041,
                100,
                1044351
            );
            cs.AddRes(idx2, typeof(CraftNails), "Железные гвозди", 20, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx2, typeof(BlankScroll), "Чистый свиток", 2, "Требуются чистые свитки для чертежа.");
            ForceNonExceptional(cs, idx2);

            // 3. Закладка большого дракара
            int idx3 = cs.AddCraft(
                typeof(LargeDragonShipyardDeed),
                category,
                "Закладка верфи: Большой дракар",
                90.0,
                115.0,
                typeof(Log),
                1044041,
                200,
                1044351
            );
            cs.AddRes(idx3, typeof(CraftNails), "Железные гвозди", 40, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx3, typeof(BlankScroll), "Чистый свиток", 5, "Требуются чистые свитки для чертежа.");
            ForceNonExceptional(cs, idx3);
            
            // 4. Закладка орочьего галеона
            int idx4 = cs.AddCraft(
	            typeof(OrcishGalleonShipyardDeed),
	            category,
	            "Закладка верфи: Орочий галеон",
	            100.0,
	            120.0,
	            typeof(Log),
	            1044041,
	            300,
	            1044351
            );
            cs.AddRes(idx4, typeof(CraftNails), "Железные гвозди", 60, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx4, typeof(BlankScroll), "Чистый свиток", 8, "Требуются чистые свитки для чертежа.");
            ForceNonExceptional(cs, idx4);

            // 5. Закладка гаргульского галеона
            int idx5 = cs.AddCraft(
	            typeof(GargishGalleonShipyardDeed),
	            category,
	            "Закладка верфи: Гаргульский галеон",
	            105.0,
	            120.0,
	            typeof(Log),
	            1044041,
	            400,
	            1044351
            );
            cs.AddRes(idx5, typeof(CraftNails), "Железные гвозди", 80, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx5, typeof(BlankScroll), "Чистый свиток", 10, "Требуются чистые свитки для чертежа.");
            ForceNonExceptional(cs, idx5);

            // 6. Закладка галеона Токуно
            int idx6 = cs.AddCraft(
	            typeof(TokunoGalleonShipyardDeed),
	            category,
	            "Закладка верфи: Галеон Токуно",
	            110.0,
	            120.0,
	            typeof(Log),
	            1044041,
	            500,
	            1044351
            );
            cs.AddRes(idx6, typeof(CraftNails), "Железные гвозди", 100, "Недостаточно гвоздей для разметки стапеля.");
            cs.AddRes(idx6, typeof(BlankScroll), "Чистый свиток", 15, "Требуются чистые свитки для чертежа.");
            ForceNonExceptional(cs, idx6);

        }

        private static void ForceNonExceptional(CraftSystem cs, int index)
        {
            CraftItem item = cs.CraftItems.GetAt(index);
            if (item != null)
                item.ForceNonExceptional = true;
        }
    }
}
