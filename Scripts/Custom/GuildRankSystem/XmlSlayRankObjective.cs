using System;
using Server;
using Server.Mobiles;

namespace Server.Engines.Quests
{
	public class XmlSlayRankObjective : BaseObjective
	{
		private int m_TargetRank;

		public override object ObjectiveDescription
		{
			get { return $"Убейте {MaxProgress} монстров {m_TargetRank}-го ранга и выше (убито: {CurProgress}/{MaxProgress})."; }
		}

		public XmlSlayRankObjective() : base(1)
		{
			m_TargetRank = 10;
		}

		public XmlSlayRankObjective(int targetRank, int amount) : base(amount)
		{
			m_TargetRank = targetRank;
		}

		public static void Initialize()
		{
			EventSink.CreatureDeath += OnCreatureDeath;
		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			if (e.Killer is PlayerMobile pm && e.Creature is BaseCreature bc && pm.Quests != null)
			{
				foreach (BaseQuest quest in pm.Quests)
				{
					if (quest is DynamicXmlGuildQuest)
					{
						foreach (BaseObjective obj in quest.Objectives)
						{
							if (obj is XmlSlayRankObjective rankObj && !rankObj.Completed)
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
		
            if (monsterRank > 0 && monsterRank <= m_TargetRank)
            {
                CurProgress = Math.Min(MaxProgress, CurProgress + 1);
                pm.SendMessage(0x59, $"Убит монстр {monsterRank}-го ранга! Прогресс: {CurProgress}/{MaxProgress}");
		
                if (CurProgress >= MaxProgress)
                {
                    Complete();
                }
            }
        }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(m_TargetRank);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_TargetRank = reader.ReadInt();
		}
	}
}
