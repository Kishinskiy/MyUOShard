using System;
using System.Collections.Generic;
using Server;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Engines.Quests
{
    public static class GuildmasterQuestHook
    {
        private static OnPacketReceive m_OriginalDoubleClickHandler;

        public static void Initialize()
        {
            // Перехватываем стандартный пакет двойного клика (0x06) без правки ядра
            PacketHandler handler = PacketHandlers.GetHandler(0x06);
            if (handler != null)
            {
                m_OriginalDoubleClickHandler = handler.OnReceive;
                PacketHandlers.Register(0x06, 5, true, OnDoubleClickPacket);
            }
        }

        private static void OnDoubleClickPacket(NetState state, PacketReader pvSrc)
        {
            Mobile from = state.Mobile;
            Serial serial = (Serial)pvSrc.ReadInt32();

            // Если игрок дважды кликнул по любому наследнику BaseGuildmaster в радиусе 3 тайлов
            if (from is PlayerMobile pm && serial.IsMobile)
            {
                Mobile target = World.FindMobile(serial);
                if (target is BaseGuildmaster gm && pm.InRange(gm.Location, 3))
                {
                    if (HandleGuildmasterInteraction(pm, gm))
                    {
                        return; // Прерываем стандартный вызов
                    }
                }
            }

            // Во всех остальных случаях возвращаем управление стандартному обработчику ядра
            pvSrc.Seek(1, System.IO.SeekOrigin.Begin);
            m_OriginalDoubleClickHandler?.Invoke(state, pvSrc);
        }

        public static bool HandleGuildmasterInteraction(PlayerMobile pm, BaseGuildmaster gm)
        {
            if (pm == null || gm == null || pm.Quests == null)
                return false;

            // 1. Проверяем активные XML-квесты игрока
            foreach (BaseQuest active in pm.Quests)
            {
                if (active is DynamicXmlGuildQuest)
                {
                    // Проверяем, этот ли гильдмастер выдавал задание
                    if (active.Quester != null && active.Quester != gm)
                    {
                        if (active.Quester is Mobile qm)
                        {
                            string loc = (qm.Region != null && !string.IsNullOrEmpty(qm.Region.Name)) ? qm.Region.Name : "другом городе";
                            gm.SayTo(pm, $"Это поручение тебе выдал {qm.Name} ({loc}). Обратись к нему, чтобы отчитаться.");
                        }
                        else
                        {
                            gm.SayTo(pm, "Это поручение выдал другой гильдмастер. Обратись к нему.");
                        }
                        return true;
                    }

                    // Если гильдмастер тот самый — открываем окно сдачи или прогресса
                    if (active.Completed)
                    {
                        pm.SendGump(new MondainQuestGump(active, MondainQuestGump.Section.Complete, false, true));
                    }
                    else
                    {
                        pm.SendGump(new MondainQuestGump(active, MondainQuestGump.Section.InProgress, false));
                    }
                    return true;
                }
            }

            // 2. Собираем все доступные квесты из XML
            List<BaseQuest> availableQuests = new List<BaseQuest>();
            string masterTypeName = gm.GetType().Name;

            foreach (XmlGuildQuestConfig cfg in XmlGuildQuestManager.Quests)
            {
                if (cfg.GuildType.Equals("Any", StringComparison.OrdinalIgnoreCase) ||
                    masterTypeName.IndexOf(cfg.GuildType, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    DynamicXmlGuildQuest xmlQuest = new DynamicXmlGuildQuest(cfg)
                    {
                        Owner = pm,
                        Quester = gm
                    };

                    if (xmlQuest.CanOffer())
                    {
                        availableQuests.Add(xmlQuest);
                    }
                }
            }

            // 3. Предлагаем квест или открываем окно выбора
            if (availableQuests.Count == 1)
            {
                pm.SendGump(new MondainQuestGump(availableQuests[0]));
                return true;
            }
            else if (availableQuests.Count > 1)
            {
                pm.CloseGump(typeof(GuildQuestSelectGump));
                pm.SendGump(new GuildQuestSelectGump(pm, availableQuests));
                return true;
            }
            else
            {
                // Проверяем 4-часовой кулдаун на ранговые испытания
                TimeSpan remaining = XmlGuildQuestPersistence.GetRemainingRankCooldown(pm);
                if (remaining > TimeSpan.Zero)
                {
                    gm.SayTo(pm, $"Ты недавно прошел испытание. Новое задание на повышение ранга будет доступно через {(int)remaining.TotalHours} ч. {remaining.Minutes} мин.");
                    return true;
                }
            }

            return false;
        }

        public class GuildQuestSelectGump : Gump
        {
            private readonly PlayerMobile m_Player;
            private readonly List<BaseQuest> m_Quests;

            public GuildQuestSelectGump(PlayerMobile player, List<BaseQuest> quests) : base(100, 100)
            {
                m_Player = player;
                m_Quests = quests;

                AddPage(0);
                AddBackground(0, 0, 360, 100 + (quests.Count * 35), 9270);
                AddLabel(25, 20, 1153, $"Выберите задание гильдии (Ваш статус: {player.GetGuildRankTitle()}):");

                for (int i = 0; i < quests.Count; i++)
                {
                    int y = 55 + (i * 35);
                    AddButton(25, y, 4005, 4007, i + 1, GumpButtonType.Reply, 0);
                    AddLabel(65, y + 2, 0x480, quests[i].Title.ToString());
                }
            }

            public override void OnResponse(NetState sender, RelayInfo info)
            {
                int index = info.ButtonID - 1;
                if (index >= 0 && index < m_Quests.Count)
                {
                    m_Player.SendGump(new MondainQuestGump(m_Quests[index]));
                }
            }
        }
    }
}
