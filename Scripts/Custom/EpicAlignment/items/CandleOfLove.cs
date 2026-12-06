using System;
using System.Collections.Generic;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Spells;

namespace Server.Custom.VirtueQuests
{
	public class CandleOfLove : Item
	{
		private DateTime m_NextUse;
		private static readonly TimeSpan BuffDuration = TimeSpan.FromMinutes(10); // Длительность баффа
		private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);     // Перезарядка свечи

		// Таблица активных таймеров, чтобы бафф не стакался сам с собой
		private static readonly Dictionary<Mobile, Timer> m_ActiveBuffs = new Dictionary<Mobile, Timer>();

		[CommandProperty(AccessLevel.GameMaster)]
		public DateTime NextUse
		{
			get { return m_NextUse; }
			set { m_NextUse = value; InvalidateProperties(); }
		}

		[Constructable]
		public CandleOfLove() : base(0x1433) // Горящая свеча на подставке
		{
			Name = "Свеча Любви";
			Hue = 1166; // Теплый золотисто-янтарный оттенок
			Light = LightType.Circle150;
			Weight = 1.0;
			LootType = LootType.Regular;
			m_NextUse = DateTime.MinValue;
		}

		public CandleOfLove(Serial serial) : base(serial) { }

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
				from.SendMessage(33, $"Пламя свечи ещё восстанавливает силы. Подождите ещё {Math.Ceiling(remaining.TotalMinutes)} мин.");
				return;
			}

			// Активируем бафф и ставим свечу на перезарядку
			m_NextUse = DateTime.UtcNow + Cooldown;
			ApplyLoveBuff(from);

			from.SendMessage(1166, "Негасимое пламя свечи наполняет душу теплом, исцеляя раны и укрепляя тело на 10 минут.");
			from.PlaySound(0x225);
			from.FixedParticles(0x376A, 9, 32, 5005, 1166, 0, EffectLayer.Waist);
		}

		public static void ApplyLoveBuff(Mobile from)
		{
			if (from == null || !from.Alive)
				return;

			// Если бафф уже висел — сбрасываем старый таймер для обновления времени
			if (m_ActiveBuffs.TryGetValue(from, out Timer oldTimer))
			{
				oldTimer.Stop();
				m_ActiveBuffs.Remove(from);
			}

			// 1. Снимаем базовые проклятия (Weakness, Clumsy, Feeblemind, Curse)
			StatMod mod;
			mod = from.GetStatMod("[Magic] Str Malus");
			if (mod != null) from.RemoveStatMod("[Magic] Str Malus");

			mod = from.GetStatMod("[Magic] Dex Malus");
			if (mod != null) from.RemoveStatMod("[Magic] Dex Malus");

			mod = from.GetStatMod("[Magic] Int Malus");
			if (mod != null) from.RemoveStatMod("[Magic] Int Malus");

			// 2. Мгновенное исцеление на 35 HP
			from.Heal(35);

			// 3. Временный бонус +15 к Силе и Ловкости (даёт прирост HP и Stamina)
			from.AddStatMod(new StatMod(StatType.Str, "CandleOfLove_Str", 15, BuffDuration));
			from.AddStatMod(new StatMod(StatType.Dex, "CandleOfLove_Dex", 15, BuffDuration));

			// 4. Добавляем иконку баффа в окно статуса клиента UO
			BuffInfo.AddBuff(from, new BuffInfo(
				BuffIcon.GiftOfLife,
				1075643, // Заголовок (Gift of Life)
				1075644, // Описание
				BuffDuration,
				from,
				"Сила +15, Ловкость +15"
			));

			// Таймер очистки баффа по истечении времени
			Timer timer = Timer.DelayCall(BuffDuration, () =>
			{
				if (from != null && !from.Deleted)
				{
					BuffInfo.RemoveBuff(from, BuffIcon.GiftOfLife);
					from.SendMessage(1166, "Тёплое сияние Свечи Любви мягко угасает.");
				}

				m_ActiveBuffs.Remove(from);
			});

			m_ActiveBuffs[from] = timer;
		}

		public override void AddNameProperties(ObjectPropertyList list)
		{
			base.AddNameProperties(list);
			list.Add(1060658, "Реликвия Аватара\tПринцип Любви");
			list.Add(1060659, "Происхождение\tАббатство Эмпат");
			list.Add(1060660, "Эффект\t+15 Str/Dex, исцеление и снятие проклятий (10 мин.)");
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
