using System;
using Server;

namespace Server.Custom.Investigation
{
    public interface IInvestigatable
    {
        void OnInvestigate(Mobile from, SkillName skillUsed);
    }
}
