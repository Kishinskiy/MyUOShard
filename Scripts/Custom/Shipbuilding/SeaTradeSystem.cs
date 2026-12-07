using System;
using System.Collections.Generic;
using System.Linq;
using Server;
using Server.Engines.CityLoyalty;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Multis;
using Server.Network;

namespace Server.Custom.Shipbuilding
{
	public class SeaPortInfo
	{
		public string Name { get; }
		public Point2D DockCoords { get; }
		public City? LinkedCity { get; }

		public SeaPortInfo(string name, int x, int y, City? city = null)
		{
			Name = name;
			DockCoords = new Point2D(x, y);
			LinkedCity = city;
		}
	}

	public static class SeaTradeSystem
	{
		public static readonly Dictionary<string, SeaPortInfo> Ports =
			new Dictionary<string, SeaPortInfo>(StringComparer.OrdinalIgnoreCase)
			{
				{ "Britain", new SeaPortInfo("Порт Британии", 1492, 1765, City.Britain) },
				{ "Vesper", new SeaPortInfo("Порт Веспера", 3035, 825, City.Vesper) },
				{ "Trinsic", new SeaPortInfo("Порт Тринсика", 2075, 2855, City.Trinsic) },
				{ "Jhelom", new SeaPortInfo("Порт Джелома", 1505, 3705, City.Jhelom) },
				{ "Moonglow", new SeaPortInfo("Порт Муунглоу", 4415, 1035, City.Moonglow) },
				{ "Skara Brae", new SeaPortInfo("Порт Скара Брэ", 645, 2230, City.SkaraBrae) },
				{ "Magincia", new SeaPortInfo("Порт Новой Магинсии", 3714, 2220, City.NewMagincia) },
				{ "Nujel'm", new SeaPortInfo("Порт Нуджельма", 3805, 1280, null) },
				{ "Buccaneer's Den", new SeaPortInfo("Бухта Пиратов (Контрабанда)", 2735, 2165, null) }
			};

		public static readonly Tuple<string, int, int>[] CargoTypes = new[]
		{
			new Tuple<string, int, int>("Ящик с экзотическими специями", 2500, 0x489),
			new Tuple<string, int, int>("Бочонки эльфийского вина", 4000, 0x59B),
			new Tuple<string, int, int>("Слитки редких руд", 6000, 0x481),
			new Tuple<string, int, int>("Контрабандные артефакты", 9000, 0x497)
		};

		private static readonly Dictionary<BaseBoat, DateTime> _AmbushCooldowns = new Dictionary<BaseBoat, DateTime>();

		public static void Initialize()
		{
			Timer.DelayCall(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(45), CheckSeaAmbushes);
		}

		public static BaseBoat FindPlayerBoatNearDock(Mobile player, Point3D dockLoc, Map map)
		{
			if (player == null || map == null)
				return null;

			IPooledEnumerable eable = map.GetItemsInRange(dockLoc, 14);
			BaseBoat foundBoat = null;

			foreach (Item item in eable)
			{
				if (item is BaseBoat boat && !boat.Deleted && boat.Hold != null)
				{
					if (boat.Owner == player || boat.HasAccess(player))
					{
						foundBoat = boat;
						break;
					}
				}
			}

			eable.Free();

			return foundBoat;
		}

		public static int CalculatePayout(SeaTradeCrate crate)
		{
			if (crate == null)
				return 0;

			double distance = 1000.0;
			if (Ports.TryGetValue(crate.OriginPort, out var origin) &&
			    Ports.TryGetValue(crate.DestinationPort, out var dest))
			{
				distance = Utility.GetDistanceToSqrt(
					new Point3D(origin.DockCoords.X, origin.DockCoords.Y, 0),
					new Point3D(dest.DockCoords.X, dest.DockCoords.Y, 0));
			}

			double distMult = 1.35 + Math.Min(0.95, distance / 3500.0);

			if (crate.IsFeluccaRoute)
				distMult += 0.35;

			return (int)Math.Round(crate.PurchasePrice * distMult);
		}

		private static void CheckSeaAmbushes()
		{
			foreach (BaseBoat boat in BaseBoat.Boats.ToList())
			{
				if (boat == null || boat.Deleted || boat.Hold == null || boat.Map == null || boat.Map == Map.Internal)
					continue;

				var crates = boat.Hold.FindItemsByType<SeaTradeCrate>();
				if (crates == null || crates.Capacity == 0)
					continue;

				Mobile captain = boat.Owner;
				if (captain == null || captain.Deleted || captain.NetState == null || captain.Map != boat.Map ||
				    !boat.Contains(captain))
					continue;

				if (_AmbushCooldowns.TryGetValue(boat, out DateTime nextAmbush) && DateTime.UtcNow < nextAmbush)
					continue;

				bool nearPort = Ports.Values.Any(p =>
					Utility.GetDistanceToSqrt(boat.Location, new Point3D(p.DockCoords.X, p.DockCoords.Y, boat.Z)) < 60);

				if (nearPort)
					continue;

				double ambushChance = boat.Map == Map.Felucca ? 0.35 : 0.25;
				if (Utility.RandomDouble() < ambushChance)
				{
					_AmbushCooldowns[boat] = DateTime.UtcNow.AddMinutes(4.0);
					SpawnPirateAmbush(boat, captain, crates.Capacity);
				}
			}
		}

		private static void SpawnPirateAmbush(BaseBoat boat, Mobile captain, int crateCount)
		{
			Map map = boat.Map;
			Point3D spawnLoc = Point3D.Zero;

			for (int i = 0; i < 15; i++)
			{
				int dx = Utility.RandomMinMax(-10, 10);
				int dy = Utility.RandomMinMax(-10, 10);
				if (Math.Abs(dx) < 5 && Math.Abs(dy) < 5)
					continue;

				int x = boat.X + dx;
				int y = boat.Y + dy;
				LandTile land = map.Tiles.GetLandTile(x, y);

				if ((land.ID >= 168 && land.ID <= 171) || (land.ID >= 310 && land.ID <= 311))
				{
					spawnLoc = new Point3D(x, y, -5);
					break;
				}
			}

			if (spawnLoc == Point3D.Zero)
				return;

			captain.PlaySound(0x11D);
			captain.SendMessage(0x22,
				"ТРЕВОГА! Впередсмотрящий заметил пиратскую абордажную команду по курсу! Защищайте груз!");

			SmallBoat pirateBoat = new SmallBoat(Direction.North);
			pirateBoat.Hue = 0x497;
			pirateBoat.MoveToWorld(spawnLoc, map);

			int pirateCount = Math.Min(5, 2 + (crateCount / 3));
			for (int i = 0; i < pirateCount; i++)
			{
				BaseCreature pirate = (i == 0) ? (BaseCreature)new PirateCaptain() : new PirateCrew();
				pirate.MoveToWorld(
					new Point3D(spawnLoc.X + Utility.RandomMinMax(-1, 1), spawnLoc.Y + Utility.RandomMinMax(-1, 1),
						pirateBoat.Z + 3), map);
				pirate.Combatant = captain;
			}

			Timer.DelayCall(TimeSpan.FromMinutes(10.0), () =>
			{
				if (pirateBoat != null && !pirateBoat.Deleted)
					pirateBoat.Delete();
			});
		}
	}

	public class SeaTradeCrate : Item
	{
		public string CargoName { get; private set; }
		public string OriginPort { get; private set; }
		public string DestinationPort { get; private set; }
		public int PurchasePrice { get; private set; }
		public bool IsFeluccaRoute { get; private set; }

		[Constructable]
		public SeaTradeCrate(string cargoName, string origin, string destination, int price, int hue, bool isFelucca)
			: base(0xE3E)
		{
			CargoName = cargoName;
			OriginPort = origin;
			DestinationPort = destination;
			PurchasePrice = price;
			IsFeluccaRoute = isFelucca;

			Name = $"Торговый груз: {cargoName} [В порт {destination}]";
			Hue = hue;
			Weight = 250.0;
		}

		public SeaTradeCrate(Serial serial) : base(serial)
		{
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			list.Add(1060658, "Отправлено из\t{0}", OriginPort);
			list.Add(1060659, "Порт назначения\t{0}", DestinationPort);
			list.Add(1060660, "Ожидаемая выручка\t{0:N0} gp", SeaTradeSystem.CalculatePayout(this));
		}

		public override bool OnDroppedInto(Mobile from, Container target, Point3D p)
		{
			if (target is BankBox)
			{
				from.SendMessage(0x22,
					"Портовые грузы запрещено хранить в банке! Погрузите ящик в трюм вашего корабля.");
				return false;
			}

			return base.OnDroppedInto(from, target, p);
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write(CargoName);
			writer.Write(OriginPort);
			writer.Write(DestinationPort);
			writer.Write(PurchasePrice);
			writer.Write(IsFeluccaRoute);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			CargoName = reader.ReadString();
			OriginPort = reader.ReadString();
			DestinationPort = reader.ReadString();
			PurchasePrice = reader.ReadInt();
			IsFeluccaRoute = reader.ReadBool();
		}
	}

	public class SeaTradeGump : Gump
	{
		private readonly Mobile m_From;
		private readonly Mobile m_Minister;
		private readonly string m_PortName;
		private readonly BaseBoat m_Boat;

		public SeaTradeGump(Mobile from, Mobile minister, string portName) : base(100, 100)
		{
			m_From = from;
			m_Minister = minister;
			m_PortName = portName;
			m_Boat = SeaTradeSystem.FindPlayerBoatNearDock(from, minister.Location, minister.Map);
			AddPage(0);
			AddBackground(0, 0, 500, 420, 9270);
			AddAlphaRegion(15, 15, 470, 390);
			AddHtml(20, 22, 460, 25, $"МОРСКАЯ ФАКТОРИЯ: {m_PortName.ToUpper()}", false, false);
			if (m_Boat == null)
			{
				AddHtml(30, 60, 440, 45,
					"Ваш корабль не обнаружен у причала! Подведите судно ближе (в пределах 14 тайлов от Торгового Министра), чтобы загрузить или сдать груз.",
					false, false);
				return;
			}

			int freeWeight = m_Boat.Hold.MaxWeight - m_Boat.Hold.TotalWeight;
			var incomingCrates = m_Boat.Hold.FindItemsByType<SeaTradeCrate>()
				.Where(c => c.DestinationPort.Equals(m_PortName, StringComparison.OrdinalIgnoreCase))
				.ToList();
			AddLabel(30, 55, 0x44, $"Судно у причала обнаружено! Свободно в трюме: {freeWeight} камней.");
			if (incomingCrates.Count > 0)
			{
				int totalPayout = incomingCrates.Sum(c => SeaTradeSystem.CalculatePayout(c));
				AddButton(30, 85, 4005, 4007, 1, GumpButtonType.Reply, 0);
				AddLabel(65, 87, 0x59,
					$"Сдать прибывший груз ({incomingCrates.Count} ящ.) -> Выручка: {totalPayout:N0} gp");
			}
			else
			{
				AddLabel(30, 87, 0x3B2, "В трюме нет грузов, предназначенных для этого порта.");
			}

			AddLabel(30, 125, 0x480, "Закупить ящик в случайный порт назначения (вес 250 камней):");
			int y = 155;
			for (int i = 0; i < SeaTradeSystem.CargoTypes.Length; i++)
			{
				var cargo = SeaTradeSystem.CargoTypes[i];
				AddButton(30, y, 4005, 4007, 10 + i, GumpButtonType.Reply, 0);
				AddLabel(65, y + 2, 0x35, $"{cargo.Item1} — Цена: {cargo.Item2:N0} gp");
				y += 45;
			}

			AddHtml(30, 345, 440, 45,
				"Совет: Чем больше трюм из редкого дерева и металла, тем больше ящиков вы увезете за один рейс! Остерегайтесь пиратов в открытом море.",
				false, false);
		}

		public override void OnResponse(NetState sender, RelayInfo info)
		{
			if (m_Minister == null || m_Minister.Deleted || m_Boat == null || m_Boat.Deleted || m_Boat.Hold == null)
				return;
			if (!m_From.InRange(m_Minister.Location, 5))
				return;
			if (info.ButtonID == 1)
			{
				var incoming = m_Boat.Hold.FindItemsByType<SeaTradeCrate>()
					.Where(c => c.DestinationPort.Equals(m_PortName, StringComparison.OrdinalIgnoreCase))
					.ToList();
				if (incoming.Count == 0)
					return;
				int totalGold = 0;
				foreach (var crate in incoming)
				{
					totalGold += SeaTradeSystem.CalculatePayout(crate);
					crate.Delete();
				}

				Banker.Deposit(m_From, totalGold);
				m_From.PlaySound(0x5B5);
				m_From.SendMessage(0x44,
					$"Вы успешно сдали {incoming.Count} ящ. груза! Выручка ({totalGold:N0} gp) переведена на ваш банковский счет.");
				if (SeaTradeSystem.Ports.TryGetValue(m_PortName, out var portInfo) && portInfo.LinkedCity.HasValue)
				{
					var citySys = CityLoyaltySystem.GetCityInstance(portInfo.LinkedCity.Value);
					citySys?.AwardLove(m_From, 100 * incoming.Count);
				}

				m_From.SendGump(new SeaTradeGump(m_From, m_Minister, m_PortName));
			}
			else if (info.ButtonID >= 10 && info.ButtonID < 10 + SeaTradeSystem.CargoTypes.Length)
			{
				int idx = info.ButtonID - 10;
				var cargo = SeaTradeSystem.CargoTypes[idx];
				if (m_Boat.Hold.MaxWeight - m_Boat.Hold.TotalWeight < 250)
				{
					m_From.SendMessage(0x22,
						"В трюме вашего корабля недостаточно места (требуется 250 свободных камней).");
					m_From.SendGump(new SeaTradeGump(m_From, m_Minister, m_PortName));
					return;
				}

				if (!Banker.Withdraw(m_From, cargo.Item2))
				{
					m_From.SendMessage(0x22,
						$"Недостаточно золота в банке для закупки груза (нужно {cargo.Item2:N0} gp).");
					m_From.SendGump(new SeaTradeGump(m_From, m_Minister, m_PortName));
					return;
				}

				var otherPorts = SeaTradeSystem.Ports.Keys
					.Where(k => !k.Equals(m_PortName, StringComparison.OrdinalIgnoreCase))
					.ToList();
				string destPort = otherPorts[Utility.Random(otherPorts.Count)];
				bool isFelucca = m_Minister.Map == Map.Felucca;
				var crate = new SeaTradeCrate(cargo.Item1, m_PortName, destPort, cargo.Item2, cargo.Item3, isFelucca);
				m_Boat.Hold.DropItem(crate);
				m_From.PlaySound(0x23D);
				m_From.SendMessage(0x59, $"Груз «{cargo.Item1}» погружен в трюм! Пункт назначения: {destPort}.");
				m_From.SendGump(new SeaTradeGump(m_From, m_Minister, m_PortName));
			}
		}
	}
}
