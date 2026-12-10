using System;
using System.Collections.Generic;
using System.Linq;
using Server.Custom.EpicAlignment;
using Server.Engines.CannedEvil;
using Server.Items;
using Server.Misc;
using Server.Network;

namespace Server.Mobiles
{
	[CorpseName("останки Темного Лорда")]
	public class DarkLord : BaseChampion
	{
		private static readonly Dictionary<Mobile, Point3D> m_Table = new Dictionary<Mobile, Point3D>();
		private DateTime m_NextAbilityTime;

		[Constructable]
		public DarkLord() : base(AIType.AI_Mage)
		{
			Name = "Малкор";
			Title = "Темный Лорд Бездны";
			Body = 1248;


			SetStr(1200, 1300);
			SetDex(100, 125);
			SetInt(600, 700);

			SetHits(30000);
			SetStam(203, 650);

			SetDamage(11, 18);

			SetDamageType(ResistanceType.Physical, 60);
			SetDamageType(ResistanceType.Fire, 20);
			SetDamageType(ResistanceType.Energy, 20);

			SetResistance(ResistanceType.Physical, 50, 60);
			SetResistance(ResistanceType.Fire, 60, 70);
			SetResistance(ResistanceType.Cold, 50, 60);
			SetResistance(ResistanceType.Poison, 30, 40);
			SetResistance(ResistanceType.Energy, 70, 80);

			SetSkill(SkillName.Anatomy, 110.0, 120.0);
			SetSkill(SkillName.Magery, 130.0, 140.0);
			SetSkill(SkillName.EvalInt, 120.0, 140.0);
			SetSkill(SkillName.MagicResist, 120);
			SetSkill(SkillName.Tactics, 120.0);
			SetSkill(SkillName.Wrestling, 110.0, 120.0);
			SetSkill(SkillName.Meditation, 100.0);

			Fame = 28000;
            Karma = -28000;

			VirtualArmor = 70;

			AddItem(new HoodedShroudOfShadows(1175));
			AddItem(new Scythe { Hue = 1175, Movable = false });
		}

		public override Type[] UniqueList => new Type[] { typeof(BladeOfBattle), typeof(BraveKnightOfTheBritannia) };
		public override Type[] SharedList => new Type[] { typeof(CloakOfPower) };
		public override Type[] DecorativeList => new Type[] { typeof(EvilIdolSkull) };
		public override MonsterStatuetteType[] StatueTypes => new MonsterStatuetteType[] { MonsterStatuetteType.Daemon };

		public override ChampionSkullType SkullType => ChampionSkullType.None;

		public override void GenerateLoot()
        {
			AddLoot(LootPack.SuperBoss, 4);
            
        }

		public override void OnThink()
		{
			base.OnThink();

			if (Combatant != null && DateTime.UtcNow >= m_NextAbilityTime)
			{
				DrainLight();
				m_NextAbilityTime = DateTime.UtcNow + TimeSpan.FromSeconds(15);
			}
		}

		private void DrainLight()
		{
			Say("Ваш свет угаснет! Вы никогда не станете Аватаром!");
			PlaySound(0x1FB);

			foreach (Mobile m in GetMobilesInRange(8))
			{
				if (m != this && m.Player && m.Alive && CanBeHarmful(m))
				{
					DoHarmful(m);
					int damage = Utility.RandomMinMax(30, 50);

					if (m.Karma > 5000)
					{
						damage += 25;
						m.SendMessage(38, "Тьма обжигает вашу светлую душу!");
					}

					AOS.Damage(m, this, damage, 0, 0, 50, 0, 50);
					Hits += damage / 2;
					m.FixedParticles(0x374A, 10, 15, 5013, 1175, 0, EffectLayer.Waist);
				}
			}
		}

		
		public override void OnGotMeleeAttack(Mobile attacker)
		{
			base.OnGotMeleeAttack(attacker);

			if (0.15 >= Utility.RandomDouble())
			{
				Say("Слуги Бездны, защитите меня!");
				BaseCreature spawn = new Daemon();
				spawn.MoveToWorld(Location, Map);
				spawn.Combatant = attacker;
			}
		}

		// ВОТ ЭТОТ БЛОК ПЕРЕХВАТЫВАЕТ СМЕРТЬ БОССА
		[CommandProperty(AccessLevel.GameMaster)]
        public PlayerMobile Initiator { get; set; }
		
        public override void OnDeath(Container c)
        {
            PlayerMobile winner = DetermineWinner();
		
            if (winner != null)
            {
                Item trophy = new EssenceOfAbyssLord();
		
                if (winner.Backpack != null && winner.AddToBackpack(trophy))
                {
                    winner.SendMessage(0x35, $"[Испытание] В ваш рюкзак помещен трофей: {trophy.Name}! Отнесите его Гильдмастеру в Moonglow.");
                }
                else
                {
                    trophy.MoveToWorld(winner.Location, winner.Map);
                    winner.SendMessage(0x22, $"В рюкзаке не хватило места! Трофей [{trophy.Name}] упал к вашим ногам.");
                }
		
                winner.PlaySound(0x5B5);
            }
		
            // Убираем прямой вызов EpicAvatarRewardSystem.OnChampionDefeated,
            // так как теперь статус Аватара выдает Гильдмастер в Moonglow!
            base.OnDeath(c);
        }
		
        private PlayerMobile DetermineWinner()
        {
            List<DamageStore> rights = GetLootingRights();
            PlayerMobile topDamager = null;
            int maxDamage = -1;
		
            foreach (DamageStore store in rights)
            {
                PlayerMobile pm = store.m_Mobile as PlayerMobile;
		
                // Если урон нанес питомец или саммон — засчитываем хозяину
                if (pm == null && store.m_Mobile is BaseCreature bc)
                    pm = (bc.ControlMaster ?? bc.SummonMaster) as PlayerMobile;
		
                if (pm == null || pm.Deleted)
                    continue;
		
                // Если инициатор ритуала участвовал в бою и нанес урон — отдаем приоритет ему
                if (Initiator != null && pm == Initiator && store.m_Damage > 0)
                    return Initiator;
		
                if (store.m_Damage > maxDamage)
                {
                    maxDamage = store.m_Damage;
                    topDamager = pm;
                }
            }
		
            return topDamager;
        }

		public override bool AlwaysMurderer => true;
		public override bool BardImmune => true;

		public DarkLord(Serial serial) : base(serial)
		{
		}

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
            writer.Write(1);
			writer.Write(Initiator);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
            int version = reader.ReadInt();
            if (version >= 1)
				Initiator = reader.ReadMobile() as PlayerMobile;
		}
	}
}
