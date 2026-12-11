using System;
using System.Collections.Generic;
using Server;
using Server.Mobiles;

namespace Server.Custom.Investigation
{
    /// <summary>
    /// Верёвочная лестница наверх из скрытого подвала AncientLoreTome.
    /// Активируется двойным кликом, чтобы игрок не покидал подвал случайно,
    /// просто пройдя по клетке.
    /// </summary>
    public class AncientLoreReturnLadder : Item
    {
        public static readonly List<AncientLoreReturnLadder> Instances = new List<AncientLoreReturnLadder>();

        private string m_RoomId;
        private Point3D m_Destination;
        private Map m_DestinationMap;

        [CommandProperty(AccessLevel.GameMaster)]
        public string RoomId
        {
            get => m_RoomId;
            set => m_RoomId = value ?? string.Empty;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D Destination
        {
            get => m_Destination;
            set => m_Destination = value;
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Map DestinationMap
        {
            get => m_DestinationMap;
            set => m_DestinationMap = value;
        }

        [Constructable]
        public AncientLoreReturnLadder()
            : this(string.Empty, Point3D.Zero, null)
        {
        }

        public AncientLoreReturnLadder(string roomId, Point3D destination, Map destinationMap)
            : base(0x07A3) // Лестница
        {
            Name = "верёвочная лестница наверх";
            Movable = false;
            m_RoomId = roomId ?? string.Empty;
            m_Destination = destination;
            m_DestinationMap = destinationMap;

            Instances.Add(this);
        }

        public AncientLoreReturnLadder(Serial serial)
            : base(serial)
        {
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from == null || from.Deleted || Deleted)
                return;

            if (!from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            Map map = m_DestinationMap ?? from.Map;

            if (m_Destination == Point3D.Zero || map == null)
                return;

            BaseCreature.TeleportPets(from, m_Destination, map);
            from.MoveToWorld(m_Destination, map);
            from.PlaySound(0x1FE);
        }

        public override void OnDelete()
        {
            Instances.Remove(this);
            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version

            writer.Write(m_RoomId);
            writer.Write(m_Destination);
            writer.Write(m_DestinationMap);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_RoomId = reader.ReadString();
            m_Destination = reader.ReadPoint3D();
            m_DestinationMap = reader.ReadMap();

            if (!Instances.Contains(this))
                Instances.Add(this);
        }
    }
}
