using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using Server;
using Server.Mobiles;

namespace Server.Engines.Quests
{
    public static class XmlGuildQuestPersistence
    {
        private static readonly string SaveDir = Path.Combine(Core.BaseDirectory, "Saves", "GuildQuests");
        private static readonly string SavePath = Path.Combine(SaveDir, "ActiveGuildQuests.xml");
        private static readonly string RanksPath = Path.Combine(SaveDir, "PlayerRanks.xml");

        // Хранит время последней сдачи рангового квеста (Serial игрока -> Время UTC)
        private static readonly Dictionary<int, DateTime> RankCooldowns = new Dictionary<int, DateTime>();
        public static readonly TimeSpan RankQuestCooldown = TimeSpan.FromHours(4);

        public static void Configure()
        {
            EventSink.WorldSave += OnWorldSave;
        }

        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.Zero, LoadActiveQuests);
            Timer.DelayCall(TimeSpan.Zero, LoadRanks);
        }

        public static void SetRankCooldown(PlayerMobile pm)
        {
            if (pm != null)
            {
                RankCooldowns[pm.Serial.Value] = DateTime.UtcNow + RankQuestCooldown;

                // Ранг мог только что измениться — сразу сохраняем его,
                // чтобы перезапуск сервера не откатил игрока на "Без ранга".
                SaveRanks();
            }
        }

        public static TimeSpan GetRemainingRankCooldown(PlayerMobile pm)
        {
            if (pm == null)
                return TimeSpan.Zero;

            if (RankCooldowns.TryGetValue(pm.Serial.Value, out DateTime expireTime))
            {
                if (expireTime > DateTime.UtcNow)
                    return expireTime - DateTime.UtcNow;

                RankCooldowns.Remove(pm.Serial.Value);
            }

            return TimeSpan.Zero;
        }

        private static void OnWorldSave(WorldSaveEventArgs e)
        {
            SaveActiveQuests();
            SaveRanks();
        }

        public static void SaveRanks()
        {
            try
            {
                if (!Directory.Exists(SaveDir))
                    Directory.CreateDirectory(SaveDir);

                XElement root = new XElement("PlayerRanks");

                foreach (Mobile m in World.Mobiles.Values)
                {
                    if (m is PlayerMobile pm)
                    {
                        root.Add(new XElement("Rank",
                            new XAttribute("serial", pm.Serial.Value),
                            new XAttribute("value", pm.QuestGuildRank)
                        ));
                    }
                }

                XDocument doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
                doc.Save(RanksPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GuildRankSystem] Ошибка сохранения PlayerRanks.xml: {ex.Message}");
            }
        }

        public static void LoadRanks()
        {
            if (!File.Exists(RanksPath))
                return;

            try
            {
                XDocument doc = XDocument.Load(RanksPath);
                if (doc.Root == null)
                    return;

                int restored = 0;

                foreach (XElement rankEl in doc.Root.Elements("Rank"))
                {
                    int serialVal = (int?)rankEl.Attribute("serial") ?? 0;
                    int value = (int?)rankEl.Attribute("value") ?? 11;

                    if (serialVal <= 0)
                        continue;

                    if (World.FindMobile((Serial)serialVal) is PlayerMobile pm && !pm.Deleted)
                    {
                        pm.QuestGuildRank = value;
                        restored++;
                    }
                }

                Console.WriteLine($"[GuildRankSystem] Восстановлено рангов игроков: {restored}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GuildRankSystem] Ошибка загрузки PlayerRanks.xml: {ex.Message}");
            }
        }

        public static void SaveActiveQuests()
        {
            try
            {
                if (!Directory.Exists(SaveDir))
                    Directory.CreateDirectory(SaveDir);

                XElement root = new XElement("ActiveGuildQuests");

                // 1. Сохраняем активные квесты игроков
                foreach (Mobile m in World.Mobiles.Values)
                {
                    if (m is PlayerMobile pm && pm.Quests != null && pm.Quests.Count > 0)
                    {
                        foreach (BaseQuest q in pm.Quests)
                        {
                            if (q is DynamicXmlGuildQuest dq && dq.Config != null)
                            {
                                int questerSerial = (dq.Quester is Mobile qm) ? qm.Serial.Value : 0;

                                XElement questEl = new XElement("PlayerQuest",
                                    new XAttribute("serial", pm.Serial.Value),
                                    new XAttribute("questId", dq.Config.Id),
                                    new XAttribute("quester", questerSerial)
                                );

                                for (int i = 0; i < dq.Objectives.Count; i++)
                                {
                                    BaseObjective obj = dq.Objectives[i];
                                    questEl.Add(new XElement("Objective",
                                        new XAttribute("index", i),
                                        new XAttribute("progress", obj.CurProgress),
                                        new XAttribute("completed", obj.Completed)
                                    ));
                                }

                                root.Add(questEl);
                            }
                        }
                    }
                }

                // 2. Сохраняем активные кулдауны на ранговые квесты
                XElement cooldownsEl = new XElement("RankCooldowns");
                DateTime now = DateTime.UtcNow;

                foreach (var kvp in RankCooldowns)
                {
                    if (kvp.Value > now)
                    {
                        cooldownsEl.Add(new XElement("Cooldown",
                            new XAttribute("serial", kvp.Key),
                            new XAttribute("expiresUtc", kvp.Value.ToString("o"))
                        ));
                    }
                }
                root.Add(cooldownsEl);

                XDocument doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
                doc.Save(SavePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GuildRankSystem] Ошибка сохранения ActiveGuildQuests.xml: {ex.Message}");
            }
        }

        public static void LoadActiveQuests()
        {
            XmlGuildQuestManager.EnsureLoaded();
            RankCooldowns.Clear();

            // Удаляем сломанные экземпляры DynamicXmlGuildQuest
            foreach (Mobile m in World.Mobiles.Values)
            {
                if (m is PlayerMobile pm && pm.Quests != null)
                {
                    for (int i = pm.Quests.Count - 1; i >= 0; i--)
                    {
                        if (pm.Quests[i] is DynamicXmlGuildQuest dq && dq.Config == null)
                        {
                            pm.Quests.RemoveAt(i);
                        }
                    }
                }
            }

            if (!File.Exists(SavePath))
                return;

            try
            {
                XDocument doc = XDocument.Load(SavePath);
                if (doc.Root == null)
                    return;

                int restoredCount = 0;

                foreach (XElement questEl in doc.Root.Elements("PlayerQuest"))
                {
                    int serialVal = (int?)questEl.Attribute("serial") ?? 0;
                    string questId = (string)questEl.Attribute("questId");

                    if (serialVal <= 0 || string.IsNullOrEmpty(questId))
                        continue;

                    Mobile m = World.FindMobile((Serial)serialVal);
                    if (!(m is PlayerMobile pm) || pm.Deleted || pm.Quests == null)
                        continue;

                    XmlGuildQuestConfig config = XmlGuildQuestManager.Quests.Find(q => q.Id == questId);
                    if (config == null)
                    {
                        Console.WriteLine($"[GuildRankSystem] Не удалось восстановить квест '{questId}' для {pm.Name}: конфиг не найден.");
                        continue;
                    }

                    for (int i = pm.Quests.Count - 1; i >= 0; i--)
                    {
                        if (pm.Quests[i] is DynamicXmlGuildQuest existing && existing.Config != null && existing.Config.Id == questId)
                        {
                            pm.Quests.RemoveAt(i);
                        }
                    }

                    DynamicXmlGuildQuest restoredQuest = new DynamicXmlGuildQuest(config);
                    restoredQuest.Owner = pm;

                    int questerSerial = (int?)questEl.Attribute("quester") ?? 0;
                    if (questerSerial > 0)
                    {
                        Mobile questerMob = World.FindMobile((Serial)questerSerial);
                        if (questerMob != null && !questerMob.Deleted)
                        {
                            restoredQuest.Quester = questerMob;
                        }
                    }


                    foreach (XElement objEl in questEl.Elements("Objective"))
                    {
                        int idx = (int?)objEl.Attribute("index") ?? -1;
                        int progress = (int?)objEl.Attribute("progress") ?? 0;
                        bool completed = (bool?)objEl.Attribute("completed") ?? false;

                        if (idx >= 0 && idx < restoredQuest.Objectives.Count)
                        {
                            restoredQuest.Objectives[idx].CurProgress = progress;
                            if (completed && !restoredQuest.Objectives[idx].Completed)
                            {
                                restoredQuest.Objectives[idx].Complete();
                            }
                        }
                    }

                    pm.Quests.Add(restoredQuest);
                    restoredCount++;
                }

                // Загружаем кулдауны
                XElement cooldownsEl = doc.Root.Element("RankCooldowns");
                if (cooldownsEl != null)
                {
                    DateTime now = DateTime.UtcNow;
                    foreach (XElement cdEl in cooldownsEl.Elements("Cooldown"))
                    {
                        int serialVal = (int?)cdEl.Attribute("serial") ?? 0;
                        string expiresStr = (string)cdEl.Attribute("expiresUtc");

                        if (serialVal > 0 && DateTime.TryParse(expiresStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime expiresUtc))
                        {
                            if (expiresUtc > now)
                            {
                                RankCooldowns[serialVal] = expiresUtc;
                            }
                        }
                    }
                }

                Console.WriteLine($"[GuildRankSystem] Восстановлено квестов: {restoredCount}, активных кулдаунов ранга: {RankCooldowns.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GuildRankSystem] Ошибка загрузки ActiveGuildQuests.xml: {ex.Message}");
            }
        }
    }
}
