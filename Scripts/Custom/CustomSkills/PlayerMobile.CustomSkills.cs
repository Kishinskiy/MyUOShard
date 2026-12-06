using System;
using Server;
using Server.CustomSkills;
using Server.Items;

namespace Server.Mobiles
{
	public partial class PlayerMobile
	{
		[CommandProperty(AccessLevel.GameMaster)]
		public double SkillRelicHunting
		{
			get { return CustomSkillManager.GetRawValue(this, CustomSkillName.RelicHunting) / 10.0; }
			set { CustomSkillManager.SetRawValue(this, CustomSkillName.RelicHunting, (int)(value * 10)); }
		}

		[CommandProperty(AccessLevel.GameMaster)]
		public double SkillBossSlaying
		{
			get { return CustomSkillManager.GetRawValue(this, CustomSkillName.BossSlaying) / 10.0; }
			set { CustomSkillManager.SetRawValue(this, CustomSkillName.BossSlaying, (int)(value * 10)); }
		}

		[CommandProperty(AccessLevel.GameMaster)]
		public double SkillIronWill
		{
			get { return CustomSkillManager.GetRawValue(this, CustomSkillName.IronWill) / 10.0; }
			set { CustomSkillManager.SetRawValue(this, CustomSkillName.IronWill, (int)(value * 10)); }
		}

		[CommandProperty(AccessLevel.GameMaster)]
		public double SkillJewelryCrafting
		{
			get { return CustomSkillManager.GetRawValue(this, CustomSkillName.JewelryCrafting) / 10.0; }
			set { CustomSkillManager.SetRawValue(this, CustomSkillName.JewelryCrafting, (int)(value * 10)); }
		}


		// Изменено с void на int + добавлен return
		public override int Damage(int amount, Mobile from, bool informMount, bool checkDisrupt)
		{
			if (amount > 0 && from != null && from != this)
			{
				int skill = CustomSkillManager.GetRawValue(this, CustomSkillName.IronWill);
				if (skill > 0)
				{
					double procChance = (skill / 1000.0) * 0.15;

					if (Utility.RandomDouble() < procChance)
					{
						amount = Math.Max(1, amount / 2);
						FixedParticles(0x375A, 9, 20, 5016, EffectLayer.Waist);
						SendMessage(0x59, "Ваша Железная воля поглотила половину урона!");
					}
				}
			}

			return base.Damage(amount, from, informMount, checkDisrupt);
		}
	}
}
