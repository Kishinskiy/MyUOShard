using System;
using Server;
using Server.Gumps;
using Server.Network;

namespace Server.CustomSkills
{
    public class CustomSkillsGump : Gump
    {
        private readonly Mobile m_From;

        public CustomSkillsGump(Mobile from) : base(100, 100)
        {
            m_From = from;

            int grandTotal = CustomSkillManager.GetGrandTotalSkills(from);
            int maxCap = from.SkillsCap;

            AddPage(0);
            AddBackground(0, 0, 500, 340, 9270);
            AddAlphaRegion(12, 12, 476, 316);

            AddHtml(20, 20, 460, 25, "<CENTER><BASEFONT COLOR=#FFD700>ДОПОЛНИТЕЛЬНЫЕ НАВЫКИ ПЕРСОНАЖА</BASEFONT></CENTER>", false, false);

            // Полоска общего бюджета Skill Cap
            string capColor = grandTotal >= maxCap ? "#FF5555" : "#55FF55";
            AddHtml(25, 50, 450, 22,
                $"<BASEFONT COLOR=#FFFFFF>Общий лимит (Обычные + Новые): </BASEFONT><BASEFONT COLOR={capColor}>{grandTotal / 10.0:F1} / {maxCap / 10.0:F1}</BASEFONT>",
                false, false);

            int y = 85;
            int index = 0;

            foreach (var kvp in CustomSkillManager.Registry)
            {
                CustomSkillName skill = kvp.Key;
                CustomSkillInfo info = kvp.Value;

                int val = CustomSkillManager.GetRawValue(from, skill);
                int cap = CustomSkillManager.GetRawCap(from, skill);
                CustomSkillLock lockState = CustomSkillManager.GetLock(from, skill);

                // Название и значение навыка
                AddLabel(25, y, 0x480, info.Name);
                AddLabel(290, y, 0x59, $"{val / 10.0:F1} / {cap / 10.0:F1}");

                // Кнопка переключения стрелки (Up / Down / Locked)
                int buttonId = 100 + index;
                int gumpArt = 2436; // Стрелка вверх по умолчанию
                if (lockState == CustomSkillLock.Down)
                    gumpArt = 2438; // Стрелка вниз
                else if (lockState == CustomSkillLock.Locked)
                    gumpArt = 2092; // Замок

                AddButton(420, y + 2, gumpArt, gumpArt, buttonId, GumpButtonType.Reply, 0);

                // Описание бонуса мелким шрифтом ниже
                AddLabel(25, y + 22, 0x3B2, info.Description);

                y += 65;
                index++;
            }

            AddHtml(25, 295, 450, 20, "<BASEFONT COLOR=#AAAAAA>Нажмите на стрелку справа, чтобы изменить режим роста (↑ / ↓ / 🔒).</BASEFONT>", false, false);
        }

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            if (info.ButtonID >= 100 && info.ButtonID < 200)
            {
                int skillIndex = info.ButtonID - 100;
                if (Enum.IsDefined(typeof(CustomSkillName), skillIndex))
                {
                    CustomSkillName skill = (CustomSkillName)skillIndex;
                    CustomSkillLock current = CustomSkillManager.GetLock(m_From, skill);

                    // Циклическое переключение: Up -> Down -> Locked -> Up
                    CustomSkillLock next = (CustomSkillLock)(((int)current + 1) % 3);
                    CustomSkillManager.SetLock(m_From, skill, next);

                    m_From.SendGump(new CustomSkillsGump(m_From));
                }
            }
        }
    }
}
