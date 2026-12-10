using System;
using Server;
using Server.Engines.CannedEvil;
using Server.Mobiles;

namespace Server.Custom
{
    public static class SoloBalanceHealth
    {
        private static RegenRateHandler m_VanillaHitsRegen;
        private static RegenRateHandler m_VanillaManaRegen;

        public static bool Enabled => Config.Get("SoloBalance.Enabled", true);

        // Подключаемся после RegenRates.Configure (у него CallPriority(10)),
        // чтобы обернуть штатные обработчики регенерации, а не перезаписать их.
        [CallPriority(100)]
        public static void Configure()
        {
            if (!Enabled)
                return;

            if (Mobile.HitsRegenRateHandler != null && Mobile.HitsRegenRateHandler != (RegenRateHandler)OnHitsRegenRate)
            {
                m_VanillaHitsRegen = Mobile.HitsRegenRateHandler;
                Mobile.HitsRegenRateHandler = OnHitsRegenRate;
            }

            if (Mobile.ManaRegenRateHandler != null && Mobile.ManaRegenRateHandler != (RegenRateHandler)OnManaRegenRate)
            {
                m_VanillaManaRegen = Mobile.ManaRegenRateHandler;
                Mobile.ManaRegenRateHandler = OnManaRegenRate;
            }
        }

        private static TimeSpan OnHitsRegenRate(Mobile m)
        {
            TimeSpan original = m_VanillaHitsRegen != null ? m_VanillaHitsRegen(m) : Mobile.DefaultHitsRate;

            return m is BaseCreature bc ? ScaleHitsRegen(bc, original) : original;
        }

        private static TimeSpan OnManaRegenRate(Mobile m)
        {
            TimeSpan original = m_VanillaManaRegen != null ? m_VanillaManaRegen(m) : Mobile.DefaultManaRate;

            return m is BaseCreature bc ? ScaleManaRegen(bc, original) : original;
        }

        // Здоровье
        public static double BossHealthMultiplier => Config.Get("SoloBalance.BossHealthMultiplier", 0.25);
        public static double ParagonHealthMultiplier => Config.Get("SoloBalance.ParagonHealthMultiplier", 0.40);
        public static double RegularHealthMultiplier => Config.Get("SoloBalance.RegularHealthMultiplier", 0.60);

        // Урон
        public static double BossDamageMultiplier => Config.Get("SoloBalance.BossDamageMultiplier", 0.50);
        public static double ParagonDamageMultiplier => Config.Get("SoloBalance.ParagonDamageMultiplier", 0.65);
        public static double RegularDamageMultiplier => Config.Get("SoloBalance.RegularDamageMultiplier", 0.80);

        // Регенерация
        public static double BossRegenMultiplier => Config.Get("SoloBalance.BossRegenMultiplier", 0.20);
        public static double ParagonRegenMultiplier => Config.Get("SoloBalance.ParagonRegenMultiplier", 0.25);
        public static double RegularRegenMultiplier => Config.Get("SoloBalance.RegularRegenMultiplier", 0.50);

        public static bool IsValidTarget(BaseCreature bc)
        {
            return Enabled && bc != null && !bc.Deleted && !bc.Controlled && !bc.Summoned && !bc.Blessed && !(bc is BaseVendor);
        }

        public static bool IsBoss(BaseCreature bc, int hitsRef = 0)
        {
            if (bc == null)
                return false;

            // Классификация фиксируется при спавне, чтобы уменьшенное здоровье
            // не переводило босса в разряд обычных существ.
            if (bc.SoloBalanceIsBoss.HasValue)
                return bc.SoloBalanceIsBoss.Value;

            return IsBossCore(bc, hitsRef);
        }

        private static bool IsBossCore(BaseCreature bc, int hitsRef = 0)
        {
            int hits = hitsRef > 0 ? hitsRef : bc.HitsMax;

            return bc is BaseChampion
                || bc is BasePeerless
                || bc.Fame >= 20000
                || hits >= 5000
                || bc.GetType().Name.IndexOf("Boss", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Масштабирование характеристик при спавне (здоровье и запас маны)
        public static void ApplySpawnScaling(BaseCreature bc)
        {
            if (!IsValidTarget(bc) || bc.SoloBalanceScaled)
                return;

            bc.SoloBalanceScaled = true;

            int originalHits = bc.HitsMaxSeed > 0 ? bc.HitsMaxSeed : bc.HitsMax;
            bc.SoloBalanceIsBoss = IsBossCore(bc, originalHits);

            int scaledHits = ScaleHits(bc, originalHits);

            if (scaledHits > 0 && scaledHits != originalHits)
            {
                bc.SetHits(scaledHits);
            }

            int originalMana = bc.ManaMaxSeed > 0 ? bc.ManaMaxSeed : bc.ManaMax;
            int scaledMana = ScaleMana(bc, originalMana);

            if (scaledMana != originalMana)
            {
                bc.SetMana(scaledMana);
            }
        }

        // 1. Масштабирование здоровья при спавне
        public static int ScaleHits(BaseCreature bc, int originalHits)
        {
            if (!IsValidTarget(bc) || originalHits <= 10)
                return originalHits;

            double multiplier = RegularHealthMultiplier;

            if (IsBoss(bc, originalHits))
                multiplier = BossHealthMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonHealthMultiplier;

            return Math.Max(10, (int)Math.Round(originalHits * multiplier));
        }

        // 2. Снижение входящего урона по игроку и его питомцам
        public static void ScaleOutgoingDamage(BaseCreature attacker, Mobile defender, ref int damage)
        {
            if (!IsValidTarget(attacker) || defender == null || damage <= 1)
                return;

            // Применяем только если цель — игрок или его подконтрольный/призванный питомец
            bool isPlayerSide = defender.Player || (defender is BaseCreature pet && (pet.Controlled || pet.Summoned));
            if (!isPlayerSide)
                return;

            double multiplier = RegularDamageMultiplier;

            if (IsBoss(attacker))
                multiplier = BossDamageMultiplier;
            else if (attacker.IsParagon)
                multiplier = ParagonDamageMultiplier;

            damage = Math.Max(1, (int)Math.Round(damage * multiplier));
        }

        // 3. Замедление регенерации здоровья (интервал между тиками)
        public static TimeSpan ScaleHitsRegen(BaseCreature bc, TimeSpan originalRate)
        {
            if (!IsValidTarget(bc) || originalRate <= TimeSpan.Zero)
                return originalRate;

            double multiplier = RegularRegenMultiplier;

            if (IsBoss(bc))
                multiplier = BossRegenMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonRegenMultiplier;

            return ScaleRegenDelay(originalRate, multiplier);
        }

        private static TimeSpan ScaleRegenDelay(TimeSpan originalRate, double multiplier)
        {
            if (multiplier <= 0.0)
            {
                // 0.0 в конфиге означает «отключить регенерацию»
                return TimeSpan.FromDays(365.0);
            }

            long ticks = (long)Math.Round(originalRate.Ticks / multiplier);

            return ticks > 0 ? TimeSpan.FromTicks(ticks) : originalRate;
        }

        // Пассивное восстановление здоровья (тики регена и самолечение)
        public static double BossPassiveHealMultiplier => Config.Get("SoloBalance.BossPassiveHealMultiplier", 0.10);
        public static double ParagonPassiveHealMultiplier => Config.Get("SoloBalance.ParagonPassiveHealMultiplier", 0.25);
        public static double RegularPassiveHealMultiplier => Config.Get("SoloBalance.RegularPassiveHealMultiplier", 0.50);

		// 4. Урезание пассивного восстановления здоровья (вызывается в OnHeal)
		public static void ScalePassiveHeal(BaseCreature bc, Mobile healer, ref int amount)
		{
			if (!IsValidTarget(bc) || amount <= 0)
				return;

			// Не режем лечение, если монстра намеренно лечит игрок (например, для прокачки скилла)
			if (healer != null && healer.Player)
				return;

			double multiplier = RegularPassiveHealMultiplier;

			if (IsBoss(bc))
				multiplier = BossPassiveHealMultiplier;
			else if (bc.IsParagon)
				multiplier = ParagonPassiveHealMultiplier;

			amount = (int)Math.Round(amount * multiplier);
		}

		// Регенерация маны
        public static double BossManaRegenMultiplier => Config.Get("SoloBalance.BossManaRegenMultiplier", 0.15);
        public static double ParagonManaRegenMultiplier => Config.Get("SoloBalance.ParagonManaRegenMultiplier", 0.30);
        public static double RegularManaRegenMultiplier => Config.Get("SoloBalance.RegularManaRegenMultiplier", 0.60);
		
        // Запас маны при спавне
        public static double BossManaPoolMultiplier => Config.Get("SoloBalance.BossManaPoolMultiplier", 0.25);
        public static double ParagonManaPoolMultiplier => Config.Get("SoloBalance.ParagonManaPoolMultiplier", 0.50);
        public static double RegularManaPoolMultiplier => Config.Get("SoloBalance.RegularManaPoolMultiplier", 0.75);
		
        // 5. Замедление регенерации маны (интервал между тиками)
        public static TimeSpan ScaleManaRegen(BaseCreature bc, TimeSpan originalRate)
        {
            if (!IsValidTarget(bc) || originalRate <= TimeSpan.Zero)
                return originalRate;
		
            double multiplier = RegularManaRegenMultiplier;
		
            if (IsBoss(bc))
                multiplier = BossManaRegenMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonManaRegenMultiplier;
		
            return ScaleRegenDelay(originalRate, multiplier);
        }
		
        // 6. Уменьшение максимального запаса маны при спавне
        public static int ScaleMana(BaseCreature bc, int originalMana)
        {
            if (!IsValidTarget(bc) || originalMana <= 10)
                return originalMana;
		
            double multiplier = RegularManaPoolMultiplier;
		
            if (IsBoss(bc))
                multiplier = BossManaPoolMultiplier;
            else if (bc.IsParagon)
                multiplier = ParagonManaPoolMultiplier;
		
            return Math.Max(10, (int)Math.Round(originalMana * multiplier));
        }
    }
}
