
# AncientLoreTome — как это работает

Кастомная система «древних знаний»: игрок находит фолиант, расшифровывает его,
затем собирает записи из свитков, которые спрятаны в уликах по миру. Улики
расследуются навыком **Forensics**, часть из них открывает лаз в скрытый подвал
Going Gumshoe, где лежит вторая, более ценная улика. Всё это связано цепочкой
из двух заданий Хранителя древних знаний.

Код: `Scripts/Custom/AncientLoreTome/`, настройки: `Config/AncientLoreTome.cfg`.

---

## 1. Путь игрока

1. Найти `AncientLoreTome` (фолиант) — в шкафах, с боссов или получить у Хранителя.
2. Расшифровать фолиант навыком **Evaluating Intelligence** (минимум 40.0).
3. Взять у Хранителя задание «Эхо древних страниц».
4. Исследовать улики навыком **Forensics**: снаружи — вход в подвал,
   внутри подвала — свиток с записью.
5. Перенести записи из свитков в фолиант (двойной клик по свитку).
6. Собрать 4 базовые записи, затем найти финальную улику в Лицее
   (нужна запись `lycaeum_archive_01`, навык 80.0).
7. Открыть «Печать Первого Хранителя» и забрать награду у Хранителя.

Фолиант должен лежать в рюкзаке — и для чтения, и для использования свитков.

---

## 2. Фолиант: получение и расшифровка

### Где взять

- **Шкафы.** Двойной клик по книжному шкафу с шансом, зависящим от региона
  (см. таблицу настроек). В домах игроков поиск не работает, у каждого шкафа
  общий кулдаун. Найденный фолиант кладётся в рюкзак или в контейнер шкафа.
- **Чемпионы и пирлесс-боссы.** Шанс 50% (`ChampionDropChance`).
- **Парагоны.** Шанс 15% (`ParagonDropChance`).
  Призванные, подконтрольные и blessed-существа фолиант не дают.
- **Хранитель.** При принятии первого задания выдаёт фолиант, если его нет.

### Расшифровка

Двойной клик по неизученному фолианту (или применение на него EvalInt) запускает
изучение:

- требуется **Evaluating Intelligence ≥ 40.0**;
- время изучения: `max(3, 15 − EvalInt / 10)` секунд;
- шанс успеха: `(EvalInt − 15) / 120`, ограничен диапазоном 20–90%;
- при попытке прокачивается EvalInt;
- при успехе текст основного раздела берётся из `VirtueLoreResearchMod`,
  фолиант меняет название и цвет, сразу открывается оглавление;
- при неудаче можно пробовать снова (кулдауна нет).

Изучение прерывается, если убрать фолиант из рюкзака, умереть или удалить предмет.

### Оглавление

Двойной клик по изученному фолианту открывает `AncientLoreTomeGump`:

- «Основные знания фолианта» — текст, полученный при расшифровке;
- список открытых свитками записей с возможностью прочитать каждую;
- кнопка «Расшифровать оставшиеся страницы», если основная часть ещё закрыта.

Состояние (`IsDecoded`, текст, список записей) сохраняется в мире.

---

## 3. Записи и свитки

Реестр записей — `AncientLoreEntries`. Всего пять:

| ID | Название | Финальная |
|----|----------|-----------|
| `moonglow_grave_01` | Могила придворного звездочёта | нет |
| `britain_crypt_01` | Тайна королевского склепа | нет |
| `lycaeum_archive_01` | Запечатанный архив Лицея | нет |
| `moongate_whisper_01` | Шёпот у врат | нет |
| `ancient_seal_01` | Печать Первого Хранителя | да |

`SecretClueObject` при успешном расследовании кладёт в рюкзак
`AncientLoreClueScroll` с привязкой к ID записи. Свиток:

- используется только из рюкзака;
- требует фолиант в рюкзаке;
- вызывает `AncientLoreTome.UnlockEntry(id)`, добавляет запись и исчезает;
- если запись уже открыта — просто исчезает;
- уведомляет цепочку заданий (`AncientLoreQuestHelper.NotifyScrollUnlocked`).

Повторно забрать свиток с той же улики можно через `ClueCooldownMinutes`
(по умолчанию 15 минут). Кулдаун персональный для каждого игрока и сохраняется
в мире (истёкшие записи при загрузке отбрасываются).

---

## 4. Улики и Forensics

`SecretClueObject` реализует `IInvestigatable`. В `Scripts/Skills/ForensicEval.cs`
цель проверяется до ванильной логики трупов и сундуков: если это
`IInvestigatable`, вызывается `OnInvestigate(from, SkillName.Forensics)`.

Проверка при расследовании:

1. игрок в радиусе 2 клеток;
2. `Skills[Forensics].Value >= RequiredSkill`;
3. для финальной улики — в фолианте уже есть `PrerequisiteLoreEntryId`;
4. `CheckSkill(Forensics, RequiredSkill − 15, RequiredSkill + 15)`.

При успехе игрок видит текст улики, слышит звук, получает свиток (если он задан)
и, если у улики есть `SecretDestination`, на 20 секунд открывается
`SecretPassageEntrance` на клетке `(X, Y + 1, Z)`. Проход открывается только
один раз за раз, повторно — после закрытия. Вход срабатывает при наступании
(`OnMoveOver`) или двойном клике.

Все улики можно создать вручную: `[add SecretClueObject` и настроить через
`[props` — `RequiredSkill`, `ClueText`, `ClueId`, `LoreEntryId`,
`PrerequisiteLoreEntryId`, `SecretDestination`, `SecretMap`, `Cooldown`.

---

## 5. Скрытые подвалы Going Gumshoe

По умолчанию используются те же четыре комнаты, что и в квесте Going Gumshoe
(Treasures of Khaldun). Они находятся в пустой области, декор для них строит
`KhaldunDecorationAddon` с якорем `(6232, 2887, −1)`.

Карта: **Trammel**, на Siege-ширде — **Felucca** (`Siege.SiegeShard`).

| Подвал | Прибытие | Внутренняя улика | Запись | Навык |
|--------|----------|------------------|--------|-------|
| Архив Лицея | `(6242, 2892, 0)` | `lycaeum_vault_clue` | `lycaeum_archive_01` | 55 |
| Склеп Мунглоу | `(6198, 2893, 0)` | `moonglow_vault_clue` | `moonglow_grave_01` | 60 |
| Склеп Британии | `(6154, 2898, 0)` | `britain_vault_clue` | `britain_crypt_01` | 65 |
| Пещера у врат | `(6294, 2891, 0)` | `moongate_vault_clue` | `moongate_whisper_01` | 70 |

Внешние улики (входы):

| ClueId | Объект | Координаты | Навык | Ведёт в |
|--------|--------|------------|-------|---------|
| `lycaeum_shelf` | шкаф в Лицее | `(4305, 985, 10)` | 50 | `(6242, 2892, 0)` |
| `moonglow_grave` | надгробие | `(4410, 1170, 0)` | 55 | `(6198, 2893, 0)` |
| `britain_crypt` | плита у отделения | `(1678, 1587, 7)` | 60 | `(6154, 2898, 0)` |
| `moongate_stone` | камень у врат | `(4464, 1288, 5)` | 65 | `(6294, 2891, 0)` |
| `final_seal` | ниша в Лицее | `(4310, 995, 10)` | 80 | — (сразу свиток) |

Внутри подвала рядом с точкой прибытия стоит вторая улика (она и выдаёт свиток),
а на клетке прибытия — `AncientLoreReturnLadder` («верёвочная лестница наверх»).
Лестница срабатывает **только по двойному клику**, чтобы нельзя было выйти
случайно, шагнув на клетку, и возвращает игрока к соответствующей внешней улике.

Если `EnableClueBasements=false`, подвалы не строятся, а внешние улики выдают
свиток сразу — работает прежний режим.

Подвал и лестницы создаются один раз: наличие проверяется по
`KhaldunDecorationAddon.Instance` и по `RoomId` в `AncientLoreReturnLadder.Instances`.
`Generate.cs` из Treasures of Khaldun переиспользует уже существующий addon и
не создаёт второй. Старые улики из работающего мира при рестарте досинхронизируются
по `ClueId` (обновляются текст, навык, запись и координаты прохода).

---

## 6. Цепочка заданий

NPC — **Хранитель древних знаний**, стоит на `(4300, 975, 10)` (Trammel, на Siege —
Felucca). Создаётся один раз при инициализации, квесты выдаёт вручную по двойному
клику (радиус 5 клеток).

### Задание 1 — «Эхо древних страниц»

- Исследовать **3** разные улики (Forensics).
- Открыть в фолианте **2** базовые записи.
- При принятии выдаёт фолиант, если его нет, и учитывает уже открытые записи.
- Награда: 500 золота.
- После выполнения открывает второе задание.

### Задание 2 — «Печать Первого Хранителя»

- Открыть финальную запись `ancient_seal_01`.
- Награда: титул **«Хранитель Древних Знаний»** (`LorekeeperTitleDeed`)
  и 2000 золота.

Оба задания `DoneOnce`: после завершения помечаются через
`QuestHelper.Delay(..., TimeSpan.MaxValue)`, поэтому повторно не предлагаются.
Прогресс заданий сохраняется в мире.

---

## 7. Настройки `Config/AncientLoreTome.cfg`

| Ключ | По умолчанию | Что делает |
|------|--------------|------------|
| `ChampionDropChance` | 0.50 | шанс фолианта с чемпиона/пирлесс-босса |
| `ParagonDropChance` | 0.15 | шанс фолианта с парагона |
| `BaseWorldChance` | 0.02 | шанс находки в шкафу в обычном мире |
| `TownChance` | 0.03 | шанс в городе |
| `LibraryChance` | 0.08 | шанс в Мунглоу / Лицее / Британии |
| `DungeonChance` | 0.15 | шанс в подземельях |
| `FeluccaBonus` | 0.05 | прибавка к шансу в Felucca |
| `SearchCooldownHours` | 2.0 | кулдаун повторного обыска шкафа |
| `EnableClueSites` | true | автоматическая расстановка улик |
| `EnableClueBasements` | true | строить подвалы и внутренние улики |
| `ClueRequiredSkill` | 60.0 | навык по умолчанию для улики, созданной вручную |
| `ClueCooldownMinutes` | 15.0 | кулдаун повторной выдачи свитка с улики |

Автоматическая расстановка не трогает уже существующие объекты: улики ищутся по
`ClueId`, лестницы — по `RoomId`, addon — по `Instance`. Поэтому рестарт не
плодит дубликаты.

---

## 8. Файлы

| Файл | Ответственность |
|------|-----------------|
| `AncientLoreTome.cs` | предмет-фолиант, расшифровка, открытые записи, сериализация |
| `AncientLoreTomeGump.cs` | оглавление и чтение записей |
| `AncientLoreEntries.cs` | реестр из пяти записей и их тексты |
| `AncientLoreClueScroll.cs` | свиток: переносит запись в фолиант |
| `IInvestigatable.cs` | интерфейс расследуемых объектов |
| `SecretClueObject.cs` | улика: проверка навыка, свиток, тайный проход |
| `SecretPassageEntrance.cs` | временный вход в подвал (20 секунд, не переживает рестарт) |
| `AncientLoreReturnLadder.cs` | возврат из подвала по двойному клику |
| `AncientLoreInvestigationSites.cs` | расстановка улик, подвалов и лестниц |
| `AncientLoreQuests.cs` | два задания, прогресс, уведомления |
| `AncientLoreQuester.cs` | NPC-хранитель и выдача заданий |
| `LorekeeperTitleDeed.cs` | награда-титул |
| `BookshelfLoreSearch.cs` | поиск фолианта в шкафах (перехват клика 0x06) |
| `LoreTomeChestLootMod.cs` | дроп фолианта с чемпионов, пирлессов и парагонов |

Внешние точки интеграции:

- `Scripts/Skills/ForensicEval.cs` — вызов `IInvestigatable` до ванильной логики;
- `Scripts/Custom/Internal/VirtueLoreResearchMod.cs` — EvalInt по фолианту;
- `Scripts/Services/Seasonal Events/TreasuresOfKhaldun/Generate.cs` — переиспользование
  общего декора подвалов.

---

## 9. Администрирование

- Создать улику: `[add SecretClueObject`, затем `[props` — задать `ClueId`,
  `LoreEntryId`, `RequiredSkill`, `ClueText`, `SecretDestination`, `SecretMap`.
- Создать фолиант: `[add AncientLoreTome`.
- Создать лестницу: `[add AncientLoreReturnLadder` (по умолчанию без цели —
  задать `Destination` и `DestinationMap`).
- Посмотреть/изменить записи фолианта: `[props` на предмете
  (`IsDecoded`, `LoreTitle`, `LoreText`); список открытых записей меняется
  свитками или кодом через `UnlockEntry`.
- Отключить автоматическую расстановку: `EnableClueSites=false`.
- Вернуть старый режим без подвалов: `EnableClueBasements=false`.

---

# Приложение. Исходное техзадание (архив)

> Историческая справка: черновик, по которому собиралась система.
> Актуальное описание — выше.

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