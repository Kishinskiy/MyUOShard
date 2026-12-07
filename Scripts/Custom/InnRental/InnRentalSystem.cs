using System;
using Server;
using Server.Items;
using Server.Mobiles;
using Server.Gumps;
using Server.Network;

namespace Server.Custom.InnRental
{
    public class InnRoomDoor : MetalDoor
    {
        private Mobile m_Renter;
        private DateTime m_RentalEnd;
        private int m_PricePerDay;
        private Point3D m_KickLocation;

        [CommandProperty(AccessLevel.GameMaster)]
        public Mobile Renter
        {
            get { return m_Renter; }
            set { m_Renter = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public DateTime RentalEnd
        {
            get { return m_RentalEnd; }
            set { m_RentalEnd = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public int PricePerDay
        {
            get { return m_PricePerDay; }
            set { m_PricePerDay = value; InvalidateProperties(); }
        }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D KickLocation
        {
            get { return m_KickLocation; }
            set { m_KickLocation = value; }
        }

        [Constructable]
        public InnRoomDoor(DoorFacing facing) : base(facing)
        {
            m_PricePerDay = 500; // Цена за 1 реальный день по умолчанию
            Locked = true;
        }

        public InnRoomDoor(Serial serial) : base(serial)
        {
        }

        public bool IsRented
        {
            get
            {
                if (m_Renter != null && DateTime.UtcNow >= m_RentalEnd)
                {
                    EvictRenter();
                }
                return m_Renter != null;
            }
        }

        public void EvictRenter()
        {
            if (m_Renter != null)
            {
                m_Renter.SendMessage(0x22, "Срок аренды вашей комнаты в гостинице истек!");
                m_Renter = null;
            }
            Locked = true;
            Open = false;
            InvalidateProperties();
        }

        public override void GetProperties(ObjectPropertyList list)
        {
            base.GetProperties(list);

            if (IsRented)
            {
                list.Add(1060658, "Арендатор\t{0}", m_Renter.Name);
                list.Add(1060659, "Оплачено до\t{0} UTC", m_RentalEnd.ToString("dd.MM.yyyy HH:mm"));
            }
            else
            {
                list.Add(1060658, "Статус\tСвободно ({0} gp / день)", m_PricePerDay);
            }
        }

        public override void Use(Mobile from)
        {
            if (IsRented)
            {
                if (from == m_Renter || from.AccessLevel >= AccessLevel.GameMaster)
                {
                    Locked = false;
                    base.Use(from);
                    Locked = true; // Автоматически запираем за собой, чтобы чужие не вошли
                }
                else
                {
                    from.SendMessage(0x22, "Эта комната уже арендована другим постояльцем.");
                }
            }
            else
            {
                from.CloseGump(typeof(InnRentGump));
                from.SendGump(new InnRentGump(from, this));
            }
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write((int)0); // version

            writer.Write(m_Renter);
            writer.Write(m_RentalEnd);
            writer.Write(m_PricePerDay);
            writer.Write(m_KickLocation);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            m_Renter = reader.ReadMobile();
            m_RentalEnd = reader.ReadDateTime();
            m_PricePerDay = reader.ReadInt();
            m_KickLocation = reader.ReadPoint3D();
        }
    }

    public class InnRentGump : Gump
    {
        private Mobile m_From;
        private InnRoomDoor m_Door;

        public InnRentGump(Mobile from, InnRoomDoor door) : base(100, 100)
        {
            m_From = from;
            m_Door = door;

            AddPage(0);
            AddBackground(0, 0, 320, 200, 9200);
            AddAlphaRegion(10, 10, 300, 180);

            AddHtml(20, 20, 280, 25, "<CENTER><BASEFONT COLOR=#FFFFFF>Аренда комнаты в гостинице</BASEFONT></CENTER>", false, false);
            AddHtml(20, 55, 280, 60, String.Format("<BASEFONT COLOR=#CCCCCC>Стоимость проживания: <BASEFONT COLOR=#FFD700>{0} золотых<BASEFONT COLOR=#CCCCCC> за 24 часа. Деньги спишутся из банка или сумки.</BASEFONT>", m_Door.PricePerDay), false, false);

            AddButton(40, 140, 4005, 4007, 1, GumpButtonType.Reply, 0);
            AddLabel(75, 142, 1152, "Снять на 1 день");

            AddButton(190, 140, 4017, 4019, 0, GumpButtonType.Reply, 0);
            AddLabel(225, 142, 1152, "Отмена");
        }

        public override void OnResponse(NetState sender, RelayInfo info)
        {
            if (info.ButtonID == 1)
            {
                if (m_Door.IsRented)
                {
                    m_From.SendMessage("Эту комнату уже успели занять.");
                    return;
                }

                if (Banker.Withdraw(m_From, m_Door.PricePerDay, true))
                {
                    m_Door.Renter = m_From;
                    m_Door.RentalEnd = DateTime.UtcNow.AddDays(1);
                    m_From.SendMessage(0x44, "Вы успешно арендовали комнату на 24 часа!");
                }
                else
                {
                    m_From.SendMessage(0x22, "У вас недостаточно золота (в сумке или банке).");
                }
            }
        }
    }
}
