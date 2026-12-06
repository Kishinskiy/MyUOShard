using System;
using Server;
using Server.Engines.Quests;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.EpicAlignment
{
    public class DeliverHeartQuest : BaseQuest
    {
        // Указываем, что после сдачи этого квеста сразу откроется второй квест цепочки!
        // public override Type NextQuest => typeof(AvatarAscensionQuest);

        public override object Title => "Трофей Бездны";

        public override object Description =>
            "В твоих руках пульсирует темной энергией Сердце Малкора.<br><br>" +
            "Столь могущественный артефакт нельзя оставлять без присмотра. Отнеси его Великому Магистру Аурелиусу в Moonglow " +
            "(или Верховному Некроманту в Umbra, если твоя душа принадлежит Тьме), чтобы узнать, как распорядиться этой силой.";

        public override object Refuse => "Ты решил пока оставить сердце при себе.";

        public override object Uncomplete => "Сердце Малкора все еще при тебе. Отнеси его Великому Магистру в Moonglow.";

        public override object Complete =>
            "Невероятно... Тебе удалось сокрушить самого Владыку Бездны и добыть его сердце!<br><br>" +
            "Эта эссенция открывает путь к древнему обряду Вознесения. Но прежде чем мы начнем ритуал, тебе предстоит пройти еще одно испытание...";

        public DeliverHeartQuest() : base()
        {
            // Цель: доставить 1 сердце Малкора Магистру Аурелиусу в Moonglow
            AddObjective(new DeliverObjective(typeof(EssenceOfAbyssLord),
                "Сердце Малкора: Эссенция Бездны", 1, typeof(MageGuildmaster), //TODO: Заменить на кастомного персонажа
                "Великий Магистр Аурелиус (Moonglow)"));

            // Награда за первый этап — только переход к следующему шагу цепочки
            AddReward(new BaseReward("Тайное знание обряда Вознесения"));
            
        }

        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write(0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
