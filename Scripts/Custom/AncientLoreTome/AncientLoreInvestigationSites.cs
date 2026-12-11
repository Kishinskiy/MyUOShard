using System;
using Server;
using Server.Custom.VirtueQuests;
using Server.Items;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Базовая расстановка расследовательских точек AncientLoreTome.
    /// Отключается в Config/AncientLoreTome.cfg (EnableClueSites).
    ///
    /// Снаружи игрок находит улику, успешное расследование открывает лаз,
    /// который ведёт в один из скрытых подвалов Going Gumshoe. Внутри
    /// находится вторая улика со свитком для фолианта и верёвочная
    /// лестница наверх.
    /// </summary>
    public static class AncientLoreInvestigationSites
    {
        private static readonly bool Enabled = Config.Get("AncientLoreTome.EnableClueSites", true);
        private static readonly bool BasementsEnabled = Config.Get("AncientLoreTome.EnableClueBasements", true);

        private static readonly Map ShardMap = Siege.SiegeShard ? Map.Felucca : Map.Trammel;
        private static readonly Point3D BasementWorldAnchor = new Point3D(6232, 2887, -1);

        // Точки входа в подвалы Going Gumshoe (Trammel / Felucca).
        private static readonly Point3D LycaeumVault = new Point3D(6242, 2892, 0);
        private static readonly Point3D MoonglowVault = new Point3D(6198, 2893, 0);
        private static readonly Point3D BritainVault = new Point3D(6154, 2898, 0);
        private static readonly Point3D MoongateVault = new Point3D(6294, 2891, 0);

        public static void Initialize()
        {
            if (!Enabled)
                return;

            if (BasementsEnabled)
            {
                EnsureBasementWorld();

                SpawnBasementRoom(
                    "lycaeum_vault",
                    LycaeumVault,
                    0x0E43,
                    "запылённый сундук в архивном подвале",
                    "lycaeum_vault_clue",
                    AncientLoreEntries.LycaeumArchive,
                    55.0,
                    "Среди сырых фолиантов вы находите медный футляр. Внутри — лист, исписанный почерком, которого нет ни в одном каталоге Лицея.",
                    new Point3D(4305, 985, 10));

                SpawnBasementRoom(
                    "moonglow_vault",
                    MoonglowVault,
                    0x0E43,
                    "старый сундук в склепе под надгробием",
                    "moonglow_vault_clue",
                    AncientLoreEntries.MoonglowGrave,
                    60.0,
                    "В нише за надгробием спрятан сундук. На его крышке выцарапаны те же звёздные знаки, что и на плите наверху.",
                    new Point3D(4410, 1170, 0));

                SpawnBasementRoom(
                    "britain_vault",
                    BritainVault,
                    0x0E43,
                    "королевский ларец в склепе под плитой",
                    "britain_vault_clue",
                    AncientLoreEntries.BritainCrypt,
                    65.0,
                    "В склепе пахнет старой бумагой. Под каменной скамьёй — королевская печать и обрывок записи, запечатанный воском.",
                    new Point3D(1678, 1587, 7));

                SpawnBasementRoom(
                    "moongate_vault",
                    MoongateVault,
                    0x0E43,
                    "лунный ларец в тайной пещере",
                    "moongate_vault_clue",
                    AncientLoreEntries.MoongateWhisper,
                    70.0,
                    "В дальней комнате подвала стоит ларец, обвитый лунным серебром. Изнутри доносится тихий шёпот, похожий на чужое имя.",
                    new Point3D(4464, 1288, 5));
            }

            // Внешние улики-входы: если подвалы выключены, работают по-старому
            // и сразу выдают свиток.
            SpawnClue(
                0xC14,
                "пыльный архивный шкаф Лицея",
                new Point3D(4305, 985, 10),
                "lycaeum_shelf",
                BasementsEnabled ? null : AncientLoreEntries.LycaeumArchive,
                50.0,
                "За книгами вы замечаете двойную заднюю стенку. На ней процарапаны строки, которых нет ни в одном каталоге Лицея.",
                null,
                BasementsEnabled ? LycaeumVault : Point3D.Zero);

            SpawnClue(
                0x1165,
                "треснувшее надгробие у дома учёных",
                new Point3D(4410, 1170, 0),
                "moonglow_grave",
                BasementsEnabled ? null : AncientLoreEntries.MoonglowGrave,
                55.0,
                "Под слоем мха на плите проступают звёздные знаки. Похоже, это не имя, а карта.",
                null,
                BasementsEnabled ? MoonglowVault : Point3D.Zero);

            SpawnClue(
                0x1166,
                "старая плита у детективного отделения",
                new Point3D(1678, 1587, 7),
                "britain_crypt",
                BasementsEnabled ? null : AncientLoreEntries.BritainCrypt,
                60.0,
                "Край плиты отходит в сторону. В щели виден обрывок пергамента с королевской печатью.",
                null,
                BasementsEnabled ? BritainVault : Point3D.Zero);

            SpawnClue(
                0x1166,
                "камень с рунами у лунных врат",
                new Point3D(4464, 1288, 5),
                "moongate_stone",
                BasementsEnabled ? null : AncientLoreEntries.MoongateWhisper,
                65.0,
                "Руны на камне тёплые на ощупь. Если прислушаться, ветер доносит обрывок чужого имени.",
                null,
                BasementsEnabled ? MoongateVault : Point3D.Zero);

            SpawnClue(
                0xC14,
                "запечатанная ниша в глубине Лицея",
                new Point3D(4310, 995, 10),
                "final_seal",
                AncientLoreEntries.SealEntry,
                80.0,
                "Ниша отвечает на ваше прикосновение тихим гулом. Здесь спрятана последняя запись Первого Хранителя.",
                AncientLoreEntries.LycaeumArchive);
        }

        /// <summary>
        /// Строит подвалы Going Gumshoe, если их ещё нет в мире. Если сезон
        /// Treasures of Khaldun запустится позже, он переиспользует этот же addon.
        /// </summary>
        private static void EnsureBasementWorld()
        {
            KhaldunDecorationAddon addon = KhaldunDecorationAddon.Instance;

            if (addon != null && !addon.Deleted && addon.Map == ShardMap)
                return;

            addon = new KhaldunDecorationAddon();
            addon.MoveToWorld(BasementWorldAnchor, ShardMap);
        }

        private static void SpawnBasementRoom(
            string roomId,
            Point3D arrival,
            int itemId,
            string name,
            string clueId,
            string loreEntryId,
            double requiredSkill,
            string clueText,
            Point3D outdoorReturn)
        {
            // Внутренняя улика стоит на клетке рядом с точкой прибытия.
            SpawnClue(
                itemId,
                name,
                new Point3D(arrival.X - 1, arrival.Y, arrival.Z),
                clueId,
                loreEntryId,
                requiredSkill,
                clueText);

            SpawnLadder(roomId, arrival, outdoorReturn);
        }

        private static void SpawnLadder(string roomId, Point3D location, Point3D destination)
        {
            foreach (AncientLoreReturnLadder ladder in AncientLoreReturnLadder.Instances)
            {
                if (ladder != null && !ladder.Deleted && string.Equals(ladder.RoomId, roomId, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            AncientLoreReturnLadder entrance = new AncientLoreReturnLadder(roomId, destination, ShardMap);
            entrance.MoveToWorld(location, ShardMap);
        }

        private static void SpawnClue(
            int itemId,
            string name,
            Point3D location,
            string clueId,
            string loreEntryId,
            double requiredSkill,
            string clueText,
            string prerequisiteEntryId = null,
            Point3D secretDestination = default)
        {
            foreach (SecretClueObject existing in SecretClueObject.Instances)
            {
                if (existing == null || existing.Deleted || !string.Equals(existing.ClueId, clueId, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Улики из ранней версии мира могли быть созданы без прохода
                // в подвал. Досинхронизируем их с текущей расстановкой.
                existing.LoreEntryId = loreEntryId;
                existing.RequiredSkill = requiredSkill;
                existing.ClueText = clueText;
                existing.PrerequisiteLoreEntryId = prerequisiteEntryId;
                existing.SecretDestination = secretDestination;
                existing.SecretMap = secretDestination == Point3D.Zero ? null : ShardMap;

                return;
            }

            SecretClueObject clue = new SecretClueObject();

            clue.ItemID = itemId;
            clue.Name = name;
            clue.ClueId = clueId;
            clue.LoreEntryId = loreEntryId;
            clue.RequiredSkill = requiredSkill;
            clue.ClueText = clueText;
            clue.PrerequisiteLoreEntryId = prerequisiteEntryId;
            clue.SecretDestination = secretDestination;
            clue.SecretMap = secretDestination == Point3D.Zero ? null : ShardMap;

            clue.MoveToWorld(location, ShardMap);
        }
    }
}
