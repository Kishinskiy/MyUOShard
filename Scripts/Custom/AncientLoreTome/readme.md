
1. Базовый интерфейс улик (IInvestigatable.cs)

Создай интерфейс, чтобы любые предметы (надгробия, шкафы, статуи, коврики) могли реагировать на проверку навыками.
csharp
using System;
using Server;

namespace Server.Custom.Investigation
{
    public interface IInvestigatable
    {
        void OnInvestigate(Mobile from, SkillName skillUsed);
    }
}
Используйте код с осторожностью.

2. Перехват в навыке ForensicEvaluation.cs

Открой стандартный скрипт Scripts/Skills/ForensicEvaluation.cs и в методе OnTarget (внутри InternalTarget) добавь проверку на новый интерфейс перед стандартной логикой осмотра трупов и сундуков.
csharp
// Внутри ForensicEvaluation.cs -> InternalTarget.OnTarget(Mobile from, object targeted)
if (targeted is Server.Custom.Investigation.IInvestigatable clue)
{
    clue.OnInvestigate(from, SkillName.ForensicEvaluation);
    return;
}
Используйте код с осторожностью.
(По аналогии ты сможешь добавить этот вызов в DetectHidden.cs или SpiritSpeak.cs, если захочешь, чтобы разные тайники требовали разные навыки).

3. Универсальный объект-улика и тайный проход (SecretClueObject.cs)

Этот класс может прикидываться любым предметом окружения (например, треснувшим надгробием в Moonglow или книжной полкой). При успешном осмотре он может:
1. Открыть временный тайный проход (сдвинуть стену/плиту или активировать телепорт).
2. Выдать древний свиток для твоего AncientLoreTome с индивидуальным кулдауном на игрока.
csharp
using System;
using System.Collections.Generic;
using Server.Items;
using Server.Mobiles;

namespace Server.Custom.Investigation
{
    public class SecretClueObject : Item, IInvestigatable
    {
        private double m_RequiredSkill;
        private string m_ClueText;
        private string m_LoreEntryId; // ID записи или свитка для AncientLoreTome
        private Point3D m_SecretDestination;
        private Map m_SecretMap;
        private TimeSpan m_Cooldown;
        private bool m_PassageOpen;

        // Храним время последнего сбора свитка каждым игроком
        private Dictionary<Serial, DateTime> m_PlayerCooldowns = new Dictionary<Serial, DateTime>();

        [CommandProperty(AccessLevel.GameMaster)]
        public double RequiredSkill { get => m_RequiredSkill; set => m_RequiredSkill = value; }

        [CommandProperty(AccessLevel.GameMaster)]
        public string ClueText { get => m_ClueText; set => m_ClueText = value; }

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreEntryId { get => m_LoreEntryId; set => m_LoreEntryId = value; }

        [CommandProperty(AccessLevel.GameMaster)]
        public Point3D SecretDestination { get => m_SecretDestination; set => m_SecretDestination = value; }

        [CommandProperty(AccessLevel.GameMaster)]
        public Map SecretMap { get => m_SecretMap; set => m_SecretMap = value; }

        [CommandProperty(AccessLevel.GameMaster)]
        public TimeSpan Cooldown { get => m_Cooldown; set => m_Cooldown = value; }

        [Constructable]
        public SecretClueObject() : base(0x1165) // По умолчанию ID надгробия
        {
            Name = "древнее треснувшее надгробие";
            Movable = false;
            m_RequiredSkill = 60.0;
            m_ClueText = "Вы замечаете свежие царапины у основания плиты. Нажав на скрытый выступ, вы слышите скрежет механизма!";
            m_Cooldown = TimeSpan.FromHours(12.0);
        }

        public SecretClueObject(Serial serial) : base(serial) { }

        public void OnInvestigate(Mobile from, SkillName skillUsed)
        {
            if (!from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            if (from.Skills[skillUsed].Value < m_RequiredSkill)
            {
                from.SendMessage(0x22, "Вы осмотрели объект, но ваших знаний недостаточно, чтобы заметить детали.");
                return;
            }

            if (!from.CheckSkill(skillUsed, m_RequiredSkill - 15.0, m_RequiredSkill + 15.0))
            {
                from.SendMessage(0x3B2, "Вам не удалось найти ничего необычного. Попробуйте еще раз.");
                return;
            }

            // Успешное расследование
            from.SendMessage(0x59, m_ClueText);
            from.PlaySound(0x249); // Звук шелеста/механизма

            // 1. Выдача свитка для AncientLoreTome (с проверкой кулдауна)
            GiveLoreScrollIfReady(from);

            // 2. Открытие тайного прохода в подвал/укрытие
            if (m_SecretDestination != Point3D.Zero && !m_PassageOpen)
            {
                OpenSecretPassage(from);
            }
        }

        private void GiveLoreScrollIfReady(Mobile from)
        {
            if (string.IsNullOrEmpty(m_LoreEntryId))
                return;

            if (m_PlayerCooldowns.TryGetValue(from.Serial, out DateTime nextAvailable) && DateTime.UtcNow < nextAvailable)
            {
                from.SendMessage(0x3B2, "Тайник со свитком пуст — вы уже забирали эту запись недавно.");
                return;
            }

            // Создаем свиток, привязанный к ID твоей системы AncientLoreTome
            Item scroll = new AncientLoreClueScroll(m_LoreEntryId);
            if (from.AddToBackpack(scroll))
            {
                m_PlayerCooldowns[from.Serial] = DateTime.UtcNow + m_Cooldown;
                from.SendMessage(0x44, "Вы извлекли из тайника древний свиток знаний!");
            }
            else
            {
                scroll.Delete();
                from.SendMessage(0x22, "В вашем рюкзаке недостаточно места для свитка.");
            }
        }

        private void OpenSecretPassage(Mobile from)
        {
            m_PassageOpen = true;
            Map targetMap = m_SecretMap ?? Map;

            // Спавним временный визуальный вход (например, лестницу в подвал или темный проем)
            SecretPassageEntrance entrance = new SecretPassageEntrance(m_SecretDestination, targetMap);
            entrance.MoveToWorld(new Point3D(X, Y + 1, Z), Map);

            Effects.PlaySound(Location, Map, 0x1F8);
            PublicOverheadMessage(Network.MessageType.Regular, 0x3B2, false, "*Плита со скрежетом отъезжает в сторону, открывая лаз вниз*");

            // Закрываем проход через 20 секунд
            Timer.DelayCall(TimeSpan.FromSeconds(20.0), () =>
            {
                if (entrance != null && !entrance.Deleted)
                    entrance.Delete();

                m_PassageOpen = false;
            });
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0); // version
            writer.Write(m_RequiredSkill);
            writer.Write(m_ClueText);
            writer.Write(m_LoreEntryId);
            writer.Write(m_SecretDestination);
            writer.Write(m_SecretMap);
            writer.Write(m_Cooldown);

            writer.Write(m_PlayerCooldowns.Count);
            foreach (var kvp in m_PlayerCooldowns)
            {
                writer.Write(kvp.Key);
                writer.Write(kvp.Value);
            }
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_RequiredSkill = reader.ReadDouble();
            m_ClueText = reader.ReadString();
            m_LoreEntryId = reader.ReadString();
            m_SecretDestination = reader.ReadPoint3D();
            m_SecretMap = reader.ReadMap();
            m_Cooldown = reader.ReadTimeSpan();

            int count = reader.ReadInt();
            m_PlayerCooldowns = new Dictionary<Serial, DateTime>(count);
            for (int i = 0; i < count; i++)
            {
                Serial s = reader.ReadSerial();
                DateTime dt = reader.ReadDateTime();
                if (DateTime.UtcNow < dt) // Не загружаем истекшие кулдауны
                    m_PlayerCooldowns[s] = dt;
            }
        }
    }
}
Используйте код с осторожностью.

4. Временный вход в подвал (SecretPassageEntrance.cs)

Этот объект появляется рядом с могилой или стеной на 20 секунд. Когда игрок наступает на него (OnMoveOver) или дважды кликает, он переносится в скрытый подвал.
csharp
using System;
using Server;

namespace Server.Custom.Investigation
{
    public class SecretPassageEntrance : Item
    {
        private Point3D m_Destination;
        private Map m_TargetMap;

        public SecretPassageEntrance(Point3D dest, Map map) : base(0x07A3) // Люк / лестница вниз
        {
            Name = "тайный лаз в подземелье";
            Movable = false;
            m_Destination = dest;
            m_TargetMap = map;
        }

        public SecretPassageEntrance(Serial serial) : base(serial) { }

        public override bool OnMoveOver(Mobile m)
        {
            if (m.Player && m_Destination != Point3D.Zero)
            {
                BaseCreature.TeleportPets(m, m_Destination, m_TargetMap);
                m.MoveToWorld(m_Destination, m_TargetMap);
                m.PlaySound(0x1FE);
                return false;
            }
            return true;
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (from.InRange(GetWorldLocation(), 2))
                OnMoveOver(from);
            else
                from.SendLocalizedMessage(500446);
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
            Delete(); // Удаляем временный лаз при рестарте сервера
        }
    }
}
Используйте код с осторожностью.

5. Связка с твоим AncientLoreTome (AncientLoreClueScroll.cs)

Чтобы найденные в подвалах и за могилами свитки сразу записывались в твой том знаний, сделай простую обертку. Внутри метода OnDoubleClick свиток ищет AncientLoreTome в рюкзаке игрока и передает ему свой LoreEntryId.
csharp
using System;
using Server;
using Server.Items;

namespace Server.Custom.Investigation
{
    public class AncientLoreClueScroll : Item
    {
        private string m_LoreEntryId;

        [CommandProperty(AccessLevel.GameMaster)]
        public string LoreEntryId { get => m_LoreEntryId; set => m_LoreEntryId = value; }

        [Constructable]
        public AncientLoreClueScroll(string loreId) : base(0x14ED)
        {
            Name = "запыленный свиток с тайными записями";
            Hue = 0x482;
            m_LoreEntryId = loreId;
        }

        public AncientLoreClueScroll(Serial serial) : base(serial) { }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack))
            {
                from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
                return;
            }

            // Ищем твой том в сумке игрока (подставь точное имя класса твоего тома)
            // var tome = from.Backpack.FindItemByType<AncientLoreTome>();
            // if (tome != null && tome.UnlockEntry(m_LoreEntryId))
            // {
            //     from.SendMessage(0x59, "Знания со свитка перенесены в ваш Ancient Lore Tome!");
            //     from.PlaySound(0x249);
            //     Delete();
            // }
            // else
            // {
            //     from.SendMessage(0x22, "Вам нужен Ancient Lore Tome в рюкзаке, или эта запись уже изучена.");
            // }
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
            writer.Write(m_LoreEntryId);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            m_LoreEntryId = reader.ReadString();
        }
    }




Как настроить это в игре без правки кода

1. Зайди в игру администратором и пропиши [add SecretClueObject рядом с нужной могилой в Moonglow.
2. Открой [props на созданном объекте:
	• Поменяй ItemID на нужный декор (например, треснувшая плита, урна, книжный шкаф) или сделай Hue = 1 и положи поверх существующей статики карты.
	• Укажи SecretDestination (координаты свободной черной комнаты под картой или пустого подвала, например в области Green Acres или под самим кладбищем).
	• Впиши LoreEntryId (например, "moonglow_grave_01").
3. Внутри секретного подвала поставь обычный Teleporter на выход, сундук с редкими ресурсами/свитками и еще пару SecretClueObject со следующими частями истории.
Покажи код твоего AncientLoreTome, чтобы я мог точно прописать метод разблокировки страниц в AncientLoreClueScroll и добавить подсказки-наводки на следующие тайники прямо в интерфейс книги?