using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Targeting;

namespace Server.Custom.BulletinContracts
{
    public class ContractTemplate
    {
        public string Type { get; set; }
        public string Author { get; set; }
        public string Subject { get; set; }
        public string TargetName { get; set; }
        public int MinCount { get; set; }
        public int MaxCount { get; set; }
        public int RewardPerUnit { get; set; }
        public List<string> Lines { get; set; } = new List<string>();
    }

    public class GlobalBulletinContractSystem
    {
        private static readonly string XmlPath = Path.Combine(Core.BaseDirectory, "Data", "BulletinContracts.xml");
        private static List<ContractTemplate> m_Templates = new List<ContractTemplate>();
        private static Timer m_GlobalTimer;

        // Интервал появления новых объявлений на всех досках мира
        private static readonly TimeSpan SpawnInterval = TimeSpan.FromHours(2);

        public static void Configure()
        {
            LoadTemplates();

            CommandSystem.Register("ReloadContracts", AccessLevel.Administrator, new CommandEventHandler(OnReloadContracts));
            CommandSystem.Register("GenerateContract", AccessLevel.GameMaster, new CommandEventHandler(OnGenerateContract));
            CommandSystem.Register("GenerateAllContracts", AccessLevel.Administrator, new CommandEventHandler(OnGenerateAllContracts));

            // Запускаем глобальный таймер для всех стандартных досок в мире
            m_GlobalTimer = Timer.DelayCall(TimeSpan.FromMinutes(1), SpawnInterval, () => GenerateOnAllBoards());
        }

        [Usage("ReloadContracts")]
        [Description("Перезагружает шаблоны объявлений из Data/BulletinContracts.xml")]
        private static void OnReloadContracts(CommandEventArgs e)
        {
            LoadTemplates();
            e.Mobile.SendMessage(0x44, $"Загружено шаблонов объявлений из XML: {m_Templates.Count}");
        }

        [Usage("GenerateContract")]
        [Description("Добавляет случайное объявление на выбранную стандартную доску.")]
        private static void OnGenerateContract(CommandEventArgs e)
        {
            e.Mobile.SendMessage("Выберите любую доску объявлений (Bulletin Board):");
            e.Mobile.BeginTarget(-1, false, TargetFlags.None, (from, targeted) =>
            {
                if (targeted is BaseBulletinBoard board)
                {
                    if (m_Templates.Count == 0)
                    {
                        from.SendMessage(0x22, "Список шаблонов пуст! Проверьте Data/BulletinContracts.xml.");
                        return;
                    }

                    PostContractToBoard(board);
                    from.SendMessage(0x44, "Новое объявление успешно добавлено на доску!");
                }
                else
                {
                    from.SendMessage(0x22, "Это не доска объявлений.");
                }
            });
        }

        [Usage("GenerateAllContracts")]
        [Description("Добавляет по одному объявлению на ВСЕ доски в мире.")]
        private static void OnGenerateAllContracts(CommandEventArgs e)
        {
            int count = GenerateOnAllBoards();
            e.Mobile.SendMessage(0x44, $"Объявления добавлены на {count} досок по всему миру.");
        }

        public static int GenerateOnAllBoards()
        {
            if (m_Templates.Count == 0)
                return 0;

            List<BaseBulletinBoard> boards = new List<BaseBulletinBoard>();

            foreach (Item item in World.Items.Values)
            {
                if (item is BaseBulletinBoard board && !board.Deleted)
                {
                    boards.Add(board);
                }
            }

            foreach (BaseBulletinBoard board in boards)
            {
                PostContractToBoard(board);
            }

            return boards.Count;
        }

        public static void PostContractToBoard(BaseBulletinBoard board)
        {
            if (board == null || board.Deleted || m_Templates.Count == 0)
                return;

            // Удаляем старые сообщения, если на доске их больше 15
            while (board.Items.Count >= 15)
            {
                if (board.Items[0] is BulletinMessage oldMsg)
                    oldMsg.Delete();
                else
                    break;
            }

            ContractTemplate tpl = m_Templates[Utility.Random(m_Templates.Count)];
            int count = Utility.RandomMinMax(tpl.MinCount, tpl.MaxCount);
            int reward = count * tpl.RewardPerUnit;

            List<string> formattedLines = new List<string>();
            foreach (string rawLine in tpl.Lines)
            {
                string line = rawLine
                    .Replace("{count}", count.ToString())
                    .Replace("{target}", tpl.TargetName)
                    .Replace("{reward}", reward.ToString());

                formattedLines.Add(line);
            }

            Mobile dummyPoster = new DummyPoster(tpl.Author);
            board.PostMessage(dummyPoster, null, tpl.Subject, formattedLines.ToArray());
            dummyPoster.Delete();
        }

        public static void LoadTemplates()
        {
            m_Templates.Clear();

            if (!File.Exists(XmlPath))
            {
                Utility.WriteConsoleColor(ConsoleColor.Yellow, "[BulletinContracts] Файл BulletinContracts.xml не найден. Создаю шаблон по умолчанию...");
                CreateDefaultXml();
            }

            try
            {
                XDocument doc = XDocument.Load(XmlPath);
                foreach (XElement el in doc.Root.Elements("Contract"))
                {
                    ContractTemplate tpl = new ContractTemplate
                    {
                        Type = (string)el.Attribute("Type") ?? "Hunt",
                        Author = (string)el.Element("Author") ?? "Неизвестный заказчик",
                        Subject = (string)el.Element("Subject") ?? "Контракт",
                        TargetName = (string)el.Element("TargetName") ?? "Цель",
                        MinCount = (int?)el.Element("MinCount") ?? 5,
                        MaxCount = (int?)el.Element("MaxCount") ?? 10,
                        RewardPerUnit = (int?)el.Element("RewardPerUnit") ?? 100
                    };

                    XElement linesEl = el.Element("Lines");
                    if (linesEl != null)
                    {
                        foreach (XElement line in linesEl.Elements("Line"))
                        {
                            tpl.Lines.Add(line.Value);
                        }
                    }

                    m_Templates.Add(tpl);
                }

                Utility.WriteConsoleColor(ConsoleColor.Green, $"[BulletinContracts] Успешно загружено контрактов из XML: {m_Templates.Count}");
            }
            catch (Exception ex)
            {
                Utility.WriteConsoleColor(ConsoleColor.Red, $"[BulletinContracts] Ошибка чтения XML: {ex.Message}");
            }
        }

        private static void CreateDefaultXml()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(XmlPath));
                XDocument doc = new XDocument(
                    new XElement("BulletinContracts",
                        new XElement("Contract",
                            new XAttribute("Type", "Hunt"),
                            new XElement("Author", "Гильдия Охотников"),
                            new XElement("Subject", "Охота на Эттинов"),
                            new XElement("TargetName", "Ettin (Эттинов)"),
                            new XElement("MinCount", 5),
                            new XElement("MaxCount", 15),
                            new XElement("RewardPerUnit", 150),
                            new XElement("Lines",
                                new XElement("Line", "Требуется зачистка окрестностей!"),
                                new XElement("Line", "Цель: убить {count} {target}."),
                                new XElement("Line", "Награда: {reward} золотых.")
                            )
                        )
                    )
                );
                doc.Save(XmlPath);
            }
            catch (Exception ex)
            {
                Utility.WriteConsoleColor(ConsoleColor.Red, $"[BulletinContracts] Не удалось создать XML по умолчанию: {ex.Message}");
            }
        }
    }

    public class DummyPoster : Mobile
    {
        public DummyPoster(string name) { Name = name; }
        public DummyPoster(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); reader.ReadInt(); }
    }
}