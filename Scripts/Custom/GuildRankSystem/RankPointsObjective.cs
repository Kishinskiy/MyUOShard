using System;
using Server;
using Server.Mobiles;

namespace Server.Engines.Quests
{
    public class RankPointsObjective : BaseObjective
    {
        public override object ObjectiveDescription
        {
            get { return $"Наберите {MaxProgress:N0} очков охоты, побеждая монстров (набрано: {CurProgress:N0}/{MaxProgress:N0})."; }
        }

        public RankPointsObjective() : base(5000)
        {
        }

        public RankPointsObjective(int maxProgress = 5000) : base(maxProgress)
        {
        }

        public static void Initialize()
        {
            EventSink.CreatureDeath += OnCreatureDeath;
        }

        private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            if (e.Killer is PlayerMobile pm && e.Creature is BaseCreature bc)
            {
                if (pm.Quests == null)
                    return;

                foreach (BaseQuest quest in pm.Quests)
                {
                    if (quest is DynamicXmlGuildQuest)
                    {
                        foreach (BaseObjective obj in quest.Objectives)
                        {
                            if (obj is RankPointsObjective rankObj && !rankObj.Completed)
                            {
                                rankObj.ProcessKill(pm, bc);
                            }
                        }
                    }
                }
            }
        }

        public void ProcessKill(PlayerMobile pm, BaseCreature bc)
        {
            int monsterRank = RankSystemHelper.GetMonsterRank(bc);

            if (monsterRank == 0)
                return;

            bool isFelucca = bc.Map == Map.Felucca;
            int earned = RankSystemHelper.CalculateEarnedPoints(pm.QuestGuildRank, monsterRank, isFelucca);

            if (earned > 0)
            {
                CurProgress = Math.Min(MaxProgress, CurProgress + earned);
                pm.SendMessage(0x59, $"Убит враг {monsterRank}-го ранга! Очки испытания: +{earned} ({CurProgress:N0}/{MaxProgress:N0})");

                if (CurProgress >= MaxProgress)
                {
                    Complete();
                }
            }
            else
            {
                int targetRank = Math.Max(1, pm.QuestGuildRank - 1);
                int maxAllowedRank = Math.Min(10, targetRank + RankSystemHelper.MaxWeakRankDiff);
                pm.SendMessage(0x22, $"Этот враг ({monsterRank}-й ранг) слишком слаб для вашего ранга (нужны враги не ниже {maxAllowedRank}-го ранга).");
            }
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
        }
    }
}
