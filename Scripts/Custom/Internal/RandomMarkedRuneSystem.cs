using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Server;
using Server.Commands;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom
{
	public class CustomTreasureSpot
	{
		public string Title { get; }
		public Point3D Location { get; }
		public Map Map { get; }
		public int Radius { get; }
		public int Hue { get; }

		public CustomTreasureSpot(string title, int x, int y, int z, Map map, int radius, int hue)
		{
			Title = title;
			Location = new Point3D(x, y, z);
			Map = map;
			Radius = radius;
			Hue = hue;
		}
	}

	public static class RandomMarkedRuneSystem
	{
		private static readonly string XmlPath =
			Path.Combine(Core.BaseDirectory, "Data", "Custom", "CustomRuneSpots.xml");

		public static List<CustomTreasureSpot> XmlTreasureSpots { get; private set; } = new List<CustomTreasureSpot>();

		public static void Configure()
		{
			CommandSystem.Register("ReloadRuneSpots", AccessLevel.Administrator, e =>
			{
				LoadSpotsFromXml();
				e.Mobile.SendMessage(0x35, $"[RandomRunes] Загружено особых точек из XML: {XmlTreasureSpots.Count}.");
			});
		}

		public static void Initialize()
		{
			LoadSpotsFromXml();
			EventSink.CreatureDeath += OnCreatureDeath;

			// Таймер раз в 2 секунды проверяет, не прилетел ли игрок к точке активной SecretStashRune
			Timer.DelayCall(TimeSpan.FromSeconds(2.0), TimeSpan.FromSeconds(2.0), CheckPlayersForStashRunes);

			CommandSystem.Register("GiveRandomRunes", AccessLevel.GameMaster, e =>
			{
				for (int i = 0; i < 5; i++)
				{
					e.Mobile.AddToBackpack(CreateRandomMarkedRune());
				}

				e.Mobile.SendMessage(0x44, "5 случайных размеченных рун тайников добавлены в ваш рюкзак.");
			});
		}

		private static void CheckPlayersForStashRunes()
		{
			foreach (PlayerMobile pm in PlayerMobile.Instances)
			{
				if (pm == null || pm.Deleted || pm.NetState == null || !pm.Alive || pm.Backpack == null)
					continue;

				Item[] runes = pm.Backpack.FindItemsByType(typeof(SecretStashRune), true);
				for (int i = 0; i < runes.Length; i++)
				{
					if (runes[i] is SecretStashRune stashRune && !stashRune.Claimed)
					{
						stashRune.TryTriggerAtLocation(pm);
					}
				}
			}
		}

		public static void LoadSpotsFromXml()
		{
			XmlTreasureSpots.Clear();

			if (!File.Exists(XmlPath))
			{
				Console.WriteLine(
					$"[RandomRunes] Файл {XmlPath} не найден. Все руны будут генерироваться случайно по карте.");
				return;
			}

			try
			{
				XDocument doc = XDocument.Load(XmlPath);
				if (doc.Root == null)
					return;

				// Считываем все теги <Spot> независимо от вложенных секций (FixedSpots, DungeonDeepPoints и т.д.)
				foreach (XElement el in doc.Descendants("Spot"))
				{
					var spot = ParseSpotElement(el);
					if (spot != null)
						XmlTreasureSpots.Add(spot);
				}

				Console.WriteLine($"[RandomRunes] Загружено особых точек из XML: {XmlTreasureSpots.Count}.");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[RandomRunes] Ошибка чтения CustomRuneSpots.xml: {ex.Message}");
			}
		}

		private static CustomTreasureSpot ParseSpotElement(XElement el)
		{
			string title = (string)el.Attribute("title") ?? "Древний тайник";
			int x = (int?)el.Attribute("x") ?? 0;
			int y = (int?)el.Attribute("y") ?? 0;
			int z = (int?)el.Attribute("z") ?? 0;
			string mapName = (string)el.Attribute("map") ?? "Trammel";
			string hueStr = (string)el.Attribute("hue") ?? "0x490";

			// Если в XML не указан radius, для глубинных точек берем разброс 25, для остальных 10
			int defaultRadius = (el.Parent != null && el.Parent.Name == "DungeonDeepPoints") ? 25 : 10;
			int radius = (int?)el.Attribute("radius") ?? defaultRadius;

			if (x == 0 && y == 0)
				return null;

			Map map = Map.Parse(mapName);
			if (map == null || map == Map.Internal)
				map = Map.Trammel;

			int hue = ParseHue(hueStr);

			return new CustomTreasureSpot(title, x, y, z, map, radius, hue);
		}

		private static int ParseHue(string hueStr)
		{
			if (string.IsNullOrWhiteSpace(hueStr))
				return 0x481;

			hueStr = hueStr.Trim();
			if (hueStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
			{
				if (int.TryParse(hueStr.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
					    out int hexVal))
					return hexVal;
			}
			else if (int.TryParse(hueStr, out int decVal))
			{
				return decVal;
			}

			return 0x481;
		}

		private static void OnCreatureDeath(CreatureDeathEventArgs e)
		{
			BaseCreature bc = e.Creature as BaseCreature;
			Container corpse = e.Corpse;

			if (bc == null || corpse == null || bc.Controlled || bc.Summoned)
				return;

			double chance = 0.0;

			if (bc is BaseChampion || bc is BasePeerless || bc.Fame >= 24000)
				chance = 0.25;
			else if (bc.Fame >= 15000)
				chance = 0.08;
			else if (bc.Fame >= 7000)
				chance = 0.025;

			if (bc.IsParagon)
				chance += 0.05;

			if (chance > 0 && Utility.RandomDouble() < chance)
			{
				corpse.DropItem(CreateRandomMarkedRune());
			}
		}

		public static RecallRune CreateRandomMarkedRune()
		{
			// 30% шанс выбрать случайную точку из XML
			if (XmlTreasureSpots.Count > 0 && Utility.RandomDouble() < 0.30)
			{
				return CreateFromXmlSpot();
			}

			// 70% шанс сгенерировать полностью случайную точку в диких землях
			return CreateProceduralWorldRune();
		}

		private static RecallRune CreateFromXmlSpot()
		{
			CustomTreasureSpot spot = XmlTreasureSpots[Utility.Random(XmlTreasureSpots.Count)];
			Point3D finalLoc = spot.Location;

			int r = Math.Max(0, spot.Radius);
			if (r > 0)
			{
				for (int i = 0; i < 40; i++)
				{
					int x = spot.Location.X + Utility.RandomMinMax(-r, r);
					int y = spot.Location.Y + Utility.RandomMinMax(-r, r);
					int z = spot.Map.GetAverageZ(x, y);

					if (spot.Map.CanSpawnMobile(x, y, z))
					{
						finalLoc = new Point3D(x, y, z);
						break;
					}
				}
			}

			string desc = $"Загадочная руна: {spot.Title} ({finalLoc.X}, {finalLoc.Y}) [{spot.Map.Name}]";
			int hue = spot.Hue > 0 ? spot.Hue : 0x490;

			return new SecretStashRune(finalLoc, spot.Map, desc, hue);
		}

		private static RecallRune CreateProceduralWorldRune()
		{
			Map map = Map.Trammel;
			double mapRoll = Utility.RandomDouble();
			if (mapRoll < 0.25) map = Map.Felucca;
			else if (mapRoll < 0.40) map = Map.Ilshenar;
			else if (mapRoll < 0.50) map = Map.Malas;

			Point3D loc = FindValidSurfacePoint(map);

			if (loc == Point3D.Zero && map != Map.Trammel)
			{
				map = Map.Trammel;
				loc = FindValidSurfacePoint(map);
			}

			string areaName = "Неизведанные земли";
			if (loc != Point3D.Zero)
			{
				Region reg = Region.Find(loc, map);
				if (reg != null && !string.IsNullOrWhiteSpace(reg.Name))
					areaName = reg.Name;
			}

			string desc = $"Загадочная руна: Тайник — {areaName} ({loc.X}, {loc.Y}) [{map.Name}]";
			int hue = map == Map.Felucca ? 0x489 : 0x481;

			return new SecretStashRune(loc, map, desc, hue);
		}

		private static Point3D FindValidSurfacePoint(Map map)
		{
			int minX = 200, maxX = 4800, minY = 200, maxY = 3900;

			if (map == Map.Ilshenar)
			{
				minX = 200;
				maxX = 1800;
				minY = 200;
				maxY = 1400;
			}
			else if (map == Map.Malas)
			{
				minX = 550;
				maxX = 2400;
				minY = 100;
				maxY = 1900;
			}

			for (int attempt = 0; attempt < 120; attempt++)
			{
				int x = Utility.RandomMinMax(minX, maxX);
				int y = Utility.RandomMinMax(minY, maxY);
				int z = map.GetAverageZ(x, y);

				if (!map.CanSpawnMobile(x, y, z))
					continue;

				Region reg = Region.Find(new Point3D(x, y, z), map);
				if (reg != null && (reg.IsPartOf(typeof(TownRegion)) || reg.IsPartOf(typeof(HouseRegion)) ||
				                    reg.IsPartOf(typeof(GuardedRegion))))
					continue;

				return new Point3D(x, y, z);
			}

			return Point3D.Zero;
		}

		public static void SpawnSecretStashAt(Point3D loc, Map map)
		{
			WoodenChest chest = new WoodenChest
			{
				Name = map == Map.Felucca ? "Древний тайник контрабандистов [Felucca]" : "Забытый тайник странника",
				Hue = 0x481,
				Movable = false
			};
			int mult = map == Map.Felucca ? 2 : 1;
			chest.DropItem(new Gold(Utility.RandomMinMax(3000, 7000) * mult));
			for (int i = 0; i < 3 * mult; i++)
				chest.DropItem(Loot.RandomGem());
			if (Utility.RandomDouble() < 0.25)
				chest.DropItem(new SkillCapScroll(Utility.RandomList(5, 10)));
			chest.MoveToWorld(loc, map);
			int guardCount = map == Map.Felucca ? 3 : 2;
			for (int i = 0; i < guardCount; i++)
			{
				BaseCreature guard;
				switch (Utility.Random(4))
				{
					case 0: guard = new Lich(); break;
					case 1: guard = new OgreLord(); break;
					case 2: guard = new Gargoyle(); break;
					default: guard = new DreadSpider(); break;
				}

				if (map == Map.Felucca && Utility.RandomDouble() < 0.3)
					guard.IsParagon = true;
				Point3D gLoc = new Point3D(loc.X + Utility.RandomMinMax(-2, 2), loc.Y + Utility.RandomMinMax(-2, 2),
					loc.Z);
				guard.MoveToWorld(gLoc, map);
			}

			Timer.DelayCall(TimeSpan.FromHours(3.0), () =>
			{
				if (chest != null && !chest.Deleted)
					chest.Delete();
			});
		}
	}

	public class SecretStashRune : RecallRune
	{
		private bool m_Claimed;

		[CommandProperty(AccessLevel.GameMaster)]
		public bool Claimed
		{
			get => m_Claimed;
			set
			{
				m_Claimed = value;
				InvalidateProperties();
			}
		}

		[Constructable]
		public SecretStashRune(Point3D target, Map map, string desc, int hue) : base()
		{
			Target = target;
			TargetMap = map;
			Description = desc;
			Marked = true;
			Hue = hue;
			m_Claimed = false;
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			if (m_Claimed)
				list.Add(1060658, "Состояние\tМагия рассеялась (Тайник найден)");
			else
				list.Add(1060658, "Состояние\tАктивна (Тайник ждёт первооткрывателя)");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!m_Claimed && from.Map == TargetMap && from.InRange(Target, 8))
			{
				ActivateStash(from);
				return;
			}

			base.OnDoubleClick(from);
		}

		public void TryTriggerAtLocation(Mobile from)
		{
			if (m_Claimed || from == null || from.Map != TargetMap)
				return;
			if (from.InRange(Target, 8))
			{
				ActivateStash(from);
			}
		}

		private void ActivateStash(Mobile from)
		{
			m_Claimed = true;
			Hue = 0x3B2;
			Description = $"[Опустошена] {Description}";
			InvalidateProperties();
			RandomMarkedRuneSystem.SpawnSecretStashAt(Target, TargetMap);
			from.SendMessage(0x35, "Древняя магия руны рассеялась, явив спрятанный тайник и его стражей!");
			from.PlaySound(0x1F7);
		}

		public SecretStashRune(Serial serial) : base(serial) { }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(m_Claimed);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_Claimed = reader.ReadBool();
		}
	}
}
