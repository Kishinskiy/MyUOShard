using System;
using Server.CustomSkills;
using Server.Items;
using Server.Mobiles;

namespace Server.Misc
{
	public class SkillCapLootHook
	{
		public static void Initialize()
		{
			EventSink.CreatureDeath += OnCreatureDeath;
		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			BaseCreature bc = e.Creature as BaseCreature;
			Container corpse = e.Corpse;

			if (bc == null || corpse == null || corpse.Deleted || bc.Controlled || bc.Summoned || bc.NoLootOnDeath)
				return;

			double capChance = 0.0;
			double psChance = 0.0;
			int scrollTier = 1;

			// 1. Обычные монстры (от 1500 Fame) -> Тир 1 (+5..+15)
			if (bc.Fame >= 1500)
			{
				capChance = Config.Get("PlayerCaps.RegularScrollDropChance", 0.015);
				psChance = Config.Get("PlayerCaps.RegularPowerScrollDropChance", 0.01);
			}

			// 2. Парагоны -> Тир 2 (+10..+20)
			if (bc.IsParagon)
			{
				capChance = Math.Max(capChance, Config.Get("PlayerCaps.ParagonScrollDropChance", 0.15));
				psChance = Math.Max(psChance, Config.Get("PlayerCaps.ParagonPowerScrollDropChance", 0.10));
				scrollTier = Math.Max(scrollTier, 2);
			}

			// 3. Боссы и Мини-боссы -> Тир 3 (+15..+20) или Тир 2 (+10..+20)
			if (bc is BaseChampion || bc is BasePeerless || bc.Fame >= 24000)
			{
				capChance = Math.Max(capChance, Config.Get("PlayerCaps.BossScrollDropChance", 0.35));
				psChance = Math.Max(psChance, Config.Get("PlayerCaps.BossPowerScrollDropChance", 0.25));
				scrollTier = 3;
			}
			else if (bc.Fame >= 15000)
			{
				capChance = Math.Max(capChance, Config.Get("PlayerCaps.MiniBossScrollDropChance", 0.10));
				psChance = Math.Max(psChance, Config.Get("PlayerCaps.MiniBossPowerScrollDropChance", 0.07));
				scrollTier = Math.Max(scrollTier, 2);
			}

			// Выпадение свитка расширения общего капа с учетом тира врага
			if (capChance > 0 && Utility.RandomDouble() < capChance)
			{
				corpse.DropItem(SkillCapScroll.CreateRandomScroll(scrollTier));
				NotifyKiller(bc, "В останках поверженного чудовища блеснул свиток расширения пределов!");
			}

			// Выпадение свитка силы для кастомных навыков (105-120) с учетом тира врага
			if (psChance > 0 && Utility.RandomDouble() < psChance)
			{
				corpse.DropItem(CustomPowerScroll.CreateRandomScroll(scrollTier));
				NotifyKiller(bc, "В останках поверженного чудовища блеснул свиток силы!");
			}
		}

		private static void NotifyKiller(BaseCreature creature, string message)
		{
			Mobile topDamager = creature.GetHighestDamager();

			if (topDamager != null && topDamager.Player)
			{
				topDamager.SendMessage(0x35, message);
			}
		}
	}
}
