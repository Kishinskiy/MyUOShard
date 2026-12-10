# Система кастомных навыков и расширения Skill Cap (ServUO)

Этот модуль добавляет:
1. **Свитки расширения пределов (`SkillCapScroll`)** — увеличивают общий бюджет `SkillsCap` персонажа (+5, +10, +15, +20), позволяя изучать больше умений одновременно вплоть до изучения всех навыков игры.
2. **Систему дополнительных навыков (`CustomSkillSystem`)** — позволяет создавать новые навыки, не требующие модификации файлов клиента (`skills.mul` / `skills.uop`), с единым бюджетом очков, стрелками роста (`↑` / `↓` / `🔒`) и свитками силы (`CustomPowerScroll`).

---

## Структура файлов мода

* `Config/PlayerCaps.cfg` — настройки максимального общего капа и шансов выпадения обоих типов свитков.
* `Scripts/Custom/SkillCapSystem/SkillCapScroll.cs` — предмет свитка расширения общего `SkillsCap`.
* `Scripts/Custom/SkillCapSystem/SkillCapLootHook.cs` — автоматическое выпадение `SkillCapScroll` и `CustomPowerScroll` с боссов, мини-боссов и парагонов.
* `Scripts/Custom/CustomSkills/CustomSkillSystem.cs` — ядро кастомных навыков, реестр, хранение прогресса и логика прокачки.
* `Scripts/Custom/CustomSkills/CustomSkillsGump.cs` — интерфейс окна навыков (вызывается командой `[cskills` или через контекстное меню персонажа).
* `Scripts/Custom/CustomSkills/CustomPowerScroll.cs` — свитки силы (105.0–120.0) для повышения индивидуального предела новых навыков.
* `Scripts/Custom/CustomSkills/CustomSkillEffects.cs` — обработчики событий для прокачки и пассивных эффектов.
* `Scripts/Custom/CustomSkills/PlayerMobile.CustomSkills.cs` — привязка свойств `[props` и защитных эффектов к персонажу.

---

## Настройка конфигурации и лута (`Config/PlayerCaps.cfg`)

Все параметры баланса вынесены в штатный файл `Config/PlayerCaps.cfg`:

```ini
# === Skill Cap Scrolls Mod ===
# Абсолютный максимум общего Skill Cap при использовании свитков (69600 = 6960.0)
MaxTotalSkillCap=69600

# Шансы выпадения свитков расширения общего капа (0.015 = 1.5%, 0.35 = 35%)
RegularScrollDropChance=0.015
ParagonScrollDropChance=0.15
MiniBossScrollDropChance=0.10
BossScrollDropChance=0.35

# === Custom Power Scrolls (105-120 для новых навыков) ===
# Шансы выпадения свитков силы для кастомных умений
RegularPowerScrollDropChance=0.01
ParagonPowerScrollDropChance=0.10
MiniBossPowerScrollDropChance=0.07
BossPowerScrollDropChance=0.25
```

### Как работает генерация лута:
* **Смерть монстров (`SkillCapLootHook.cs`):** Автоматически срабатывает через событие `EventSink.CreatureDeath`. Обычные монстры с `Fame >= 1500` получают шанс `Regular*`; парагоны — `Paragon*`; мини-боссы (`Fame >= 15000`) — `MiniBoss*`; чемпионы/пирлессы (`BaseChampion`, `BasePeerless`) и монстры с `Fame >= 24000` — `Boss*`.
* **Уведомление:** при выпадении свитка игроку, нанёсшему больше всего урона, приходит сообщение в журнал.
* **Автоматическое включение в дроп:** Любой новый навык, добавленный в `CustomSkillName`, автоматически начинает попадать в генератор случайных свитков `CustomPowerScroll.CreateRandomScroll()`. Уровни свитка зависят от тира врага: обычные монстры — 70% на 105.0 и 30% на 110.0; мини-боссы и парагоны — 55% на 110.0, 35% на 115.0 и 10% на 120.0; боссы — 60% на 115.0 и 40% на 120.0.

---

## Пошаговая инструкция: как добавить новый кастомный навык

Для добавления нового умения (например, **«Мастерство щита» — `ShieldMastery`**) выполните 3 шага.

### Шаг 1. Зарегистрируйте навык в `CustomSkillSystem.cs`

1. Откройте файл `Scripts/Custom/CustomSkills/CustomSkillSystem.cs`.
2. Добавьте новое значение в перечисление `CustomSkillName` (присвойте ему следующий порядковый номер):

```csharp
public enum CustomSkillName
{
    RelicHunting = 0,   // Кладоискательство
    BossSlaying = 1,    // Охота на боссов
    IronWill = 2,       // Железная воля
    ShieldMastery = 3   // <-- Новый навык
}
```

3. В том же файле добавьте описание навыка в словарь `Registry`:

```csharp
public static readonly Dictionary<CustomSkillName, CustomSkillInfo> Registry = new Dictionary<CustomSkillName, CustomSkillInfo>
{
    // ... существующие навыки ...
    {
        CustomSkillName.ShieldMastery,
        new CustomSkillInfo(
            CustomSkillName.ShieldMastery,
            "Мастерство щита",
            "Увеличивает шанс блокирования ударов щитом до +15%."
        )
    }
};
```

*(Примечание: интерфейс `CustomSkillsGump.cs` и генератор свитков `CustomPowerScroll.cs` подхватят новый навык автоматически. Если навыков станет больше 4, увеличьте высоту фона в `CustomSkillsGump.cs` в строке `AddBackground(0, 0, 500, 340, 9270);` — добавляйте по `65` пикселей на каждый новый навык).*

---

### Шаг 2. Добавьте логику прокачки и эффект навыка

Выберите подходящее место для срабатывания навыка (в `CustomSkillEffects.cs`, `PlayerMobile.CustomSkills.cs` или в нужном скрипте предмета/магии):

#### Как проверять прокачку навыка (`CheckGain`):
Вызывайте `CustomSkillManager.CheckGain(игрок, CustomSkillName.ИмяНавыка, шансРоста)` при выполнении целевого действия:

```csharp
// Пример: шанс 5% (0.05) повысить навык при успешном парировании
CustomSkillManager.CheckGain(player, CustomSkillName.ShieldMastery, 0.05);
```
*Система сама проверит, стоит ли стрелка вверх (`Up`), не достигнут ли потолок (`100.0` или `120.0`) и хватает ли свободного места в общем `SkillsCap`.*

#### Как получить текущее значение навыка (`GetRawValue`):
Значение возвращается в десятых долях (`1000` = `100.0`, `1200` = `120.0`):

```csharp
int rawSkill = CustomSkillManager.GetRawValue(player, CustomSkillName.ShieldMastery);

if (rawSkill > 0)
{
    // Преобразуем в коэффициент от 0.0 до 1.0 (при 100.0)
    double factor = rawSkill / 1000.0;
    double bonusBlockChance = 0.15 * factor; // +15% при 100.0
}
```

---

### Шаг 3. (Опционально) Добавьте свойство для ГМов в `PlayerMobile.CustomSkills.cs`

Чтобы администраторы могли смотреть и менять новый навык через команду `[props` в игре, добавьте свойство в `PlayerMobile.CustomSkills.cs`:

```csharp
[CommandProperty(AccessLevel.GameMaster)]
public double SkillShieldMastery
{
    get { return CustomSkillManager.GetRawValue(this, CustomSkillName.ShieldMastery) / 10.0; }
    set { CustomSkillManager.SetRawValue(this, CustomSkillName.ShieldMastery, (int)(value * 10)); }
}
```

---

## Полезные команды администратора (GM)

* `[cskills` — открыть окно дополнительных навыков персонажа.
* `[SetCSkill <ИмяНавыка> <ЗначениеВДесятых>` — установить значение навыка (например: `[SetCSkill BossSlaying 1000` установит `100.0`).
* `[add SkillCapScroll <Бонус>` — создать свиток расширения общего капа (`5`, `10`, `15` или `20`).
* `[add CustomPowerScroll <ИмяНавыка> <ЗначениеВДесятых>` — создать свиток силы для кастомного навыка (например: `[add CustomPowerScroll RelicHunting 1200`).
