using System;
using Server;
using Server.Engines.Craft;

namespace Server.Items
{
    public class JewelryTool : BaseTool, ICraftable
    {
        public override CraftSystem CraftSystem => DefJewelryCrafting.CraftSystem;

        [Constructable]
        public JewelryTool() : base(0x1EBC)
        {
            Name = "Инструмент Ювелира (Лупа)";
            Hue = 1365;
            UsesRemaining = 50;
        }

        public new int OnCraft(int quality, bool makersMark, Mobile from, CraftSystem craftSystem, Type typeRes, ITool tool, CraftItem craftItem, int resHue)
        {
	        int result = base.OnCraft(quality, makersMark, from, craftSystem, typeRes, tool, craftItem, resHue);

	        if (Resource != CraftResource.None && Resource != CraftResource.Iron)
	        {
		        Hue = CraftResources.GetHue(Resource);
		        Name = $"Инструмент Ювелира ({CraftResources.GetName(Resource)})";
	        }

	        int tierBonus = CraftResources.GetIndex(Resource) * 10;
	        if (tierBonus > 0)
		        UsesRemaining += tierBonus;

	        InvalidateProperties();
	        return result;
        }

        public double GetBonusChanceForGem(string gemEffect)
        {
            if (string.IsNullOrEmpty(gemEffect))
                return 0.0;

            switch (Resource)
            {
                case CraftResource.Valorite:
                    return 0.30; // +30% ко всем камням

                case CraftResource.Verite:
                    if (gemEffect == "emerald" || gemEffect == "tourmaline" || gemEffect == "perfectemerald" ||
                        gemEffect == "whitepearl" || gemEffect == "poison_resist")
                        return 0.25;
                    return 0.05;

                case CraftResource.Agapite:
                    if (gemEffect == "sapphire" || gemEffect == "amethyst" || gemEffect == "cold_resist")
                        return 0.20;
                    return 0.05;

                case CraftResource.Gold:
                    if (gemEffect == "citrine" || gemEffect == "amber" || gemEffect == "ecrucitrine" ||
                        gemEffect == "brilliantamber")
                        return 0.20;
                    return 0.05;

                case CraftResource.Bronze:
                    if (gemEffect == "ruby" || gemEffect == "firerubyslayer" || gemEffect == "fire_resist")
                        return 0.15;
                    return 0.03;

                case CraftResource.Copper:
                    if (gemEffect == "turquoise" || gemEffect == "energy_resist")
                        return 0.15;
                    return 0.03;

                case CraftResource.ShadowIron:
                    if (gemEffect == "darksapphire" || gemEffect == "vamp_shard")
                        return 0.15;
                    return 0.03;

                case CraftResource.DullCopper:
                    if (gemEffect == "diamond" || gemEffect == "physical_resist")
                        return 0.15;
                    return 0.03;

                default:
                    return 0.0;
            }
        }

        private string GetSpecializationDescription()
        {
            switch (Resource)
            {
                case CraftResource.Valorite:   return "+30% шанс успеха для ВСЕХ камней";
                case CraftResource.Verite:     return "+25% шанс: Скорость, Точность, Реген ХП, Яд";
                case CraftResource.Agapite:    return "+20% шанс: Мана, Экономия (LMC), Холод";
                case CraftResource.Gold:       return "+20% шанс: Удача, Зелья, Магия (SDI/FCR)";
                case CraftResource.Bronze:     return "+15% шанс: Урон (DI), Огонь";
                case CraftResource.Copper:     return "+15% шанс: Молния, Энергия";
                case CraftResource.ShadowIron: return "+15% шанс: Вампиризм, Реген Маны";
                case CraftResource.DullCopper: return "+15% шанс: Защита (DCI), Физ. стойкость";
                default:                       return "Стандартная линза (без бонуса стихий)";
            }
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);

            if (Resource != CraftResource.None && Resource != CraftResource.Iron)
            {
                list.Add(1060658, $"<BASEFONT COLOR=#00FF7F>Специализация\t{GetSpecializationDescription()}<BASEFONT COLOR=#FFFFFF>");
            }
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || !from.Alive) return;

            if (UsesRemaining > 0)
            {
                base.OnDoubleClick(from);
            }
        }

        public JewelryTool(Serial serial) : base(serial) { }
        public override void Serialize(GenericWriter writer) { base.Serialize(writer); writer.Write((int)0); }
        public override void Deserialize(GenericReader reader) { base.Deserialize(reader); int version = reader.ReadInt(); }
    }
}
