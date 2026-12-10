using System;
using System.Collections.Generic;
using System.Linq;
using Server;
using Server.Commands;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Bestiary
{
    public static class BestiaryMechanics
    {
        // Настройки (Config/Bestiary.cfg)
        private static readonly double BookDropChanceMin = Config.Get("Bestiary.BookDropChanceMin", 0.01);
        private static readonly double BookDropChanceMax = Config.Get("Bestiary.BookDropChanceMax", 0.10);
        private static readonly double BookDropParagonBonus = Config.Get("Bestiary.BookDropParagonBonus", 0.03);
        private static readonly double BookTargetedChance = Config.Get("Bestiary.BookTargetedChance", 0.40);
        private static readonly double BookBonusHigh = Config.Get("Bestiary.BookBonusHigh", 15.0);
        private static readonly double BookBonusMid = Config.Get("Bestiary.BookBonusMid", 10.0);
        private static readonly double BookBonusLow = Config.Get("Bestiary.BookBonusLow", 7.5);

        internal static readonly double ResearchScrollBonus = Config.Get("Bestiary.ResearchScrollBonus", 5.0);
        internal static readonly double ResearchScrollMinKnowledge = Config.Get("Bestiary.ResearchScrollMinKnowledge", 25.0);
        internal static readonly double ResearchScrollInscriptionRequired = Config.Get("Bestiary.ResearchScrollInscriptionRequired", 50.0);
        internal static readonly int ResearchScrollManaCost = Config.Get("Bestiary.ResearchScrollManaCost", 15);

        public static void Initialize()
        {
            EventSink.CreatureDeath += OnCreatureDeath;
            CommandSystem.Register("bestiary", AccessLevel.Player, e =>
            {
                if (e.Mobile is PlayerMobile pm)
                    pm.SendGump(new BestiaryGump(pm, 0));
            });
        }

                private static void OnCreatureDeath(CreatureDeathEventArgs e)
        {
            BaseCreature victim = e.Creature as BaseCreature;
            Container corpse = e.Corpse;

            if (victim == null || victim.Blessed || victim.Controlled || victim.Summoned || victim.Body.IsAnimal || !victim.IsAggressiveMonster)
                return;

            Mobile killer = e.Killer;
            if (killer is BaseCreature bc)
                killer = bc.GetMaster();

            if (killer == null || !killer.Player)
                return;

            var knowledge = BestiarySystem.GetKnowledge(killer, victim, create: true);
            knowledge.Kills++;

            // 1. Применяем бонусы добычи и шанс выпадения книги
            if (corpse != null && !corpse.Deleted)
            {
                if (knowledge.SkillValue > 0.0)
                    ApplyLootBonuses(killer, victim, corpse);

                TryDropBestiaryBook(killer, victim, corpse);
            }

            // 2. Прокачка знания о монстре (шаг +0.1, с убывающей отдачей как у скиллов UO)
            if (knowledge.SkillValue < knowledge.SkillCap)
            {
                double gainChance = CalculateKnowledgeGainChance(killer, victim, knowledge.SkillValue);

                if (Utility.RandomDouble() < gainChance)
                {
                    knowledge.SkillValue = Math.Min(knowledge.SkillCap, Math.Round(knowledge.SkillValue + 0.1, 1));
                    string mobTitle = !string.IsNullOrEmpty(victim.Name) ? victim.Name : victim.GetType().Name;

                    killer.SendMessage(0x59, $"[Бестиарий] Ваши знания о существе [{mobTitle}] выросли до {knowledge.SkillValue:F1}%!");

                    if (knowledge.SkillValue == 50.0)
                    {
                        killer.PlaySound(0x1F7);
                        killer.SendMessage(0x35, $"[Бестиарий] Вы изучили сопротивления существа [{mobTitle}]! Проверьте книгу.");
                    }
                    else if (knowledge.SkillValue == 100.0)
                    {
                        killer.PlaySound(0x1F7);
                        killer.SendMessage(0x35, $"[Бестиарий] Вы в совершенстве постигли анатомию [{mobTitle}] (100.0%)!");
                    }
                }
            }
        }

        private static double CalculateKnowledgeGainChance(Mobile killer, BaseCreature victim, double currentSkill)
        {
            // 1. Оцениваем опасность монстра по Fame и максимальному здоровью
            double dangerScore = Math.Max(victim.Fame, victim.HitsMax * 15.0);
            if (victim.IsParagon)
                dangerScore *= 1.5;

            // Базовый шанс на 0.0%: от 15% для слабых мобов до 2% для самых опасных боссов
            double baseChance;
            if (dangerScore <= 2000)
                baseChance = 0.15;
            else if (dangerScore >= 25000)
                baseChance = 0.02;
            else
                baseChance = 0.15 - ((dangerScore - 2000.0) / 23000.0) * 0.13;

            // 2. Нелинейное усложнение с ростом текущего процента изучения (степень 2.2)
            double remainingRatio = Math.Max(0.0, 1.0 - (currentSkill / 100.0));
            double progressMultiplier = Math.Pow(remainingRatio, 2.2);

            // 3. Бонус от исследовательских навыков игрока (Anatomy и Forensic Evaluation дают до +40% к шансу)
            double researchSkills = killer.Skills[SkillName.Anatomy].Value + killer.Skills[SkillName.Forensics].Value;
            double skillMultiplier = 1.0 + (researchSkills / 500.0); // При 100+100 = 1.4x

            // Итоговый шанс (минимальный порог 0.05% на 99.9%, чтобы прокачка не упиралась в абсолютный ноль)
            double finalChance = baseChance * progressMultiplier * skillMultiplier;
            return Math.Max(0.0005, finalChance);
        }


        private static void ApplyLootBonuses(Mobile killer, BaseCreature victim, Container corpse)
        {
            // Увеличиваем золото в трупе
            double goldMult = BestiarySystem.GetGoldBonusMultiplier(killer, victim);
            if (goldMult > 1.0)
            {
                foreach (Gold gold in corpse.Items.OfType<Gold>().ToList())
                {
                    gold.Amount = (int)Math.Ceiling(gold.Amount * goldMult);
                }
            }

            // Шанс выбить дополнительный ценный ресурс/трофей за счёт знаний анатомии монстра
            double dropChance = BestiarySystem.GetRareDropChance(killer, victim);
            if (dropChance > 0 && Utility.RandomDouble() < dropChance)
            {
                Item bonusResource = CreateBonusResourceFor(victim);
                if (bonusResource != null)
                {
                    corpse.DropItem(bonusResource);
                    killer.SendMessage(0x3B2, "Благодаря знаниям бестиария вы нашли дополнительный трофей в останках!");
                }
            }
        }

        // Подбор ресурса в зависимости от типа/силы монстра
        private static Item CreateBonusResourceFor(BaseCreature victim)
        {
            int amount = Utility.RandomMinMax(2, 5);

            // Если с монстра снимается кожа — даём редкую кожу
            if (victim.Hides > 0)
            {
                switch (victim.HideType)
                {
                    case HideType.Barbed: return new BarbedLeather(amount);
                    case HideType.Horned: return new HornedLeather(amount);
                    case HideType.Spined: return new SpinedLeather(amount);
                    default: return new Leather(amount * 2);
                }
            }

            // Для магических/сильных существ — драгоценные камни или свиток трансцендентности (очень редко)
            if (victim.Fame >= 10000 && Utility.RandomDouble() < 0.05)
                return ScrollOfTranscendence.CreateRandom(1, 5);

            Item gem = Loot.RandomGem();
            if (gem != null)
                gem.Amount = Utility.RandomMinMax(1, 3);

            return gem;
        }

        private static void TryDropBestiaryBook(Mobile killer, BaseCreature victim, Container corpse)
        {
	        double dropChance = Math.Min(BookDropChanceMax, Math.Max(BookDropChanceMin, victim.Fame / 150000.0));

	        if (victim.IsParagon)
		        dropChance += BookDropParagonBonus;

	        if (Utility.RandomDouble() < dropChance)
	        {
		        BestiaryBook book;

		        // С шансом BookTargetedChance книга посвящена именно побежденному виду монстра, иначе — случайному существу из мира
		        if (Utility.RandomDouble() < BookTargetedChance)
		        {
			        string typeName = victim.GetType().Name;
			        string displayName = !string.IsNullOrEmpty(victim.Name) ? victim.Name : typeName;
			        double bonus = victim.Fame >= 15000 ? BookBonusHigh : (victim.Fame >= 5000 ? BookBonusMid : BookBonusLow);
			        book = new BestiaryBook(typeName, displayName, bonus);
		        }
		        else
		        {
			        book = new BestiaryBook();
		        }

		        corpse.DropItem(book);
		        killer.SendMessage(0x59, $"Среди трофеев поверженного существа вы обнаружили {book.Name}!");
	        }
        }
    }

    // Окно бестиария игрока (команда [bestiary)
        public class BestiaryGump : Gump
    {
        private readonly PlayerMobile _player;
        private readonly int _page;
        private readonly string _selectedMonsterType;
        private readonly List<KeyValuePair<string, MonsterKnowledge>> _entries;

        public BestiaryGump(PlayerMobile pm, int page, string selectedMonsterType = null) : base(80, 80)
        {
            _player = pm;
            _page = page;
            _selectedMonsterType = selectedMonsterType;

            _entries = BestiarySystem.PlayerData.TryGetValue(pm.Serial, out var dict)
                ? dict.OrderByDescending(x => x.Value.SkillValue).ThenByDescending(x => x.Value.Kills).ToList()
                : new List<KeyValuePair<string, MonsterKnowledge>>();

            AddPage(0);
            AddBackground(0, 0, 680, 440, 9200);
            AddAlphaRegion(10, 10, 660, 420);

            AddHtml(20, 15, 640, 25, "<CENTER><BASEFONT COLOR=#FFD700>БЕСТИАРИЙ ИССЛЕДОВАТЕЛЯ</BASEFONT></CENTER>", false, false);

            if (_entries.Count == 0)
            {
                AddHtml(30, 70, 620, 40, "<BASEFONT COLOR=#FFFFFF>Страницы книги пока пусты. Сражайтесь с монстрами, чтобы изучать их анатомию и повадки!</BASEFONT>", false, false);
                return;
            }

            AddLabel(25, 45, 0x35, "Существо");
            AddLabel(205, 45, 0x35, "Изучено");
            AddLabel(275, 45, 0x35, "Убито");
            AddLabel(335, 45, 0x35, "Инфо");

            int perPage = 12;
            int start = page * perPage;
            int y = 75;

            for (int i = start; i < start + perPage && i < _entries.Count; i++)
            {
                var kvp = _entries[i];
                bool isSelected = string.Equals(kvp.Key, _selectedMonsterType, StringComparison.OrdinalIgnoreCase);

                AddLabel(25, y, isSelected ? 0x35 : 0x481, kvp.Key);
                AddLabel(205, y, 0x59, $"{kvp.Value.SkillValue:F1}%");
                AddLabel(275, y, 0x3B2, kvp.Value.Kills.ToString());

                AddButton(340, y + 2, 4005, 4007, 100 + i, GumpButtonType.Reply, 0);
                y += 25;
            }

            if (page > 0)
                AddButton(25, 395, 4014, 4016, 1, GumpButtonType.Reply, 0);

            if (start + perPage < _entries.Count)
                AddButton(335, 395, 4005, 4007, 2, GumpButtonType.Reply, 0);

            DrawMonsterDetailsPanel();
        }

        private void DrawMonsterDetailsPanel()
        {
            AddImageTiled(385, 45, 2, 370, 9304);

            if (string.IsNullOrEmpty(_selectedMonsterType))
            {
                AddHtml(400, 120, 255, 100, "<BASEFONT COLOR=#CCCCCC>Нажмите на стрелку рядом с изученным существом, чтобы открыть заметки о его уязвимостях и бонусах.</BASEFONT>", false, false);
                return;
            }

            var entry = _entries.FirstOrDefault(x => string.Equals(x.Key, _selectedMonsterType, StringComparison.OrdinalIgnoreCase));
            if (entry.Value == null)
                return;

            double skill = entry.Value.SkillValue;
            int y = 50;

            AddHtml(400, y, 260, 25, $"<BASEFONT COLOR=#FFD700><B>{entry.Key}</B></BASEFONT>", false, false);
            y += 28;

            AddLabel(400, y, 0x59, $"Изучение вида: {skill:F1}% / {entry.Value.SkillCap:F1}%");
            y += 22;
            AddLabel(400, y, 0x3B2, $"Повержено особей: {entry.Value.Kills}");
            y += 30;

            double dmgBonus = (skill / BestiarySystem.MaxKnowledgeSkill) * BestiarySystem.DamageBonusAtMax * 100.0;
            double goldBonus = (skill / BestiarySystem.MaxKnowledgeSkill) * BestiarySystem.GoldBonusAtMax * 100.0;
            double dropBonus = (skill / BestiarySystem.MaxKnowledgeSkill) * BestiarySystem.RareDropChanceAtMax * 100.0;

            AddLabel(400, y, 0x35, "Ваши бонусы против вида:");
            y += 22;
            AddLabel(410, y, 0x481, $"• Урон оружием: +{dmgBonus:F1}%");
            y += 20;
            AddLabel(410, y, 0x481, $"• Золото в добыче: +{goldBonus:F1}%");
            y += 20;
            AddLabel(410, y, 0x481, $"• Шанс редкого трофея: +{dropBonus:F1}%");
            y += 32;

            BaseCreature sample = CreateSampleCreature(_selectedMonsterType);
            if (sample != null)
            {
                if (skill >= 50.0)
                {
                    AddLabel(400, y, 0x35, "Сопротивления (открыто на 50.0%):");
                    y += 22;
                    AddLabel(410, y, 0x481, $"Физ: {sample.PhysicalResistance}% | Огонь: {sample.FireResistance}% | Холод: {sample.ColdResistance}%");
                    y += 20;
                    AddLabel(410, y, 0x481, $"Яд: {sample.PoisonResistance}% | Энергия: {sample.EnergyResistance}%");
                    y += 28;
                }
                else
                {
                    AddHtml(400, y, 255, 40, "<BASEFONT COLOR=#888888>[Сопротивления существа откроются при изучении 50.0%]</BASEFONT>", false, false);
                    y += 45;
                }

                if (skill >= 100.0)
                {
                    AddLabel(400, y, 0x35, "Анатомия (открыто на 100.0%):");
                    y += 22;
                    AddLabel(410, y, 0x481, $"Здоровье: ~{sample.HitsMax} | Урон: {sample.DamageMin}-{sample.DamageMax}");
                }
                else
                {
                    AddHtml(400, y, 255, 40, "<BASEFONT COLOR=#888888>[Характеристики и урон откроются при изучении 100.0%]</BASEFONT>", false, false);
                }

                sample.Delete();
            }

            // Кнопка переписывания не зависит от возможности создать образец существа
            if (skill >= BestiaryMechanics.ResearchScrollMinKnowledge)
            {
                AddButton(400, 385, 4005, 4007, 50, GumpButtonType.Reply, 0);
                AddLabel(435, 387, 0x35, $"Переписать на свиток (+{BestiaryMechanics.ResearchScrollBonus:F1}%)");
            }
            else
            {
                AddHtml(400, 382, 255, 35, $"<BASEFONT COLOR=#777777>[Копирование на свиток доступно с {BestiaryMechanics.ResearchScrollMinKnowledge:F1}%]</BASEFONT>", false, false);
            }
        }

        private static BaseCreature CreateSampleCreature(string typeName)
        {
            Type t = ScriptCompiler.FindTypeByName(typeName);
            if (t != null && typeof(BaseCreature).IsAssignableFrom(t))
            {
                try
                {
                    return Activator.CreateInstance(t) as BaseCreature;
                }
                catch { }
            }
            return null;
        }

        public override void OnResponse(Network.NetState sender, RelayInfo info)
        {
            if (info.ButtonID == 1 && _page > 0)
            {
                _player.PlaySound(0x55);
                _player.SendGump(new BestiaryGump(_player, _page - 1, _selectedMonsterType));
            }
            else if (info.ButtonID == 2)
            {
                _player.PlaySound(0x55);
                _player.SendGump(new BestiaryGump(_player, _page + 1, _selectedMonsterType));
            }
            else if (info.ButtonID >= 100)
            {
                int index = info.ButtonID - 100;
                if (index >= 0 && index < _entries.Count)
                {
                    _player.PlaySound(0x55);
                    _player.SendGump(new BestiaryGump(_player, _page, _entries[index].Key));
                }
            }
            else if (info.ButtonID == 50 && !string.IsNullOrEmpty(_selectedMonsterType))
            {
	            TryCraftResearchScroll(_player, _selectedMonsterType);
	            _player.SendGump(new BestiaryGump(_player, _page, _selectedMonsterType));
            }
        }
        
        private static void TryCraftResearchScroll(PlayerMobile pm, string monsterType)
        {
	        var knowledge = BestiarySystem.GetKnowledge(pm, monsterType, create: false);
	        if (knowledge == null || knowledge.SkillValue < BestiaryMechanics.ResearchScrollMinKnowledge)
	        {
		        pm.SendMessage(0x22, $"Недостаточно знаний об этом существе (требуется минимум {BestiaryMechanics.ResearchScrollMinKnowledge:F1}%).");
		        return;
	        }

	        if (pm.Skills[SkillName.Inscribe].Value < BestiaryMechanics.ResearchScrollInscriptionRequired)
	        {
		        pm.SendMessage(0x22, $"Для переписывания научных трактатов требуется навык Inscription не ниже {BestiaryMechanics.ResearchScrollInscriptionRequired:F1}.");
		        return;
	        }

	        if (pm.Mana < BestiaryMechanics.ResearchScrollManaCost)
	        {
		        pm.SendMessage(0x22, $"Недостаточно маны для переписывания трактата (требуется {BestiaryMechanics.ResearchScrollManaCost} Mana).");
		        return;
	        }

	        if (pm.Backpack == null || !pm.Backpack.ConsumeTotal(typeof(BlankScroll), 1))
	        {
		        pm.SendMessage(0x22, "В вашем рюкзаке должен быть хотя бы один чистый свиток (Blank Scroll).");
		        return;
	        }

	        pm.Mana -= BestiaryMechanics.ResearchScrollManaCost;

	        // Шанс успеха от 50% (при 50.0 Inscription) до 100% (при 100.0 Inscription)
	        double successChance = Math.Min(1.0, pm.Skills[SkillName.Inscribe].Value / 100.0);
	        if (Utility.RandomDouble() <= successChance)
	        {
		        pm.PlaySound(0x249);
		        var scroll = new BestiaryResearchScroll(monsterType, BestiaryMechanics.ResearchScrollBonus);
		        pm.AddToBackpack(scroll);
		        pm.SendMessage(0x44, $"Вы аккуратно переписали свои наблюдения и создали «{scroll.Name}»!");
	        }
	        else
	        {
		        pm.PlaySound(0x23D);
		        pm.SendMessage(0x22, "Чернила смазались, и чистый свиток был испорчен.");
	        }
        }

    }

}
