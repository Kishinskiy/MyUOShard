using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.VirtueQuests
{
	public class BookOfTruth : Item
	{
		private DateTime m_NextUse;
		private static readonly TimeSpan BuffDuration = TimeSpan.FromMinutes(10); // Длительность баффа
		private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);     // Перезарядка книги

		private static readonly Dictionary<Mobile, Timer> m_ActiveBuffs = new Dictionary<Mobile, Timer>();

		[CommandProperty(AccessLevel.GameMaster)]
		public DateTime NextUse
		{
			get { return m_NextUse; }
			set { m_NextUse = value; InvalidateProperties(); }
		}

		[Constructable]
		public BookOfTruth() : base(0x2253) // Древний фолиант
		{
			Name = "Книга Истины";
			Hue = 1152; // Чистый сапфирово-синий оттенок Истины
			Weight = 2.0;
			LootType = LootType.Regular;
			m_NextUse = DateTime.MinValue;
		}

		public BookOfTruth(Serial serial) : base(serial) { }

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446); // That is too far away.
				return;
			}

			if (DateTime.UtcNow < m_NextUse)
			{
				TimeSpan remaining = m_NextUse - DateTime.UtcNow;
				from.SendMessage(33, $"Символы на страницах фолианта ещё тусклы. Подождите ещё {Math.Ceiling(remaining.TotalMinutes)} мин.");
				return;
			}

			m_NextUse = DateTime.UtcNow + Cooldown;
			ApplyTruthBuff(from);

			from.SendMessage(1152, "Страницы фолианта сияют холодным светом, развеивая любые иллюзии и проясняя разум на 10 минут.");
			from.PlaySound(0x249);
			from.FixedParticles(0x375A, 9, 20, 5027, 1152, 0, EffectLayer.Head);
		}

		public static void ApplyTruthBuff(Mobile from)
		{
			if (from == null || !from.Alive)
				return;

			// Сбрасываем предыдущий таймер, если бафф уже был активен
			if (m_ActiveBuffs.TryGetValue(from, out Timer oldTimer))
			{
				oldTimer.Stop();
				m_ActiveBuffs.Remove(from);
			}

			// 1. Снимаем дебафф на Интеллект (Feeblemind / Curse)
			StatMod mod = from.GetStatMod("[Magic] Int Malus");
			if (mod != null)
				from.RemoveStatMod("[Magic] Int Malus");

			// 2. Мгновенно восполняем 35 маны
			from.Mana = Math.Min(from.ManaMax, from.Mana + 35);

			// 3. Добавляем +15 к Интеллекту на 10 минут
			from.AddStatMod(new StatMod(StatType.Int, "BookOfTruth_Int", 15, BuffDuration));

			// 4. Развеиваем невидимость и скрытность в радиусе 8 тайлов вокруг персонажа
			if (from.Map != null && from.Map != Map.Internal)
			{
				int revealedCount = 0;
				IPooledEnumerable eable = from.Map.GetMobilesInRange(from.Location, 8);

				foreach (Mobile m in eable)
				{
					if (m != from && m.Hidden && m.AccessLevel == AccessLevel.Player)
					{
						m.RevealingAction();
						m.SendMessage(1152, "Холодный свет Книги Истины раскрыл ваше укрытие!");
						revealedCount++;
					}
				}

				eable.Free();

				if (revealedCount > 0)
				{
					from.SendMessage(1152, $"Свет Истины обнаружил скрытых существ: {revealedCount}.");
				}
			}

			// 5. Иконка баффа в интерфейсе клиента UO (Arcane Empowerment)
			BuffInfo.AddBuff(from, new BuffInfo(
				BuffIcon.ArcaneEmpowerment,
				1075645, // Arcane Empowerment
				1075646,
				BuffDuration,
				from,
				"Интеллект +15"
			));

			// Таймер окончания баффа
			Timer timer = Timer.DelayCall(BuffDuration, () =>
			{
				if (from != null && !from.Deleted)
				{
					BuffInfo.RemoveBuff(from, BuffIcon.ArcaneEmpowerment);
					from.SendMessage(1152, "Холодное сияние Книги Истины угасает.");
				}

				m_ActiveBuffs.Remove(from);
			});

			m_ActiveBuffs[from] = timer;
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Истины");
			list.Add(1060659, "Происхождение\tСвятыня Лицея Мунглоу");
			list.Add(1060660, "Эффект\t+15 Int, восполнение маны и развеивание скрытности (10 мин.)");
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(1);
			writer.WriteDeltaTime(m_NextUse);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();

			switch (version)
			{
				case 1:
				{
					m_NextUse = reader.ReadDeltaTime();
					break;
				}
			}
		}
	}
}
