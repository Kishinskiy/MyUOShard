using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.VirtueQuests
{
	public class BellOfCourage : Item
	{
		private DateTime m_NextUse;
		private static readonly TimeSpan BuffDuration = TimeSpan.FromMinutes(10); // Длительность баффа
		private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);     // Перезарядка колокола

		private static readonly Dictionary<Mobile, Timer> m_ActiveBuffs = new Dictionary<Mobile, Timer>();

		[CommandProperty(AccessLevel.GameMaster)]
		public DateTime NextUse
		{
			get { return m_NextUse; }
			set { m_NextUse = value; InvalidateProperties(); }
		}

		[Constructable]
		public BellOfCourage() : base(0x1C12) // Ритуальный колокол
		{
			Name = "Колокол Храбрости";
			Hue = 1157; // Алый оттенок Доблести
			Weight = 2.0;
			LootType = LootType.Regular;
			m_NextUse = DateTime.MinValue;
		}

		public BellOfCourage(Serial serial) : base(serial) { }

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
				from.SendMessage(33, $"Металл колокола ещё вибрирует после недавнего звона. Подождите ещё {Math.Ceiling(remaining.TotalMinutes)} мин.");
				return;
			}

			m_NextUse = DateTime.UtcNow + Cooldown;
			ApplyCourageBuff(from);

			from.SendMessage(1157, "Чистый, гулкий звон колокола разрушает страх, снимает оцепенение и пробуждает отвагу на 10 минут.");
			from.PlaySound(0x0F5); // Звон колокола
			from.FixedParticles(0x3779, 10, 15, 5032, 1157, 0, EffectLayer.Waist);
		}

		public static void ApplyCourageBuff(Mobile from)
		{
			if (from == null || !from.Alive)
				return;

			// Сбрасываем предыдущий таймер, если бафф уже был активен
			if (m_ActiveBuffs.TryGetValue(from, out Timer oldTimer))
			{
				oldTimer.Stop();
				m_ActiveBuffs.Remove(from);
			}

			// 1. Снимаем паралич и заморозку
			if (from.Paralyzed)
			{
				from.Paralyzed = false;
			}

			if (from.Frozen)
			{
				from.Frozen = false;
			}

			// 2. Снимаем дебафф на Силу (Weaken / Curse)
			StatMod mod = from.GetStatMod("[Magic] Str Malus");
			if (mod != null)
				from.RemoveStatMod("[Magic] Str Malus");

			// 3. Мгновенно восполняем 35 выносливости (Stamina)
			from.Stam = Math.Min(from.StamMax, from.Stam + 35);

			// 4. Добавляем +20 к Силе на 10 минут (даёт прирост к урону в ближнем бою и запасу HP)
			from.AddStatMod(new StatMod(StatType.Str, "BellOfCourage_Str", 20, BuffDuration));

			// 5. Иконка баффа в интерфейсе клиента UO (Rage / Consecrate)
			BuffInfo.AddBuff(from, new BuffInfo(
				BuffIcon.Rage,
				1075845, // Rage / Боевая ярость
				1075846,
				BuffDuration,
				from,
				"Сила +20"
			));

			// Таймер окончания баффа
			Timer timer = Timer.DelayCall(BuffDuration, () =>
			{
				if (from != null && !from.Deleted)
				{
					BuffInfo.RemoveBuff(from, BuffIcon.Rage);
					from.SendMessage(1157, "Боевой пыл Колокола Храбрости постепенно утихает.");
				}

				m_ActiveBuffs.Remove(from);
			});

			m_ActiveBuffs[from] = timer;
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Храбрости");
			list.Add(1060659, "Происхождение\tЗмеиная Крепость");
			list.Add(1060660, "Эффект\t+20 Str, выносливость и снятие паралича (10 мин.)");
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
