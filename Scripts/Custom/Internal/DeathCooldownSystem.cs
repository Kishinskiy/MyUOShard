using System;
using System.Collections.Generic;
using Server.Commands;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom
{
    public static class DeathCooldownSystem
    {
        private static readonly Dictionary<PlayerMobile, ResurrectionRitual> m_Rituals = new Dictionary<PlayerMobile, ResurrectionRitual>();
        private static readonly Dictionary<PlayerMobile, Dictionary<object, Action>> m_PendingActions = new Dictionary<PlayerMobile, Dictionary<object, Action>>();

        [ThreadStatic]
        private static int m_BypassDepth;

        public static bool Enabled { get; private set; } = true;
        public static TimeSpan RepeatDeathWindow { get; private set; } = TimeSpan.FromMinutes(15.0);
        public static TimeSpan BaseCooldown { get; private set; } = TimeSpan.FromMinutes(1.0);
        public static double CooldownMultiplier { get; private set; } = 2.0;
        public static TimeSpan MaxCooldown { get; private set; } = TimeSpan.FromMinutes(60.0);
        public static TimeSpan RitualDuration { get; private set; } = TimeSpan.FromSeconds(10.0);
        public static int RitualRange { get; private set; } = 4;
        public static bool PlayerResurrectionBypass { get; private set; } = true;

        public static bool IsBypassActive { get { return m_BypassDepth > 0; } }

        private static bool m_Configured;

        public static void Configure()
        {
            Enabled = Config.Get("DeathCooldown.Enabled", true);
            RepeatDeathWindow = Config.Get("DeathCooldown.RepeatDeathWindow", TimeSpan.FromMinutes(15.0));
            BaseCooldown = Config.Get("DeathCooldown.BaseCooldown", TimeSpan.FromMinutes(1.0));
            CooldownMultiplier = Config.Get("DeathCooldown.CooldownMultiplier", 2.0);
            MaxCooldown = Config.Get("DeathCooldown.MaxCooldown", TimeSpan.FromMinutes(60.0));
            RitualDuration = Config.Get("DeathCooldown.RitualDuration", TimeSpan.FromSeconds(10.0));
            RitualRange = Config.Get("DeathCooldown.RitualRange", 4);
            PlayerResurrectionBypass = Config.Get("DeathCooldown.PlayerResurrectionBypass", true);

            if (RepeatDeathWindow < TimeSpan.Zero)
                RepeatDeathWindow = TimeSpan.Zero;
            if (BaseCooldown < TimeSpan.Zero)
                BaseCooldown = TimeSpan.Zero;
            if (CooldownMultiplier < 1.0)
                CooldownMultiplier = 1.0;
            if (MaxCooldown < TimeSpan.Zero)
                MaxCooldown = TimeSpan.Zero;
            if (RitualDuration < TimeSpan.Zero)
                RitualDuration = TimeSpan.Zero;
            if (RitualRange < 1)
                RitualRange = 1;

            if (!m_Configured)
            {
                EventSink.PlayerDeath += OnPlayerDeath;
                m_Configured = true;
            }
        }

        public static void Initialize()
        {
            CommandSystem.Register("DeathCooldownInfo", AccessLevel.Player, e =>
            {
                PlayerMobile pm = e.Mobile as PlayerMobile;
                if (pm == null)
                    return;

                TimeSpan remaining = GetRemainingCooldown(pm);
                string status = remaining > TimeSpan.Zero
                    ? $"Кулдаун: {FormatTime(remaining)}, подряд смертей: {pm.DeathCooldownStreak}."
                    : $"Кулдаун не активен, подряд смертей: {pm.DeathCooldownStreak}.";

                pm.SendMessage(0x35, status);
            });

            CommandSystem.Register("ResetDeathCooldown", AccessLevel.GameMaster, e =>
            {
                e.Mobile.SendMessage(0x35, "Выберите игрока для сброса кулдауна воскрешения.");
                e.Mobile.Target = new ResetTarget();
            });
        }

        public static void OnPlayerDeath(PlayerDeathEventArgs e)
        {
            PlayerMobile pm = e.Mobile as PlayerMobile;
            if (pm == null)
                return;

            if (m_Rituals.ContainsKey(pm))
                CancelRitual(pm, "Ритуал воскрешения прерван смертью.");

            if (!Enabled || pm.IsStaff())
                return;

            DateTime now = DateTime.UtcNow;

            if (pm.LastDeathTime != DateTime.MinValue && now - pm.LastDeathTime <= RepeatDeathWindow)
                pm.DeathCooldownStreak = Math.Min(pm.DeathCooldownStreak + 1, 1000);
            else
                pm.DeathCooldownStreak = 1;

            pm.LastDeathTime = now;
            pm.DeathCooldownEnd = now + GetCooldownForStreak(pm.DeathCooldownStreak);
            pm.NextDeathCooldownNotify = DateTime.MinValue;

            TimeSpan cooldown = pm.DeathCooldownEnd - now;
            if (cooldown > TimeSpan.Zero)
            {
                pm.SendMessage(0x22, $"Вы погибли. Воскрешение будет доступно через {FormatTime(cooldown)} (подряд смертей: {pm.DeathCooldownStreak}).");
                pm.NextDeathCooldownNotify = now + TimeSpan.FromSeconds(2.0);
            }
        }

        public static TimeSpan GetCooldownForStreak(int streak)
        {
            if (!Enabled || streak <= 0)
                return TimeSpan.Zero;
            if (BaseCooldown <= TimeSpan.Zero || MaxCooldown <= TimeSpan.Zero)
                return TimeSpan.Zero;

            double maxSeconds = MaxCooldown.TotalSeconds;
            double seconds = BaseCooldown.TotalSeconds;

            if (seconds >= maxSeconds)
                return MaxCooldown;

            for (int i = 1; i < streak; i++)
            {
                seconds *= CooldownMultiplier;
                if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds >= maxSeconds)
                    return MaxCooldown;
            }

            return TimeSpan.FromSeconds(Math.Min(seconds, maxSeconds));
        }

        public static TimeSpan GetRemainingCooldown(PlayerMobile pm)
        {
            if (pm == null || !Enabled || pm.IsStaff())
                return TimeSpan.Zero;

            if (pm.DeathCooldownEnd <= DateTime.UtcNow)
                return TimeSpan.Zero;

            return pm.DeathCooldownEnd - DateTime.UtcNow;
        }

        public static bool IsOnCooldown(PlayerMobile pm, out TimeSpan remaining)
        {
            remaining = GetRemainingCooldown(pm);
            return remaining > TimeSpan.Zero;
        }

        public static bool CanResurrect(Mobile m, bool notify = true)
        {
            if (!Enabled || IsBypassActive)
                return true;

            PlayerMobile pm = m as PlayerMobile;
            if (pm == null || pm.IsStaff())
                return true;

            TimeSpan remaining;
            if (!IsOnCooldown(pm, out remaining))
                return true;

            if (notify)
                NotifyCooldown(pm, remaining);

            return false;
        }

        public static void RunBypassingCooldown(Action action)
        {
            if (action == null)
                return;

            m_BypassDepth++;
            try
            {
                action();
            }
            finally
            {
                m_BypassDepth--;
            }
        }

        public static bool RunResurrection(PlayerMobile pm, Mobile healer, Item anchor, Action onComplete, Action onCancel = null, bool validateCurrentLocation = true)
        {
            if (pm == null)
            {
                if (onComplete != null)
                    onComplete();
                return true;
            }

            if (!CanResurrect(pm, true))
            {
                if (onCancel != null)
                    onCancel();
                return false;
            }

            if (!Enabled || RitualDuration <= TimeSpan.Zero || IsBypassActive)
            {
                if (onComplete != null)
                    onComplete();
                return true;
            }

            if (!BeginRitual(pm, healer, anchor, onComplete, onCancel, validateCurrentLocation))
            {
                if (onCancel != null)
                    onCancel();
                return false;
            }

            return true;
        }

        public static bool BeginRitual(PlayerMobile pm, Mobile healer, Item anchor, Action onComplete, Action onCancel = null, bool validateCurrentLocation = true)
        {
            if (pm == null || pm.Deleted || pm.Alive)
                return false;

            if (m_Rituals.ContainsKey(pm))
            {
                pm.SendMessage(0x22, "Ритуал воскрешения уже идёт.");
                return false;
            }

            ResurrectionRitual ritual = new ResurrectionRitual(pm, healer, anchor, onComplete, onCancel, validateCurrentLocation);
            m_Rituals[pm] = ritual;
            ritual.Start();

            pm.SendMessage(0x35, $"Начинается ритуал воскрешения ({FormatTime(RitualDuration)}). Не отходите слишком далеко.");
            pm.PlaySound(0x1F2);
            pm.FixedEffect(0x376A, 10, 16, 1150, 0);

            return true;
        }

        /// <summary>
        /// Выполняет действие сразу, если кулдаун уже истёк, или откладывает его до его окончания.
        /// Повторные вызовы с тем же ключом для игрока заменяют предыдущее отложенное действие.
        /// </summary>
        public static void RunWhenReady(PlayerMobile pm, object key, Action action)
        {
            if (pm == null || action == null)
                return;

            TimeSpan remaining = GetRemainingCooldown(pm);
            if (remaining <= TimeSpan.Zero)
            {
                action();
                return;
            }

            NotifyCooldown(pm, remaining);

            Dictionary<object, Action> actions;
            bool needsSchedule = false;
            if (!m_PendingActions.TryGetValue(pm, out actions))
            {
                actions = new Dictionary<object, Action>();
                m_PendingActions[pm] = actions;
                needsSchedule = true;
            }

            actions[key ?? action] = action;

            if (needsSchedule)
                ScheduleReadyCheck(pm);
        }

        private static void ScheduleReadyCheck(PlayerMobile pm)
        {
            TimeSpan remaining = GetRemainingCooldown(pm);
            if (remaining <= TimeSpan.Zero)
            {
                RunPendingActions(pm);
                return;
            }

            double delayMs = Math.Min(int.MaxValue, remaining.TotalMilliseconds + 500.0);

            Timer.DelayCall(TimeSpan.FromMilliseconds(delayMs), () =>
            {
                if (pm == null || pm.Deleted)
                {
                    m_PendingActions.Remove(pm);
                    return;
                }

                if (GetRemainingCooldown(pm) > TimeSpan.Zero)
                {
                    ScheduleReadyCheck(pm);
                    return;
                }

                RunPendingActions(pm);
            });
        }

        private static void RunPendingActions(PlayerMobile pm)
        {
            Dictionary<object, Action> actions;
            if (!m_PendingActions.TryGetValue(pm, out actions))
                return;

            m_PendingActions.Remove(pm);

            if (actions == null)
                return;

            foreach (Action action in new List<Action>(actions.Values))
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("DeathCooldownSystem delayed action error: {0}", ex);
                }
            }
        }

        public static void CancelRitual(PlayerMobile pm, string message = null)
        {
            if (pm == null)
                return;

            ResurrectionRitual ritual;
            if (m_Rituals.TryGetValue(pm, out ritual))
                ritual.Cancel(message, true);
        }

        public static void NotifyCooldown(PlayerMobile pm, TimeSpan remaining)
        {
            if (pm == null || remaining <= TimeSpan.Zero)
                return;

            DateTime now = DateTime.UtcNow;
            if (pm.NextDeathCooldownNotify > now)
                return;

            pm.NextDeathCooldownNotify = now + TimeSpan.FromSeconds(2.0);
            pm.SendMessage(0x22, $"Дух ещё не готов вернуться в тело. Воскрешение будет доступно через {FormatTime(remaining)}.");
        }

        public static string FormatTime(TimeSpan time)
        {
            int totalSeconds = Math.Max(0, (int)Math.Ceiling(time.TotalSeconds));
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;

            if (hours > 0)
                return $"{hours} ч {minutes} мин {seconds} сек";
            if (minutes > 0)
                return $"{minutes} мин {seconds} сек";

            return $"{seconds} сек";
        }

        private static void ResetPlayer(PlayerMobile pm)
        {
            if (pm == null)
                return;

            CancelRitual(pm);
            pm.LastDeathTime = DateTime.MinValue;
            pm.DeathCooldownEnd = DateTime.MinValue;
            pm.DeathCooldownStreak = 0;
            pm.NextDeathCooldownNotify = DateTime.MinValue;
            RunPendingActions(pm);
        }

        private class ResetTarget : Target
        {
            public ResetTarget()
                : base(12, false, TargetFlags.None)
            {
            }

            protected override void OnTarget(Mobile from, object targeted)
            {
                PlayerMobile pm = targeted as PlayerMobile;
                if (pm == null)
                {
                    from.SendMessage(0x22, "Цель должна быть игроком.");
                    return;
                }

                ResetPlayer(pm);
                from.SendMessage(0x35, $"Кулдаун воскрешения игрока {pm.Name} сброшен.");
                pm.SendMessage(0x35, "Ваш кулдаун воскрешения был сброшен.");
            }
        }

        private class ResurrectionRitual : Timer
        {
            private readonly PlayerMobile m_Mobile;
            private readonly Mobile m_Healer;
            private readonly Item m_Anchor;
            private readonly Action m_OnComplete;
            private readonly Action m_OnCancel;
            private readonly bool m_ValidateCurrentLocation;
            private readonly DateTime m_End;
            private int m_LastSeconds = -1;
            private bool m_Finished;

            public ResurrectionRitual(PlayerMobile pm, Mobile healer, Item anchor, Action onComplete, Action onCancel, bool validateCurrentLocation)
                : base(TimeSpan.FromSeconds(1.0), TimeSpan.FromSeconds(1.0))
            {
                m_Mobile = pm;
                m_Healer = healer;
                m_Anchor = anchor;
                m_OnComplete = onComplete;
                m_OnCancel = onCancel;
                m_ValidateCurrentLocation = validateCurrentLocation;
                m_End = DateTime.UtcNow + RitualDuration;
                Priority = TimerPriority.TwentyFiveMS;
            }

            protected override void OnTick()
            {
                if (m_Finished)
                    return;

                if (m_Mobile == null || m_Mobile.Deleted)
                {
                    Cancel(null, false);
                    return;
                }

                if (m_Mobile.Alive)
                {
                    Cancel("Ритуал воскрешения прерван: вы уже вернулись к жизни.", true);
                    return;
                }

                if (m_Mobile.NetState == null)
                {
                    Cancel(null, true);
                    return;
                }

                if (m_ValidateCurrentLocation && (m_Mobile.Map == null || !m_Mobile.Map.CanFit(m_Mobile.Location, 16, false, false)))
                {
                    Cancel("Ритуал воскрешения прерван: здесь нельзя воскреснуть.", true);
                    return;
                }

                if (m_Anchor != null && (m_Anchor.Deleted || m_Anchor.Map != m_Mobile.Map || !m_Mobile.InRange(m_Anchor.GetWorldLocation(), RitualRange)))
                {
                    Cancel("Ритуал воскрешения прерван: вы слишком далеко от алтаря.", true);
                    return;
                }

                if (m_Healer != null && m_Healer != m_Mobile && (m_Healer.Deleted || m_Healer.Map != m_Mobile.Map || !m_Mobile.InRange(m_Healer, RitualRange)))
                {
                    Cancel("Ритуал воскрешения прерван: вы слишком далеко от целителя.", true);
                    return;
                }

                DateTime now = DateTime.UtcNow;
                if (now >= m_End)
                {
                    Finish();
                    return;
                }

                int secondsLeft = (int)Math.Ceiling((m_End - now).TotalSeconds);
                if (secondsLeft != m_LastSeconds)
                {
                    m_LastSeconds = secondsLeft;
                    m_Mobile.SendMessage(0x3B2, $"Ритуал воскрешения: осталось {secondsLeft} сек.");
                }

                m_Mobile.FixedEffect(0x376A, 10, 16, 1150, 0);
                Effects.SendLocationEffect(m_Mobile.Location, m_Mobile.Map, 0x3709, 30, 10, 1150, 0);
            }

            private void Finish()
            {
                if (m_Finished)
                    return;

                m_Finished = true;
                Stop();
                RemoveFromTable();

                if (m_Mobile != null && !m_Mobile.Deleted)
                {
                    m_Mobile.PlaySound(0x214);
                    m_Mobile.FixedEffect(0x376A, 10, 16);
                }

                if (m_OnComplete != null)
                    m_OnComplete();
            }

            public void Cancel(string message, bool invokeCancel)
            {
                if (m_Finished)
                    return;

                m_Finished = true;
                Stop();
                RemoveFromTable();

                if (message != null && m_Mobile != null && !m_Mobile.Deleted && m_Mobile.NetState != null)
                    m_Mobile.SendMessage(0x22, message);

                if (invokeCancel && m_OnCancel != null)
                    m_OnCancel();
            }

            private void RemoveFromTable()
            {
                if (m_Mobile == null)
                    return;

                ResurrectionRitual current;
                if (m_Rituals.TryGetValue(m_Mobile, out current) && current == this)
                    m_Rituals.Remove(m_Mobile);
            }
        }
    }
}
