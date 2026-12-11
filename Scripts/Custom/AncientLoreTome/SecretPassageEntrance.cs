using System;
using Server;
using Server.Mobiles;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Временный вход в тайный проход. Удаляется при рестарте сервера.
    /// </summary>
    public class SecretPassageEntrance : Item
    {
        private Point3D m_Destination;
        private Map m_TargetMap;

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D Destination
        {
            get => m_Destination;
            set => m_Destination = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Map TargetMap
        {
            get => m_TargetMap;
            set => m_TargetMap = value;
        }

        [Constructable]
        public SecretPassageEntrance()
            : this(Point3D.Zero, null)
        {
        }

        public SecretPassageEntrance(Point3D dest, Map map)
            : base(0x07A3) // Люк / лестница вниз
        {
            Name = "тайный лаз в подземелье";
            Movable = false;
            m_Destination = dest;
            m_TargetMap = map;
        }

        public SecretPassageEntrance(Serial serial)
            : base(serial)
        {
        }

        public override bool OnMoveOver(Mobile m)
        {
            if (m == null || !m.Player || m_Destination == Point3D.Zero)
                return true;

            Map map = m_TargetMap ?? m.Map;

            if (map == null)
                return true;

            BaseCreature.TeleportPets(m, m_Destination, map);
            m.MoveToWorld(m_Destination, map);
            m.PlaySound(0x1FE);

            return false;
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from.InRange(GetWorldLocation(), 2))
                OnMoveOver(from);
            else
                from.SendLocalizedMessage(500446); // That is too far away.
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
            writer.Write(m_Destination);
            writer.Write(m_TargetMap);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_Destination = reader.ReadPoint3D();
            m_TargetMap = reader.ReadMap();

            // Временный объект не должен переживать рестарт.
            Timer.DelayCall(Delete);
        }
    }
}
