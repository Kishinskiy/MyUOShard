using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Regions;

namespace Server.Custom.VirtueQuests
{
    public static class BookshelfLoreSearch
    {
        // Кулдаун на обыск одного и того же шкафа (2 часа)
        private static readonly TimeSpan SearchCooldown = TimeSpan.FromHours(2.0);

        // Базовые шансы для разных локаций
        private const double BaseWorldChance = 0.02;      // 2% — обычные дома NPC и дикие земли
        private const double TownChance = 0.03;           // 3% — обычные города
        private const double LibraryChance = 0.08;        // 8% — знаменитые библиотеки (Мунглоу, Британия)
        private const double DungeonChance = 0.15;        // 15% — подземелья (Данжи)
        private const double FeluccaBonus = 0.05;         // +5% бонус за опасность мира Felucca

        private static readonly Dictionary<string, DateTime> m_SearchedShelves = new Dictionary<string, DateTime>();

        private static readonly HashSet<int> m_BookcaseItemIDs = new HashSet<int>
        {
            0xA97, 0xA98, 0xA99, 0xA9A, 0xA9B, 0xA9C, 0xA9D, 0xA9E, // Обычные шкафы
            0xC14, 0xC15,                                           // Разрушенные шкафы
            0x2DEF, 0x2DF0,                                         // Эльфийские шкафы
            0x407C, 0x407D, 0x407E, 0x407F,                         // Гаргульские шкафы
            0x4C24, 0x4C25                                          // Дополнительные
        };

        public static void Initialize()
        {
            PacketHandlers.Register(0x06, 5, true, OnDoubleClickPacket);
        }

        private static void OnDoubleClickPacket(NetState state, PacketReader pvSrc)
        {
            Mobile from = state.Mobile;
            if (from == null || !from.Alive || from.Backpack == null)
                return;

            int rawInt = pvSrc.ReadInt32();
            Serial serial = (Serial)(rawInt & 0x7FFFFFFF);
            uint rawSerial = (uint)rawInt;

            pvSrc.Seek(-4, System.IO.SeekOrigin.Current);
            PacketHandlers.UseReq(state, pvSrc);

            if (serial.IsItem)
            {
                Item item = World.FindItem(serial);
                if (item != null && !item.Deleted && item.Parent == null && IsBookcase(item.ItemID))
                {
                    if (from.InRange(item.GetWorldLocation(), 2) && from.InLOS(item))
                    {
                        TrySearchBookcase(from, item.Map, item.Location, $"item_{item.Serial}", item as Container);
                    }
                }
            }
            else if (rawSerial >= 0x40000000)
            {
                int x = (int)((rawSerial >> 16) & 0x7FFF);
                int y = (int)(rawSerial & 0xFFFF);

                if (from.Map != null && from.InRange(new Point2D(x, y), 2))
                {
                    StaticTile[] tiles = from.Map.Tiles.GetStaticTiles(x, y, true);
                    foreach (StaticTile tile in tiles)
                    {
                        if (IsBookcase(tile.ID) && Math.Abs(from.Z - tile.Z) <= 15)
                        {
                            Point3D loc = new Point3D(x, y, tile.Z);
                            if (from.InLOS(loc))
                            {
                                string key = $"static_{from.Map.MapID}_{x}_{y}_{tile.Z}";
                                TrySearchBookcase(from, from.Map, loc, key, null);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private static bool IsBookcase(int itemID)
        {
            return m_BookcaseItemIDs.Contains(itemID & 0x3FFF);
        }

        private static double GetFindChance(Map map, Point3D loc)
        {
            if (map == null)
                return BaseWorldChance;

            Region reg = Region.Find(loc, map);
            double chance = BaseWorldChance;

            if (reg != null)
            {
                // 1. Проверяем подземелья (включая Халдун, Деспайс, Хитлот и т.д.)
                if (reg.IsPartOf<DungeonRegion>())
                {
                    chance = DungeonChance;
                }
                // 2. Проверяем города и библиотеки
                else if (reg.IsPartOf<TownRegion>())
                {
                    string regName = reg.Name ?? string.Empty;

                    // Мунглоу (город магов и Лицей) или Британия (Королевская библиотека)
                    if (regName.IndexOf("Moonglow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        regName.IndexOf("Lycaeum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        regName.IndexOf("Britain", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        chance = LibraryChance;
                    }
                    else
                    {
                        chance = TownChance;
                    }
                }
            }

            // 3. Бонус за повышенную опасность в Felucca
            if (map == Map.Felucca)
            {
                chance += FeluccaBonus;
            }

            return Math.Min(1.0, chance);
        }

        private static void TrySearchBookcase(Mobile from, Map map, Point3D loc, string shelfKey, Container container)
        {
            if (Server.Multis.BaseHouse.FindHouseAt(loc, map, 16) != null)
                return;

            if (m_SearchedShelves.Count > 5000)
                CleanupCooldowns();

            bool isContainer = container != null;

            if (m_SearchedShelves.TryGetValue(shelfKey, out DateTime nextSearchTime))
            {
                if (DateTime.UtcNow < nextSearchTime)
                {
                    if (!isContainer)
                        from.SendMessage(0x3B2, "Вы бегло осматриваете полки, но ничего примечательного не находите.");
                    
                    return;
                }
            }

            m_SearchedShelves[shelfKey] = DateTime.UtcNow + SearchCooldown;

            double chance = GetFindChance(map, loc);

            if (Utility.RandomDouble() < chance)
            {
                AncientLoreTome tome = new AncientLoreTome();

                if (isContainer)
                {
                    container.DropItem(tome);
                    from.SendMessage(0x44, "На одной из полок шкафа выделяется древний фолиант!");
                }
                else
                {
                    from.AddToBackpack(tome);
                    from.PlaySound(0x55);
                    from.SendMessage(0x44, "Среди старых пыльных книг вы замечаете фолиант, покрытый странными рунами, и забираете его!");
                }
            }
            else if (!isContainer)
            {
                from.SendMessage(0x3B2, "Вы перебираете старые книги на полках, но находите лишь ветхие трактаты.");
            }
        }

        private static void CleanupCooldowns()
        {
            List<string> toRemove = new List<string>();
            DateTime now = DateTime.UtcNow;

            foreach (var kvp in m_SearchedShelves)
            {
                if (now >= kvp.Value)
                    toRemove.Add(kvp.Key);
            }

            foreach (string key in toRemove)
                m_SearchedShelves.Remove(key);
        }
    }
}
