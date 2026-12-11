using System;
using Server;
using Server.Engines.Quests;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.VirtueQuests
{
    /// <summary>
    /// Хранитель древних знаний — выдаёт цепочку расследований,
    /// связанную с AncientLoreTome.
    /// </summary>
    public class AncientLoreQuester : MondainQuester
    {
        public override Type[] Quests => null;

        public static AncientLoreQuester TramInstance { get; set; }

        public static void Initialize()
        {
            if (TramInstance == null)
            {
                TramInstance = new AncientLoreQuester();
                TramInstance.MoveToWorld(new Point3D(4300, 975, 10), Siege.SiegeShard ? Map.Felucca : Map.Trammel);
                TramInstance.Direction = Direction.South;
            }
        }

        [Constructable]
        public AncientLoreQuester()
            : base("Хранитель", "древних знаний")
        {
        }

        public AncientLoreQuester(Serial serial)
            : base(serial)
        {
        }

        public override void InitBody()
        {
            Name = "Хранитель древних знаний";
            InitStats(100, 100, 25);

            Female = false;
            CantWalk = true;

            Race = Race.Human;
            Hue = Race.RandomSkinHue();
            HairItemID = Race.RandomHair(false);
            HairHue = Race.RandomHairHue();
            FacialHairItemID = Race.RandomFacialHair(false);
            FacialHairHue = Race.RandomHairHue();
        }

        public override void InitOutfit()
        {
            AddItem(new Backpack());

            SetWearable(new Robe(), 0x1BB);
            SetWearable(new Shoes(), 0x1BB);
            SetWearable(new WizardsHat(), 0x1BB);
        }

        public override void OnDoubleClick(Mobile m)
        {
            PlayerMobile pm = m as PlayerMobile;

            if (pm == null)
                return;

            if (!InRange(pm.Location, 5))
            {
                SayTo(pm, "Подойдите ближе, дитя. Древние знания не любят крика через зал.");
                return;
            }

            AncientLoreQuest1 quest1 = QuestHelper.GetQuest<AncientLoreQuest1>(pm);

            if (quest1 != null)
            {
                if (quest1.Completed)
                {
                    quest1.GiveRewards();
                }
                else
                {
                    pm.SendGump(new MondainQuestGump(quest1, MondainQuestGump.Section.InProgress, false));
                    quest1.InProgress();
                }

                return;
            }

            AncientLoreQuest2 quest2 = QuestHelper.GetQuest<AncientLoreQuest2>(pm);

            if (quest2 != null)
            {
                if (quest2.Completed)
                {
                    quest2.GiveRewards();
                }
                else
                {
                    pm.SendGump(new MondainQuestGump(quest2, MondainQuestGump.Section.InProgress, false));
                    quest2.InProgress();
                }

                return;
            }

            if (HasCompleted(pm, typeof(AncientLoreQuest1)))
            {
                if (!HasCompleted(pm, typeof(AncientLoreQuest2)))
                {
                    if (QuestHelper.QuestLimitReached(pm))
                        return;

                    BaseQuest nextQuest = QuestHelper.RandomQuest(pm, new Type[] { typeof(AncientLoreQuest2) }, this);

                    if (nextQuest != null)
                        pm.SendGump(new MondainQuestGump(nextQuest));

                    return;
                }

                SayTo(pm, "Вы уже постигли все тайны, что я мог доверить смертному. Пусть страницы хранят вас.");
                return;
            }

            if (QuestHelper.QuestLimitReached(pm))
                return;

            BaseQuest quest = QuestHelper.RandomQuest(pm, new Type[] { typeof(AncientLoreQuest1) }, this);

            if (quest != null)
                pm.SendGump(new MondainQuestGump(quest));
        }

        private static bool HasCompleted(PlayerMobile pm, Type questType)
        {
            QuestRestartInfo info = QuestHelper.GetRestartInfo(pm, questType);

            return info != null && info.RestartTime == DateTime.MaxValue;
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            if (Map != null)
                TramInstance = this;
        }
    }
}
