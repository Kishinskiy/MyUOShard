using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Server.Items;

namespace Server.Mobiles
{
    // 1. Расширенный список товаров
    public class CustomSBBanker : SBBanker
    {
        private readonly List<GenericBuyInfo> m_BuyInfo;
        private readonly IShopSellInfo m_SellInfo;

        public CustomSBBanker()
        {
            m_BuyInfo = new List<GenericBuyInfo>(base.BuyInfo);
            AddCustomItems(m_BuyInfo);
            m_SellInfo = base.SellInfo;
        }

        public static void AddCustomItems(List<GenericBuyInfo> buyList)
        {
            // ВАШИ ТОВАРЫ:
            buyList.Add(new GenericBuyInfo(typeof(RecallRune), 25, 20, 0x1F14, 0));
        }

        public override List<GenericBuyInfo> BuyInfo => m_BuyInfo;
        public override IShopSellInfo SellInfo => m_SellInfo;
    }

    // 2. Отдельный класс CustomBanker
    public class CustomBanker : Banker
    {
        private readonly List<SBInfo> m_SBInfos = new List<SBInfo>();
        protected override List<SBInfo> SBInfos => m_SBInfos;

        [Constructable]
        public CustomBanker()
        {
        }

        public override void InitSBInfo()
        {
            m_SBInfos.Add(new CustomSBBanker());
        }

        public CustomBanker(Serial serial) : base(serial)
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

    // 3. Диагностика и инжектор для ванильных Banker
    public class BankerItemInjector
    {
        public static void Initialize()
        {
            EventSink.WorldLoad += () =>
            {
                int found = 0;
                foreach (Mobile m in World.Mobiles.Values)
                {
                    if (m is Banker banker && !(m is CustomBanker))
                    {
                        found++;
                        if (found == 1)
                        {
                            Console.WriteLine($"[DEBUG] Найден банкир: {banker.GetType().FullName}");

                            Type t = banker.GetType();
                            while (t != null && t != typeof(Mobile))
                            {
                                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                                {
                                    if (typeof(IList).IsAssignableFrom(f.FieldType))
                                    {
                                        Console.WriteLine($"[DEBUG] Поле-список в {t.Name}: {f.Name} (Тип: {f.FieldType.Name})");
                                    }
                                }
                                t = t.BaseType;
                            }

                            var prop = banker.GetType().GetProperty("SBInfos", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy);
                            if (prop != null)
                            {
                                var val = prop.GetValue(banker) as List<SBInfo>;
                                Console.WriteLine($"[DEBUG] Свойство SBInfos найдено! Количество элементов: {val?.Count ?? -1}");
                                if (val != null)
                                {
                                    foreach (var sb in val)
                                    {
                                        Console.WriteLine($"[DEBUG] Внутри SBInfos: {sb.GetType().Name}, товаров в BuyInfo: {sb.BuyInfo.Count}");
                                    }
                                }
                            }
                            else
                            {
                                Console.WriteLine("[DEBUG] Свойство SBInfos НЕ найдено!");
                            }
                        }

                        InjectToVanillaBanker(banker);
                    }
                }
                Console.WriteLine($"[DEBUG] Всего найдено ванильных банкиров в мире: {found}");
            };
        }

        private static void InjectToVanillaBanker(Banker banker)
        {
            var prop = banker.GetType().GetProperty("SBInfos", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.FlattenHierarchy);
            if (prop?.GetValue(banker) is List<SBInfo> sbInfos && sbInfos.Count > 0)
            {
                var buyInfo = sbInfos[0].BuyInfo;
                if (!buyInfo.Exists(info => info.Type == typeof(RecallRune)))
                {
                    CustomSBBanker.AddCustomItems(buyInfo);
                }

                // Очищаем старый BuyPack (контейнер товаров вендора), чтобы Restock создал все предметы заново из обновленного BuyInfo
                if (banker.BuyPack != null)
                {
                    var items = new List<Item>(banker.BuyPack.Items);
                    foreach (var item in items)
                    {
                        item.Delete();
                    }
                }

                banker.Restock();
            }
        }

    }
}
