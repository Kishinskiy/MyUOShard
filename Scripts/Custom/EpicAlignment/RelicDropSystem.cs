using System;
using System.Collections;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.VirtueQuests
{
	public static class RelicDropSystem
	{
		// =========================================================================
		// НАСТРОЙКИ ШАНСОВ ВЫПАДЕНИЯ (от 0.0 до 1.0, где 0.50 = 50%, 0.03 = 3%)
		// =========================================================================

		// Шанс выпадения реликвий с боссов Чемпионов (Neira, Barracoon, Rikktor)
		public static double ChampionBossDropChanceFelucca = 0.50; // 50% в Felucca
		public static double ChampionBossDropChanceOther = 0.25;   // 25% в Trammel/других мирах


		public static void Initialize()
		{
			EventSink.CreatureDeath += OnCreatureDeath;

		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			BaseCreature bc = e.Creature as BaseCreature;
			Container corpse = e.Corpse;

			if (bc == null || corpse == null || corpse.Deleted)
				return;

			// Игнорируем призванных и прирученных существ
			if (bc.Summoned || bc.Controlled)
				return;

			Map map = corpse.Map;
			if (map == null || map == Map.Internal)
				return;

			bool isFelucca = (map == Map.Felucca);
			double bossChance = isFelucca ? ChampionBossDropChanceFelucca : ChampionBossDropChanceOther;

			// 1. Книга Истины — с Neira (Чемпион Deceit)
			if (bc is Neira)
			{
				if (Utility.RandomDouble() < bossChance)
				{
					DropRelicToCorpse(corpse, new BookOfTruth(), "В останках некроманта обнаружена древняя Книга Истины!");
				}
			}
			// 2. Свеча Любви — с Barracoon (Чемпион Despise)
			else if (bc is Barracoon)
			{
				if (Utility.RandomDouble() < bossChance)
				{
					DropRelicToCorpse(corpse, new CandleOfLove(), "Среди трофеев повелителя крыс вспыхивает негасимая Свеча Любви!");
				}
			}
			// 3. Колокол Храбрости — с Rikktor (Чемпион Destard)
			else if (bc is Rikktor)
			{
				if (Utility.RandomDouble() < bossChance)
				{
					DropRelicToCorpse(corpse, new BellOfCourage(), "Из сокровищницы поверженного Рикктора доносится гулкий звон Колокола Храбрости!");
				}
			}

		}

		private static void DropRelicToCorpse(Container corpse, Item relic, string announcement)
		{
			corpse.DropItem(relic);

			// Оповещаем всех игроков в радиусе 18 тайлов от трупа
			IPooledEnumerable eable = corpse.GetClientsInRange(18);
			foreach (NetState ns in eable)
			{
				if (ns.Mobile != null)
				{
					ns.Mobile.SendMessage(0x58, announcement);
					ns.Mobile.PlaySound(0x1F7);
				}
			}
			eable.Free();
		}
	}
}
