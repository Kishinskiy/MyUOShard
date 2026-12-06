using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.CustomSkills;
using Server.Custom.JewelryCrafting;

namespace Server.Engines.Craft
{
	public enum JewelryRecipes
	{
		SapphireMana = 1001,
		EmeraldHCI = 1002,
		DiamondDCI = 1003,
		CitrineRegen = 1004,
		AmethystLMC = 1005,
		TourmalineSSI = 1006,
		AmberLRC = 1007,

		RubyDI = 1101,
		StarSapphireHPI = 1102,
		FireRubySlayer = 1103,
		PerfectEmeraldRegen = 1104,
		DarkSapphireManaRegen = 1105,
		BlueDiamondCasting = 1106,
		TurquoiseCrit = 1107,
		EcruCitrinePot = 1108,
		WhitePearlSSI = 1109,
		BrilliantAmberFCR = 1110,

		VampiricShard = 1201,

		AmuletOfLife = 1301,
		RingOfAstralPower = 1302,
		BraceletOfStorms = 1303,
		EarringsOfVampire = 1304,
		TalismanOfFortune = 1305,

		PhysicalResistGem = 1401,
		FireResistGem = 1402,
		ColdResistGem = 1403,
		PoisonResistGem = 1404,
		EnergyResistGem = 1405
	}

	public class DefJewelryCrafting : CraftSystem
	{
		public override SkillName MainSkill => SkillName.Tinkering;
		public override int GumpTitleNumber => 0;

		private static CraftSystem m_CraftSystem;
		public static CraftSystem CraftSystem => m_CraftSystem ?? (m_CraftSystem = new DefJewelryCrafting());

		public override double GetChanceAtMin(CraftItem item) => 1.0;

		private DefJewelryCrafting() : base(1, 1, 1.25)
		{
		}

		private static double GetJewelrySkill(Mobile from)
		{
			return CustomSkillManager.GetRawValue(from, CustomSkillName.JewelryCrafting) / 10.0;
		}

		private static bool HasAnyForgeNearby(Mobile from, int range = 2)
		{
			if (from == null || from.Map == null)
				return false;

			DefBlacksmithy.CheckAnvilAndForge(from, range, out _, out bool standardForge);
			if (standardForge)
				return true;

			IPooledEnumerable items = from.Map.GetItemsInRange(from.Location, range);
			foreach (Item item in items)
			{
				if (Math.Abs(item.Z - from.Z) > 16)
					continue;

				string typeName = item.GetType().Name;
				if (item is SoulForge ||
				    typeName.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0 ||
				    (item.ItemID >= 0x4263 && item.ItemID <= 0x428A) ||
				    (item.ItemID >= 0x423A && item.ItemID <= 0x424F))
				{
					items.Free();
					return true;
				}
			}

			items.Free();

			return false;
		}

		public override int CanCraft(Mobile from, ITool tool, Type itemType)
		{
			int num = 0;
			if (tool == null || tool.Deleted || tool.UsesRemaining <= 0) return 1044038;
			if (!tool.CheckAccessible(from, ref num)) return num;

			if (!HasAnyForgeNearby(from, 2))
			{
				from.SendMessage(0x22,
					"Для работы ювелирным инструментом встаньте рядом с любой кузницей или SoulForge!");
				return 1044628;
			}

			return 0;
		}

		public override void PlayCraftEffect(Mobile from) => from.PlaySound(0x1F7);

		public override int PlayEndingEffect(Mobile from, bool failed, bool lostMaterial, bool toolBroken, int quality,
			bool makersMark, CraftItem item)
		{
			if (toolBroken)
				from.SendMessage(0x22, "Ваш ювелирный инструмент пришел в негодность.");

			double gainChance = failed ? 0.25 : 0.70;
			CustomSkillManager.CheckGain(from, CustomSkillName.JewelryCrafting, gainChance);

			if (failed)
			{
				from.PlaySound(0x41);
				return lostMaterial ? 1044043 : 1044157;
			}

			from.PlaySound(0x4F);
			return 1044154;
		}

		public override void InitCraftList()
		{
			// =========================================================================
			// ⚙️ ВЫБОР МЕТАЛЛА ОПРАВЫ В МЕНЮ КРАФТА (КНОПКА СЛЕВА ВНИЗУ)
			// =========================================================================
			SetSubRes(typeof(IronIngot), 1044022);

			AddSubRes(typeof(IronIngot), 1044022, 0.0, 1044036, 1044267); // Iron
			AddSubRes(typeof(DullCopperIngot), 1044023, 0.0, 1044036, 1044268); // Dull Copper
			AddSubRes(typeof(ShadowIronIngot), 1044024, 0.0, 1044036, 1044268); // Shadow Iron
			AddSubRes(typeof(CopperIngot), 1044025, 0.0, 1044036, 1044268); // Copper
			AddSubRes(typeof(BronzeIngot), 1044026, 0.0, 1044036, 1044268); // Bronze
			AddSubRes(typeof(GoldIngot), 1044027, 0.0, 1044036, 1044268); // Gold
			AddSubRes(typeof(AgapiteIngot), 1044028, 0.0, 1044036, 1044268); // Agapite
			AddSubRes(typeof(VeriteIngot), 1044029, 0.0, 1044036, 1044268); // Verite
			AddSubRes(typeof(ValoriteIngot), 1044030, 0.0, 1044036, 1044268); // Valorite

			// =========================================================================
			// 🟢 КАТЕГОРИЯ 1: ПЕРВИЧНАЯ ОГРАНКА (ТИР I — ИЗ СЫРЫХ САМОЦВЕТОВ)
			// =========================================================================
			AddTier1Gem("sapphire", "Сапфир Разума (+8 Mana)", 0.0, typeof(Sapphire), "Неограненный сапфир", 3, 5, 1144,
				SkillName.Meditation);
			AddTier1Gem("emerald", "Изумруд Точности (+5% HCI)", 0.0, typeof(Emerald), "Неограненный изумруд", 3, 5,
				1168, SkillName.Tactics);
			AddTier1Gem("diamond", "Алмаз Защиты (+5% DCI)", 5.0, typeof(Diamond), "Неограненный алмаз", 3, 5, 1150,
				SkillName.Parry);
			AddTier1Gem("citrine", "Цитрин Выносливости (+5 Stam Regen / +30 Luck)", 10.0, typeof(Citrine),
				"Неограненный цитрин", 3, 5, 1166, SkillName.Anatomy);
			AddTier1Gem("amber", "Янтарь Снабжения (+10% LRC)", 10.0, typeof(Amber), "Неограненный янтарь", 3, 5, 1170,
				SkillName.Magery);

			AddTier1Gem("ruby", "Рубин Урона (+15% DI)", 15.0, typeof(Ruby), "Неограненный рубин", 4, 6, 1157,
				SkillName.Tactics);
			AddTier1Gem("amethyst", "Аметист Экономии (-5% LMC)", 15.0, typeof(Amethyst), "Неограненный аметист", 4, 6,
				1162, SkillName.EvalInt);
			AddTier1Gem("tourmaline", "Турмалин Скорости (+5% SSI)", 20.0, typeof(Tourmaline), "Неограненный турмалин",
				4, 6, 1190, SkillName.Tactics);
			AddTier1Gem("starsapphire", "Звёздный Сапфир Жизни (+8 Max HP)", 20.0, typeof(StarSapphire),
				"Неограненный звёздный сапфир", 3, 6, 1202, SkillName.Anatomy);

			AddTier1Gem("perfectemerald", "Совершенный Изумруд Регенерации (+3 HP Regen)", 40.0, typeof(PerfectEmerald),
				"Совершенный изумруд", 2, 8, 1150, SkillName.Anatomy);
			AddTier1Gem("darksapphire", "Тёмный Сапфир Потока (+3 Mana Regen)", 40.0, typeof(DarkSapphire),
				"Тёмный сапфир", 2, 8, 1240, SkillName.Meditation);
			AddTier1Gem("bluediamond", "Голубой Алмаз Времени (+1 FC)", 45.0, typeof(BlueDiamond), "Голубой алмаз", 2,
				8, 1266, SkillName.Magery);
			AddTier1Gem("turquoise", "Бирюза Грома (35% Hit Lightning)", 45.0, typeof(Turquoise), "Драгоценная бирюза",
				2, 8, 1315, SkillName.Tactics);
			AddTier1Gem("ecrucitrine", "Экру-Цитрин Знахаря (+50% Enhance Potions)", 45.0, typeof(EcruCitrine),
				"Редкий экру-цитрин", 2, 8, 1166, SkillName.Alchemy);
			AddTier1Gem("whitepearl", "Белая Жемчужина Стремительности (+10% SSI)", 45.0, typeof(WhitePearl),
				"Белая жемчужина", 2, 8, 1153, SkillName.Tactics);
			AddTier1Gem("brilliantamber", "Сияющий Янтарь Чародея (+1 FCR / +10% SDI)", 45.0, typeof(BrilliantAmber),
				"Сияющий янтарь", 2, 8, 1281, SkillName.EvalInt);
			AddTier1Gem("firerubyslayer", "Огненный Рубин Истребителя (+20% DI / +10% HCI)", 50.0, typeof(FireRuby),
				"Огненный рубин", 2, 10, 1359, SkillName.Tactics);

			// =========================================================================
			// 🔵 КАТЕГОРИЯ 2: СИНТЕЗ ТИРА II (3 КАМНЯ ТИРА I + СЛИТКИ ОПРАВЫ, ОТ 25.0)
			// =========================================================================
			RegisterAllFusionRecipesForTier("Синтез: Тир II (x1.5)", 1, 25.0, 8);

			// =========================================================================
			// 🟣 КАТЕГОРИЯ 3: СИНТЕЗ ТИРА III (3 КАМНЯ ТИРА II + СЛИТКИ ОПРАВЫ, ОТ 55.0)
			// =========================================================================
			RegisterAllFusionRecipesForTier("Синтез: Тир III (x2.15)", 2, 55.0, 12);

			// =========================================================================
			// 🟡 КАТЕГОРИЯ 4: СИНТЕЗ ТИРА IV (3 КАМНЯ ТИРА III + СЛИТКИ ОПРАВЫ, ОТ 85.0)
			// =========================================================================
			RegisterAllFusionRecipesForTier("Синтез: Тир IV (x3.0)", 3, 85.0, 16);

			// =========================================================================
			// 🛡️ КАТЕГОРИЯ 5: КАМНИ СТОЙКОСТИ И ОСКОЛОК ВАМПИРИЗМА
			// =========================================================================
			AddTier1Gem("physical_resist", "Жемчужина Физической Стойкости", 60.0, typeof(WhitePearl),
				"Белая жемчужина", 3, 10, 1153, SkillName.Parry, "Камни стойкости");
			AddTier1Gem("fire_resist", "Огненный Рубин Стойкости", 60.0, typeof(FireRuby), "Огненный рубин", 3, 10,
				1175, SkillName.MagicResist, "Камни стойкости");
			AddTier1Gem("cold_resist", "Сапфир Ледяной Стойкости", 55.0, typeof(Sapphire), "Неограненный сапфир", 5, 10,
				1144, SkillName.MagicResist, "Камни стойкости");
			AddTier1Gem("poison_resist", "Изумруд Ядовитой Стойкости", 55.0, typeof(Emerald), "Неограненный изумруд", 5,
				10, 1168, SkillName.MagicResist, "Камни стойкости");
			AddTier1Gem("energy_resist", "Бирюза Энергетической Стойкости", 60.0, typeof(Turquoise),
				"Драгоценная бирюза", 3, 10, 1315, SkillName.MagicResist, "Камни стойкости");

			int vampIdx = AddCraft(typeof(JewelryGem), "Камни стойкости",
				"Осколок Вампиризма (20% Hit Leech) [От 65.0]", 0.0, 100.0, typeof(IronIngot),
				"Слитки для оправы (выбираются в меню)", 10, "Не хватает слитков.");
			AddRes(vampIdx, typeof(FireRuby), "Огненный рубин", 3, "Требуется огненный рубин.");
			AddRes(vampIdx, typeof(DaemonBlood), "Кровь демона", 15, "Нужна кровь демона.");
			AddCreateItem(vampIdx, (from, craftItem, tool) =>
			{
				Type selectedIngot = GetSelectedIngotType(from);
				if (!CheckRequiredSkill(from, 65.0, typeof(FireRuby), 3, selectedIngot, 10, tool, "vamp_shard"))
					return null;
				double jew = GetJewelrySkill(from);
				double necro = from.Skills[SkillName.Necromancy].Value;
				double avg = (jew + necro) / 2.0;
				double baseQuality = avg <= 65.0 ? 0.6 : 0.6 + ((avg - 65.0) * 0.03);
				double resMult = CalculateResonanceMultiplier(from, "vamp_shard", selectedIngot, out bool hasRes,
					out string metalName);
				if (hasRes)
				{
					from.SendMessage(0x35, $"[Магический резонанс!] Оправа ({metalName}) усилила Осколок Вампиризма!");
					from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
				}

				return new JewelryGem("vamp_shard", baseQuality * resMult, 0x1EA7, 1175, 1, metalName, hasRes);
			});
// =========================================================================
// 💍 КАТЕГОРИЯ 6: ЮВЕЛИРНЫЕ ИЗДЕЛИЯ
// =========================================================================
			AddJewelryCraft(typeof(GoldRing), "Кольцо Точности (От 10.0)", 10.0, "emerald", "Изумруд Точности", 4, 1168,
				(item, q) =>
				{
					item.Name = "Кольцо Точности [Ювелирное изделие]";
					((GoldRing)item).Attributes.AttackChance = (int)Math.Max(1, Math.Round(5.0 * q));
				});
			AddJewelryCraft(typeof(GoldBracelet), "Браслет Защиты (От 10.0)", 10.0, "diamond", "Алмаз Защиты", 4, 1150,
				(item, q) =>
				{
					item.Name = "Браслет Защиты [Ювелирное изделие]";
					((GoldBracelet)item).Attributes.DefendChance = (int)Math.Max(1, Math.Round(5.0 * q));
				});
			AddJewelryCraft(typeof(GoldNecklace), "Амулет Живительного Сияния (От 50.0)", 50.0, "perfectemerald",
				"Совершенный Изумруд Регенерации", 10, 1150, (item, q) =>
				{
					item.Name = "Амулет Живительного Сияния [Ювелирный Артефакт]";
					((GoldNecklace)item).Attributes.BonusHits = (int)Math.Round(15.0 * q);
					((GoldNecklace)item).Attributes.RegenHits = (int)Math.Round(3.0 * q);
				});
			AddJewelryCraft(typeof(GoldRing), "Кольцо Астральной Силы (От 50.0)", 50.0, "darksapphire",
				"Тёмный Сапфир Потока", 10, 1240, (item, q) =>
				{
					item.Name = "Кольцо Астральной Силы [Ювелирный Артефакт]";
					((GoldRing)item).Attributes.BonusMana = (int)Math.Round(20.0 * q);
					((GoldRing)item).Attributes.RegenMana = (int)Math.Round(4.0 * q);
				});
			AddJewelryCraft(typeof(GoldBracelet), "Браслет Первобытной Бури (От 60.0)", 60.0, "turquoise",
				"Бирюза Грома", 12, 1315, (item, q) =>
				{
					item.Name = "Браслет Первобытной Бури [Ювелирный Артефакт]";
					((GoldBracelet)item).Attributes.WeaponDamage = (int)Math.Round(20.0 * q);
					((GoldBracelet)item).Attributes.SpellDamage = (int)Math.Round(15.0 * q);
				});
			AddJewelryCraft(typeof(GoldEarrings), "Серьги Кровавого Графа (От 60.0)", 60.0, "vamp_shard",
				"Осколок Вампиризма", 10, 1175, (item, q) =>
				{
					item.Name = "Серьги Кровавого Графа [Ювелирный Артефакт]";
					((GoldEarrings)item).Attributes.RegenHits = (int)Math.Round(5.0 * q);
					((GoldEarrings)item).Attributes.AttackChance = (int)Math.Round(15.0 * q);
				});
		}

		private void AddTier1Gem(string effect, string displayName, double reqSkill, Type rawGemType, string rawGemName,
			int gemCount, int ingotCount, int hue, SkillName secondarySkill,
			string category = "Первичная огранка (Тир I)")
		{
			int idx = AddCraft(typeof(JewelryGem), category, $"{displayName} [От {reqSkill:F1}]", 0.0, 100.0,
				typeof(IronIngot), "Слитки оправы (выбираются в меню)", ingotCount, "Не хватает слитков для оправы.");
			AddRes(idx, rawGemType, rawGemName, gemCount, $"Не хватает камней ({rawGemName}).");
			AddCreateItem(idx, (from, craftItem, tool) =>
			{
				Type selectedIngot = GetSelectedIngotType(from);
				if (!CheckRequiredSkill(from, reqSkill, rawGemType, gemCount, selectedIngot, ingotCount, tool, effect))
					return null;
				double jew = GetJewelrySkill(from);
				double sec = from.Skills[secondarySkill].Value;
				double avg = (jew + sec) / 2.0;
				double baseQuality = avg <= reqSkill ? 0.55 : 0.55 + ((avg - reqSkill) * 0.025);
				double resMult = CalculateResonanceMultiplier(from, effect, selectedIngot, out bool hasRes,
					out string metalName);
				if (hasRes)
				{
					from.SendMessage(0x35,
						$"[Магический резонанс!] Оправа из металла «{metalName}» усилила свойства камня!");
					from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
				}

				return new JewelryGem(effect, baseQuality * resMult, 0x1EA7, hue, 1, metalName, hasRes);
			});
		}

		private void RegisterAllFusionRecipesForTier(string categoryName, int sourceTier, double reqSkill,
			int ingotCount)
		{
			var allGems = new (string effect, string name, int hue)[]
			{
				("sapphire", "Сапфир Разума", 1144), ("emerald", "Изумруд Точности", 1168),
				("diamond", "Алмаз Защиты", 1150), ("citrine", "Цитрин Выносливости", 1166),
				("amber", "Янтарь Снабжения", 1170), ("ruby", "Рубин Урона", 1157),
				("amethyst", "Аметист Экономии", 1162), ("tourmaline", "Турмалин Скорости", 1190),
				("starsapphire", "Звёздный Сапфир Жизни", 1202),
				("perfectemerald", "Совершенный Изумруд Регенерации", 1150),
				("darksapphire", "Тёмный Сапфир Потока", 1240), ("bluediamond", "Голубой Алмаз Времени", 1266),
				("turquoise", "Бирюза Грома", 1315), ("ecrucitrine", "Экру-Цитрин Знахаря", 1166),
				("whitepearl", "Белая Жемчужина Стремительности", 1153),
				("brilliantamber", "Сияющий Янтарь Чародея", 1281),
				("firerubyslayer", "Огненный Рубин Истребителя", 1359), ("vamp_shard", "Осколок Вампиризма", 1175),
				("physical_resist", "Жемчужина Физической Стойкости", 1153),
				("fire_resist", "Огненный Рубин Стойкости", 1175),
				("cold_resist", "Сапфир Ледяной Стойкости", 1144),
				("poison_resist", "Изумруд Ядовитой Стойкости", 1168),
				("energy_resist", "Бирюза Энергетической Стойкости", 1315)
			};
			int targetTier = sourceTier + 1;
			foreach (var g in allGems)
			{
				string effect = g.effect;
				string name = g.name;
				int hue = g.hue;
				int idx = AddCraft(typeof(JewelryGem), categoryName,
					$"Синтез: {name} [Тир {targetTier}] (От {reqSkill:F1})", 0.0, 100.0,
					typeof(IronIngot), "Слитки оправы (выбираются в меню)", ingotCount,
					"Не хватает слитков для синтеза.");
				AddRes(idx, typeof(JewelryGem), $"3 камня «{name}» Тира {sourceTier}", 1,
					$"Требуются ограненные камни «{name}» Тира {sourceTier}.");
				AddCreateItem(idx, (from, craftItem, tool) =>
				{
					Type selectedIngot = GetSelectedIngotType(from);
					if (!TryFuseGems(from, reqSkill, effect, name, sourceTier, selectedIngot, ingotCount, tool,
						    out double fusedQuality))
						return null;
					double resMult = CalculateResonanceMultiplier(from, effect, selectedIngot, out bool hasRes,
						out string metalName);
					if (hasRes)
					{
						from.SendMessage(0x35,
							$"[Магический резонанс!] Слияние в оправе «{metalName}» многократно усилило камень!");
						from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
					}

					return new JewelryGem(effect, fusedQuality * resMult, 0x1EA7, hue, targetTier, metalName, hasRes);
				});
			}
		}

		private void AddJewelryCraft(Type itemType, string title, double reqSkill, string reqEffect, string reqGemName,
			int ingotCount, int hue, Action<Item, double> applyStats)
		{
			int idx = AddCraft(itemType, "Ювелирные изделия", title, 0.0, 100.0, typeof(IronIngot),
				"Слитки оправы (выбираются в меню)", ingotCount, "Не хватает слитков.");
			AddRes(idx, typeof(JewelryGem), $"Ограненный камень: {reqGemName} (любого тира)", 1,
				$"Требуется ограненный камень: {reqGemName}!");
			AddCreateItem(idx, (from, craftItem, tool) =>
			{
				Type selectedIngot = GetSelectedIngotType(from);
				if (!PrepareSpecificGemForConsume(from, reqSkill, reqEffect, reqGemName, selectedIngot, ingotCount,
					    tool,
					    out double q))
					return null;
				double resMult = CalculateResonanceMultiplier(from, reqEffect, selectedIngot, out bool hasRes,
					out string metalName);
				double skillMult = 1.0 + Math.Max(0.0, (GetJewelrySkill(from) - reqSkill) * 0.004);
				double finalQ = q * resMult * skillMult;
				if (Activator.CreateInstance(itemType) is Item created)
				{
					created.Hue = hue;
					applyStats(created, finalQ);
					if (hasRes)
					{
						created.Name += $" [{metalName}: Резонанс]";
						from.SendMessage(0x35,
							$"[Магический резонанс!] Металл «{metalName}» усилил свойства украшения!");
					}

					return created;
				}

				return null;
			});
		}

		private Type GetSelectedIngotType(Mobile from)
		{
			CraftContext context = GetContext(from);
			if (context != null && context.LastResourceIndex >= 0 && context.LastResourceIndex < CraftSubRes.Count)
			{
				CraftSubRes subRes = CraftSubRes.GetAt(context.LastResourceIndex);
				if (subRes != null && subRes.ItemType != null)
					return subRes.ItemType;
			}

			return typeof(IronIngot);
		}

		private static double CalculateSuccessChance(double currentSkill, double requiredSkill, ITool tool,
			string gemEffect)
		{
			double toolBonus = 0.0;
			if (tool is JewelryTool jTool && !string.IsNullOrEmpty(gemEffect))
			{
				toolBonus = jTool.GetBonusChanceForGem(gemEffect);
			}

// Базовый шанс 55% на пороге навыка + 2% за каждую единицу навыка сверх порога + бонус Лупы
			return Math.Min(1.0, Math.Max(0.10, 0.55 + ((currentSkill - requiredSkill) * 0.02) + toolBonus));
		}

		private static double CalculateResonanceMultiplier(Mobile from, string gemEffect, Type selectedIngot,
			out bool hasResonance, out string metalName)
		{
			hasResonance = false;
			metalName = "Железо";
			if (selectedIngot == typeof(ValoriteIngot))
			{
				metalName = "Валорит";
				hasResonance = true;
				return 1.75;
			}

			if (selectedIngot == typeof(VeriteIngot))
			{
				metalName = "Верит";
				if (gemEffect == "emerald" || gemEffect == "tourmaline" || gemEffect == "perfectemerald" ||
				    gemEffect == "whitepearl" || gemEffect == "poison_resist")
				{
					hasResonance = true;
					return 1.55;
				}

				return 1.15;
			}

			if (selectedIngot == typeof(AgapiteIngot))
			{
				metalName = "Агапит";
				if (gemEffect == "sapphire" || gemEffect == "amethyst" || gemEffect == "cold_resist")
				{
					hasResonance = true;
					return 1.45;
				}

				return 1.12;
			}

			if (selectedIngot == typeof(GoldIngot))
			{
				metalName = "Золото";
				if (gemEffect == "citrine" || gemEffect == "amber" || gemEffect == "ecrucitrine" ||
				    gemEffect == "brilliantamber")
				{
					hasResonance = true;
					return 1.45;
				}

				return 1.10;
			}

			if (selectedIngot == typeof(BronzeIngot))
			{
				metalName = "Бронза";
				if (gemEffect == "ruby" || gemEffect == "firerubyslayer" || gemEffect == "fire_resist")
				{
					hasResonance = true;
					return 1.40;
				}

				return 1.08;
			}

			if (selectedIngot == typeof(CopperIngot))
			{
				metalName = "Медь";
				if (gemEffect == "turquoise" || gemEffect == "energy_resist")
				{
					hasResonance = true;
					return 1.40;
				}

				return 1.06;
			}

			if (selectedIngot == typeof(ShadowIronIngot))
			{
				metalName = "Теневое железо";
				if (gemEffect == "darksapphire" || gemEffect == "vamp_shard")
				{
					hasResonance = true;
					return 1.40;
				}

				return 1.05;
			}

			if (selectedIngot == typeof(DullCopperIngot))
			{
				metalName = "Тусклая медь";
				if (gemEffect == "diamond" || gemEffect == "physical_resist")
				{
					hasResonance = true;
					return 1.35;
				}

				return 1.04;
			}

			return 1.0;
		}

		private static bool CheckRequiredSkill(Mobile from, double requiredSkill, Type res1, int amt1, Type res2 = null,
			int amt2 = 0, ITool tool = null, string gemEffect = null)
		{
			double current = GetJewelrySkill(from);
			if (current < requiredSkill)
			{
				from.SendMessage(0x22,
					$"Для этого изделия требуется навык Ювелирное дело: {requiredSkill:F1} (ваш навык: {current:F1}).");
				if (res1 != null && amt1 > 0 && Activator.CreateInstance(res1, amt1) is Item item1)
					from.AddToBackpack(item1);
				if (res2 != null && amt2 > 0 && Activator.CreateInstance(res2, amt2) is Item item2)
					from.AddToBackpack(item2);
				return false;
			}

			double successChance = CalculateSuccessChance(current, requiredSkill, tool, gemEffect);
			if (Utility.RandomDouble() > successChance)
			{
				from.SendMessage(0x22,
					$"Неудача при огранке! Часть материалов потеряна (шанс успеха был {successChance * 100:F0}%).");
				if (res1 != null && amt1 > 1 && Activator.CreateInstance(res1, amt1 / 2) is Item item1)
					from.AddToBackpack(item1);
				return false;
			}

			return true;
		}

		private static bool TryFuseGems(Mobile from, double requiredSkill, string effect, string gemDisplayName,
			int sourceTier, Type ingotType, int ingotAmount, ITool tool, out double newQuality)
		{
			newQuality = 1.0;
			if (from?.Backpack == null)
				return false;
			double currentSkill = GetJewelrySkill(from);
			if (currentSkill < requiredSkill)
			{
				from.SendMessage(0x22,
					$"Для синтеза [{gemDisplayName} Тир {sourceTier + 1}] требуется навык Ювелирное дело: {requiredSkill:F1} (ваш: {currentSkill:F1}).");
				ReturnIngotsAndOneGem(from, ingotType, ingotAmount);
				return false;
			}

			Item[] allGems = from.Backpack.FindItemsByType(typeof(JewelryGem), true);
			List<JewelryGem> matchedGems = new List<JewelryGem>();
			foreach (Item item in allGems)
			{
				if (item is JewelryGem jg && jg.GemEffect == effect && jg.Tier == sourceTier)
				{
					matchedGems.Add(jg);
					if (matchedGems.Count == 3)
						break;
				}
			}

			if (matchedGems.Count < 3)
			{
				from.SendMessage(0x22,
					$"Для слияния требуется 3 камня «{gemDisplayName}» Тира {sourceTier} (найдено: {matchedGems.Count}). Ресурсы возвращены.");
				ReturnIngotsAndOneGem(from, ingotType, ingotAmount);
				return false;
			}

// Проверяем шанс успеха синтеза с учетом навыка и бонуса Лупы Ювелира!
			double successChance = CalculateSuccessChance(currentSkill, requiredSkill, tool, effect);
			if (Utility.RandomDouble() > successChance)
			{
				from.SendMessage(0x22,
					$"Синтез сорвался! 1 камень и слитки разрушены, 2 камня удалось спасти (шанс успеха был {successChance * 100:F0}%).");
// Ядро ServUO уже удалило 1 камень и слитки, поэтому 2 оставшихся камня не трогаем — они остаются в рюкзаке!
				return false;
			}

// Средняя чистота 3 камней + бонус мастерства Ювелира (до +25% за навык сверх порога) + множитель тира
			double avgQuality = (matchedGems[0].GemQuality + matchedGems[1].GemQuality + matchedGems[2].GemQuality) /
			                    3.0;
			double skillMasteryBonus = 1.0 + Math.Min(0.25, Math.Max(0.0, (currentSkill - requiredSkill) * 0.005));
			double tierMultiplier = sourceTier == 1 ? 1.50 : (sourceTier == 2 ? 2.15 : 3.00);
			newQuality = avgQuality * skillMasteryBonus * tierMultiplier;
			matchedGems[0].Delete();
			matchedGems[1].Delete();
			Item firstInPack = from.Backpack.FindItemByType(typeof(JewelryGem), true);
			if (firstInPack is JewelryGem firstGem && firstGem != matchedGems[2])
			{
				matchedGems[2].GemEffect = firstGem.GemEffect;
				matchedGems[2].GemQuality = firstGem.GemQuality;
				matchedGems[2].Tier = firstGem.Tier;
				matchedGems[2].MetalName = firstGem.MetalName;
				matchedGems[2].HasResonance = firstGem.HasResonance;
				matchedGems[2].Hue = firstGem.Hue;
			}

			return true;
		}

		private static bool PrepareSpecificGemForConsume(Mobile from, double requiredSkill, string requiredEffect,
			string displayGemName, Type ingotType, int ingotAmount, ITool tool, out double qualityMultiplier)
		{
			qualityMultiplier = 1.0;
			if (from?.Backpack == null)
				return false;
			Item[] allGems = from.Backpack.FindItemsByType(typeof(JewelryGem), true);
			JewelryGem targetGem = null;
			foreach (Item item in allGems)
			{
				if (item is JewelryGem gem && gem.GemEffect == requiredEffect)
				{
					if (targetGem == null || gem.GemQuality > targetGem.GemQuality)
						targetGem = gem;
				}
			}

			double currentSkill = GetJewelrySkill(from);
			if (currentSkill < requiredSkill)
			{
				from.SendMessage(0x22,
					$"Для создания украшения требуется навык Ювелирное дело: {requiredSkill:F1} (ваш: {currentSkill:F1}).");
				ReturnIngotsAndOneGem(from, ingotType, ingotAmount);
				return false;
			}

			if (targetGem == null)
			{
				from.SendMessage(0x22,
					$"В рюкзаке не найден ограненный камень: [{displayGemName}]! Ресурсы возвращены.");
				ReturnIngotsAndOneGem(from, ingotType, ingotAmount);
				return false;
			}

// Проверяем шанс создания украшения с учетом навыка и бонуса Лупы
			double successChance = CalculateSuccessChance(currentSkill, requiredSkill, tool, requiredEffect);
			if (Utility.RandomDouble() > successChance)
			{
				from.SendMessage(0x22,
					$"Неудача при ковке оправы украшения! Камень удалось сохранить (шанс успеха был {successChance * 100:F0}%).");
				from.AddToBackpack(new JewelryGem(targetGem.GemEffect, targetGem.GemQuality, targetGem.ItemID,
					targetGem.Hue, targetGem.Tier, targetGem.MetalName, targetGem.HasResonance));
				return false;
			}

			qualityMultiplier = targetGem.GemQuality;
			Item firstItem = from.Backpack.FindItemByType(typeof(JewelryGem), true);
			if (firstItem is JewelryGem firstToBeDeleted && firstToBeDeleted != targetGem)
			{
				targetGem.GemEffect = firstToBeDeleted.GemEffect;
				targetGem.GemQuality = firstToBeDeleted.GemQuality;
				targetGem.Tier = firstToBeDeleted.Tier;
				targetGem.MetalName = firstToBeDeleted.MetalName;
				targetGem.HasResonance = firstToBeDeleted.HasResonance;
				targetGem.Hue = firstToBeDeleted.Hue;
			}

			return true;
		}

		private static void ReturnIngotsAndOneGem(Mobile from, Type ingotType, int ingotAmount)
		{
			if (ingotType != null && ingotAmount > 0 && Activator.CreateInstance(ingotType, ingotAmount) is Item ingots)
				from.AddToBackpack(ingots);
			Item[] allGems = from.Backpack.FindItemsByType(typeof(JewelryGem), true);
			if (allGems.Length > 0 && allGems[0] is JewelryGem firstGem)
			{
				from.AddToBackpack(new JewelryGem(firstGem.GemEffect, firstGem.GemQuality, firstGem.ItemID,
					firstGem.Hue, firstGem.Tier, firstGem.MetalName, firstGem.HasResonance));
			}
		}
	}
}
