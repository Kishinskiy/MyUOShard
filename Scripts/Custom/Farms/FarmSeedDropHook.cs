using System;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Farms
{
    public static class FarmSeedDropHook
    {
        // Базовый шанс выпадения семечка (0.15 = 15%)
        private const double BaseDropChance = 0.15;

        // Отдельный шанс выпадения для остальных мобов (0.05 = 5%)
        private const double OtherMonsterDropChance = 0.05;

        // Список всех доступных типов семян из вашего мода
        private static readonly Type[] AllSeeds = new Type[]
        {
            typeof(OnionSeed),
            typeof(PotatoSeed),
            typeof(CabbageSeed),
            typeof(CarrotSeed),
            typeof(LettuceSeed),
            typeof(PumpkinSeed),
            typeof(TurnipSeed),
            typeof(GrapesSeed),
            typeof(WatermelonSeed),
            typeof(WheatSeed),
            typeof(AppleSeed),
            typeof(PeachSeed),
            typeof(PearSeed),
            typeof(BananaSeed),
            typeof(LemonSeed),
            typeof(LimeSeed),
            typeof(CoconutSeed),
            typeof(DatesSeed)
        };

        public static void Initialize()
        {
            EventSink.CreatureDeath += OnCreatureDeath;
        }

        private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            if (e.Creature is BaseCreature bc && e.Corpse != null)
            {
                // Не даем лут с призванных существ и питомцев игроков
                if (bc.Summoned || bc.Controlled || bc.IsBonded)
                    return;

                if (CanDropSeeds(bc) && Utility.RandomDouble() < BaseDropChance)
                {
                    Item seed = CreateRandomSeed(bc);
                    if (seed != null)
                    {
                        e.Corpse.DropItem(seed);
                    }
                }
            }
        }

        private static bool CanDropSeeds(BaseCreature bc)
        {
            // Исключаем нежить и элементалей по названию класса
            string typeName = bc.GetType().Name;
            if (typeName.Contains("Elemental") ||
                typeName.Contains("Skeleton") ||
                typeName.Contains("Zombie") ||
                typeName.Contains("Lich") ||
                typeName.Contains("Ghost") ||
                typeName.Contains("Wraith") ||
                typeName.Contains("Spectre") ||
                typeName.Contains("Shade") ||
                typeName.Contains("Ghoul") ||
                typeName.Contains("Mummy"))
            {
                return false;
            }

            return true;
        }

        private static Item CreateRandomSeed(BaseCreature bc)
        {
            // Тематический дроп для растительных и болотных монстров (падает по 2-3 семечка)
            string typeName = bc.GetType().Name;
            if (typeName == "Reaper" || typeName == "Corpser" || typeName == "BogThing" || typeName == "Bogling")
            {
                Item multiSeed = Loot.Construct(AllSeeds[Utility.Random(AllSeeds.Length)]);
                if (multiSeed != null)
                    multiSeed.Amount = Utility.RandomMinMax(2, 3);
                return multiSeed;
            }

            // 2. Категория всех остальных подходящих мобов (со своим отдельным шансом)
            if (Utility.RandomDouble() < OtherMonsterDropChance)
            {
                Type randomType = AllSeeds[Utility.Random(AllSeeds.Length)];
                return Loot.Construct(randomType);
            }
            return null;
        }
    }
}
