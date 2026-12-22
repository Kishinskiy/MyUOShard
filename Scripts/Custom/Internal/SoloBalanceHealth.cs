using System;
using Server;
using Server.Engines.CannedEvil;
using Server.Engines.Despise;
using Server.Engines.Shadowguard;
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
            if (!Enabled || bc == null || bc.Deleted || bc.Controlled || bc.Summoned || bc.Blessed)
                return false;

            // Мирные NPC, манекены и служебные существа не участвуют в бою
            // и не должны получать урезанные характеристики.
            if (bc is BaseVendor
                || bc is BaseEscortable
                || bc is BaseHire
                || bc is BaseShieldGuard
                || bc is Actor
                || bc is Mannequin
                || bc is Charydbis.EffectSpawn
                || bc is Server.Engines.Quests.RitualQuest.BexilPunchingBag)
            {
                return false;
            }

            return true;
        }

        public static bool IsBoss(BaseCreature bc, int hitsRef = 0)
        {
            if (bc == null)
                return false;

            // Классификация фиксируется при спавне, чтобы уменьшенное здоровье
            // не переводило босса в разряд обычных существ.
            if (bc.SoloBalanceIsBoss.HasValue)
                return bc.SoloBalanceIsBoss.Value;

            return IsBossCore(bc);
        }

        private static bool IsBossCore(BaseCreature bc)
        {
            if (bc == null)
                return false;

            // Явная классификация по проектному списку боссов (RandomItemGenerator.BossEntry)
            // и базовым классам. Не используем Fame/HitsMax как эвристику: под неё
            // попадали обычные сильные монстры, тамеблы и служебные манекены.
            return bc is BaseChampion
                || bc is BasePeerless
                || bc is BaseRenowned
                || bc is DespiseBoss
                || bc is ShadowguardBoss
                || bc is Harrower
                || bc is Navrey
                || bc is DemonKnight
                || bc is Shadowlord
                || bc is ClockworkExodus
                || bc is CoraTheSorceress
                || bc is Zipactriotl
                || bc is MyrmidexQueen
                || bc is Krampus
                || bc is Leviathan
                || bc is TRex
                || bc is BaseShipCaptain
                || bc is Impaler
                || bc is DarknightCreeper
                || bc is FleshRenderer
                || bc is ShadowKnight
                || bc is AbysmalHorror;
        }

        // Масштабирование характеристик при спавне (здоровье и запас маны)
        public static void ApplySpawnScaling(BaseCreature bc)
        {
            if (bc == null || bc.SoloBalanceScaled || bc.Map == null || bc.Map == Map.Internal || !IsValidTarget(bc))
                return;

            // Ставим флаг сразу, чтобы повторные вызовы (OnMapChange + OnLocationChange + OnBeforeSpawn)
            // не запланировали дублирующие таймеры.
            bc.SoloBalanceScaled = true;

            Timer.DelayCall(TimeSpan.Zero, () =>
            {
                if (bc == null || bc.Deleted || bc.Map == null || bc.Map == Map.Internal || !IsValidTarget(bc))
                {
                    if (bc != null && !bc.Deleted)
                        bc.SoloBalanceScaled = false;

                    return;
                }

                int originalHits = bc.SoloBalanceOriginalHitsMax;
                int originalMana = bc.SoloBalanceOriginalManaMax;

                bc.SoloBalanceBaseHitsMax = originalHits;
                bc.SoloBalanceBaseManaMax = originalMana;
                bc.SoloBalanceIsBoss = IsBossCore(bc);

                int scaledHits = ScaleHits(bc, originalHits);
                int scaledMana = ScaleMana(bc, originalMana);

                bc.ApplySoloBalanceScaledStats(scaledHits, scaledMana);
            });
        }

        // Возврат исходных характеристик при приручении. Вызывается до OnAfterTame,
        // чтобы StatLossAfterTame/ScaleStats не резали уже уменьшенное здоровье.
        public static void RestoreOnTame(BaseCreature bc)
        {
            if (bc == null || !bc.SoloBalanceScaled)
                return;

            // Восстанавливаем один раз, чтобы повторный SetControlMaster
            // (hitching post, повторное приручение) не отменял штрафы приручения.
            if (bc.SoloBalanceBaseHitsMax > 0)
            {
                int currentMax = bc.HitsMax;
                double ratio = currentMax > 0 ? (double)bc.Hits / currentMax : 1.0;
                ratio = Math.Max(0.0, Math.Min(1.0, ratio));

                int original = bc.SoloBalanceBaseHitsMax;
                bc.SoloBalanceBaseHitsMax = 0;
                bc.SetHits(original);

                if (ratio < 1.0)
                    bc.Hits = (int)Math.Round(original * ratio);
            }

            if (bc.SoloBalanceBaseManaMax > 0)
            {
                int currentMax = bc.ManaMax;
                double ratio = currentMax > 0 ? (double)bc.Mana / currentMax : 1.0;
                ratio = Math.Max(0.0, Math.Min(1.0, ratio));

                int original = bc.SoloBalanceBaseManaMax;
                bc.SoloBalanceBaseManaMax = 0;
                bc.SetMana(original);

                if (ratio < 1.0)
                    bc.Mana = (int)Math.Round(original * ratio);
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
