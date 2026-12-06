using System;
using System.Collections.Generic;
using Server;
using Server.ContextMenus;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.VirtueQuests
{
    // 5. Лунный Шар / Забытый Лунный Камень (Центральный катализатор для открытия Moongate)
    public class OrbOfTheMoons : Item
    {
        private int m_Charges;
        private bool m_IsCasting; // Защита от спама во время чтения заклинания
        private const int MaxCharges = 5; // Максимальное количество зарядов

        [CommandProperty(AccessLevel.GameMaster)]
        public int Charges
        {
            get { return m_Charges; }
            set
            {
                m_Charges = Math.Max(0, Math.Min(MaxCharges, value));
                UpdateVisuals();
                InvalidateProperties();
            }
        }

        [Constructable]
        public OrbOfTheMoons() : base(0x0E2E)
        {
            Name = "Лунный Шар Аватара";
            Hue = 1154;
            Light = LightType.Circle225;
            Weight = 1.0;
            LootType = LootType.Regular;
            m_Charges = 0; // По умолчанию шар разряжен
        }


        public OrbOfTheMoons(Serial serial) : base(serial) { }

        public void UpdateVisuals()
        {
            if (m_Charges > 0)
            {
                ItemID = 0x0E2D; // Анимированный сияющий шар (или оставьте 0x0E2E, если нужна прежняя форма)
                Hue = 0;      // Яркое мистическое лунное сияние
                Light = LightType.Circle225;
            }
            else
            {
                ItemID = 0x0E2E; // Обычный тусклый шар
                Hue = 902;       // Серый цвет разряженного камня
                Light = LightType.Empty;
            }
        }

        // Добавляем пункт "Moongate" (1023948) в контекстное меню при одиночном клике
        public override void GetContextMenuEntries(Mobile from, List<ContextMenuEntry> list)
        {
            base.GetContextMenuEntries(from, list);

            if (from.Alive && (IsChildOf(from.Backpack) || from.InRange(GetWorldLocation(), 2)))
            {
                list.Add(new ActivateOrbEntry(from, this));
            }
        }

        private class ActivateOrbEntry : ContextMenuEntry
        {
            private readonly Mobile m_From;
            private readonly OrbOfTheMoons m_Orb;

            // 1023948 — клилок для слова "Moongate"
            public ActivateOrbEntry(Mobile from, OrbOfTheMoons orb) : base(1023948, 2)
            {
                m_From = from;
                m_Orb = orb;

                // Делаем пункт неактивным (серым), если зарядов 0 или уже идёт активация
                Enabled = orb != null && !orb.Deleted && orb.Charges > 0 && !orb.m_IsCasting;
            }

            public override void OnClick()
            {
                if (m_Orb == null || m_Orb.Deleted || m_From == null || !m_From.CheckAlive())
                    return;

                if (!m_Orb.IsChildOf(m_From.Backpack) && !m_From.InRange(m_Orb.GetWorldLocation(), 2))
                {
                    m_From.SendLocalizedMessage(500446); // That is too far away.
                    return;
                }

                m_Orb.ActivateMoongate(m_From);
            }
        }

        // Логика чтения заклинания и создания Лунных врат перед игроком
        public void ActivateMoongate(Mobile from)
        {
            if (m_IsCasting)
            {
                from.SendMessage(33, "Вы уже призываете Лунные врата.");
                return;
            }

            if (m_Charges <= 0)
            {
                from.SendMessage(33, "Лунный шар разряжен.");
                return;
            }

            if (from.Map == null || from.Map == Map.Internal)
                return;

            // Вычисляем координаты на 1 тайл перед игроком по направлению его взгляда
            int x = from.X;
            int y = from.Y;
            Movement.Movement.Offset(from.Direction, ref x, ref y);
            int z = from.Map.GetAverageZ(x, y);
            Point3D gateLoc = new Point3D(x, y, z);

            // Проверяем, можно ли поставить врата в эту точку (нет ли стены/препятствия)
            if (!from.Map.CanFit(gateLoc, 16, false, false))
            {
                from.SendMessage(33, "Перед вами недостаточно свободного места для открытия Лунных врат.");
                return;
            }

            // Блокируем повторное нажатие на время каста
            m_IsCasting = true;

            // 1. Персонаж произносит мантру Gate Travel
            from.PublicOverheadMessage(MessageType.Spell, 0x3B2, false, "Vas Rel Por");

            // 2. Анимация чтения заклинания (работает пешком и верхом)
            from.Animate(263, 7, 1, true, false, 0);

            // 3. Эффект свечения вокруг рук/персонажа во время каста
            from.FixedParticles(0x373A, 10, 15, 5018, EffectLayer.Waist);
            from.PlaySound(0x1E9); // Звук начала магического каста

            // 4. Открываем врата через 1.5 секунды после завершения анимации
            Timer.DelayCall(TimeSpan.FromSeconds(1.5), () =>
            {
                m_IsCasting = false;

                if (Deleted || from == null || !from.Alive || from.Map == null || from.Map == Map.Internal)
                    return;

                if (m_Charges <= 0)
                    return;

                // Повторно проверяем место перед игроком (если он повернулся или отошёл)
                int targetX = from.X;
                int targetY = from.Y;
                Movement.Movement.Offset(from.Direction, ref targetX, ref targetY);
                int targetZ = from.Map.GetAverageZ(targetX, targetY);
                Point3D finalLoc = new Point3D(targetX, targetY, targetZ);

                if (!from.Map.CanFit(finalLoc, 16, false, false))
                {
                    from.SendMessage(33, "Заклинание сорвалось: перед вами нет свободного места.");
                    from.PlaySound(0x5C); // Звук срыва заклинания (fizzle)
                    return;
                }

                // Тратим 1 заряд
                Charges--;

                // Создаём временные лунные врата на 30 секунд
                TemporaryAvatarMoongate gate = new TemporaryAvatarMoongate(TimeSpan.FromSeconds(30));
                gate.MoveToWorld(finalLoc, from.Map);

                from.SendMessage(1154, $"Лунный шар вспыхивает, открывая врата! Осталось зарядов: {m_Charges}/{MaxCharges}.");
                from.PlaySound(0x20E); // Звук открытия Gate Travel
                Effects.SendLocationParticles(EffectItem.Create(finalLoc, from.Map, EffectItem.DefaultDuration), 0x376A, 9, 32, 5008);
            });
        }

        public override void OnDoubleClick(Mobile from)
        {
            if (!IsChildOf(from.Backpack) && !from.InRange(GetWorldLocation(), 2))
            {
                from.SendLocalizedMessage(500446); // That is too far away.
                return;
            }

            // Если шар не заряжен полностью и игрок стоит у SoulForge — предлагаем зарядить
            if (m_Charges < MaxCharges && IsNearSoulForge(from, 3))
            {
                from.SendMessage(1154, "Вы чувствуете резонанс Кузни Душ. Укажите на Kotl Power Core, чтобы зарядить шар.");
                from.Target = new ChargeTarget(this);
                return;
            }

            if (m_Charges <= 0)
            {
                from.SendMessage(33, "Лунный шар тускл и полностью разряжен.");
                return;
            }

            from.SendMessage(1154, $"В глубине шара вращаются две луны Сосарии (Зарядов: {m_Charges}/{MaxCharges}).");
            from.PlaySound(0x1ED);
        }

        public override void AddNameProperties(ObjectPropertyList list)
        {
            base.AddNameProperties(list);
            list.Add(1060658, "Заряды\t{0}/{1}", m_Charges, MaxCharges);
        }

        public static bool IsNearSoulForge(Mobile from, int range)
        {
            if (from == null || from.Map == null || from.Map == Map.Internal)
                return false;

            // 1. Проверяем все серверные предметы и аддоны (включая SmallSoulForge, RoyalSoulForge и т.д.)
            IPooledEnumerable eable = from.Map.GetItemsInRange(from.Location, range);

            foreach (Item item in eable)
            {
                if (IsSoulForgeItem(item))
                {
                    eable.Free();
                    return true;
                }

                if (item is AddonComponent ac && IsSoulForgeItem(ac.Addon))
                {
                    eable.Free();
                    return true;
                }
            }

            eable.Free();

            // 2. Проверяем статические тайлы карты (если кузница душ встроена в статику города/данжа)
            for (int dx = -range; dx <= range; dx++)
            {
                for (int dy = -range; dy <= range; dy++)
                {
                    StaticTile[] tiles = from.Map.Tiles.GetStaticTiles(from.X + dx, from.Y + dy, true);
                    for (int i = 0; i < tiles.Length; i++)
                    {
                        int id = tiles[i].ID & 0x3FFF;
                        if (IsSoulForgeID(id))
                            return true;
                    }
                }
            }

            return false;
        }

        private static bool IsSoulForgeItem(object obj)
        {
            if (obj == null)
                return false;

            if (obj is SoulForge || obj is SmallSoulForge)
                return true;

            // Универсальная проверка для любых кастомных или редких вариантов SoulForge (например, RoyalSoulForge)
            string typeName = obj.GetType().Name;
            if (typeName.IndexOf("SoulForge", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (obj is Item it && IsSoulForgeID(it.ItemID))
                return true;

            return false;
        }

        private static bool IsSoulForgeID(int itemID)
		{
			// Стандартные диапазоны ItemID для большой, малой и королевской SoulForge
			return (itemID >= 0x4263 && itemID <= 0x428A) ||
			       (itemID >= 0x44C7 && itemID <= 0x44D4) ||
			       (itemID >= 0x4B8F && itemID <= 0x4B96);
		}

        private class ChargeTarget : Target
        {
            private readonly OrbOfTheMoons m_Orb;

            public ChargeTarget(OrbOfTheMoons orb) : base(2, false, TargetFlags.None)
            {
                m_Orb = orb;
            }

            protected override void OnTarget(Mobile from, object targeted)
            {
                if (m_Orb == null || m_Orb.Deleted)
                    return;

                if (!m_Orb.IsChildOf(from.Backpack) && !from.InRange(m_Orb.GetWorldLocation(), 2))
                {
                    from.SendLocalizedMessage(500446);
                    return;
                }

                if (!IsNearSoulForge(from, 3))
                {
                    from.SendMessage(33, "Вы отошли слишком далеко от SoulForge! Зарядка невозможна.");
                    return;
                }

                if (targeted is KotlPowerCore core)
                {
                    if (!core.IsChildOf(from.Backpack))
                    {
                        from.SendMessage(33, "Kotl Power Core должен находиться в вашем рюкзаке.");
                        return;
                    }

                    if (m_Orb.Charges >= MaxCharges)
                    {
                        from.SendMessage(1154, "Лунный шар уже заряжен на максимум.");
                        return;
                    }

                    core.Consume();
                    m_Orb.Charges = MaxCharges;

                    from.SendMessage(1154, $"Энергия Kotl Power Core перетекает в шар! Текущий заряд: {m_Orb.Charges}/{MaxCharges}.");
                    from.PlaySound(0x208);
                    from.FixedParticles(0x376A, 9, 32, 5005, EffectLayer.Waist);
                }
                else
                {
                    from.SendMessage(33, "Для зарядки шара необходимо выбрать Kotl Power Core.");
                }
            }
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(1);
            writer.Write(m_Charges);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();

            switch (version)
            {
                case 1:
                    {
                        m_Charges = reader.ReadInt();
                        UpdateVisuals();
                        break;
                    }
            }
        }
    }

    // Временные общественные лунные врата с меню выбора городов
    public class TemporaryAvatarMoongate : PublicMoongate
    {
        private Timer m_DeleteTimer;

        public TemporaryAvatarMoongate(TimeSpan duration) : base()
        {
            Hue = 1154;
            Name = "Лунные врата Аватара";

            m_DeleteTimer = Timer.DelayCall(duration, () =>
            {
                if (!Deleted)
                    Delete();
            });
        }

        public TemporaryAvatarMoongate(Serial serial) : base(serial) { }

        public override void OnDelete()
        {
            if (m_DeleteTimer != null)
            {
                m_DeleteTimer.Stop();
                m_DeleteTimer = null;
            }

            base.OnDelete();
        }

        public override void Serialize(GenericWriter writer)
        {
            base.Serialize(writer);
            writer.Write(0);
        }

        public override void Deserialize(GenericReader reader)
        {
            base.Deserialize(reader);
            int version = reader.ReadInt();
            Delete();
        }
    }
}
