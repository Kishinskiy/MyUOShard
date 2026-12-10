using System;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.VirtueQuests
{
	public static class LoreTomeDropMod
	{
		// Настройки (Config/AncientLoreTome.cfg)
		private static readonly double ChampionDropChance = Config.Get("AncientLoreTome.ChampionDropChance", 0.50);
		private static readonly double ParagonDropChance = Config.Get("AncientLoreTome.ParagonDropChance", 0.15);

		public static void Initialize()
		{
			EventSink.CreatureDeath += OnCreatureDeath;
		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			BaseCreature victim = e.Creature as BaseCreature;
			Container corpse = e.Corpse;

			if (victim == null || corpse == null || corpse.Deleted)
				return;

			// Не даём фолианты с призванных, подконтрольных и благословлённых существ
			if (victim.Blessed || victim.Controlled || victim.Summoned)
				return;

			if (victim is BaseChampion || victim is BasePeerless)
			{
				// Шанс выпадения неизученного фолианта с Чемпиона или Пирлесс-босса
				if (Utility.RandomDouble() < ChampionDropChance)
					corpse.DropItem(new AncientLoreTome());
			}
			else if (victim.IsParagon)
			{
				if (Utility.RandomDouble() < ParagonDropChance)
					corpse.DropItem(new AncientLoreTome());
			}
		}
	}
}
