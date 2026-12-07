using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Accounting;
using Server.Commands;
using Server.Mobiles;
using Server.Engines.CityLoyalty;

namespace Server.Custom.CityLevels
{
    public static class CityBankInterest
    {
        // Настройки экономики вкладов
        private const double BaseDailyRate = 0.001;      // 0.10% в сутки при уровне города 0.0
        private const double MaxBonusDailyRate = 0.009; // +0.90% в сутки при уровне города 100.0 (итого до 1.00%)
        private const int MaxDepositCap = 10000000;     // Максимальная сумма вклада для начисления % (10 млн gp)
        private const int MinDepositRequired = 1000;    // Минимальный баланс в банке для получения процентов

        private static readonly string SavePath = Path.Combine("Saves/Custom", "CityBankInterest.bin");
        private static DateTime _nextPayout = DateTime.UtcNow.AddDays(1);

        public static void Configure()
        {
            EventSink.WorldSave += OnSave;
            EventSink.WorldLoad += OnLoad;
        }

        public static void Initialize()
        {
            Timer.DelayCall(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(15), CheckPayoutCycle);

            CommandSystem.Register("BankInfo", AccessLevel.Player, e =>
            {
                if (e.Mobile is PlayerMobile pm)
                    ShowBankInfo(pm);
            });

            CommandSystem.Register("ForceBankPayout", AccessLevel.Administrator, e =>
            {
                ProcessAllPayouts();
                e.Mobile.SendMessage(0x44, "Принудительная выплата банковских процентов выполнена.");
            });
        }

        private static void CheckPayoutCycle()
        {
            if (DateTime.UtcNow < _nextPayout)
                return;

            ProcessAllPayouts();
            _nextPayout = DateTime.UtcNow.AddDays(1);
        }

        public static void ProcessAllPayouts()
        {
            if (!CityLoyaltySystem.Enabled)
                return;

            var processedAccounts = new HashSet<IAccount>();
            int rewardedAccounts = 0;

            foreach (Mobile m in World.Mobiles.Values)
            {
                PlayerMobile pm = m as PlayerMobile;
                if (pm == null || pm.Deleted || pm.Account == null)
                    continue;

                if (AccountGold.Enabled && processedAccounts.Contains(pm.Account))
                    continue;

                CityLoyaltySystem citizenship = CityLoyaltySystem.GetCitizenship(pm);
                if (citizenship == null)
                    continue;

                int balance = Banker.GetBalance(pm);
                if (balance < MinDepositRequired)
                    continue;

                int effectiveDeposit = Math.Min(balance, MaxDepositCap);
                double cityRate = GetDailyRateForCity(citizenship.City);
                double ratingBonus = GetRatingBonusRate(pm, citizenship, out LoyaltyRating rating);
                double nobleBonus = GetNobleTitleBonusRate(pm, citizenship, out CityTitle nobleTitle);
                double totalRate = cityRate + ratingBonus + nobleBonus;

                int interest = (int)(effectiveDeposit * totalRate);

                if (interest > 0 && Banker.Deposit(pm, interest))
                {
                    processedAccounts.Add(pm.Account);
                    rewardedAccounts++;

                    if (pm.NetState != null)
                    {
                        pm.SendMessage(0x44, string.Format(
                            "[Банк города {0}] Начислены проценты: +{1:N0} gp (общая ставка {2:F2}%).",
                            citizenship.City, interest, totalRate * 100.0));
                    }
                }
            }

            if (rewardedAccounts > 0)
            {
                Console.WriteLine($"[CityBankInterest] Выплачены банковские проценты {rewardedAccounts} персонажам.");
            }
        }

        // 1. Базовая ставка от уровня развития города (0.10% - 1.00%)
        public static double GetDailyRateForCity(City city)
        {
            var data = CityLevelSystem.GetCity(city);
            if (data == null || data.SkillCap <= 0)
                return BaseDailyRate;

            double factor = Math.Min(1.0, Math.Max(0.0, data.SkillValue / data.SkillCap));
            return BaseDailyRate + (MaxBonusDailyRate * factor);
        }

        // 2. Бонус за рейтинг репутации (Love) в городе (до +1.00%)
        public static double GetRatingBonusRate(PlayerMobile pm, CityLoyaltySystem citizenship, out LoyaltyRating rating)
        {
            rating = LoyaltyRating.Unknown;
            if (pm == null || citizenship == null)
                return 0.0;

            var entry = citizenship.GetPlayerEntry<CityLoyaltyEntry>(pm);
            if (entry == null)
                return 0.0;

            rating = citizenship.GetLoyaltyRating(pm, entry);

            switch (rating)
            {
                case LoyaltyRating.Commended: return 0.0005; // +0.05%
                case LoyaltyRating.Esteemed:  return 0.0010; // +0.10%
                case LoyaltyRating.Respected: return 0.0015; // +0.15%
                case LoyaltyRating.Honored:   return 0.0025; // +0.25%
                case LoyaltyRating.Admired:   return 0.0035; // +0.35%
                case LoyaltyRating.Adored:    return 0.0045; // +0.45%
                case LoyaltyRating.Lauded:    return 0.0060; // +0.60%
                case LoyaltyRating.Exalted:   return 0.0075; // +0.75%
                case LoyaltyRating.Revered:   return 0.0090; // +0.90%
                case LoyaltyRating.Venerated: return 0.0100; // +1.00%
                default:                      return 0.0;
            }
        }

        // 3. Бонус за купленный дворянский титул в городе (до +0.75%)
        public static double GetNobleTitleBonusRate(PlayerMobile pm, CityLoyaltySystem citizenship, out CityTitle highestTitle)
        {
            highestTitle = CityTitle.Citizen;
            if (pm == null || citizenship == null)
                return 0.0;

            if (citizenship.HasTitle(pm, CityTitle.Duke))
            {
                highestTitle = CityTitle.Duke;
                return 0.0075; // +0.75%
            }
            if (citizenship.HasTitle(pm, CityTitle.Marquis))
            {
                highestTitle = CityTitle.Marquis;
                return 0.0050; // +0.50%
            }
            if (citizenship.HasTitle(pm, CityTitle.Earl))
            {
                highestTitle = CityTitle.Earl;
                return 0.0035; // +0.35%
            }
            if (citizenship.HasTitle(pm, CityTitle.Viscount))
            {
                highestTitle = CityTitle.Viscount;
                return 0.0025; // +0.25%
            }
            if (citizenship.HasTitle(pm, CityTitle.Baron))
            {
                highestTitle = CityTitle.Baron;
                return 0.0015; // +0.15%
            }
            if (citizenship.HasTitle(pm, CityTitle.Baronet))
            {
                highestTitle = CityTitle.Baronet;
                return 0.0010; // +0.10%
            }
            if (citizenship.HasTitle(pm, CityTitle.Knight))
            {
                highestTitle = CityTitle.Knight;
                return 0.0005; // +0.05%
            }

            return 0.0;
        }

        private static void ShowBankInfo(PlayerMobile pm)
        {
            CityLoyaltySystem citizenship = CityLoyaltySystem.GetCitizenship(pm);
            if (citizenship == null)
            {
                pm.SendMessage(0x22, "Вы не являетесь гражданином ни одного города. Оформите гражданство у городского камня, чтобы получать проценты по вкладу!");
                return;
            }

            City city = citizenship.City;
            var cityData = CityLevelSystem.GetCity(city);
            double cityRate = GetDailyRateForCity(city);
            double ratingBonus = GetRatingBonusRate(pm, citizenship, out LoyaltyRating rating);
            double nobleBonus = GetNobleTitleBonusRate(pm, citizenship, out CityTitle nobleTitle);
            double totalRate = cityRate + ratingBonus + nobleBonus;

            int balance = Banker.GetBalance(pm);
            int effectiveDeposit = Math.Min(balance, MaxDepositCap);
            int expectedIncome = balance >= MinDepositRequired ? (int)(effectiveDeposit * totalRate) : 0;
            TimeSpan timeLeft = _nextPayout > DateTime.UtcNow ? _nextPayout - DateTime.UtcNow : TimeSpan.Zero;

            pm.SendMessage(0x59, $"=== Банковский вклад ({city}) ===");
            pm.SendMessage(0x3B2, $"Уровень города: {cityData.SkillValue:F1} / {cityData.SkillCap:F1} (ставка города: {cityRate * 100.0:F2}%).");
            pm.SendMessage(0x3B2, $"Рейтинг лояльности: {rating} (+{ratingBonus * 100.0:F2}%) | Титул: {nobleTitle} (+{nobleBonus * 100.0:F2}%).");
            pm.SendMessage(0x44,  $"Итоговая ставка: {totalRate * 100.0:F2}% | Ожидаемая выплата: +{expectedIncome:N0} gp (баланс: {balance:N0} gp).");
            pm.SendMessage(0x3B2, $"До следующего начисления: {timeLeft.Hours} ч. {timeLeft.Minutes} мин.");
        }

        private static void OnSave(WorldSaveEventArgs e)
        {
            Persistence.Serialize(SavePath, writer =>
            {
                writer.Write(0);
                writer.Write(_nextPayout);
            });
        }

        private static void OnLoad()
        {
            Persistence.Deserialize(SavePath, reader =>
            {
                int version = reader.ReadInt();
                _nextPayout = reader.ReadDateTime();
            });
        }
    }
}
