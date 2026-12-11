using System;
using System.Collections.Generic;
using Server;
using Server.Engines.Quests;
using Server.Items;
using Server.Mobiles;
using Server.Custom.Investigation;

namespace Server.Custom.VirtueQuests
{
    /// <summary>
    /// Связка расследований с цепочкой заданий хранителя AncientLoreTome.
    /// </summary>
    public static class AncientLoreQuestHelper
    {
        public static void NotifyInvestigated(Mobile from, SecretClueObject clue)
        {
            PlayerMobile pm = from as PlayerMobile;

            if (pm == null || clue == null)
                return;

            AncientLoreQuest1 quest = QuestHelper.GetQuest<AncientLoreQuest1>(pm);

            if (quest == null)
                return;

            string clueId = string.IsNullOrEmpty(clue.ClueId)
                ? "serial:" + clue.Serial.Value
                : clue.ClueId;

            quest.RegisterClue(clueId);
        }

        public static void NotifyScrollUnlocked(Mobile from, string entryId)
        {
            PlayerMobile pm = from as PlayerMobile;

            if (pm == null || string.IsNullOrEmpty(entryId))
                return;

            if (AncientLoreEntries.IsFinal(entryId))
            {
                AncientLoreQuest2 finalQuest = QuestHelper.GetQuest<AncientLoreQuest2>(pm);

                if (finalQuest != null)
                    finalQuest.RegisterFinalEntry(entryId);
            }
            else
            {
                AncientLoreQuest1 quest = QuestHelper.GetQuest<AncientLoreQuest1>(pm);

                if (quest != null)
                    quest.RegisterEntry(entryId);
            }
        }
    }

    /// <summary>
    /// Первое задание: исследовать древние улики и собрать первые записи.
    /// </summary>
    public class AncientLoreQuest1 : BaseQuest
    {
        private readonly HashSet<string> m_Clues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> m_Entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool m_Announced;

        public override bool DoneOnce => true;

        public override object Title => "Эхо древних страниц";

        public override object Description =>
            "Хранитель древних знаний поднимает голову от пыльных фолиантов. " +
            "«Вы слышали шёпот? Нет? Значит, вы ещё не касались настоящих тайн. " +
            "По Британии разбросаны обломки знаний: треснувшие плиты, старые шкафы, " +
            "камни у лунных врат. Осмотрите их с помощью Forensics, соберите древние " +
            "свитки и перенесите их записи в фолиант. Три улики и две записи — вот " +
            "первый шаг. Возвращайтесь, когда страницы заговорят».";

        public override object Refuse => "Вы решили не ввязываться в эту странную историю.";

        public override object Uncomplete =>
            "Исследуйте древние улики (Forensics) и перенесите найденные свитки в фолиант.";

        public override object Complete => null;

        public override Type NextQuest => typeof(AncientLoreQuest2);

        public override int AcceptSound => 0x2E8;

        public AncientLoreQuest1()
        {
            AddReward(new BaseReward(typeof(Gold), 500, "золото"));

            AddObjective(new InvestigateCluesObjective());
            AddObjective(new UnlockEntriesObjective());
        }

        public override void OnAccept()
        {
            base.OnAccept();

            if (Owner == null)
                return;

            AncientLoreTome tome = AncientLoreTome.FindInPack(Owner);

            if (tome == null)
            {
                tome = new AncientLoreTome();

                if (Owner.Backpack == null || !Owner.Backpack.TryDropItem(Owner, tome, false))
                    tome.MoveToWorld(Owner.Location, Owner.Map);

                Owner.SendMessage(0x35, "Хранитель передал вам древний фолиант. Теперь знания есть куда собирать.");
            }

            if (tome != null)
            {
                foreach (string id in tome.GetUnlockedEntries())
                {
                    if (!AncientLoreEntries.IsFinal(id))
                        m_Entries.Add(id);
                }
            }

            UpdateObjectives();
        }

        public override void GiveRewards()
        {
            base.GiveRewards();

            // Первое задание не должно предлагаться повторно, даже если игрок
            // откажется от следующего задания и вернётся позже.
            if (Owner != null)
                QuestHelper.Delay(Owner, typeof(AncientLoreQuest1), TimeSpan.MaxValue);
        }

        public void RegisterClue(string clueId)
        {
            if (string.IsNullOrEmpty(clueId) || Completed)
                return;

            if (m_Clues.Add(clueId))
                UpdateObjectives();
        }

        public void RegisterEntry(string entryId)
        {
            if (string.IsNullOrEmpty(entryId) || AncientLoreEntries.IsFinal(entryId) || Completed)
                return;

            if (m_Entries.Add(entryId))
                UpdateObjectives();
        }

        private void UpdateObjectives()
        {
            if (Objectives == null || Objectives.Count < 2)
                return;

            Objectives[0].CurProgress = Math.Min(Objectives[0].MaxProgress, m_Clues.Count);
            Objectives[1].CurProgress = Math.Min(Objectives[1].MaxProgress, m_Entries.Count);

            NotifyIfCompleted();
        }

        private void NotifyIfCompleted()
        {
            if (m_Announced || !Completed)
                return;

            m_Announced = true;

            if (Owner != null)
            {
                Owner.SendMessage(0x35, "Вы собрали достаточно сведений. Вернитесь к Хранителю древних знаний.");
                Owner.PlaySound(UpdateSound);
            }
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version

            writer.Write(m_Announced);

            writer.Write(m_Clues.Count);
            foreach (string clue in m_Clues)
                writer.Write(clue);

            writer.Write(m_Entries.Count);
            foreach (string entry in m_Entries)
                writer.Write(entry);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_Announced = reader.ReadBool();

            int clues = reader.ReadInt();
            for (int i = 0; i < clues; i++)
                m_Clues.Add(reader.ReadString());

            int entries = reader.ReadInt();
            for (int i = 0; i < entries; i++)
                m_Entries.Add(reader.ReadString());
        }

        private class InvestigateCluesObjective : BaseObjective
        {
            public override object ObjectiveDescription =>
                string.Format("Исследуйте древние улики с помощью Forensics ({0}/{1}).", CurProgress, MaxProgress);

            public InvestigateCluesObjective()
                : base(3)
            {
            }
        }

        private class UnlockEntriesObjective : BaseObjective
        {
            public override object ObjectiveDescription =>
                string.Format("Перенесите записи древних свитков в фолиант ({0}/{1}).", CurProgress, MaxProgress);

            public UnlockEntriesObjective()
                : base(2)
            {
            }
        }
    }

    /// <summary>
    /// Второе задание: собрать достаточно знаний, чтобы открыть Печать
    /// Первого Хранителя.
    /// </summary>
    public class AncientLoreQuest2 : BaseQuest
    {
        private bool m_Announced;

        public override bool DoneOnce => true;

        public override object Title => "Печать Первого Хранителя";

        public override object Description =>
            "«Четыре эха уже звучат в вашем фолианте, но этого мало. " +
            "Печать Первого Хранителя не открывается силой — она открывается пониманием. " +
            "Найдите последнюю улику, ту, что хранит самую древнюю запись, и перенесите " +
            "её в фолиант. Когда страницы заговорят вместе, возвращайтесь ко мне».";

        public override object Refuse => "Вы решили не доводить дело до конца.";

        public override object Uncomplete =>
            "Найдите последнюю улику и откройте запись «Печать Первого Хранителя» в фолианте.";

        public override object Complete => null;

        public override int AcceptSound => 0x2E8;

        public AncientLoreQuest2()
        {
            AddReward(new BaseReward(typeof(LorekeeperTitleDeed), "Титул Хранителя Древних Знаний"));
            AddReward(new BaseReward(typeof(Gold), 2000, "золото"));

            AddObjective(new SealObjective());
        }

        public override void OnAccept()
        {
            base.OnAccept();

            if (Owner == null)
                return;

            AncientLoreTome tome = AncientLoreTome.FindInPack(Owner);

            if (tome != null && tome.HasEntry(AncientLoreEntries.SealEntry))
                RegisterFinalEntry(AncientLoreEntries.SealEntry);
        }

        public void RegisterFinalEntry(string entryId)
        {
            if (!AncientLoreEntries.IsFinal(entryId) || Objectives == null || Objectives.Count == 0)
                return;

            if (Objectives[0].CurProgress < Objectives[0].MaxProgress)
                Objectives[0].CurProgress = Objectives[0].MaxProgress;

            NotifyIfCompleted();
        }

        private void NotifyIfCompleted()
        {
            if (m_Announced || !Completed)
                return;

            m_Announced = true;

            if (Owner != null)
            {
                Owner.SendMessage(0x35, "Печать открыта. Вернитесь к Хранителю древних знаний за наградой.");
                Owner.PlaySound(UpdateSound);
            }
        }

        public override void GiveRewards()
        {
            base.GiveRewards();

            // Отмечаем именно завершение (DateTime.MaxValue), чтобы отличить
            // его от отказа от задания в QuestRestartInfo.
            if (Owner != null)
                QuestHelper.Delay(Owner, typeof(AncientLoreQuest2), TimeSpan.MaxValue);
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version
            writer.Write(m_Announced);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_Announced = reader.ReadBool();
        }

        private class SealObjective : BaseObjective
        {
            public override object ObjectiveDescription =>
                string.Format("Откройте последнюю запись в фолианте ({0}/{1}).", CurProgress, MaxProgress);

            public SealObjective()
                : base(1)
            {
            }
        }
    }
}
