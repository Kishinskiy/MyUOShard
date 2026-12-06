using System;
using Server;
using Server.Items;

namespace Server.CustomSkills
{
	public class CustomPowerScroll : Item
	{
		private CustomSkillName m_Skill;
		private int m_Value; // 1050, 1100, 1150, 1200

		[CommandProperty(AccessLevel.GameMaster)]
		public CustomSkillName Skill
		{
			get { return m_Skill; }
			set { m_Skill = value; InvalidateProperties(); }
		}

		[CommandProperty(AccessLevel.GameMaster)]
		public int Value
		{
			get { return m_Value; }
			set { m_Value = value; InvalidateProperties(); }
		}

		[Constructable]
		public CustomPowerScroll() : this(CustomSkillName.RelicHunting, 1050)
		{
		}

		[Constructable]
		public CustomPowerScroll(CustomSkillName skill, int value) : base(0x14F0)
		{
			m_Skill = skill;
			m_Value = value;
			Hue = 0x481;
			Weight = 1.0;
		}

		public CustomPowerScroll(Serial serial) : base(serial)
		{
		}

		public override void AddNameProperty(ObjectPropertyList list)
		{
			string skillName = CustomSkillManager.Registry.ContainsKey(m_Skill)
				? CustomSkillManager.Registry[m_Skill].Name
				: m_Skill.ToString();

			list.Add($"Свиток силы: {skillName} ({m_Value / 10.0:F1})");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack))
			{
				from.SendLocalizedMessage(1042001);
				return;
			}

			int currentCap = CustomSkillManager.GetRawCap(from, m_Skill);
			if (currentCap >= m_Value)
			{
				from.SendMessage(0x22, "Ваш предел для этого навыка уже равен или выше значения свитка.");
				return;
			}

			CustomSkillManager.SetRawCap(from, m_Skill, m_Value);
			from.SendMessage(0x44, $"Ваш максимальный предел навыка увеличен до {m_Value / 10.0:F1}!");
			from.FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
			from.PlaySound(0x1FD);
			Delete();
		}

		public static CustomPowerScroll CreateRandomScroll()
		{
			return CreateRandomScroll(1);
		}

		public static CustomPowerScroll CreateRandomScroll(int tier)
		{
			Array values = Enum.GetValues(typeof(CustomSkillName));
			CustomSkillName randomSkill = (CustomSkillName)values.GetValue(Utility.Random(values.Length));

			double roll = Utility.RandomDouble();
			int level = 1050;

			if (tier >= 3)
			{
				// Боссы и Чемпионы: 40% -> 120.0, 60% -> 115.0
				level = roll < 0.40 ? 1200 : 1150;
			}
			else if (tier == 2)
			{
				// Парагоны и Мини-боссы: 10% -> 120.0, 35% -> 115.0, 55% -> 110.0
				if (roll < 0.10)
					level = 1200;
				else if (roll < 0.45)
					level = 1150;
				else
					level = 1100;
			}
			else
			{
				// Обычные монстры: 30% -> 110.0, 70% -> 105.0
				level = roll < 0.30 ? 1100 : 1050;
			}

			return new CustomPowerScroll(randomSkill, level);
		}


		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
			writer.Write((int)m_Skill);
			writer.Write(m_Value);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_Skill = (CustomSkillName)reader.ReadInt();
			m_Value = reader.ReadInt();
		}
	}
}
