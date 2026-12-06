using System;
using System.Collections.Generic;
using Server;
using Server.Commands;
using Server.ContextMenus;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Accounting;


namespace Server.CustomSkills
{
    public enum CustomSkillName
    {
        RelicHunting = 0,   // Кладоискательство
        BossSlaying = 1,    // Охота на боссов
        IronWill = 2,       // Железная воля (защита)
        JewelryCrafting = 3 // Ювелирное дело
    }

    public enum CustomSkillLock
    {
        Up = 0,     // Растет
        Down = 1,   // Падает при нехватке капа
        Locked = 2  // Заблокирован
    }

    public class CustomSkillInfo
    {
        public CustomSkillName Skill { get; }
        public string Name { get; }
        public string Description { get; }

        public CustomSkillInfo(CustomSkillName skill, string name, string description)
        {
            Skill = skill;
            Name = name;
            Description = description;
        }
    }

    public static class CustomSkillManager
    {
        public static readonly Dictionary<CustomSkillName, CustomSkillInfo> Registry = new Dictionary<CustomSkillName, CustomSkillInfo>
        {
            {
                CustomSkillName.RelicHunting,
                new CustomSkillInfo(CustomSkillName.RelicHunting, "Кладоискательство", "+до 50% золота с монстров и шанс найти самоцветы.")
            },
            {
                CustomSkillName.BossSlaying,
                new CustomSkillInfo(CustomSkillName.BossSlaying, "Охота на боссов", "+до 25% урона по Парагонам и Боссам.")
            },
            {
                CustomSkillName.IronWill,
                new CustomSkillInfo(CustomSkillName.IronWill, "Железная воля", "До 15% шанса поглотить половину входящего урона.")
            },
            {
                CustomSkillName.JewelryCrafting,
                new CustomSkillInfo(CustomSkillName.JewelryCrafting, "Ювелирное дело", "Огранка самоцветов, создание реликвий и инкрустация.")
            }
        };

        public static void Initialize()
        {
            CommandSystem.Register("CSkills", AccessLevel.Player, e =>
            {
                OpenCustomSkillsGump(e.Mobile);
            });

            // Команда для ГМов: [SetCSkill RelicHunting 1000
            CommandSystem.Register("SetCSkill", AccessLevel.GameMaster, e =>
            {
                if (e.Arguments.Length < 2)
                {
                    e.Mobile.SendMessage("Использование: [SetCSkill <ИмяНавыка> <ЗначениеВДесятых>");
                    return;
                }

                if (Enum.TryParse(e.Arguments[0], true, out CustomSkillName skill) && int.TryParse(e.Arguments[1], out int val))
                {
                    SetRawValue(e.Mobile, skill, val);
                    e.Mobile.SendMessage($"Навык {skill} установлен на {val / 10.0:F1}");
                }
            });

            // Подсказка игроку при входе в мир, как открыть окно кастомных навыков
            EventSink.Login += OnPlayerLogin;
        }

        private static void OnPlayerLogin(LoginEventArgs e)
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendMessage(0x59, "Доступны особые навыки! Введите команду [CSkills, чтобы открыть меню развития.");
            }
        }

        public static void OpenCustomSkillsGump(Mobile from)
        {
            if (from == null)
                return;

            from.CloseGump(typeof(CustomSkillsGump));
            from.SendGump(new CustomSkillsGump(from));
        }

        private static string GetKey(Mobile m, CustomSkillName skill, string suffix)
        {
            return $"CSkill_{m.Serial.Value}_{(int)skill}_{suffix}";
        }

        // Текущее значение навыка (в десятых, 1000 = 100.0)
        public static int GetRawValue(Mobile m, CustomSkillName skill)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                string val = acct.GetTag(GetKey(m, skill, "Val"));
                if (int.TryParse(val, out int result))
                    return result;
            }
            return 0;
        }

        public static void SetRawValue(Mobile m, CustomSkillName skill, int value)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                int cap = GetRawCap(m, skill);
                value = Math.Max(0, Math.Min(value, cap));
                acct.SetTag(GetKey(m, skill, "Val"), value.ToString());
            }
        }

        // Индивидуальный потолок навыка (по умолчанию 1000 = 100.0)
        public static int GetRawCap(Mobile m, CustomSkillName skill)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                string val = acct.GetTag(GetKey(m, skill, "Cap"));
                if (int.TryParse(val, out int result))
                    return result;
            }
            return 1000;
        }

        public static void SetRawCap(Mobile m, CustomSkillName skill, int cap)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                acct.SetTag(GetKey(m, skill, "Cap"), cap.ToString());
            }
        }

        // Статус стрелки (Up / Down / Locked)
        public static CustomSkillLock GetLock(Mobile m, CustomSkillName skill)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                string val = acct.GetTag(GetKey(m, skill, "Lock"));
                if (int.TryParse(val, out int result) && Enum.IsDefined(typeof(CustomSkillLock), result))
                    return (CustomSkillLock)result;
            }
            return CustomSkillLock.Up;
        }

        public static void SetLock(Mobile m, CustomSkillName skill, CustomSkillLock lockState)
        {
            if (m is PlayerMobile pm && pm.Account is Account acct)
            {
                acct.SetTag(GetKey(m, skill, "Lock"), ((int)lockState).ToString());
            }
        }

        // Сумма всех кастомных навыков
        public static int GetCustomSkillsTotal(Mobile m)
        {
            int total = 0;
            foreach (CustomSkillName skill in Enum.GetValues(typeof(CustomSkillName)))
            {
                total += GetRawValue(m, skill);
            }
            return total;
        }

        // Общая сумма (Стандартные навыки + Кастомные навыки)
        public static int GetGrandTotalSkills(Mobile m)
        {
            return m.SkillsTotal + GetCustomSkillsTotal(m);
        }

        // Проверка и рост навыка (с учетом общего SkillsCap и стрелок вниз)
        public static void CheckGain(Mobile m, CustomSkillName skill, double chance)
        {
            if (m == null || !m.Player)
                return;

            if (GetLock(m, skill) != CustomSkillLock.Up)
                return;

            int current = GetRawValue(m, skill);
            int cap = GetRawCap(m, skill);

            if (current >= cap)
                return;

            if (Utility.RandomDouble() >= chance)
                return;

            // Проверяем, есть ли место в общем SkillsCap персонажа
            if (GetGrandTotalSkills(m) >= m.SkillsCap)
            {
                // Ищем кастомный навык со стрелкой ВНИЗ, чтобы забрать 0.1 у него
                bool lowered = false;
                foreach (CustomSkillName other in Enum.GetValues(typeof(CustomSkillName)))
                {
                    if (other != skill && GetLock(m, other) == CustomSkillLock.Down)
                    {
                        int otherVal = GetRawValue(m, other);
                        if (otherVal > 0)
                        {
                            SetRawValue(m, other, otherVal - 1);
                            lowered = true;
                            break;
                        }
                    }
                }

                if (!lowered)
                    return; // Свободного места в общем капе нет! Нужен SkillCapScroll
            }

            int newVal = current + 1;
            SetRawValue(m, skill, newVal);

            string skillName = Registry[skill].Name;
            m.SendMessage(0x59, $"Ваш навык [{skillName}] вырос на 0.1! Теперь: {newVal / 10.0:F1}");

            if (m.HasGump(typeof(CustomSkillsGump)))
            {
                OpenCustomSkillsGump(m);
            }
        }
    }

    // Перенесенный класс пункта меню (может использоваться в кастомных предметах или NPC)
    public class CustomSkillsMenuEntry : ContextMenuEntry
    {
        private readonly Mobile m_From;

        public CustomSkillsMenuEntry(Mobile from) : base(6123, -1) // 6123 = "Skills" в клиенте UO
        {
            m_From = from;
        }

        public override void OnClick()
        {
            CustomSkillManager.OpenCustomSkillsGump(m_From);
        }
    }
}
