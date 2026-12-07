using System;
using Server.Engines.Craft;
using Server.Items;

namespace Server.Custom.Farms
{
    public static class FarmCookingRecipes
    {
        public static void Initialize()
        {
            CraftSystem cooking = DefCooking.CraftSystem;

            if (cooking == null)
                return;

            // Добавляем рецепты в новую вкладку "Seeds"
            // Параметры: (ТипРезультата, НазваниеКатегории, НазваниеРецепта, МинСкилл, МаксСкилл, ТипРесурса, НазваниеРесурса, КолВоРесурса, СообщениеПриНехватке)
            AddSeedRecipe(cooking, typeof(OnionSeed), "Seeds", "Onion Seed", 0.0, 25.0, typeof(Onion), "Onion", 1, "You need an onion.");
            AddSeedRecipe(cooking, typeof(CabbageSeed), "Seeds", "Cabbage Seed", 0.0, 25.0, typeof(Cabbage), "Cabbage", 1, "You need a cabbage.");
            AddSeedRecipe(cooking, typeof(CarrotSeed), "Seeds", "Carrot Seed", 0.0, 25.0, typeof(Carrot), "Carrot", 1, "You need a carrot.");
            AddSeedRecipe(cooking, typeof(LettuceSeed), "Seeds", "Lettuce Seed", 0.0, 25.0, typeof(Lettuce), "Lettuce", 1, "You need lettuce.");
            AddSeedRecipe(cooking, typeof(PumpkinSeed), "Seeds", "Pumpkin Seed", 0.0, 25.0, typeof(Pumpkin), "Pumpkin", 1, "You need a pumpkin.");
            AddSeedRecipe(cooking, typeof(TurnipSeed), "Seeds", "Turnip Seed", 0.0, 25.0, typeof(Turnip), "Turnip", 1, "You need a turnip.");
            AddSeedRecipe(cooking, typeof(GrapesSeed), "Seeds", "Grapes Seed", 0.0, 25.0, typeof(Grapes), "Grapes", 1, "You need grapes.");
            AddSeedRecipe(cooking, typeof(WatermelonSeed), "Seeds", "Watermelon Seed", 0.0, 25.0, typeof(Watermelon), "Watermelon", 1, "You need a watermelon.");
            AddSeedRecipe(cooking, typeof(WheatSeed), "Seeds", "Wheat Seed", 0.0, 25.0, typeof(WheatSheaf), "Wheat Sheaf", 1, "You need a wheat sheaf.");
            AddSeedRecipe(cooking, typeof(AppleSeed), "Seeds", "Apple Seed", 0.0, 25.0, typeof(Apple), "Apple", 1, "You need an apple.");
            AddSeedRecipe(cooking, typeof(PeachSeed), "Seeds", "Peach Seed", 0.0, 25.0, typeof(Peach), "Peach", 1, "You need a peach.");
            AddSeedRecipe(cooking, typeof(PearSeed), "Seeds", "Pear Seed", 0.0, 25.0, typeof(Pear), "Pear", 1, "You need a pear.");
            AddSeedRecipe(cooking, typeof(BananaSeed), "Seeds", "Banana Seed", 0.0, 25.0, typeof(Banana), "Banana", 1, "You need a banana.");
            AddSeedRecipe(cooking, typeof(LemonSeed), "Seeds", "Lemon Seed", 0.0, 25.0, typeof(Lemon), "Lemon", 1, "You need a lemon.");
            AddSeedRecipe(cooking, typeof(LimeSeed), "Seeds", "Lime Seed", 0.0, 25.0, typeof(Lime), "Lime", 1, "You need a lime.");
            AddSeedRecipe(cooking, typeof(CoconutSeed), "Seeds", "Coconut Seed", 0.0, 25.0, typeof(Coconut), "Coconut", 1, "You need a coconut.");
            AddSeedRecipe(cooking, typeof(DatesSeed), "Seeds", "Dates Seed", 0.0, 25.0, typeof(Dates), "Dates", 1, "You need dates.");
        }

        private static void AddSeedRecipe(
            CraftSystem system,
            Type itemType,
            TextDefinition groupName,
            TextDefinition itemName,
            double minSkill,
            double maxSkill,
            Type resourceType,
            TextDefinition resourceName,
            int amount,
            TextDefinition message)
        {
            int index = system.AddCraft(itemType, groupName, itemName, minSkill, maxSkill, resourceType, resourceName, amount, message);
            
            // Если нужно, чтобы при крафте сразу получалось, например, 2 семечки за 1 овощ, раскомментируйте строку ниже:
            // system.CraftItems.GetAt(index).UseAllRes = false;
        }
    }
}
