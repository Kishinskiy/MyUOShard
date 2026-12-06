using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Engines.CannedEvil;
using Server.Custom.KarmaVirtueSystem;


namespace Server.Custom.VirtueQuests
{
    public static class AvatarPentagramRitual
    {
        public static string RitualMantra { get; private set; }
        public static Point3D PentagramCenter { get; private set; }
        public static List<Point3D> CenterTiles { get; private set; } = new List<Point3D>();
        public static int SearchRadius { get; private set; }
        public static List<Map> AllowedMaps { get; private set; } = new List<Map>();
        public static List<Point2D> PentagramPoints { get; private set; } = new List<Point2D>();
        public static HashSet<Type> RequiredRelicTypes { get; private set; } = new HashSet<Type>();
        public static Type CenterCatalystType { get; private set; }
        public static bool RequireChargedAnkh { get; private set; }

        public static string RewardMode { get; private set; }
        public static Point3D GateDestination { get; private set; }
        public static Map GateDestMap { get; private set; }
        public static double GateDurationMinutes { get; private set; }
        public static ChampionSpawnType ChampionType { get; private set; }

        public static void Initialize()
        {
            LoadConfig();
            EventSink.Speech += OnPlayerSpeech;

            CommandSystem.Register("CheckPentagram", AccessLevel.GameMaster, OnCheckPentagramCommand);
            CommandSystem.Register("ReloadPentagram", AccessLevel.GameMaster, OnReloadPentagramCommand);
            CommandSystem.Register("TestRitual", AccessLevel.GameMaster, OnTestRitualCommand);
        }

        private static string GetConfigPath()
        {
            string path = Path.Combine("Data", "AvatarPentagramRitual.xml");
            if (File.Exists(path))
                return Path.GetFullPath(path);

            path = Path.Combine(Core.BaseDirectory, "Data", "AvatarPentagramRitual.xml");
            if (File.Exists(path))
                return path;

            DirectoryInfo dir = new DirectoryInfo(Core.BaseDirectory);
            for (int i = 0; i < 4 && dir != null; i++)
            {
                string candidate = Path.Combine(dir.FullName, "Data", "AvatarPentagramRitual.xml");
                if (File.Exists(candidate))
                    return candidate;

                dir = dir.Parent;
            }

            return Path.Combine(Core.BaseDirectory, "Data", "AvatarPentagramRitual.xml");
        }

        [Usage("TestRitual")]
        [Description("Мгновенно запускает финальную стадию ритуала пентаграммы без траты реликвий.")]
        private static void OnTestRitualCommand(CommandEventArgs e)
        {
            PlayerMobile pm = e.Mobile as PlayerMobile;
            if (pm == null || pm.Map == null || pm.Map == Map.Internal)
                return;

            pm.SendMessage(0x58, "Принудительный запуск ритуала пентаграммы...");
            ExecuteRitual(pm, pm.Map, false);
        }

        [Usage("ReloadPentagram")]
        [Description("Перезагружает настройки ритуала пентаграммы из XML без рестарта сервера.")]
        private static void OnReloadPentagramCommand(CommandEventArgs e)
        {
            try
            {
                string loadedFrom = LoadConfig();
                if (loadedFrom == null)
                {
                    e.Mobile.SendMessage(0x22, $"Файл XML НЕ НАЙДЕН! Ожидаемый путь: {GetConfigPath()}");
                    return;
                }

                e.Mobile.SendMessage(0x44, $"Загружено из: {loadedFrom}");
                e.Mobile.SendMessage(0x58, $"Центр (2x2): {PentagramCenter} | Лучей: {PentagramPoints.Count} | Реликвий: {RequiredRelicTypes.Count}");
            }
            catch (Exception ex)
            {
                e.Mobile.SendMessage(0x22, $"Ошибка загрузки XML: {ex.Message}");
            }
        }

        public static string LoadConfig()
        {
            string configPath = GetConfigPath();

            if (!File.Exists(configPath))
            {
                Console.WriteLine($"[AvatarPentagramRitual] ОШИБКА: Файл конфигурации не найден по пути {configPath}");
                return null;
            }

            XmlDocument doc = new XmlDocument();
            doc.Load(configPath);

            XmlNode root = doc.SelectSingleNode("PentagramRitual");
            if (root == null)
                throw new Exception("Отсутствует корневой узел <PentagramRitual>.");

            RitualMantra = ReadString(root, "Mantra", "vas kal an mani");
            SearchRadius = ReadInt(root, "SearchRadius", 1);

            AllowedMaps.Clear();
            string mapsStr = ReadString(root, "AllowedMaps", "Felucca,Trammel");
            foreach (string mName in mapsStr.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                Map parsedMap = Map.Parse(mName.Trim());
                if (parsedMap != null && parsedMap != Map.Internal)
                    AllowedMaps.Add(parsedMap);
            }

            XmlNode centerNode = root.SelectSingleNode("Center");
            int cx = centerNode != null ? ReadAttrInt(centerNode, "x", 4595) : 4595;
            int cy = centerNode != null ? ReadAttrInt(centerNode, "y", 3574) : 3574;
            int cz = centerNode != null ? ReadAttrInt(centerNode, "z", 75) : 75;

            PentagramCenter = new Point3D(cx, cy, cz);

            CenterTiles.Clear();
            CenterTiles.Add(new Point3D(cx, cy, cz));
            CenterTiles.Add(new Point3D(cx + 1, cy, cz));
            CenterTiles.Add(new Point3D(cx, cy + 1, cz));
            CenterTiles.Add(new Point3D(cx + 1, cy + 1, cz));

            PentagramPoints.Clear();
            XmlNodeList rayNodes = root.SelectNodes("Rays/Ray");
            if (rayNodes != null)
            {
                foreach (XmlNode rNode in rayNodes)
                {
                    PentagramPoints.Add(new Point2D(
                        ReadAttrInt(rNode, "dx", 0),
                        ReadAttrInt(rNode, "dy", 0)
                    ));
                }
            }

            RequiredRelicTypes.Clear();
            XmlNode offeringsNode = root.SelectSingleNode("Offerings");
            RequireChargedAnkh = offeringsNode != null && ReadAttrBool(offeringsNode, "requireChargedAnkh", true);

            XmlNodeList relicNodes = root.SelectNodes("Offerings/Item");
            if (relicNodes != null)
            {
                foreach (XmlNode iNode in relicNodes)
                {
                    string typeName = iNode.Attributes?["type"]?.Value;
                    if (!string.IsNullOrWhiteSpace(typeName))
                    {
                        Type t = ScriptCompiler.FindTypeByName(typeName.Trim());
                        if (t != null)
                            RequiredRelicTypes.Add(t);
                        else
                            Console.WriteLine($"[AvatarPentagramRitual] Внимание: тип предмета '{typeName}' не найден!");
                    }
                }
            }

            CenterCatalystType = null;
            XmlNode catNode = root.SelectSingleNode("CenterCatalyst");
            if (catNode != null)
            {
                string catType = catNode.Attributes?["type"]?.Value;
                if (!string.IsNullOrWhiteSpace(catType))
                {
                    CenterCatalystType = ScriptCompiler.FindTypeByName(catType.Trim());
                    if (CenterCatalystType == null)
                        Console.WriteLine($"[AvatarPentagramRitual] Внимание: тип катализатора '{catType}' не найден!");
                }
            }

            XmlNode rewardNode = root.SelectSingleNode("Reward");
            if (rewardNode != null)
            {
                RewardMode = ReadAttrString(rewardNode, "mode", "Moongate");

                XmlNode gateNode = rewardNode.SelectSingleNode("Moongate");
                if (gateNode != null)
                {
                    GateDestination = new Point3D(
                        ReadAttrInt(gateNode, "x", 5140),
                        ReadAttrInt(gateNode, "y", 1761),
                        ReadAttrInt(gateNode, "z", 0)
                    );

                    string gMapStr = ReadAttrString(gateNode, "map", "Felucca");
                    GateDestMap = Map.Parse(gMapStr) ?? Map.Felucca;
                    GateDurationMinutes = ReadAttrDouble(gateNode, "durationMinutes", 2.0);
                }

                XmlNode champNode = rewardNode.SelectSingleNode("Champion");
                if (champNode != null)
                {
                    string cTypeStr = ReadAttrString(champNode, "type", "AvatarTrial");
                    if (Enum.TryParse(cTypeStr, true, out ChampionSpawnType parsedChamp))
                        ChampionType = parsedChamp;
                }
            }

            return configPath;
        }

        private static Point3D GetRayLocation(int index)
        {
            return new Point3D(
                PentagramCenter.X + PentagramPoints[index].X,
                PentagramCenter.Y + PentagramPoints[index].Y,
                PentagramCenter.Z
            );
        }

        [Usage("CheckPentagram")]
        [Description("Подсвечивает центр (4 клетки) и лучи пентаграммы на 16 секунд и выводит названия предметов на них.")]
        private static void OnCheckPentagramCommand(CommandEventArgs e)
        {
            Mobile from = e.Mobile;

            if (!AllowedMaps.Contains(from.Map) || !from.InRange(PentagramCenter, 15))
            {
                from.SendMessage(0x22, "Вы слишком далеко от пентаграммы или карта не указана в AllowedMaps.");
                return;
            }

            Map map = from.Map;
            from.SendMessage(0x44, $"=== Центр пентаграммы (2x2 от {PentagramCenter}) — подсветка на 16 сек. ===");

            Timer.DelayCall(TimeSpan.Zero, TimeSpan.FromSeconds(2.0), 8, () =>
            {
                if (map == null || map == Map.Internal)
                    return;

                foreach (Point3D cTile in CenterTiles)
                {
                    Effects.SendLocationEffect(cTile, map, 0x376A, 30, 10, 0x44, 0);
                }

                for (int i = 0; i < PentagramPoints.Count; i++)
                {
                    Effects.SendLocationEffect(GetRayLocation(i), map, 0x3709, 30, 10, 1153, 0);
                }
            });

            for (int i = 0; i < PentagramPoints.Count; i++)
            {
                Point3D pointLoc = GetRayLocation(i);
                List<string> foundNames = new List<string>();

                IPooledEnumerable eable = map.GetItemsInRange(pointLoc, SearchRadius);
                foreach (Item item in eable)
                {
                    if (!item.Deleted && item.Movable)
                    {
                        string displayName = string.IsNullOrEmpty(item.Name) ? item.ItemData.Name : item.Name;
                        string statusTag = "";

                        if (item is AnkhPendant)
                        {
                            statusTag = IsAnkhCharged(item) ? " [ЗАРЯЖЕН]" : " [НЕ ЗАРЯЖЕН!]";
                        }

                        foundNames.Add($"{displayName}{statusTag} [Тип: {item.GetType().Name}]");
                    }
                }
                eable.Free();

                if (foundNames.Count > 0)
                    from.SendMessage(0x58, $"Луч #{i + 1} ({pointLoc.X}, {pointLoc.Y}): {string.Join(", ", foundNames)}");
                else
                    from.SendMessage(0x22, $"Луч #{i + 1} ({pointLoc.X}, {pointLoc.Y}): пусто");
            }

            List<string> centerNames = new List<string>();
            foreach (Point3D cTile in CenterTiles)
            {
                IPooledEnumerable cEable = map.GetItemsInRange(cTile, 0);
                foreach (Item item in cEable)
                {
                    if (!item.Deleted && item.Movable)
                    {
                        string displayName = string.IsNullOrEmpty(item.Name) ? item.ItemData.Name : item.Name;
                        centerNames.Add($"{displayName} ({cTile.X},{cTile.Y}) [Тип: {item.GetType().Name}]");
                    }
                }
                cEable.Free();
            }

            if (centerNames.Count > 0)
                from.SendMessage(0x44, $"Центр (4 клетки): {string.Join(", ", centerNames)}");
            else
                from.SendMessage(0x3B2, "Центр (4 клетки): пусто");
        }

        private static void OnPlayerSpeech(SpeechEventArgs e)
        {
            PlayerMobile pm = e.Mobile as PlayerMobile;
            if (pm == null || !pm.Alive || !AllowedMaps.Contains(pm.Map) || string.IsNullOrWhiteSpace(e.Speech))
                return;

            if (!pm.InRange(PentagramCenter, 10))
                return;

            if (!string.Equals(e.Speech.Trim(), RitualMantra, StringComparison.OrdinalIgnoreCase))
                return;

            e.Blocked = true;

            List<Item> foundOfferings = CheckOfferingsUnordered(pm.Map, out string failReason);

            if (foundOfferings == null)
            {
                pm.SendMessage(0x22, failReason ?? "Ритуал не завершен! Проверьте наличие всех священных реликвий на пентаграмме.");
                pm.PlaySound(0x5C);
                return;
            }

            // Определяем сторону ритуала (Свет или Тьма) по заряженному Анкху до его уничтожения
            bool isDarkRitual = false;
            foreach (Item item in foundOfferings)
            {
                if (item is AnkhPendant ankh)
                {
                    isDarkRitual = ankh.IsDarkPath();
                    break;
                }
            }

            Map map = pm.Map;
            Point3D spawnLoc = new Point3D(PentagramCenter.X + 1, PentagramCenter.Y + 1, PentagramCenter.Z);

            // ФАЗА 1: Вспышка огня на каждом артефакте и разряды молний
            Effects.PlaySound(spawnLoc, map, 0x208);

            foreach (Item item in foundOfferings)
            {
                if (item != null && !item.Deleted)
                {
                    Effects.SendLocationEffect(item.Location, map, 0x3709, 30, 10, 1161, 0);
                    Effects.SendBoltEffect(new Entity(Serial.Zero, item.Location, map), true, 0);
                    item.Delete();
                }
            }

            // Дополнительные удары молний по всем 5 лучам пентаграммы
            for (int i = 0; i < PentagramPoints.Count; i++)
            {
                Point3D rayLoc = GetRayLocation(i);
                Effects.SendBoltEffect(new Entity(Serial.Zero, rayLoc, map), true, 0);
            }

            // ФАЗА 2: Через 1.5 секунды — землетрясение, дикий рёв демона и открытие врат
            Timer.DelayCall(TimeSpan.FromSeconds(1.5), () =>
            {
                if (map == null || map == Map.Internal)
                    return;

                ExecuteRitual(pm, map, isDarkRitual);
            });
        }

        private static bool IsAnkhCharged(Item item)
        {
            if (item is AnkhPendant ankh)
            {
                return ankh.IsAwakened();
            }

            return false;
        }
        private static List<Item> CheckOfferingsUnordered(Map map, out string failReason)
        {
            failReason = null;
            if (PentagramPoints.Count == 0 || RequiredRelicTypes.Count == 0)
                return null;
            HashSet<Type> remainingTypes = new HashSet<Type>(RequiredRelicTypes);
            List<Item> collected = new List<Item>();
            for (int i = 0; i < PentagramPoints.Count; i++)
            {
                Point3D pointLoc = GetRayLocation(i);
                Item matchedItem = null;
                bool foundUnchargedAnkh = false;
                IPooledEnumerable eable = map.GetItemsInRange(pointLoc, SearchRadius);
                foreach (Item item in eable)
                {
                    if (!item.Deleted && item.Movable && remainingTypes.Contains(item.GetType()))
                    {
                        if (RequireChargedAnkh && item is AnkhPendant && !IsAnkhCharged(item))
                        {
                            foundUnchargedAnkh = true;
                            continue;
                        }
                        matchedItem = item;
                        break;
                    }
                }
                eable.Free();
                if (matchedItem == null)
                {
                    if (foundUnchargedAnkh)
                        failReason = "Анк Аватара на луче пентаграммы не заряжен! Обойдите все 8 алтарей добродетелей, чтобы напитать его силой.";
                    return null;
                }
                remainingTypes.Remove(matchedItem.GetType());
                collected.Add(matchedItem);
            }
            if (remainingTypes.Count > 0)
                return null;
            if (CenterCatalystType != null)
            {
                Item centerItem = null;
                foreach (Point3D cTile in CenterTiles)
                {
                    IPooledEnumerable cEable = map.GetItemsInRange(cTile, 0);
                    foreach (Item item in cEable)
                    {
                        if (!item.Deleted && item.Movable && item.GetType() == CenterCatalystType)
                        {
                            centerItem = item;
                            break;
                        }
                    }
                    cEable.Free();
                    if (centerItem != null)
                        break;
                }
                if (centerItem == null)
                {
                    failReason = "В центре пентаграммы отсутствует Лунный Шар Аватара!";
                    return null;
                }
                collected.Add(centerItem);
            }
            return collected;
        }
        
        private static void ExecuteRitual(PlayerMobile pm, Map map, bool isDark)
        {
            Point3D spawnLoc = new Point3D(PentagramCenter.X + 1, PentagramCenter.Y + 1, PentagramCenter.Z);

            // 1. Дикий рёв демона (0x165) и раскат грома (0x29)
            Effects.PlaySound(spawnLoc, map, 0x165);
            Effects.PlaySound(spawnLoc, map, 0x029);

            // 2. Землетрясение (тряска экрана) для всех игроков в радиусе 20 тайлов
            IPooledEnumerable clients = map.GetClientsInRange(spawnLoc, 20);
            foreach (NetState ns in clients)
            {
                if (ns.Mobile != null)
                {
                    ns.Mobile.PlaySound(0x2F3);
                    for (int j = 0; j < 10; j++)
                    {
                        int rx = spawnLoc.X + Utility.RandomMinMax(-4, 4);
                        int ry = spawnLoc.Y + Utility.RandomMinMax(-4, 4);
                        Point3D dustLoc = new Point3D(rx, ry, spawnLoc.Z);
                        Effects.SendLocationEffect(dustLoc, map, 0x36BD, 20, 10, 0, 0);
                    }
                }
            }
            clients.Free();

            // 3. Вспышки огня и молния в центр (по всем 4 центральным клеткам)
            foreach (Point3D cTile in CenterTiles)
            {
                Effects.SendLocationEffect(cTile, map, 0x3709, 30, 10, 1153, 0);
            }
            Effects.SendLocationEffect(spawnLoc, map, 0x3728, 13, 1, 1153, 0);
            Effects.SendBoltEffect(new Entity(Serial.Zero, spawnLoc, map), true, 0);

            if (string.Equals(RewardMode, "Champion", StringComparison.OrdinalIgnoreCase))
            {
                pm.SendMessage(0x58, isDark
                    ? "Земля содрогается! Небеса разверзлись над пентаграммой — Силы Света явились покарать вас!"
                    : "Земля содрогается от дикого рёва! Древний алтарь в центре пентаграммы пробуждается!");

                // Ищем существующий кастомный алтарь в центре пентаграммы
                AvatarTrialAltar existingAltar = null;
                IPooledEnumerable eable = map.GetItemsInRange(spawnLoc, 4);
                foreach (Item item in eable)
                {
                    if (item is AvatarTrialAltar altar && !altar.Deleted)
                    {
                        existingAltar = altar;
                        break;
                    }
                }
                eable.Free();

                // Если стационарного алтаря еще нет — создаем его один раз
                if (existingAltar == null)
                {
                    existingAltar = new AvatarTrialAltar();
                    existingAltar.MoveToWorld(spawnLoc, map);
                }

                // Записываем инициатора ритуала и запускаем волны
                existingAltar.Initiator = pm;
                existingAltar.Start();
            }
            else
            {
                pm.SendMessage(0x58, "Древняя пентаграмма вспыхивает ослепительным светом! Портал открыт!");
                TemporaryRitualGate gate = new TemporaryRitualGate(
                    GateDestination,
                    GateDestMap,
                    TimeSpan.FromMinutes(GateDurationMinutes)
                );
                gate.MoveToWorld(spawnLoc, map);
            }
        }


        #region XML Helpers
        private static string ReadString(XmlNode parent, string tag, string def)
        {
            XmlNode node = parent.SelectSingleNode(tag);
            return node != null && !string.IsNullOrWhiteSpace(node.InnerText) ? node.InnerText.Trim() : def;
        }

        private static int ReadInt(XmlNode parent, string tag, int def)
        {
            XmlNode node = parent.SelectSingleNode(tag);
            return node != null && int.TryParse(node.InnerText.Trim(), out int val) ? val : def;
        }

        private static string ReadAttrString(XmlNode node, string attr, string def)
        {
            string val = node.Attributes?[attr]?.Value;
            return !string.IsNullOrWhiteSpace(val) ? val.Trim() : def;
        }

        private static int ReadAttrInt(XmlNode node, string attr, int def)
        {
            string val = node.Attributes?[attr]?.Value;
            return !string.IsNullOrWhiteSpace(val) && int.TryParse(val.Trim(), out int res) ? res : def;
        }

        private static double ReadAttrDouble(XmlNode node, string attr, double def)
        {
            string val = node.Attributes?[attr]?.Value;
            return !string.IsNullOrWhiteSpace(val) && double.TryParse(val.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double res) ? res : def;
        }

        private static bool ReadAttrBool(XmlNode node, string attr, bool def)
        {
            string val = node.Attributes?[attr]?.Value;
            return !string.IsNullOrWhiteSpace(val) && bool.TryParse(val.Trim(), out bool res) ? res : def;
        }
        #endregion
        public class TemporaryRitualGate : Moongate
        {
            private Timer m_DeleteTimer;

            public TemporaryRitualGate(Point3D target, Map targetMap, TimeSpan duration) : base(target, targetMap)
            {
                Name = "Портал Древнего Ритуала";
                Hue = 1153;
                Dispellable = false;
                m_DeleteTimer = Timer.DelayCall(duration, () =>
                {
                    if (!Deleted)
                        Delete();
                });
            }

            public TemporaryRitualGate(Serial serial) : base(serial)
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
                Delete();
            }
        }
    }
}
