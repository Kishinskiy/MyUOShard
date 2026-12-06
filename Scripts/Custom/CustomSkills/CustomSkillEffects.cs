using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.CustomSkills
{
    public class CustomSkillEffects
    {
        public static void Initialize()
        {
            EventSink.CreatureDeath += OnCreatureDeath;
            EventSink.AggressiveAction += OnAggressiveAction;
        }

        // Прокачка боевых навыков при атаке
        private static void OnAggressiveAction(AggressiveActionEventArgs e)
        {
            Mobile aggressor = e.Aggressor;
            Mobile defender = e.Aggressed;

            // 1. Охота на боссов (качается при атаке Парагонов и сильных монстров)
            if (aggressor != null && aggressor.Player && defender is BaseCreature bc)
            {
                if (bc.IsParagon || bc.Fame >= 15000)
                {
                    CustomSkillManager.CheckGain(aggressor, CustomSkillName.BossSlaying, 0.04);
                }
            }

            // 2. Железная воля (качается, когда игрока бьют монстры)
            if (defender != null && defender.Player && aggressor is BaseCreature)
            {
                CustomSkillManager.CheckGain(defender, CustomSkillName.IronWill, 0.03);
            }
        }

        // Кладоискательство при убийстве монстров
        private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            BaseCreature bc = e.Creature as BaseCreature;
            Container corpse = e.Corpse;

            if (bc == null || corpse == null || bc.Controlled || bc.Summoned)
                return;

            Mobile killer = bc.LastKiller;
            if (killer is BaseCreature pet && pet.Controlled)
                killer = pet.ControlMaster;

            if (killer == null || !killer.Player)
                return;

            int skill = CustomSkillManager.GetRawValue(killer, CustomSkillName.RelicHunting);

            if (bc.Fame >= 2000)
            {
                CustomSkillManager.CheckGain(killer, CustomSkillName.RelicHunting, 0.05);
            }

            if (skill > 0)
            {
                double factor = skill / 1000.0;
                int bonusGold = (int)(bc.Fame * 0.05 * factor);
                if (bonusGold > 10)
                    corpse.DropItem(new Gold(bonusGold));

                if (Utility.RandomDouble() < (0.05 * factor))
                {
                    corpse.DropItem(Loot.RandomGem());
                    killer.SendMessage(0x44, "Навык Кладоискательства помог найти спрятанный самоцвет!");
                }
            }
        }
    }
}
