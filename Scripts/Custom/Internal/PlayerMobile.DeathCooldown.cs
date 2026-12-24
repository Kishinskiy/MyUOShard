using System;

namespace Server.Mobiles
{
    public partial class PlayerMobile
    {
        private DateTime m_LastDeathTime;
        private DateTime m_DeathCooldownEnd;
        private int m_DeathCooldownStreak;

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime LastDeathTime
        {
            get { return m_LastDeathTime; }
            set { m_LastDeathTime = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime DeathCooldownEnd
        {
            get { return m_DeathCooldownEnd; }
            set { m_DeathCooldownEnd = value; }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int DeathCooldownStreak
        {
            get { return m_DeathCooldownStreak; }
            set { m_DeathCooldownStreak = value; }
        }

        internal DateTime NextDeathCooldownNotify { get; set; }

        internal void SerializeDeathCooldown(GenericWriter writer)
        {
            writer.Write(m_LastDeathTime);
            writer.Write(m_DeathCooldownEnd);
            writer.Write(m_DeathCooldownStreak);
        }

        internal void DeserializeDeathCooldown(GenericReader reader)
        {
            m_LastDeathTime = reader.ReadDateTime();
            m_DeathCooldownEnd = reader.ReadDateTime();
            m_DeathCooldownStreak = reader.ReadInt();
        }
    }
}
