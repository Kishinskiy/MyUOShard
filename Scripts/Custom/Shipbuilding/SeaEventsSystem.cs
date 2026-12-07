using System;
using System.Collections.Generic;
using System.Linq;
using Server;
using Server.Commands;
using Server.CustomSkills;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Network;

namespace Server.Custom.Shipbuilding
{
	public static class SeaEventsSystem
	{
		public static readonly List<SeaWreckageVortex> ActiveWrecks = new List<SeaWreckageVortex>();
		private const int MaxActiveWrecksPerMap = 5;

		public static void Initialize()
		{
			// Спавн начальных точек крушений через 10 секунд после старта сервера
			Timer.DelayCall(TimeSpan.FromSeconds(10), () =>
			{
				MaintainWrecks(Map.Trammel);
				MaintainWrecks(Map.Felucca);
			});

			// Регулярное обновление водоворотов каждые 30 минут
			Timer.DelayCall(TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(30), () =>
			{
				MaintainWrecks(Map.Trammel);
				MaintainWrecks(Map.Felucca);
			});

			// Команда навигации для моряков: [searadar
			CommandSystem.Register("SeaRadar", AccessLevel.Player, e =>
			{
				if (e.Mobile is PlayerMobile pm)
					ScanNearestSeaEvent(pm);
			});
		}

		public static void MaintainWrecks(Map map)
		{
			if (map == null || map == Map.Internal)
				return;

			// Очищаем удаленные объекты из списка
			ActiveWrecks.RemoveAll(w => w == null || w.Deleted);

			int currentCount = ActiveWrecks.Count(w => w.Map == map);
			int toSpawn = MaxActiveWrecksPerMap - currentCount;

			for (int i = 0; i < toSpawn; i++)
			{
				Point3D loc = FindDeepWaterLocation(map);
				if (loc != Point3D.Zero)
				{
					var wreck = new SeaWreckageVortex(map == Map.Felucca);
					wreck.MoveToWorld(loc, map);
					ActiveWrecks.Add(wreck);
				}
			}
		}

		// Поиск глубокой воды в открытом океане (вдали от берегов)
		public static Point3D FindDeepWaterLocation(Map map)
		{
			for (int attempt = 0; attempt < 60; attempt++)
			{
				int x = Utility.RandomMinMax(200, 4800);
				int y = Utility.RandomMinMax(200, 3900);

				// Проверяем, что в радиусе 10 тайлов только глубокая вода
				bool allWater = true;
				for (int dx = -10; dx <= 10 && allWater; dx += 5)
				{
					for (int dy = -10; dy <= 10; dy += 5)
					{
						LandTile land = map.Tiles.GetLandTile(x + dx, y + dy);
						if (!((land.ID >= 168 && land.ID <= 171) || (land.ID >= 310 && land.ID <= 311)))
						{
							allWater = false;
							break;
						}
					}
				}

				if (allWater)
					return new Point3D(x, y, -5);
			}

			return Point3D.Zero;
		}

		public static void ScanNearestSeaEvent(PlayerMobile pm)
		{
			if (pm.Map != Map.Trammel && pm.Map != Map.Felucca)
			{
				pm.SendMessage(0x22, "Морской радар работает только в океанах Trammel и Felucca.");
				return;
			}

			ActiveWrecks.RemoveAll(w => w == null || w.Deleted);
			var mapWrecks = ActiveWrecks.Where(w => w.Map == pm.Map).ToList();

			if (mapWrecks.Count == 0)
			{
				pm.SendMessage(0x3B2, "Сейчас на горизонте не замечено ни одного водоворота крушений.");
				return;
			}

			SeaWreckageVortex nearest = null;
			double minDist = double.MaxValue;

			foreach (var w in mapWrecks)
			{
				double dist = Utility.GetDistanceToSqrt(pm.Location, w.Location);
				if (dist < minDist)
				{
					minDist = dist;
					nearest = w;
				}
			}

			if (nearest != null)
			{
				Direction dir = pm.GetDirectionTo(nearest.Location);
				string dirName = GetDirectionName(dir);
				pm.SendMessage(0x59,
					$"[Морской пеленг] Ближайшее место кораблекрушения находится на {dirName} (примерно {(int)minDist} тайлов отсюда).");
			}
		}

		private static string GetDirectionName(Direction dir)
		{
			switch ((int)(dir & Direction.Mask))
			{
				case 0: return "Севере";
				case 1: return "Северо-Востоке";
				case 2: return "Востоке";
				case 3: return "Юго-Востоке";
				case 4: return "Юге";
				case 5: return "Юго-Западе";
				case 6: return "Западе";
				case 7: return "Северо-Западе";
				default: return "горизонте";
			}
		}
	}

	// Объект водоворота и обломков кораблекрушения в океане
	public class SeaWreckageVortex : Item
	{
		private bool m_IsFelucca;
		private bool m_GuardiansSpawned;
		private List<BaseCreature> m_Guardians = new List<BaseCreature>();
		private DateTime m_ExpireTime;

		[Constructable]
		public SeaWreckageVortex(bool isFelucca) : base(0x3789) // Анимация магического водоворота/аномалии
		{
			m_IsFelucca = isFelucca;
			Name = isFelucca ? "Бурлящий водоворот древнего крушения [Felucca]" : "Место кораблекрушения (Водоворот)";
			Hue = isFelucca ? 0x497 : 0x59B;
			Movable = false;
			m_ExpireTime = DateTime.UtcNow.AddHours(2.0);

			Timer.DelayCall(TimeSpan.FromHours(2.0), () =>
			{
				if (!Deleted)
					Delete();
			});
		}

		public SeaWreckageVortex(Serial serial) : base(serial)
		{
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			list.Add(1060658, "Статус\t{0}",
				!m_GuardiansSpawned ? "Не исследовано (двойной клик с корабля)" : "Охрана потревожена");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!from.InRange(Location, 8))
			{
				from.SendMessage(0x22,
					"Подведите корабль ближе к водовороту (в пределах 8 тайлов), чтобы забросить подъемные крюки!");
				return;
			}

			BaseBoat boat = BaseBoat.FindBoatAt(from, from.Map);
			if (boat == null)
			{
				from.SendMessage(0x22, "Поднимать затонувшие грузы можно только с борта корабля!");
				return;
			}

			// Этап 1: при первой попытке подъема из глубины вырываются морские чудовища
			if (!m_GuardiansSpawned)
			{
				m_GuardiansSpawned = true;
				InvalidateProperties();

				from.PlaySound(0x026);
				from.SendMessage(0x22,
					"Тросы натянулись! Из пучины вырываются морские чудовища, охраняющие затонувший груз!");

				int count = m_IsFelucca ? 4 : 3;
				for (int i = 0; i < count; i++)
				{
					BaseCreature mob = CreateSeaGuardian(m_IsFelucca);
					Point3D spawnLoc = new Point3D(X + Utility.RandomMinMax(-4, 4), Y + Utility.RandomMinMax(-4, 4),
						-5);
					mob.MoveToWorld(spawnLoc, Map);
					mob.Combatant = from;
					m_Guardians.Add(mob);
				}

				return;
			}

			// Этап 2: проверяем, все ли стражи глубин повержены
			m_Guardians.RemoveAll(g => g == null || g.Deleted || !g.Alive);
			if (m_Guardians.Count > 0)
			{
				from.SendMessage(0x22,
					$"Сначала расправьтесь со стражами глубин! Осталось чудовищ: {m_Guardians.Count}.");
				return;
			}

			// Этап 3: поднимаем сундук сокровищ прямо на палубу корабля (или в трюм)
			from.PlaySound(0x5B5);
			from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
			from.SendMessage(0x44, "Вы успешно подняли со дна тяжелый сундук с сокровищами!");

			var chest = new SunkenSeaChest(m_IsFelucca);
			if (boat.Hold != null && boat.Hold.TryDropItem(from, chest, false))
			{
				from.SendMessage(0x59, "Затонувший сундук помещен в трюм вашего корабля!");
			}
			else
			{
				chest.MoveToWorld(from.Location, from.Map);
			}

			// Повышаем кастомный навык "Кладоискательство", если он установлен
			CustomSkillManager.CheckGain(from, CustomSkillName.RelicHunting, 0.35);

			Delete();
		}

		private BaseCreature CreateSeaGuardian(bool isFelucca)
		{
			BaseCreature mob;
			switch (Utility.Random(4))
			{
				case 0: mob = new SeaSerpent(); break;
				case 1: mob = new DeepSeaSerpent(); break;
				case 2: mob = new Kraken(); break;
				default: mob = new WaterElemental(); break;
			}

			if (isFelucca && Utility.RandomDouble() < 0.35)
				mob.IsParagon = true;

			return mob;
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(m_IsFelucca);
			writer.Write(m_GuardiansSpawned);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_IsFelucca = reader.ReadBool();
			m_GuardiansSpawned = reader.ReadBool();
			SeaEventsSystem.ActiveWrecks.Add(this);
		}
	}

// Затонувший сундук с сокровищами
	public class SunkenSeaChest : WoodenChest
	{
		[Constructable]
		public SunkenSeaChest(bool isFelucca)
		{
			Name = isFelucca ? "Древний сундук с морского дна [Felucca]" : "Затонувший сундук сокровищ";
			Hue = isFelucca ? 0x481 : 0x59B;
			int mult = isFelucca ? 2 : 1;
// 1. Золото и самоцветы
			DropItem(new Gold(Utility.RandomMinMax(4000, 9000) * mult));
			for (int i = 0; i < 4 * mult; i++)
				DropItem(Loot.RandomGem());
// 2. Редкие материалы для судостроения (доски и слитки)
			DropItem(new HeartwoodBoard(Utility.RandomMinMax(30, 80) * mult));
			DropItem(new VeriteIngot(Utility.RandomMinMax(20, 50) * mult));
// 3. Шанс на свиток расширения общего Skill Cap (25% в Trammel, 50% в Felucca)
			if (Utility.RandomDouble() < (0.25 * mult))
			{
				DropItem(SkillCapScroll.CreateRandomScroll());
			}

// 4. Шанс на свиток силы для кастомных навыков (20% в Trammel, 40% в Felucca)
			if (Utility.RandomDouble() < (0.20 * mult))
			{
				DropItem(CustomPowerScroll.CreateRandomScroll());
			}

// 5. Шанс найти Проклятую морскую раковину для призыва морского босса (20% / 40%)
			if (Utility.RandomDouble() < (0.20 * mult))
			{
				DropItem(new AbyssalConch());
			}
			// Шанс 40% (80% в Felucca) найти древнюю руну странника на дне моря
			if (Utility.RandomDouble() < (0.40 * mult))
			{
				DropItem(RandomMarkedRuneSystem.CreateRandomMarkedRune());
			}
		}

		public SunkenSeaChest(Serial serial) : base(serial)
		{
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			reader.ReadInt();
		}
	}

// Предмет для призыва рейдового морского босса в открытом океане
	public class AbyssalConch : Item
	{
		[Constructable]
		public AbyssalConch() : base(0x3B12)
		{
			Name = "Проклятая раковина глубин (Призыв морского босса)";
			Hue = 0x497;
			Weight = 2.0;
		}

		public AbyssalConch(Serial serial) : base(serial)
		{
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			list.Add("Используйте с борта корабля в открытом океане, чтобы призвать владыку глубин.");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack))
			{
				from.SendLocalizedMessage(1042001);
				return;
			}

			BaseBoat boat = BaseBoat.FindBoatAt(from, from.Map);
			if (boat == null)
			{
				from.SendMessage(0x22, "Протрубить в раковину можно только находясь на борту корабля в море!");
				return;
			}

// Проверяем, что вокруг глубокая вода
			LandTile land = from.Map.Tiles.GetLandTile(from.X + 8, from.Y + 8);
			if (!((land.ID >= 168 && land.ID <= 171) || (land.ID >= 310 && land.ID <= 311)))
			{
				from.SendMessage(0x22, "Вы слишком близко к берегу. Выйдите в открытый океан!");
				return;
			}

			Point3D bossLoc = new Point3D(from.X + Utility.RandomList(-8, 8), from.Y + Utility.RandomList(-8, 8), -5);
// Призываем одного из морских боссов High Seas (Osiredon или Charybdis)
			BaseCreature seaBoss = Utility.RandomBool() ? (BaseCreature)new Osiredon() : new Charydbis();
			seaBoss.MoveToWorld(bossLoc, from.Map);
			seaBoss.Combatant = from;
			from.PlaySound(0x5C9);
			Effects.SendLocationEffect(bossLoc, from.Map, 0x373A, 30, 10, 0x497, 0);
			World.Broadcast(0x22, true,
				$"[Зов Бездны] Капитан {from.Name} протрубил в Проклятую раковину и пробудил владыку океана — {seaBoss.Name}!");
			Delete();
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			reader.ReadInt();
		}
	}
}
