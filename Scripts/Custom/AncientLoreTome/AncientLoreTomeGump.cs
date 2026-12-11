using System;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VirtueQuests
{
    /// <summary>
    /// Оглавление AncientLoreTome: список открытых свитками записей
    /// и чтение выбранной записи.
    /// </summary>
    public class AncientLoreTomeGump : Gump
    {
        public const string CoreEntryId = "@core";

        private const int CoreButton = 1;
        private const int DecodeButton = 2;
        private const int EntryButtonOffset = 10;

        private readonly AncientLoreTome m_Tome;
        private readonly Mobile m_From;
        private readonly string m_ReadEntryId;

        public AncientLoreTomeGump(AncientLoreTome tome, Mobile from)
            : this(tome, from, null)
        {
        }

        public AncientLoreTomeGump(AncientLoreTome tome, Mobile from, string readEntryId)
            : base(100, 100)
        {
            m_Tome = tome;
            m_From = from;
            m_ReadEntryId = readEntryId;

            if (!string.IsNullOrEmpty(readEntryId))
                RenderEntry(readEntryId);
            else
                RenderList();
        }

        private void RenderList()
        {
            AddPage(0);
            AddBackground(0, 0, 520, 440, 0x1E46);
            AddAlphaRegion(15, 15, 490, 410);

            AddHtml(40, 28, 440, 28, Color("Древний фолиант", 0xC8A0), false, false);
            AddImageTiled(40, 58, 440, 2, 0x2424);

            AddLabel(40, 68, 0x35, "Открыто записей: " + m_Tome.UnlockedEntryCount);

            int y = 100;
            var entries = m_Tome.GetUnlockedEntries();

            if (entries.Count == 0)
            {
                AddHtml(40, y, 440, 40, Color("Страницы пока пусты. Найдите древние свитки и перенесите их знания в фолиант.", 0x3B2), false, false);
                y += 50;
            }
            else
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    AncientLoreEntry entry = AncientLoreEntries.Get(entries[i]);

                    if (entry == null)
                        continue;

                    AddButton(40, y, 0x15E1, 0x15E5, EntryButtonOffset + i, GumpButtonType.Reply, 0);
                    AddHtml(70, y - 2, 400, 22, Color(entry.Title, 0x7FFF), false, false);

                    y += 32;
                }
            }

            if (m_Tome.IsDecoded)
            {
                AddButton(40, 375, 0x15E1, 0x15E5, CoreButton, GumpButtonType.Reply, 0);
                AddLabel(70, 379, 0x481, "Основные знания фолианта");
            }
            else
            {
                AddButton(40, 375, 0x15E1, 0x15E5, DecodeButton, GumpButtonType.Reply, 0);
                AddLabel(70, 379, 0x481, "Расшифровать оставшиеся страницы");
            }

            AddButton(235, 405, 0x15E1, 0x15E5, 0, GumpButtonType.Reply, 0);
            AddLabel(265, 408, 0x35, "Закрыть");
        }

        private void RenderEntry(string entryId)
        {
            string title;
            string text;

            if (entryId == CoreEntryId)
            {
                title = string.IsNullOrEmpty(m_Tome.LoreTitle) ? "Основные знания" : m_Tome.LoreTitle;
                text = m_Tome.LoreText ?? "Страницы этого раздела пока пусты.";
            }
            else
            {
                AncientLoreEntry entry = AncientLoreEntries.Get(entryId);

                if (entry == null)
                {
                    title = "Неизвестная запись";
                    text = "Эти руны не поддаются прочтению.";
                }
                else
                {
                    title = entry.Title;
                    text = entry.Text;
                }
            }

            AddPage(0);
            AddBackground(0, 0, 520, 440, 0x1E46);
            AddAlphaRegion(15, 15, 490, 410);

            AddHtml(40, 28, 440, 28, Color(title, 0xC8A0), false, false);
            AddImageTiled(40, 58, 440, 2, 0x2424);
            AddHtml(40, 72, 440, 300, Color(ToHtml(text), 0x7FFF), false, true);

            AddButton(40, 400, 0x15E1, 0x15E5, CoreButton, GumpButtonType.Reply, 0);
            AddLabel(70, 403, 0x481, "Назад к оглавлению");
        }

        private static string ToHtml(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            return text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br>");
        }

        private static string Color(string text, int color)
        {
            return String.Format("<BASEFONT COLOR=#{0:X6}>{1}</BASEFONT>", color, text);
        }

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            Mobile from = sender.Mobile;

            if (from == null || m_Tome == null || m_Tome.Deleted)
                return;

            if (!string.IsNullOrEmpty(m_ReadEntryId))
            {
                if (info.ButtonID == CoreButton)
                {
                    from.CloseGump(typeof(AncientLoreTomeGump));
                    from.SendGump(new AncientLoreTomeGump(m_Tome, from));
                }

                return;
            }

            switch (info.ButtonID)
            {
                case 0:
                    return;
                case CoreButton:
                {
                    from.CloseGump(typeof(AncientLoreTomeGump));
                    from.SendGump(new AncientLoreTomeGump(m_Tome, from, CoreEntryId));
                    return;
                }
                case DecodeButton:
                {
                    from.CloseGump(typeof(AncientLoreTomeGump));
                    m_Tome.StartStudying(from);
                    return;
                }
            }

            int index = info.ButtonID - EntryButtonOffset;

            if (index >= 0 && index < m_Tome.UnlockedEntryCount)
            {
                var entries = m_Tome.GetUnlockedEntries();

                if (index < entries.Count)
                {
                    from.CloseGump(typeof(AncientLoreTomeGump));
                    from.SendGump(new AncientLoreTomeGump(m_Tome, from, entries[index]));
                }
            }
        }
    }
}
