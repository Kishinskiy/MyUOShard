using System;
using System.Collections.Generic;
using Server;
using Server.ContextMenus;
using Server.Mobiles;
using Server.Items;

namespace Server.Custom.MercenarySystem
{
	public class BaseMercenary : BaseHire
	{
		private MercenaryClass m_Class;
		private MercenaryProgression m_Progression;

		protected override BaseAI ForcedAI => IsRangedCaster ? new MercenaryMageAI(this) : null;

		[CommandProperty(AccessLevel.GameMaster)]
		public MercenaryClass Class { get => m_Class; set { m_Class = value; InvalidateProperties(); } }

		[CommandProperty(AccessLevel.GameMaster)]
		public int MercLevel => m_Progression.Level;

		[CommandProperty(AccessLevel.GameMaster)]
		public int MercExp { get => m_Progression.Experience; set { m_Progression.Experience = value; m_Progression.CheckLevelUp(this, m_Class); } }

		public int NextLevelExperience => m_Progression.NextLevelExperience;

		public void RestoreProgression(int level, int experience, int nextLevelExperience)
		{
			if (m_Progression == null)
				m_Progression = new MercenaryProgression();

			m_Progression.Restore(this, m_Class, level, experience, nextLevelExperience);
			Title = $"[{MercenaryProgression.GetRankTitle(m_Progression.Level)}]";
			InvalidateProperties();
		}

		public void RestoreAppearance(int raceIndex, bool female)
		{
			if (raceIndex < 0 || raceIndex >= Race.Races.Length || Race.Races[raceIndex] == null)
				raceIndex = Race.Human.RaceIndex;

			Female = female;
			Race = Race.Races[raceIndex];
		}

		public override int MaxWeight
		{
			get { return (((Core.ML && Race == Race.Human) ? 100 : 40) + (int)(3.5 * Str)); }
		}

		[Constructable]
		public BaseMercenary() : this((MercenaryClass)Utility.Random(8))
		{
		}

		[Constructable]
		public BaseMercenary(MercenaryClass mClass) : base()
		{
			m_Class = mClass;
			m_Progression = new MercenaryProgression();

			ClearStarterItems();

			Female = Utility.RandomBool();
			Race = Utility.Random(3) == 0 ? Race.Human :
				   Utility.Random(2) == 0 ? Race.Elf : Race.Gargoyle;
			Name = NameList.RandomName(Female ? "female" : "male");
			Title = $"[{MercenaryProgression.GetRankTitle(1)}]";

			Hue = Race.RandomSkinHue();
			HairItemID = Race.RandomHair(Female);
			HairHue = Race.RandomHairHue();
			BaseSoundID = 0;
			ControlSlots = 2;

			EnsureBackpack();

			if (mClass == MercenaryClass.Knight)
			{
				AI = AIType.AI_Melee;
				SetStr(150); SetDex(80); SetInt(50); SetHits(300); SetDamage(15, 25);
				SetSkill(SkillName.Swords, 70.0); SetSkill(SkillName.Tactics, 70.0); SetSkill(SkillName.Anatomy, 50.0); SetSkill(SkillName.Parry, 60.0);
				AddItem(new PlateChest() { Movable = true }); AddItem(new VikingSword() { Movable = true }); AddItem(new BronzeShield() { Movable = true });
			}
			else if (mClass == MercenaryClass.Mage)
			{
				AI = AIType.AI_Mage;
				RangeFight = 6;
				SetStr(80); SetDex(80); SetInt(150); SetHits(150); SetMana(300); SetDamage(10, 15);
				SetSkill(SkillName.Magery, 80.0); SetSkill(SkillName.EvalInt, 80.0); SetSkill(SkillName.Meditation, 80.0); SetSkill(SkillName.Wrestling, 50.0);
				AddItem(new Robe() { Movable = true, Hue = 2418 }); AddItem(new GnarledStaff() { Movable = true });
			}
			else if (mClass == MercenaryClass.Ranger)
			{
				AI = AIType.AI_Archer;
				SetStr(100); SetDex(150); SetInt(50); SetHits(200); SetDamage(20, 30);
				SetSkill(SkillName.Archery, 80.0); SetSkill(SkillName.Tactics, 70.0); SetSkill(SkillName.Anatomy, 70.0);
				AddItem(new LeatherChest() { Movable = true }); AddItem(new Bow() { Movable = true });
			}
			else if (mClass == MercenaryClass.Bard)
			{
				AI = AIType.AI_Mage;
				RangeFight = 6;
				SetStr(100); SetDex(100); SetInt(100); SetHits(220); SetDamage(12, 18);
				SetSkill(SkillName.Musicianship, 80.0); SetSkill(SkillName.Discordance, 80.0); SetSkill(SkillName.Magery, 60.0);
				AddItem(new JesterSuit() { Movable = true, Hue = 1161 }); AddItem(new Tambourine() { Movable = true });
			}
			else if (mClass == MercenaryClass.Thief)
			{
				AI = AIType.AI_Melee;
				SetStr(90); SetDex(160); SetInt(50); SetHits(200); SetDamage(18, 28);
				SetSkill(SkillName.Fencing, 85.0); SetSkill(SkillName.Tactics, 75.0); SetSkill(SkillName.Stealth, 80.0);
				AddItem(new LeatherChest() { Movable = true, Hue = 1109 }); AddItem(new Dagger() { Movable = true });
			}
			else if (mClass == MercenaryClass.Paladin)
			{
				AI = AIType.AI_Melee;
				SetStr(140); SetDex(90); SetInt(70); SetHits(320); SetDamage(20, 30);
				SetSkill(SkillName.Swords, 80.0); SetSkill(SkillName.Tactics, 75.0); SetSkill(SkillName.Chivalry, 75.0); SetSkill(SkillName.Focus, 70.0);
				AddItem(new PlateChest() { Movable = true, Hue = 1266 }); AddItem(new Broadsword() { Movable = true });
			}
			else if (mClass == MercenaryClass.Necromancer)
			{
				AI = AIType.AI_Mage;
				RangeFight = 6;
				SetStr(90); SetDex(80); SetInt(140); SetHits(180); SetMana(280); SetDamage(12, 20);
				SetSkill(SkillName.Necromancy, 80.0); SetSkill(SkillName.SpiritSpeak, 80.0); SetSkill(SkillName.MagicResist, 70.0);
				AddItem(new BoneChest() { Movable = true, Hue = 1102 }); AddItem(new Scythe() { Movable = true });
			}
			else if (mClass == MercenaryClass.Samurai)
			{
				AI = AIType.AI_Melee;
				SetStr(130); SetDex(110); SetInt(60); SetHits(260); SetDamage(22, 32);
				SetSkill(SkillName.Swords, 85.0); SetSkill(SkillName.Bushido, 80.0); SetSkill(SkillName.Tactics, 80.0);
				AddItem(new LeatherDo() { Movable = true, Hue = 2211 }); AddItem(new NoDachi() { Movable = true });
			}

			SetResistance(ResistanceType.Physical, 45);
			SetResistance(ResistanceType.Fire, 35);
			SetResistance(ResistanceType.Cold, 35);
			SetResistance(ResistanceType.Poison, 35);
			SetResistance(ResistanceType.Energy, 35);
		}

		private void ClearStarterItems()
		{
			List<Item> items = new List<Item>(Items);
			foreach (Item item in items)
			{
				if (item != null && item.Layer != Layer.Backpack)
					item.Delete();
			}
		}

		public void AwardExperience(int amount)
		{
			if (amount <= 0 || m_Progression.Level >= 10)
				return;

			m_Progression.Experience += amount;
			m_Progression.CheckLevelUp(this, m_Class);
			Title = $"[{MercenaryProgression.GetRankTitle(m_Progression.Level)}]";
			InvalidateProperties();
		}

		public override bool CanBeHarmedBy(Mobile from, bool message)
		{
			if (from != null && from.Player)
				return false;

			return base.CanBeHarmedBy(from, message);
		}

		public override int Damage(int amount, Mobile from, bool informMount, bool checkDisrupt)
		{
			if (from != null && from.Player)
				return 0;

			return base.Damage(amount, from, informMount, checkDisrupt);
		}

		public override bool OnDragDrop(Mobile from, Item dropped)
		{
			if (IsMercenaryOwner(from) && (dropped is BaseWeapon || dropped is BaseArmor || dropped is BaseClothing))
			{
				Item current = FindItemOnLayer(dropped.Layer);
				if (current != null)
				{
					if (!current.Movable || !from.PlaceInBackpack(current))
					{
						from.SendMessage("Не удалось убрать текущую экипировку в ваш рюкзак.");
						return false;
					}
				}

				if (!EquipItem(dropped))
				{
					if (current != null)
						AddItem(current);

					from.SendMessage("Наёмник не может экипировать этот предмет: проверьте его требования.");
					return false;
				}

				from.PlaySound(0x57);
				PublicOverheadMessage(Network.MessageType.Regular, 0x35, false, "*Спасибо за снаряжение, командир!*");
				return true;
			}
			return base.OnDragDrop(from, dropped);
		}

		private bool IsMercenaryOwner(Mobile from)
		{
			return from != null && !from.Deleted && Controlled && ControlMaster == from;
		}

		private Container EnsureBackpack()
		{
			Container backpack = Backpack;

			if (backpack is MercenaryBackpack)
				return backpack;

			Container mercenaryBackpack = new MercenaryBackpack { Movable = false };

			if (backpack != null)
			{
				foreach (Item item in new List<Item>(backpack.Items))
				{
					item.Internalize();
					mercenaryBackpack.DropItem(item);
				}

				backpack.Delete();
			}

			AddItem(mercenaryBackpack);
			return mercenaryBackpack;
		}

		public override bool AllowEquipFrom(Mobile from)
		{
			return IsMercenaryOwner(from);
		}

		public override bool CheckNonlocalLift(Mobile from, Item item)
		{
			return IsMercenaryOwner(from);
		}

		public override bool CheckNonlocalDrop(Mobile from, Item item, Item target)
		{
			return IsMercenaryOwner(from);
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (IsMercenaryOwner(from) && from.InRange(this, 2))
				DisplayPaperdollTo(from);
			else
				base.OnDoubleClick(from);
		}

		public override void GetContextMenuEntries(Mobile from, List<ContextMenuEntry> list)
		{
			base.GetContextMenuEntries(from, list);

			if (IsMercenaryOwner(from) && from.Alive && from.InRange(this, 2))
				list.Add(new OpenBackpackEntry(from, this));
		}

		private class OpenBackpackEntry : ContextMenuEntry
		{
			private readonly Mobile m_From;
			private readonly BaseMercenary m_Mercenary;

			public OpenBackpackEntry(Mobile from, BaseMercenary mercenary) : base(3006145, 2)
			{
				m_From = from;
				m_Mercenary = mercenary;
			}

			public override void OnClick()
			{
				if (m_Mercenary != null && !m_Mercenary.Deleted &&
					m_Mercenary.IsMercenaryOwner(m_From) && m_From.Alive && m_From.InRange(m_Mercenary, 2))
				{
					Container backpack = m_Mercenary.EnsureBackpack();

					if (backpack != null)
						backpack.DisplayTo(m_From);
					else
						m_From.SendMessage("Не удалось открыть рюкзак наёмника.");
				}
			}
		}

		public override bool ClickTitle { get { return true; } }

		public BaseMercenary(Serial s) : base(s) { }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write((int)0);
			writer.Write((int)m_Class);
			writer.Write((int)m_Progression.Level);
			writer.Write((int)m_Progression.Experience);
			writer.Write((int)m_Progression.NextLevelExperience);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
			m_Class = MercenaryClassUtility.FromSerializedValue(reader.ReadInt());
			m_Progression = new MercenaryProgression();
			m_Progression.Level = reader.ReadInt();
			m_Progression.Experience = reader.ReadInt();
			m_Progression.NextLevelExperience = reader.ReadInt();
			if (IsRangedCaster)
			{
				RangeFight = 6;
				ChangeAIType(AI);
			}
			EnsureBackpack();
			foreach (Item item in Items)
			{
				if (item != null && !item.Deleted && item.Layer != Layer.Backpack)
					item.Movable = true;
			}
			Title = $"[{MercenaryProgression.GetRankTitle(m_Progression.Level)}]";
		}
		private bool IsRangedCaster
		{
			get
			{
				return m_Class == MercenaryClass.Mage || m_Class == MercenaryClass.Necromancer ||
				m_Class == MercenaryClass.Bard;
			}
		}
	}
	// Классы-обёртки на верхнем уровне пространства имён для XmlSpawner
	public class MercenaryKnight : BaseMercenary { [Constructable] public MercenaryKnight() : base(MercenaryClass.Knight) { } public MercenaryKnight(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryMage : BaseMercenary { [Constructable] public MercenaryMage() : base(MercenaryClass.Mage) { } public MercenaryMage(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryRanger : BaseMercenary { [Constructable] public MercenaryRanger() : base(MercenaryClass.Ranger) { } public MercenaryRanger(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryBard : BaseMercenary { [Constructable] public MercenaryBard() : base(MercenaryClass.Bard) { } public MercenaryBard(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryThief : BaseMercenary { [Constructable] public MercenaryThief() : base(MercenaryClass.Thief) { } public MercenaryThief(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryPaladin : BaseMercenary { [Constructable] public MercenaryPaladin() : base(MercenaryClass.Paladin) { } public MercenaryPaladin(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryNecromancer : BaseMercenary { [Constructable] public MercenaryNecromancer() : base(MercenaryClass.Necromancer) { } public MercenaryNecromancer(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenarySamurai : BaseMercenary { [Constructable] public MercenarySamurai() : base(MercenaryClass.Samurai) { } public MercenarySamurai(Serial s) : base(s) { } public override void Serialize(GenericWriter w) { base.Serialize(w); } public override void Deserialize(GenericReader r) { base.Deserialize(r); } }
	public class MercenaryMageAI : MageAI
	{
		private const int MinimumCombatDistance = 5;
		private const int PreferredCombatDistance = 6;
		private const int MaximumCombatDistance = 8;
		public MercenaryMageAI(BaseCreature mobile) : base(mobile)
		{
		}
		public override void RunTo(IDamageable target)
		{
			if (target == null || target.Deleted)
				return;
			int distance = (int)m_Mobile.GetDistanceToSqrt(target);
			if (distance < MinimumCombatDistance)
			{
				RunFrom(target);
			}
			else if (distance > MaximumCombatDistance &&
			!MoveTo(target, true, PreferredCombatDistance))
			{
				OnFailedMove();
			}
		}
	}
	public class MercenaryBackpack : Backpack
	{
		[Constructable]
		public MercenaryBackpack()
		{
		}
		public MercenaryBackpack(Serial serial) : base(serial)
		{
		}
		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write((int)0);
		}
		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			reader.ReadInt();
		}
		public override int DefaultMaxWeight
		{
			get
			{
				Mobile owner = Parent as Mobile;
				return owner is BaseMercenary ? owner.MaxWeight : base.DefaultMaxWeight;
			}
		}
	}
}
