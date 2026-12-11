using System;
using Server;
using Server.Custom.VirtueQuests;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Базовая расстановка расследовательских точек AncientLoreTome.
    /// Отключается в Config/AncientLoreTome.cfg (EnableClueSites).
    /// Если в мире уже есть хотя бы один SecretClueObject (например,
    /// расставленный вручную), автоматическая расстановка не выполняется.
    /// </summary>
    public static class AncientLoreInvestigationSites
    {
        private static readonly bool Enabled = Config.Get("AncientLoreTome.EnableClueSites", true);
        private static readonly Map ShardMap = Siege.SiegeShard ? Map.Felucca : Map.Trammel;

        public static void Initialize()
        {
            if (!Enabled || SecretClueObject.Instances.Count > 0)
                return;

            Spawn(
                0xC14,
                "пыльный архивный шкаф Лицея",
                new Point3D(4305, 985, 10),
                "lycaeum_shelf",
                AncientLoreEntries.LycaeumArchive,
                55.0,
                "За книгами вы замечаете двойную заднюю стенку. На ней процарапаны строки, которых нет ни в одном каталоге Лицея.");

            Spawn(
                0x1165,
                "треснувшее надгробие у дома учёных",
                new Point3D(4410, 1170, 0),
                "moonglow_grave",
                AncientLoreEntries.MoonglowGrave,
                60.0,
                "Под слоем мха на плите проступают звёздные знаки. Похоже, это не имя, а карта.");

            Spawn(
                0x1166,
                "старая плита у детективного отделения",
                new Point3D(1678, 1587, 7),
                "britain_crypt",
                AncientLoreEntries.BritainCrypt,
                65.0,
                "Край плиты отходит в сторону. В щели виден обрывок пергамента с королевской печатью.");

            Spawn(
                0x1166,
                "камень с рунами у лунных врат",
                new Point3D(4464, 1288, 5),
                "moongate_stone",
                AncientLoreEntries.MoongateWhisper,
                70.0,
                "Руны на камне тёплые на ощупь. Если прислушаться, ветер доносит обрывок чужого имени.");

            Spawn(
                0xC14,
                "запечатанная ниша в глубине Лицея",
                new Point3D(4310, 995, 10),
                "final_seal",
                AncientLoreEntries.SealEntry,
                85.0,
                "Ниша отвечает на ваше прикосновение тихим гулом. Здесь спрятана последняя запись Первого Хранителя.",
                AncientLoreEntries.LycaeumArchive);
        }

        private static void Spawn(
            int itemId,
            string name,
            Point3D location,
            string clueId,
            string loreEntryId,
            double requiredSkill,
            string clueText,
            string prerequisiteEntryId = null)
        {
            SecretClueObject clue = new SecretClueObject();

            clue.ItemID = itemId;
            clue.Name = name;
            clue.ClueId = clueId;
            clue.LoreEntryId = loreEntryId;
            clue.RequiredSkill = requiredSkill;
            clue.ClueText = clueText;
            clue.PrerequisiteLoreEntryId = prerequisiteEntryId;

            clue.MoveToWorld(location, ShardMap);
        }
    }
}
