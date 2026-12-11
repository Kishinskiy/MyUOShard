using System;
using System.Collections.Generic;

namespace Server.Custom.VirtueQuests
{
    public sealed class AncientLoreEntry
    {
        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public bool IsFinal { get; }

        public AncientLoreEntry(string id, string title, string text, bool isFinal)
        {
            Id = id;
            Title = title;
            Text = text;
            IsFinal = isFinal;
        }
    }

    /// <summary>
    /// Реестр записей, которые можно открыть в AncientLoreTome с помощью
    /// свитков, найденных при расследовании (Forensics / SecretClueObject).
    /// </summary>
    public static class AncientLoreEntries
    {
        public const string MoonglowGrave = "moonglow_grave_01";
        public const string BritainCrypt = "britain_crypt_01";
        public const string LycaeumArchive = "lycaeum_archive_01";
        public const string MoongateWhisper = "moongate_whisper_01";
        public const string SealEntry = "ancient_seal_01";

        private static readonly Dictionary<string, AncientLoreEntry> m_Entries =
            new Dictionary<string, AncientLoreEntry>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    MoonglowGrave,
                    new AncientLoreEntry(
                        MoonglowGrave,
                        "Могила придворного звездочёта",
                        "«...Здесь покоится Аэлрин, что читал волю звёзд для королей Муунглоу. " +
                        "Перед смертью он велел вырезать на плите не имя, а карту: семь точек, " +
                        "семь ночей, семь врат. Кто поймёт их порядок, тот услышит шёпот небес " +
                        "и найдёт первый ключ к Печати Первого Хранителя...»",
                        false)
                },
                {
                    BritainCrypt,
                    new AncientLoreEntry(
                        BritainCrypt,
                        "Тайна королевского склепа",
                        "«...Склеп под старой часовней Британии был запечатан не от воров, а от " +
                        "того, что в нём спало. Стражи клялись молчанием, а каменщики — своим " +
                        "резцом. На внутренней стороне западной плиты остался след: круг, " +
                        "разделённый на восемь частей. Восьмая часть всегда пуста — там и " +
                        "прячется слово, которое нельзя произносить вслух...»",
                        false)
                },
                {
                    LycaeumArchive,
                    new AncientLoreEntry(
                        LycaeumArchive,
                        "Запечатанный архив Лицея",
                        "«...Архив Лицея хранит не книги, а их тени. Каждая тень помнит, что " +
                        "было написано до того, как автор взял перо. Хранители называют это " +
                        "эхом истины. Именно в этом эхе сохранилась формула, которой боялись " +
                        "даже архимаги: она не убивает и не лечит — она возвращает вещам их " +
                        "первое имя...»",
                        false)
                },
                {
                    MoongateWhisper,
                    new AncientLoreEntry(
                        MoongateWhisper,
                        "Шёпот у врат",
                        "«...Лунные врата не всегда ведут туда, куда ведёт их свет. Иногда они " +
                        "открываются в память места. Путешественник, что стоял здесь в ночь " +
                        "затмения, слышал голоса всех, кто когда-либо проходил через камень. " +
                        "Один из голосов повторял одно и то же имя — имя того, кто первым " +
                        "запер Печать...»",
                        false)
                },
                {
                    SealEntry,
                    new AncientLoreEntry(
                        SealEntry,
                        "Печать Первого Хранителя",
                        "«...Я, Первый Хранитель, не был ни магом, ни королём. Я был свидетелем. " +
                        "Я видел, как знание стало оружием, и запечатал его не в камне, а в " +
                        "памяти. Тот, кто соберёт четыре эха и прочтёт их вместе, услышит мой " +
                        "голос. Печать не откроется силой — она откроется пониманием. " +
                        "И тогда древние страницы снова заговорят...»",
                        true)
                }
            };

        public static IEnumerable<AncientLoreEntry> All
        {
            get { return m_Entries.Values; }
        }

        public static bool TryGet(string id, out AncientLoreEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(id))
                return false;

            return m_Entries.TryGetValue(id, out entry);
        }

        public static AncientLoreEntry Get(string id)
        {
            AncientLoreEntry entry;
            return TryGet(id, out entry) ? entry : null;
        }

        public static bool Contains(string id)
        {
            return !string.IsNullOrEmpty(id) && m_Entries.ContainsKey(id);
        }

        public static bool IsFinal(string id)
        {
            AncientLoreEntry entry;
            return TryGet(id, out entry) && entry.IsFinal;
        }
    }
}
