using System;
using Server;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.CustomSkills;

namespace Server.Custom.JewelryCrafting
{
	public class JewelryManualBook : Item
	{
		[Constructable]
		public JewelryManualBook() : base(0x0FF2)
		{
			Name = "Великий Трактат Ювелирного Искусства";
			Hue = 1365;
			Weight = 1.0;
			LootType = LootType.Blessed;
		}

		public override void GetProperties(ObjectPropertyList list)
		{
			base.GetProperties(list);
			list.Add(1060658,
				"<BASEFONT COLOR=#FFD700>Справочник\tОгранка, синтез тиров и резонанс металлов<BASEFONT COLOR=#FFFFFF>");
			list.Add("Дважды кликните, чтобы открыть книгу.");
		}

		public override void OnDoubleClick(Mobile from)
		{
			if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
			{
				from.SendLocalizedMessage(500446); // That is too far away.
				return;
			}

			from.PlaySound(0x055); // Звук открытия книги
			from.CloseGump(typeof(JewelryManualGump));
			from.SendGump(new JewelryManualGump(from, 0));
		}

		public JewelryManualBook(Serial serial) : base(serial) { }

		public override void Serialize(GenericWriter writer)
		{
			base.Serialize(writer);
			writer.Write(0);
		}

		public override void Deserialize(GenericReader reader)
		{
			base.Deserialize(reader);
			int version = reader.ReadInt();
		}
	}

	public class JewelryManualGump : Gump
	{
		private readonly Mobile m_From;
		private readonly int m_Page;

		public JewelryManualGump(Mobile from, int page) : base(60, 60)
		{
			m_From = from;
			m_Page = page;

			double currentSkill = CustomSkillManager.GetRawValue(from, CustomSkillName.JewelryCrafting) / 10.0;

			AddPage(0);
			AddBackground(0, 0, 680, 480, 9270);
			AddAlphaRegion(12, 12, 656, 456);

			// Заголовок и текущий навык игрока
			AddHtml(20, 18, 640, 25,
				$"<CENTER><BASEFONT COLOR=#FFD700>ВЕЛИКИЙ ТРАКТАТ ЮВЕЛИРНОГО ИСКУССТВА</BASEFONT> <BASEFONT COLOR=#00FF7F>(Ваш навык: {currentSkill:F1})</BASEFONT></CENTER>",
				false, false);

			// Кнопки навигации по разделам
			AddNavButton(20, 50, 1, "1. Огранка (Тир I)", page == 0);
			AddNavButton(155, 50, 2, "2. Резонанс металлов", page == 1);
			AddNavButton(315, 50, 3, "3. Синтез Тиров", page == 2);
			AddNavButton(445, 50, 4, "4. Стойкость", page == 3);
			AddNavButton(555, 50, 5, "5. Изделия", page == 4);

			// Основное текстовое окно с прокруткой
			string content = GetPageHtml(page, currentSkill);
			AddHtml(22, 88, 636, 345, content, true, true);

			// Подвал с подсказкой
			AddHtml(22, 442, 636, 20,
				"<BASEFONT COLOR=#AAAAAA>Подсказка: Металл оправы выбирается в левом нижнем углу меню крафта Лупы Ювелира.</BASEFONT>",
				false, false);
		}

		private void AddNavButton(int x, int y, int btnId, string label, bool active)
		{
			AddButton(x, y, active ? 4006 : 4005, 4007, btnId, GumpButtonType.Reply, 0);
			string color = active ? "#FFD700" : "#FFFFFF";
			AddHtml(x + 32, y + 2, 130, 22, $"<BASEFONT COLOR={color}>{label}</BASEFONT>", false, false);
		}

		private string GetPageHtml(int page, double skill)
		{
			switch (page)
			{
				case 0:
					return
						"<BASEFONT COLOR=#FFD700><B>РАЗДЕЛ I: ПЕРВИЧНАЯ ОГРАНКА САМОЦВЕТОВ (ТИР I)</B></BASEFONT><BR>" +
						"<BASEFONT COLOR=#CCCCCC>Для огранки требуются необработанные камни и слитки оправы. Зеленым отмечены рецепты, доступные вам сейчас.</BASEFONT><BR><BR>" +
						FormatReq(skill, 0.0,
							"Сапфир Разума (+8 Mana) — 3 Sapphire + 5 слитков [Резонанс: Агапит / Валорит]") +
						FormatReq(skill, 0.0,
							"Изумруд Точности (+5% HCI) — 3 Emerald + 5 слитков [Резонанс: Верит / Валорит]") +
						FormatReq(skill, 5.0,
							"Алмаз Защиты (+5% DCI) — 3 Diamond + 5 слитков [Резонанс: Тусклая медь / Валорит]") +
						FormatReq(skill, 10.0,
							"Цитрин Выносливости (+5 Stam Regen / +30 Luck) — 3 Citrine + 5 слитков [Золото]") +
						FormatReq(skill, 10.0,
							"Янтарь Снабжения (+10% LRC) — 3 Amber + 5 слитков [Резонанс: Золото / Валорит]") +
						FormatReq(skill, 15.0,
							"Рубин Урона (+15% DI) — 4 Ruby + 6 слитков [Резонанс: Бронза / Валорит]") +
						FormatReq(skill, 15.0,
							"Аметист Экономии (-5% LMC) — 4 Amethyst + 6 слитков [Резонанс: Агапит / Валорит]") +
						FormatReq(skill, 20.0,
							"Турмалин Скорости (+5% SSI) — 4 Tourmaline + 6 слитков [Резонанс: Верит / Валорит]") +
						FormatReq(skill, 20.0,
							"Звёздный Сапфир Жизни (+8 Max HP) — 3 Star Sapphire + 6 слитков [Только Валорит]") +
						"<BR><BASEFONT COLOR=#00E5FF><B>Редкие ресурсные самоцветы (Mining / Lumberjacking / Fishing):</B></BASEFONT><BR>" +
						FormatReq(skill, 40.0,
							"Совершенный Изумруд (+3 HP Regen) — 2 Perfect Emerald + 8 слитков [Верит]") +
						FormatReq(skill, 40.0,
							"Тёмный Сапфир (+3 Mana Regen) — 2 Dark Sapphire + 8 слитков [Теневое железо]") +
						FormatReq(skill, 45.0,
							"Голубой Алмаз Времени (+1 FC) — 2 Blue Diamond + 8 слитков [Только Валорит]") +
						FormatReq(skill, 45.0, "Бирюза Грома (35% Hit Lightning) — 2 Turquoise + 8 слитков [Медь]") +
						FormatReq(skill, 45.0,
							"Экру-Цитрин Знахаря (+50% Enhance Potions) — 2 Ecru Citrine + 8 слитков [Золото]") +
						FormatReq(skill, 45.0, "Белая Жемчужина (+10% SSI) — 2 White Pearl + 8 слитков [Верит]") +
						FormatReq(skill, 45.0,
							"Сияющий Янтарь (+1 FCR / +10% SDI) — 2 Brilliant Amber + 8 слитков [Золото]") +
						FormatReq(skill, 50.0,
							"Огненный Рубин Истребителя (+20% DI / +10% HCI) — 2 Fire Ruby + 10 слитков [Бронза]");

				case 1:
					return
						"<BASEFONT COLOR=#FFD700><B>РАЗДЕЛ II: СТИХИЙНЫЙ РЕЗОНАНС МЕТАЛЛОВ</B></BASEFONT><BR>" +
						"<BASEFONT COLOR=#CCCCCC>Выбирая металл оправы в меню крафта, вы можете вызвать Магический Резонанс. При совпадении стихий сила камня многократно возрастает:</BASEFONT><BR><BR>" +
						"<BASEFONT COLOR=#AAAAAA>• Железо (Iron):</BASEFONT> Нейтральная базовая оправа (100% силы).<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Тусклая медь (Dull Copper) [+35% при резонансе / +4% без]:</BASEFONT><BR>  Резонирует с: Алмаз Защиты, Жемчужина Физической Стойкости.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Теневое железо (Shadow Iron) [+40% / +5%]:</BASEFONT><BR>  Резонирует с: Тёмный Сапфир Потока, Осколок Вампиризма.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Медь (Copper) [+40% / +6%]:</BASEFONT><BR>  Резонирует с: Бирюза Грома, Бирюза Энергетической Стойкости.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Бронза (Bronze) [+40% / +8%]:</BASEFONT><BR>  Резонирует с: Рубин Урона, Огненный Рубин Истребителя, Огненный Рубин Стойкости.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Золото (Gold) [+45% / +10%]:</BASEFONT><BR>  Резонирует с: Цитрин, Янтарь Снабжения, Экру-Цитрин, Сияющий Янтарь.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Агапит (Agapite) [+45% / +12%]:</BASEFONT><BR>  Резонирует с: Сапфир Разума, Аметист Экономии, Сапфир Ледяной Стойкости.<BR><BR>" +
						"<BASEFONT COLOR=#00FF7F>• Верит (Verite) [+55% / +15%]:</BASEFONT><BR>  Резонирует с: Изумруд, Турмалин, Сов. Изумруд, Белая Жемчужина, Изумруд Стойкости.<BR><BR>" +
						"<BASEFONT COLOR=#FFD700>• Валорит (Valorite) [+75% ко всем камням]:</BASEFONT><BR>  Высший металл. Вступает в абсолютный резонанс со всеми 23 видами камней!";

				case 2:
					return
						"<BASEFONT COLOR=#FFD700><B>РАЗДЕЛ III: СТУПЕНЧАТЫЙ СИНТЕЗ ТИРОВ (I — IV)</B></BASEFONT><BR>" +
						"<BASEFONT COLOR=#CCCCCC>Любой из 23 видов огранённых камней можно объединять для получения более мощного самоцвета следующего ранга:</BASEFONT><BR><BR>" +
						FormatReq(skill, 25.0,
							"Синтез: Тир II — 3 одинаковых камня Тира I + 8 слитков оправы -> Множитель силы x1.50") +
						"<BASEFONT COLOR=#AAAAAA>  Итоговая чистота рассчитывается как среднее от 3 камней × 1.50 (плюс бонус металла).</BASEFONT><BR><BR>" +
						FormatReq(skill, 55.0,
							"Синтез: Тир III — 3 одинаковых камня Тира II + 12 слитков оправы -> Множитель силы x2.15") +
						"<BASEFONT COLOR=#AAAAAA>  Позволяет создавать камни с чистотой свыше 300%.</BASEFONT><BR><BR>" +
						FormatReq(skill, 85.0,
							"Синтез: Тир IV — 3 одинаковых камня Тира III + 16 слитков оправы -> Множитель силы x3.00") +
						"<BASEFONT COLOR=#AAAAAA>  Вершина ювелирного мастерства. В сочетании с Валоритом дает максимальные статы.</BASEFONT><BR><BR>" +
						"<BASEFONT COLOR=#00E5FF><B>Инкрустация в экипировку:</B></BASEFONT><BR>" +
						"<BASEFONT COLOR=#FFFFFF>Используйте «Ювелирное зубило кузнеца» (SocketChisel) рядом с любой кузницей или SoulForge. " +
						"Двуручное оружие имеет 3 гнезда, одноручное оружие, броня и щиты — по 2 гнезда, бижутерия и одежда — по 1 гнезду.</BASEFONT>";

				case 3:
					return
						"РАЗДЕЛ IV: КАМНИ СТОЙКОСТИ И ОСКОЛОК ВАМПИРИЗМА" +
						"Особые камни для повышения сопротивлений брони/оружия и похищения жизни:" +
						FormatReq(skill, 55.0,
							"Сапфир Ледяной Стойкости (+4% Cold Resist) — 5 Sapphire + 10 слитков [Резонанс: Агапит]") +
						FormatReq(skill, 55.0,
							"Изумруд Ядовитой Стойкости (+4% Poison Resist) — 5 Emerald + 10 слитков [Резонанс: Верит]") +
						FormatReq(skill, 60.0,
							"Жемчужина Физической Стойкости (+4% Phys Resist) — 3 White Pearl + 10 слитков [Тусклая медь]") +
						FormatReq(skill, 60.0,
							"Огненный Рубин Стойкости (+4% Fire Resist) — 3 Fire Ruby + 10 слитков [Бронза]") +
						FormatReq(skill, 60.0,
							"Бирюза Энергетической Стойкости (+4% Energy Resist) — 3 Turquoise + 10 слитков [Медь]") +
						"Запретная ювелирная реликвия:" +
						FormatReq(skill, 65.0,
							"Осколок Вампиризма (+20% Hit Life Leech / +3 HPR) — 3 Fire Ruby + 15 Daemon Blood + 10 слитков [Теневое железо]");
				case 4:
					return
						"РАЗДЕЛ V: СОЗДАНИЕ ЮВЕЛИРНЫХ УКРАШЕНИЙ" +
						"При создании бижутерии можно использовать огранённый камень любого тира (от I до IV) — чем выше тир камня и резонанс оправы, тем сильнее итоговое украшение:" +
						FormatReq(skill, 10.0, "Кольцо Точности (+5% HCI) — Изумруд Точности + 4 слитка") +
						FormatReq(skill, 10.0, "Браслет Защиты (+5% DCI) — Алмаз Защиты + 4 слитка") +
						FormatReq(skill, 50.0,
							"Амулет Живительного Сияния (+15 Max HP / +3 HPR) — Совершенный Изумруд + 10 слитков") +
						FormatReq(skill, 50.0,
							"Кольцо Астральной Силы (+20 Max Mana / +4 MR) — Тёмный Сапфир + 10 слитков") +
						FormatReq(skill, 60.0,
							"Браслет Первобытной Бури (+20% DI / +15% SDI) — Бирюза Грома + 12 слитков") +
						FormatReq(skill, 60.0,
							"Серьги Кровавого Графа (+5 HPR / +15% HCI) — Осколок Вампиризма + 10 слитков");
				default:
					return "";
			}
		}

		private string FormatReq(double playerSkill, double reqSkill, string text)
		{
			bool canCraft = playerSkill >= reqSkill;
			string color = canCraft ? "#55FF55" : "#FF8888";
			return $"[{reqSkill:F1}] {text}";
		}

		public override void OnResponse(NetState sender, RelayInfo info)
		{
			if (info.ButtonID >= 1 && info.ButtonID <= 5)
			{
				m_From.PlaySound(0x055);
				m_From.SendGump(new JewelryManualGump(m_From, info.ButtonID - 1));
			}
		}
	}
}
