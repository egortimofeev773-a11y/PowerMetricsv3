# 📘 Подробное описание кода приложения PowerMetrics v3

## Дипломная работа — Справочное руководство по коду

> Этот документ содержит исчерпывающее описание архитектуры, структуры, каждого модуля
> и ключевых алгоритмов приложения **PowerMetrics v3** — системы комплексного финансового
> анализа предприятий, разработанной на платформе .NET 8 с использованием WPF.

---

## 📑 Содержание

1. [Общая информация о проекте](#1-общая-информация-о-проекте)
2. [Технологический стек](#2-технологический-стек)
3. [Архитектура приложения](#3-архитектура-приложения)
4. [Структура файлов проекта](#4-структура-файлов-проекта)
5. [Модель данных (Models)](#5-модель-данных-models)
6. [Слой данных — Database.cs](#6-слой-данных--daborcs)
7. [Бизнес-логика — FinancialService.cs](#7-бизнес-логика--financialservicecs)
8. [Сервис экспорта — ExportService.cs](#8-сервис-экспорта--exportservicecs)
9. [Локальные настройки — LocalSettings.cs](#9-локальные-настройки--localsettingscs)
10. [Точка входа — App.xaml / App.xaml.cs](#10-точка-входа--appxaml--appxamlcs)
11. [Окно авторизации — LoginWindow](#11-окно-авторизации--loginwindow)
12. [Главное окно — MainWindow](#12-главное-окно--mainwindow)
13. [Страницы приложения (Views)](#13-страницы-приложения-views)
14. [Конвертеры (Converters)](#14-конвертеры-converters)
15. [Тема оформления — PowerMetricsTheme.xaml](#15-тема-оформления--powermetricsthemexaml)
16. [Финансовые формулы — подробный разбор](#16-финансовые-формулы--подробный-разбор)
17. [Алгоритм сводного индекса](#17-алгоритм-сводного-индекса)
18. [Система ролей и разграничение доступа](#18-система-ролей-и-разграничение-доступа)
19. [Система аватаров](#19-система-аватаров)
20. [Навигация между страницами](#20-навигация-между-страницами)
21. [Анимации и визуальные эффекты](#21-анимации-и-визуальные-эффекты)
22. [Часто задаваемые вопросы (FAQ для защиты)](#22-часто-задаваемые-вопросы-faq-для-защиты)
23. [Мессенджер — MessengerPage](#23-мессенджер--messengerpage)
24. [Система онлайн-статуса (LastSeen)](#24-система-онлайн-статуса-lastseen)
25. [Журнал аудита — AuditLogPage](#25-журнал-аудита--auditlogpage)
26. [Ввод данных — DataEntryPage](#26-ввод-данных--dataentrypage)
27. [История отчётов — ReportsPage](#27-история-отчётов--reportspage)
28. [Динамический заголовок страницы](#28-динамический-заголовок-страницы)
29. [Профиль пользователя — расширенная версия](#29-профиль-пользователя--расширенная-версия)

---

## 1. Общая информация о проекте

**PowerMetrics v3** — десктопное WPF-приложение для комплексного финансового анализа
предприятий. Система предоставляет:

- **Расчёт 11 финансовых коэффициентов** (ликвидность, рентабельность, устойчивость,
  деловая активность, платёжеспособность)
- **Визуализацию данных** — карточки KPI, графики динамики, сравнительный анализ
- **Экспорт отчётов** в форматах PDF и Excel (с сохранением истории)
- **Прогнозирование** финансовых показателей
- **Ввод и редактирование** финансовых данных (DataEntryPage)
- **Управление пользователями** (админ-панель с CRUD-операциями)
- **Встроенный мессенджер** (чат между пользователями с вложениями и эмодзи)
- **Журнал аудита** — логирование всех действий пользователей
- **Информацию о предприятиях** группы
- **Систему аутентификации** с функцией «Запомнить меня» (DPAPI-шифрование)
- **Онлайн-статус** пользователей (LastSeen с heartbeat-таймером)

### Целевая платформа
- **.NET 8.0** (Long-Term Support)
- **Windows** (WPF — Windows Presentation Foundation)
- SDK-style проект (`Microsoft.NET.Sdk`)

---

## 2. Технологический стек

| Технология | Версия | Назначение |
|---|---|---|
| **.NET 8.0** | `net8.0-windows` | Целевая платформа (TFM) |
| **WPF** | встроен в .NET 8 | UI-фреймворк для десктопных приложений |
| **C# 12** | implicit | Язык программирования |
| **MaterialDesignInXAML** | 5.3.0 | Библиотека иконок и тем (Material Design 3) |
| **Microsoft.Data.Sqlite** | 10.0.3 | Поставщик SQLite для .NET |
| **QuestPDF** | 2024.12.3 | Генерация PDF-отчётов |
| **ClosedXML** | 0.104.2 | Генерация Excel-файлов (.xlsx) |
| **LiveCharts2** | 2.0.0-beta.7 | Библиотека графиков (SkiaSharp + WPF) |
| **XAML** | — | Язык разметки пользовательского интерфейса |
| **SQLite** | — | Встраиваемая реляционная СУБД |

### Почему именно эти технологии?

- **WPF** выбран потому, что это зрелый фреймворк Microsoft для создания
  десктопных приложений с богатым пользовательским интерфейсом, поддерживающий
  data binding, стилизацию, шаблоны и анимации.
- **SQLite** — лёгкая встраиваемая БД, не требующая установки сервера. Данные
  хранятся в одном файле `powermetrics.db` рядом с исполняемым файлом.
- **MaterialDesignInXAML** обеспечивает современный визуальный стиль с иконками
  Material Design (более 7000 иконок через `PackIcon`).
- **QuestPDF** — fluent-API библиотека для программной генерации PDF без шаблонов.
- **ClosedXML** — обёртка над OpenXML для удобной работы с Excel.

---

## 3. Архитектура приложения

Приложение использует архитектурный паттерн **Code-Behind** (логика размещена
непосредственно в файлах `.xaml.cs` соответствующих страниц).

```
┌─────────────────────────────────────────────────────┐
│                    PRESENTATION                      │
│  ┌──────────┐  ┌──────────┐  ┌──────────────────┐   │
│  │ LoginWin │  │ MainWin  │  │ Pages (Views/)   │   │
│  │ .xaml    │  │ .xaml    │  │ *.xaml + *.xaml.cs│   │
│  └──────────┘  └──────────┘  └──────────────────┘   │
├─────────────────────────────────────────────────────┤
│                  BUSINESS LOGIC                      │
│  ┌──────────────────┐  ┌────────────────────────┐   │
│  │ FinancialService │  │ ExportService          │   │
│  │ (11 KPI формул)  │  │ (PDF + Excel)          │   │
│  └──────────────────┘  └────────────────────────┘   │
├─────────────────────────────────────────────────────┤
│                     DATA LAYER                       │
│  ┌──────────────────┐  ┌────────────────────────┐   │
│  │ Database.cs      │  │ LocalSettings.cs       │   │
│  │ (SQLite, 5 табл.)│  │ (JSON + DPAPI)         │   │
│  └──────────────────┘  └────────────────────────┘   │
├─────────────────────────────────────────────────────┤
│                      MODELS                          │
│  ┌──────────────────┐  ┌────────────────────────┐   │
│  │ FinancialPeriod  │  │ IndicatorResult        │   │
│  │ ChatMessage      │  │ AuditLogEntry          │   │
│  │ ReportHistoryEntry│ │ Indicator              │   │
│  └──────────────────┘  └────────────────────────┘   │
└─────────────────────────────────────────────────────┘
```

### Слои:

1. **Presentation (UI)** — XAML-разметка + code-behind. Отвечает за отображение
   данных и взаимодействие с пользователем.
2. **Business Logic (Services)** — статические классы `FinancialService` и
   `ExportService`. Содержат формулы расчётов и логику экспорта.
3. **Data Layer** — класс `Database` (статический) инкапсулирует всё
   взаимодействие с SQLite через `Microsoft.Data.Sqlite`.
4. **Models** — POCO-классы (Plain Old CLR Objects), описывающие структуры
   данных: `FinancialPeriod`, `IndicatorResult`.

---

## 4. Структура файлов проекта

```
PowerMetricsv3/
├── App.xaml                          # Точка входа, ресурсы, тема
├── App.xaml.cs                       # Инициализация БД при старте
├── LoginWindow.xaml                  # Окно авторизации
├── LoginWindow.xaml.cs               # Логика авторизации
├── MainWindow.xaml                   # Главное окно (дашборд + сайдбар)
├── MainWindow.xaml.cs                # Навигация, KPI, аватар, анимации
│
├── Views/                            # Страницы приложения
│   ├── IndicatorsPage.xaml(.cs)      # Финансовые показатели (6 KPI-карт + таблица)
│   ├── IndicatorDetailWindow.xaml(.cs) # Всплывающее окно деталей показателей
│   ├── ReportsPage.xaml(.cs)         # Генерация отчётов (PDF/Excel) + история
│   ├── DynamicsPage.xaml(.cs)        # Динамика показателей (графики)
│   ├── ComparisonPage.xaml(.cs)      # Сравнение с нормативами
│   ├── TotalGragePage.xaml(.cs)      # Итоговая оценка (скоринг)
│   ├── ForecastingPage.xaml(.cs)     # Прогнозирование
│   ├── ProfilePage.xaml(.cs)         # Профиль пользователя (два блока + аватар)
│   ├── AdminPage.xaml(.cs)           # Админ-панель (CRUD пользователей)
│   ├── EnterprisesPage.xaml(.cs)     # Информация о предприятиях
│   ├── DataEntryPage.xaml(.cs)       # Ввод/редактирование финансовых данных
│   ├── AuditLogPage.xaml(.cs)        # Журнал аудита действий пользователей
│   ├── MessengerPage.xaml(.cs)       # Встроенный мессенджер (чат)
│   ├── FAQPage.xaml(.cs)             # Справка (карусель)
│   ├── HelpWindow.xaml(.cs)          # Окно помощи
│   └── RecoveryWindow.xaml(.cs)      # Восстановление пароля
│
├── Models/
│   ├── FinancialPeriod.cs            # Модель финансового периода
│   ├── IndicatorResult.cs            # Модель результата расчёта KPI
│   ├── Indicator.cs                  # Вспомогательная модель
│   ├── ChatMessage.cs                # Модель сообщения мессенджера
│   ├── AuditLogEntry.cs              # Модель записи журнала аудита
│   └── ReportHistoryEntry.cs         # Модель записи истории отчётов
│
├── Services/
│   ├── FinancialService.cs           # 11 KPI-формул + сводный индекс
│   ├── ExportService.cs              # Экспорт PDF (QuestPDF) + Excel (ClosedXML)
│   └── LocalSettings.cs             # Хранение «Запомнить меня» (DPAPI)
│
├── Data/
│   └── Database.cs                   # SQLite: таблицы, CRUD, seed-данные
│
├── Converters/
│   ├── SizeToRectConverter.cs        # Размер → Rect (для clip-масок)
│   ├── WidthToColumnsConverter.cs    # Ширина → кол-во колонок (адаптивность)
│   ├── ProgressValueToWidthConverter.cs  # Значение → ширина прогресс-бара
│   └── CardIconBackgroundConverter.cs    # Фон иконки карточки при наведении
│
├── Themes/
│   └── PowerMetricsTheme.xaml        # Все кастомные стили и кисти
│
├── Assets/Fonts/                     # Шрифты Inter и Material Symbols
│
├── Learn/                            # Папка с документацией (этот файл)
│   └── ProjectDocumentation.md
│
└── PowerMetricsv3.csproj             # Файл проекта (SDK-style)
```

---

## 5. Модель данных (Models)

### 5.1. FinancialPeriod — финансовый период

**Файл:** `Models/FinancialPeriod.cs`

Этот класс представляет **один строку данных** из таблицы `FinancialData` — то есть
финансовые показатели одного предприятия за один месяц.

```
Свойства:
├── Company          (string)  — название предприятия
├── Year             (int)     — год
├── Month            (int)     — месяц (1-12)
│
├── АКТИВ (левая сторона баланса):
│   ├── CurrentAssets       (double) — оборотные активы
│   ├── NonCurrentAssets    (double) — внеоборотные активы
│   ├── Inventories         (double) — запасы
│   ├── Receivables         (double) — дебиторская задолженность
│   └── Cash                (double) — денежные средства
│
├── ПАССИВ (правая сторона баланса):
│   ├── Equity              (double) — собственный капитал
│   ├── LongTermLiabilities (double) — долгосрочные обязательства
│   └── ShortTermLiabilities(double) — краткосрочные обязательства
│
├── ОТЧЁТ О ПРИБЫЛЯХ И УБЫТКАХ (ОПУ):
│   ├── Revenue             (double) — выручка
│   ├── CostOfGoodsSold     (double) — себестоимость
│   ├── OperatingExpenses   (double) — операционные расходы
│   └── NetProfit           (double) — чистая прибыль
│
└── ВЫЧИСЛЯЕМЫЕ (get-only properties):
    ├── TotalAssets      = CurrentAssets + NonCurrentAssets    (валюта баланса)
    ├── TotalLiabilities = LongTermLiabilities + ShortTermLiabilities
    ├── GrossProfit      = Revenue - CostOfGoodsSold          (валовая прибыль)
    ├── OperatingProfit  = GrossProfit - OperatingExpenses     (операционная прибыль)
    └── PeriodLabel      = "Январь 2023" (человекочитаемая метка)
```

**Важный момент:** Свойство `TotalAssets` вычисляется как
`CurrentAssets + NonCurrentAssets`. Это **валюта баланса** (Balance Sheet Total).
Она используется как знаменатель в формулах ROA, коэффициента автономии и др.

### 5.2. IndicatorResult — результат расчёта показателя

**Файл:** `Models/IndicatorResult.cs`

Этот класс — результат вычисления одного финансового коэффициента. Содержит
как само значение, так и его оценку (статус).

```
Свойства:
├── Name            (string) — название показателя
├── Formula         (string) — формула расчёта (текст)
├── Value           (double) — числовое значение
├── ValueText       (string) — форматированное значение для отображения
├── NormMin/NormMax (double) — диапазон нормы
├── NormText        (string) — текстовое представление нормы
├── Deviation       (double) — числовое отклонение от нормы
├── DeviationText   (string) — текст отклонения
├── ChangePercent   (double) — изменение vs предыдущий период (%)
├── ChangePercentText(string)
├── Status          (enum)   — Normal / Warning / Critical / NoData
├── StatusText      (string) — "В норме" / "Внимание" / "Ниже нормы"
└── StatusColor     (string) — HEX-цвет (#10B981 / #D3A417 / #FF6B6B)
```

**Перечисление IndicatorStatus:**
- `Normal` — значение в пределах нормы
- `Warning` — отклонение от нормы ≤ 25%
- `Critical` — отклонение от нормы > 25%
- `NoData` — данные отсутствуют

### 5.3. ChatMessage — сообщение мессенджера

**Файл:** `Models/ChatMessage.cs`

Модель одного сообщения во встроенном мессенджере.

```
Свойства:
├── Id        (int)      — первичный ключ
├── FromLogin (string)   — логин отправителя
├── ToLogin   (string)   — логин получателя
├── Text      (string)   — текст сообщения
├── Timestamp (DateTime) — дата и время отправки
├── IsRead    (bool)     — флаг прочтения
└── FilePath  (string)   — путь к прикреплённому файлу (пустая строка если нет)
```

### 5.4. AuditLogEntry — запись журнала аудита

**Файл:** `Models/AuditLogEntry.cs`

Модель записи в журнале аудита — фиксирует действия пользователей в системе.

```
Свойства:
├── Id        (int)      — первичный ключ
├── Timestamp (DateTime) — дата и время действия
├── UserLogin (string)   — логин пользователя, выполнившего действие
├── Action    (string)   — описание действия
├── Details   (string)   — дополнительные детали
└── Category  (string)   — категория: "Авторизация", "Админ", "Данные", "Система"
```

### 5.5. ReportHistoryEntry — запись истории отчётов

**Файл:** `Models/ReportHistoryEntry.cs`

Модель записи в истории сгенерированных отчётов.

```
Свойства:
├── Id              (int)      — первичный ключ
├── Timestamp       (DateTime) — дата и время генерации
├── Company         (string)   — название компании
├── ReportType      (string)   — тип отчёта (текст)
├── ReportTypeIndex (int)      — индекс типа отчёта
├── Period          (string)   — период отчёта
├── Format          (string)   — формат: "PDF" или "Excel"
├── Summary         (string)   — краткая сводка
└── FilePath        (string)   — путь к сгенерированному файлу
```

---

## 6. Слой данных — Database.cs

**Файл:** `Data/Database.cs`

Статический класс, инкапсулирующий **всю работу с базой данных SQLite**.

### 6.1. Подключение к БД

```csharp
private static readonly string DbPath =
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "powermetrics.db");
```

Файл БД создаётся рядом с `.exe`. Строка подключения формируется через
`SqliteConnectionStringBuilder` с режимом `ReadWriteCreate` — БД создаётся
автоматически при первом запуске.

### 6.2. Метод Initialize()

Вызывается **один раз** при старте приложения из `App.OnStartup()`.

**Выполняет:**
1. Создаёт таблицу `Users` (IF NOT EXISTS)
2. Добавляет колонку `AvatarPath` (ALTER TABLE, обёрнуто в try-catch — если
   колонка уже существует, исключение игнорируется)
3. Добавляет колонку `LastSeen` (аналогично через ALTER TABLE + try-catch)
4. Создаёт пользователя `admin/admin` (роль Administrator), если его нет
5. Создаёт таблицу `FinancialData` (IF NOT EXISTS)
6. Создаёт таблицу `AuditLog` (IF NOT EXISTS) — журнал аудита
7. Создаёт таблицу `ReportHistory` (IF NOT EXISTS) — история отчётов
8. Создаёт таблицу `Messages` (IF NOT EXISTS) — сообщения мессенджера
9. Добавляет колонку `FilePath` к `Messages` (для вложений)
10. Заполняет seed-данными три предприятия (по 12 месяцев каждое)

### 6.3. Таблица Users

```sql
CREATE TABLE IF NOT EXISTS Users (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    Login      TEXT NOT NULL UNIQUE,
    Password   TEXT NOT NULL,
    FullName   TEXT NOT NULL,
    Position   TEXT NOT NULL,
    Role       TEXT NOT NULL,           -- "Administrator", "Analyst", "Manager"
    IsActive   INTEGER NOT NULL DEFAULT 1,
    CreatedAt  TEXT NOT NULL,           -- ISO 8601 формат
    AvatarPath TEXT NOT NULL DEFAULT '',-- добавлено через ALTER TABLE
    LastSeen   TEXT NOT NULL DEFAULT '' -- добавлено через ALTER TABLE (ISO 8601)
);
```

### 6.4. Таблица FinancialData

```sql
CREATE TABLE IF NOT EXISTS FinancialData (
    Id                   INTEGER PRIMARY KEY AUTOINCREMENT,
    Company              TEXT    NOT NULL,
    Year                 INTEGER NOT NULL,
    Month                INTEGER NOT NULL,
    CurrentAssets        REAL NOT NULL,
    NonCurrentAssets     REAL NOT NULL,
    Inventories          REAL NOT NULL,
    Receivables          REAL NOT NULL,
    Cash                 REAL NOT NULL,
    Equity               REAL NOT NULL,
    LongTermLiabilities  REAL NOT NULL,
    ShortTermLiabilities REAL NOT NULL,
    Revenue              REAL NOT NULL,
    CostOfGoodsSold      REAL NOT NULL,
    OperatingExpenses    REAL NOT NULL,
    NetProfit            REAL NOT NULL,
    UNIQUE(Company, Year, Month)   -- уникальный ключ: одна строка на компанию+год+месяц
);
```

### 6.5. Таблица AuditLog

```sql
CREATE TABLE IF NOT EXISTS AuditLog (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp TEXT    NOT NULL,
    UserLogin TEXT    NOT NULL,
    Category  TEXT    NOT NULL,     -- "Авторизация", "Админ", "Данные", "Система"
    Action    TEXT    NOT NULL,
    Details   TEXT    NOT NULL DEFAULT ''
);
```

Хранит **историю действий** пользователей: вход в систему, добавление/удаление
данных, административные операции. Используется страницей `AuditLogPage`.

### 6.6. Таблица ReportHistory

```sql
CREATE TABLE IF NOT EXISTS ReportHistory (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp       TEXT    NOT NULL,
    Company         TEXT    NOT NULL,
    ReportType      TEXT    NOT NULL,
    ReportTypeIndex INTEGER NOT NULL,
    Period          TEXT    NOT NULL,
    Format          TEXT    NOT NULL,     -- "PDF" или "Excel"
    Summary         TEXT    NOT NULL DEFAULT '',
    FilePath        TEXT    NOT NULL DEFAULT ''
);
```

Сохраняет **историю сгенерированных отчётов** — каждый экспорт в PDF или Excel
фиксируется. Позволяет просматривать ранее созданные отчёты на странице `ReportsPage`.

### 6.7. Таблица Messages

```sql
CREATE TABLE IF NOT EXISTS Messages (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    FromLogin TEXT    NOT NULL,
    ToLogin   TEXT    NOT NULL,
    Text      TEXT    NOT NULL,
    Timestamp TEXT    NOT NULL,
    IsRead    INTEGER NOT NULL DEFAULT 0,
    FilePath  TEXT    NOT NULL DEFAULT ''    -- путь к прикреплённому файлу
);
```

Хранит **сообщения мессенджера**. Колонка `FilePath` добавлена через `ALTER TABLE`
для поддержки вложений файлов и изображений.

### 6.8. Seed-данные (начальные данные)

Три предприятия, по 12 месяцев (январь–декабрь 2023):

| Предприятие | Характеристика | Особенности данных |
|---|---|---|
| ООО «ТехноПром» | Стабильное | Равномерный рост, все KPI в норме |
| АО «ЭнергоСеть» | С проблемами ликвидности | Крупные активы, но краткосрочные обязательства высоки |
| ООО «Монолит Строй» | Высокая ROE, слабая автономия | Высокая рентабельность, но много заёмного капитала |

Метод `SeedCompanyRows` проверяет наличие данных через `SELECT COUNT(1)` перед
вставкой, чтобы не дублировать seed при повторных запусках.

### 6.9. Основные методы

| Метод | Описание |
|---|---|
| `TryLogin(login, password)` | Проверка учётных данных (возвращает bool) |
| `GetUserInfo(login)` | Возвращает (FullName, Position, Role) как Nullable ValueTuple |
| `GetAllUsers()` | Список всех пользователей для админ-панели |
| `AddUser(...)` | Создание нового пользователя |
| `DeleteUser(id)` | Удаление пользователя по ID |
| `ToggleUserActive(id)` | Переключение статуса активности (SQL: CASE WHEN) |
| `GetCompanies()` | DISTINCT список компаний из FinancialData |
| `GetFinancialPeriods(company)` | Все периоды компании (отсортированы по дате) |
| `GetFinancialPeriod(company, year, month)` | Один конкретный период |
| `GetUserAvatar(login)` | Путь к аватару пользователя |
| `UpdateUserAvatar(login, path)` | Обновление пути аватара |
| `GetUserAvatarById(id)` | Аватар по ID (для админ-панели) |
| `AddFinancialPeriod(p)` | Добавление нового финансового периода (UPSERT) |
| `DeleteFinancialPeriod(company, year, month)` | Удаление финансового периода |
| `GetFinancialDataCount()` | Общее количество записей в FinancialData |

### 6.10. Методы аудита

| Метод | Описание |
|---|---|
| `LogAction(userLogin, category, action, details)` | Записать действие в журнал аудита |
| `GetAuditLogs(limit, offset, category, user, dateFrom, dateTo)` | Получить записи с фильтрацией |
| `GetAuditLogStats()` | Статистика: всего, сегодня, уникальных пользователей |
| `GetAuditLogUsers()` | DISTINCT список пользователей, имеющих записи в журнале |
| `ClearAuditLog()` | Полная очистка журнала аудита |

### 6.11. Методы истории отчётов

| Метод | Описание |
|---|---|
| `SaveReportHistory(entry)` | Сохранить запись о сгенерированном отчёте |
| `GetReportHistory(limit)` | Получить историю отчётов (до `limit` записей) |
| `ClearReportHistory()` | Очистка истории отчётов |

### 6.12. Методы мессенджера

| Метод | Описание |
|---|---|
| `SendMessage(from, to, text, filePath?)` | Отправить сообщение (с опциональным файлом) |
| `GetMessages(login1, login2, limit)` | Получить историю переписки между двумя пользователями |
| `MarkMessagesAsRead(from, to)` | Пометить сообщения как прочитанные |
| `UpdateMessageText(messageId, newText)` | Редактирование текста сообщения |
| `DeleteMessage(messageId)` | Удаление сообщения |
| `GetUnreadCount(login, fromLogin?)` | Количество непрочитанных сообщений |
| `GetConversations(login)` | Список диалогов (с последним сообщением, временем, непрочитанными) |

### 6.13. Методы онлайн-статуса

| Метод | Описание |
|---|---|
| `UpdateLastSeen(login)` | Обновить время последнего посещения (текущий момент) |
| `GetLastSeen(login)` | Получить время последнего посещения (DateTime?) |

**Паттерн подключения:** Каждый публичный метод создаёт собственное подключение
через `using var connection = new SqliteConnection(ConnectionString)`. Это
гарантирует корректное закрытие соединения и предотвращает утечки ресурсов.
Применяется паттерн **connection-per-call**.

**Параметризованные запросы:** Все SQL-запросы используют параметры (`$login`,
`$password` и т.д.) вместо конкатенации строк. Это защита от **SQL-инъекций**.

---

## 7. Бизнес-логика — FinancialService.cs

**Файл:** `Services/FinancialService.cs`

Статический класс, содержащий **все формулы расчёта финансовых коэффициентов**.

### 7.1. Индивидуальные коэффициенты (11 штук)

Каждый коэффициент реализован как **статический метод**, принимающий `FinancialPeriod`:

| # | Метод | Формула | Что показывает |
|---|---|---|---|
| 1 | `CurrentLiquidityRatio` | ОА / КО | Способность покрыть краткосрочные обязательства оборотными активами |
| 2 | `QuickLiquidityRatio` | (ОА − Запасы) / КО | То же, но без учёта запасов (более строгий) |
| 3 | `AbsoluteLiquidityRatio` | ДС / КО | Покрытие обязательств только деньгами |
| 4 | `ROA` | ЧП / Активы | Рентабельность активов (сколько прибыли на рубль активов) |
| 5 | `ROE` | ЧП / СК | Рентабельность собственного капитала |
| 6 | `ROS` | ЧП / Выручка | Рентабельность продаж |
| 7 | `AutonomyRatio` | СК / Валюта баланса | Доля собственного капитала в активах |
| 8 | `FinancialLeverage` | (ДО + КО) / СК | Соотношение заёмного и собственного капитала |
| 9 | `OwnWorkingCapitalRatio` | (СК − ВнА) / ОА | Обеспеченность собственными оборотными средствами |
| 10 | `AssetTurnover` | Выручка / Активы | Скорость оборота активов |
| 11 | `ReceivablesDays` | (Дебиторка / Выручка) × 30 | Среднее время оплаты в днях |
| — | `SolvencyRatio` | (СК + ДО) / Активы | Платёжеспособность |

**Сокращения:** ОА = оборотные активы, КО = краткосрочные обязательства,
ДС = денежные средства, ЧП = чистая прибыль, СК = собственный капитал,
ДО = долгосрочные обязательства, ВнА = внеоборотные активы.

### 7.2. Метод SafeDiv

```csharp
private static double SafeDiv(double a, double b) => b != 0 ? a / b : 0;
```

**Назначение:** Безопасное деление с защитой от `DivideByZeroException`.
Используется во всех формулах.

### 7.3. Метод CalculateAll

Центральный метод, вычисляющий **все 11 коэффициентов** за один вызов.

**Сигнатура:**
```csharp
public static List<IndicatorResult> CalculateAll(
    FinancialPeriod current,
    FinancialPeriod? previous = null)
```

**Логика:**
1. Для каждого показателя вызывает соответствующую формулу
2. Передаёт результат в `BuildResult` вместе с нормативным диапазоном
3. Если передан `previous` — вычисляет изменение vs предыдущий период

### 7.4. Метод BuildResult — оценка показателя

Это ключевой метод, который:
1. Форматирует числовое значение в текст
2. Формирует текст нормы (≥, ≤ или диапазон)
3. **Определяет статус** (Normal / Warning / Critical):
   - Если значение попадает в `[normMin, normMax]` → **Normal**
   - Иначе вычисляет **относительное отклонение**: `|value - closest| / closest`
   - Если отклонение > 25% → **Critical**, иначе → **Warning**
4. Вычисляет процент изменения vs предыдущий период

**Параметр `invertDeviation`:** Для некоторых показателей (леверидж, оборачиваемость
дебиторки) отклонение инвертировано — чем меньше значение, тем лучше.

### 7.5. Сводный индекс — CalculateOverallIndex

```csharp
public static double CalculateOverallIndex(List<IndicatorResult> indicators)
```

**Алгоритм:**
- Каждый показатель со статусом Normal получает **100 баллов**
- Warning → **55 баллов**
- Critical → **15 баллов**
- Итого: `(набранные баллы / максимальные баллы) × 100`

**Пример:** Если из 11 показателей 8 в норме, 2 с предупреждением, 1 критический:
```
(8×100 + 2×55 + 1×15) / (11×100) × 100 = (800+110+15)/1100 × 100 = 84.1
```

### 7.6. Вспомогательные методы

```csharp
GetOverallStatus(index)  → "Устойчивое" / "Удовлетворительное" / "Неустойчивое" / "Критическое"
GetRiskLevel(index)      → "Низкий" / "Средний" / "Повышенный" / "Высокий"
```

Используют `switch expression` — современный C# 12 синтаксис.

---

## 8. Сервис экспорта — ExportService.cs

**Файл:** `Services/ExportService.cs`

### 8.1. ExportPdf

Использует библиотеку **QuestPDF** с fluent-API:

```csharp
Document.Create(doc => {
    doc.Page(page => {
        page.Header()...    // заголовок с названием компании и периодом
        page.Content()...   // таблица KPI + заключение
        page.Footer()...    // нумерация страниц
    });
}).GeneratePdf(path);
```

**Структура PDF:**
- Заголовок: название отчёта, компания, период, дата
- Сводка: общий индекс, статус, уровень риска
- Таблица: 6 колонок (Показатель, Значение, Норма, Отклонение, Статус, Δ%)
- Заключение: количество показателей по статусам

**Лицензия:** `QuestPDF.Settings.License = LicenseType.Community` — бесплатная
версия для проектов с доходом < $1M.

### 8.2. ExportExcel

Использует **ClosedXML**:

```csharp
using var wb = new XLWorkbook();
var ws = wb.AddWorksheet("Отчёт");
// ... заполнение ячеек ...
wb.SaveAs(path);
```

**Структура Excel:**
- Строки 1-5: метаинформация
- Строка 7: заголовок таблицы (синий фон, белый текст)
- Строки 8+: данные с чередующейся заливкой
- Итоговый блок: заключение

### 8.3. Куда сохраняются файлы

```csharp
string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
string folder = Path.Combine(docs, "PowerMetrics", "Exports");
Directory.CreateDirectory(folder);
```

Файлы сохраняются в `Мои документы/PowerMetrics/Exports/` с именем вида:
`ТехноПром_Полный_отчёт_20231215_143022.pdf`

---

## 9. Локальные настройки — LocalSettings.cs

**Файл:** `Services/LocalSettings.cs`

Реализует функцию **«Запомнить меня»** в окне авторизации.

### Хранение данных

Настройки сохраняются в JSON-файл `user.settings.json` рядом с исполняемым файлом:

```json
{
    "SavedLogin": "admin",
    "SavedPasswordProtected": "AQAAANCMnd8BFdERjH...",
    "RememberMe": true
}
```

### Защита пароля — DPAPI

Пароль **не хранится в открытом виде**. Используется **Data Protection API (DPAPI)**
— встроенный механизм Windows для шифрования данных привязанно к текущему
пользователю ОС:

```csharp
// Шифрование
var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);

// Дешифрование
var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
```

**DataProtectionScope.CurrentUser** означает, что расшифровать данные может только
тот пользователь Windows, который их зашифровал.

### Сериализация

Используется `System.Text.Json`:
```csharp
var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(FilePath, json);
```

---

## 10. Точка входа — App.xaml / App.xaml.cs

### App.xaml

Определяет:
1. `StartupUri="LoginWindow.xaml"` — первое окно при запуске
2. **Словари ресурсов** (ResourceDictionary):
   - `MaterialDesign3.Defaults.xaml` — базовые стили Material Design 3
   - `BundledTheme` — тёмная тема с DeepPurple/Indigo
   - `Themes/PowerMetricsTheme.xaml` — кастомные стили проекта
3. **Глобальные кисти** (Brushes):
   - `PmBackgroundDarkBrush` (#0F0E1A) — основной фон
   - `PmSurfaceDarkBrush` (#1E1B2E) — фон карточек
   - `PmPrimaryBrush` (#8B5CF6) — основной акцентный цвет (фиолетовый)
   - `PmTextPrimaryBrush` (White) — основной текст
   - И другие

### App.xaml.cs

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    Database.Initialize();  // Создаёт БД, таблицы и seed-данные
}
```

**OnStartup** вызывается до отображения любого окна. Здесь инициализируется БД.

---

## 11. Окно авторизации — LoginWindow

### Функциональность:
- Ввод логина и пароля
- Кнопка «Показать/Скрыть пароль» (переключение `PasswordBox` ↔ `TextBox`)
- Чекбокс «Запомнить меня» (сохранение через `LocalSettings` + DPAPI)
- Валидация: проверка на пустые поля, затем `Database.TryLogin()`
- Кнопка «Восстановление пароля» → открывает `RecoveryWindow`

### Навигация после входа:
```csharp
var main = new MainWindow();
main.CurrentLogin = login;          // передаём логин в главное окно
main.WindowState = WindowState.Maximized;
main.Show();
Close();                            // закрываем окно авторизации
```

---

## 12. Главное окно — MainWindow

**Файлы:** `MainWindow.xaml` + `MainWindow.xaml.cs`

Это **центральный хаб** приложения. Содержит:

### 12.1. Custom Title Bar

Строка 48px вверху с:
- Кнопка «Меню» (☰) — сворачивает/разворачивает сайдбар
- Логотип «PowerMetrics»
- Кнопки управления окном: Свернуть, Развернуть, Закрыть
- `WindowStyle="None"` — стандартный заголовок Windows скрыт

### 12.2. Сайдбар

**Анимированный** — при клике на «Меню» расширяется с 72px до 240px:
```csharp
private const double SidebarCollapsedWidth = 72.0;
private const double SidebarExpandedWidth = 240.0;
```

**Анимации:**
- `DoubleAnimation` по ширине (220ms, CubicEase)
- Метки (TextBlock): анимация Opacity (0→1) и TranslateTransform (X: 10→0)

**Пункты меню:**
- 🏠 Главная (всегда видна)
- 👤 Профиль (всегда видна)
- 💬 Сообщения (всегда видна)
- ❓ Справка (всегда видна)
- 🛡 Админ-панель (только для Administrator)
- 🏢 Предприятия (только для Administrator)
- 🚪 Выход (внизу сайдбара)

### 12.3. Динамический заголовок страницы

В хедере (title bar) отображается название текущей страницы. Обновляется
автоматически при навигации через метод `UpdateHeaderTitle(Page page)`:

```csharp
private void UpdateHeaderTitle(Page page)
{
    HeaderPageTitle.Text = page switch
    {
        ProfilePage        => "Профиль",
        IndicatorsPage     => "Финансовые показатели",
        ReportsPage        => "Отчёты",
        DynamicsPage       => "Динамика",
        ComparisonPage     => "Сравнение с нормативами",
        TotalGragePage     => "Итоговая оценка",
        ForecastingPage    => "Прогнозирование",
        AdminPage          => "Админ-панель",
        EnterprisesPage    => "Предприятия",
        DataEntryPage      => "Ввод данных",
        AuditLogPage       => "Журнал аудита",
        MessengerPage      => "Сообщения",
        FAQPage            => "Справка",
        _                  => "Главная"
    };
}
```

При возврате на главную (дашборд) заголовок сбрасывается на **«Главная»**.

### 12.4. Система онлайн-статуса (Heartbeat)

`MainWindow` содержит `DispatcherTimer` с интервалом **30 секунд**, который
периодически вызывает `Database.UpdateLastSeen(CurrentLogin)`. Это позволяет
отслеживать, когда пользователь последний раз был в системе:

```csharp
_lastSeenTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
_lastSeenTimer.Tick += (_, _) => Database.UpdateLastSeen(CurrentLogin);
_lastSeenTimer.Start();
Database.UpdateLastSeen(CurrentLogin);  // сразу при входе
```

### 12.5. Дашборд (главный экран)

Содержит:
1. **Заголовок** с аватаром пользователя
2. **Сводная карточка** — индекс, статус, риск, compliance, рекомендация,
   круговой прогресс-бар (SVG arc)
3. **6 модульных карточек** — навигация к функциональным страницам

### 12.6. Круговой прогресс-бар (DrawProgressArc)

Один из самых сложных визуальных элементов. Рисует **дугу SVG-пути**:

```csharp
private void DrawProgressArc(double percent)
```

**Алгоритм:**
1. Вычисляет радиус = `(размер / 2) - (толщина_линии / 2)`
2. Начальная точка — верхний центр (12 часов)
3. Угол = `percent / 100 × 360°`
4. Конечная точка вычисляется через `cos(θ)` и `sin(θ)`
5. Если угол > 180° → `isLargeArc = true` (флаг SVG)
6. Если percent ≥ 100 → рисует полный `EllipseGeometry`
7. Использует `StreamGeometry` с `ArcTo` для построения дуги

**Анимация:** Значение анимируется от 0 до target через `DoubleAnimation` (900ms).
Каждый кадр вызывается `OnProgressPercentChanged` → `DrawProgressArc`.

### 12.7. Frame-навигация

```csharp
private void ContentFrameNavigate(Page page)
{
    MainScroll.Visibility = Visibility.Collapsed;   // скрываем дашборд
    ContentFrame.Visibility = Visibility.Visible;    // показываем фрейм
    ContentFrame.Navigate(page);                     // загружаем страницу
}
```

При нажатии «Главная» — обратная операция: фрейм скрывается, скролл показывается.

---

## 13. Страницы приложения (Views)

### 13.1. IndicatorsPage — Финансовые показатели

**Главная аналитическая страница.** Содержит:
- Фильтры: ComboBox «Компания» и «Период»
- 6 KPI-карточек (ликвидность, устойчивость, ROE, деловая активность,
  платёжеспособность, оборачиваемость)
- Детальная таблица из 11 показателей (генерируется в code-behind)
- Сводный блок с круговым индексом
- Кнопка «Подробнее» → открывает `IndicatorDetailWindow`

### 13.2. IndicatorDetailWindow — Детали показателей

Модальное окно (`Window`), отображающее:
- Hero-блок с общим индексом и статусом
- Карточки-статусы (Normal/Warning/Critical)
- Карточки для каждого из 11 показателей с подробным описанием

### 13.3. ReportsPage — Отчёты

- Выбор компании и периода
- Выбор типа отчёта
- Кнопки «Скачать PDF» и «Скачать Excel»
- Вызывает `ExportService.ExportPdf()` / `ExportService.ExportExcel()`
- Открывает папку с файлом через `Process.Start`
- **История отчётов** — таблица ранее сгенерированных отчётов (`ReportHistory`)
- Каждый экспорт автоматически сохраняется в историю

### 13.4. DynamicsPage — Динамика

- Графики (LiveCharts2) изменения показателей во времени
- Выбор компании и показателя

### 13.5. ComparisonPage — Сравнение с нормативами

- Сравнение KPI-значений с нормативными диапазонами
- Визуальные индикаторы отклонений
- Карточки аналитики

### 13.6. TotalGragePage — Итоговая оценка

- Скоринг финансового состояния
- KPI-карточки с цветовой индикацией
- Сводная таблица

### 13.7. ForecastingPage — Прогнозирование

- Прогноз финансовых показателей на будущие периоды
- Панель аналитики с выводами

### 13.8. ProfilePage — Профиль

Полностью переработанная страница профиля с **двухколоночным** верхним блоком:

**Левая карточка (аватар + основная информация):**
- Круглый аватар 96×96 с градиентным фоном и инициалами
- Кнопка смены аватара (камера-overlay) в правом нижнем углу
- ФИО пользователя (22px, жирный)
- Должность (иконка EmailOutline) и роль (иконка Domain)
- Зелёный бейдж «Последняя активность» с текущей датой/временем

**Правая карточка (детальная информация):**
- Заголовок «Детальная информация» с иконкой
- Сетка 3×2 с шестью полями:
  - Логин (DetailLogin)
  - Роль в системе (DetailRole, фиолетовый цвет)
  - Дата регистрации (DetailCreatedAt)
  - Статус аккаунта (DetailStatus + цветная точка: зелёный/красный)
  - Должность (DetailPosition)
  - Последний вход (DetailLastSeen из `Database.GetLastSeen`)

**Статистические блоки (три карточки с цветными бордюрами):**
- Количество анализов (фиолетовый бордюр #8B5CF6)
- Количество отчётов (бирюзовый бордюр #06B6D4)
- Последний анализ (серый бордюр #6B7280)

**Секция «Мои компании»:**
- `UniformGrid` с карточками компаний, сгенерированными в code-behind
- Каждая карточка: название, кол-во периодов, последний период, индекс со статус-бейджем

### 13.9. AdminPage — Админ-панель

**Доступна только администраторам.**

Содержит:
- 3 статистические карточки (всего, активных, новых за месяц)
- Форма добавления пользователя (логин, пароль, ФИО, должность, роль)
- Таблица пользователей с фильтрами (Все/Активные/Заблокированные)
- Для каждого пользователя: аватар, данные, бейдж роли, кнопки действий

### 13.10. EnterprisesPage — Предприятия

**Доступна только администраторам.**

Отображает карточки для каждого из 3 предприятий:
- Hero-заголовок с логотипом и статусом
- Чипы (год основания, сотрудники, выручка, правовая форма)
- Руководство (генеральный, финансовый, технический директора)
- Контакты (телефон, email, сайт)
- Адрес и реквизиты (ИНН/КПП, ОГРН)
- Банковские реквизиты
- Описание деятельности

### 13.11. FAQPage — Справка

Карусель с вопросами и ответами по работе приложения.

### 13.12. DataEntryPage — Ввод данных

Страница для **добавления и удаления финансовых данных** в систему.

- Выбор компании (существующей или ввод новой) и периода (год + месяц)
- Форма с 13 полями финансовых показателей (активы, пассивы, ОПУ)
- Кнопка «Сохранить» → `Database.AddFinancialPeriod()` (UPSERT)
- Кнопка «Удалить период» → `Database.DeleteFinancialPeriod()`
- Статистические блоки: общее количество записей, количество компаний
- Все действия логируются в `AuditLog`

### 13.13. AuditLogPage — Журнал аудита

Страница просмотра **истории действий** всех пользователей в системе.

- Три статистические карточки (всего записей, за сегодня, уникальных пользователей)
- Фильтры: категория (Авторизация/Админ/Данные/Система), пользователь, период дат
- Таблица записей, сгенерированная в code-behind с цветными бейджами категорий:
  - Авторизация → фиолетовый
  - Админ → розовый
  - Данные → синий
  - Система → зелёный
- Кнопка «Очистить журнал»

### 13.14. MessengerPage — Мессенджер

**Полноценный встроенный мессенджер** с трёхпанельной структурой:

**Левая панель (список диалогов):**
- Список всех бесед с последним сообщением, временем и бейджем непрочитанных
- Аватары собеседников с зелёным индикатором онлайн-статуса
- Кнопка «Новый чат» — диалог выбора пользователя

**Центральная панель (чат):**
- Заголовок с аватаром, именем и статусом «онлайн»/«был(а) ... назад»
- Область сообщений со ScrollViewer и автопрокруткой
- Пузыри сообщений: исходящие (градиент фиолетовый) справа, входящие (тёмный) слева
- Поле ввода с кнопками: эмодзи (😀), вложение файла (📎), отправка (→)
- DispatcherTimer обновляет чат каждые **5 секунд**

**Правая панель (информация о собеседнике):**
- Большой аватар собеседника
- ФИО, роль, должность
- Статус онлайн

**Дополнительные возможности:**
- Вложение файлов: копирование в `MessengerFiles/`, ссылка в сообщении
- Встроенный просмотр изображений (PNG, JPG, GIF, BMP, WEBP) — превью в пузыре
- Полноэкранный лайтбокс при клике на изображение (оверлей с ZIndex=100)
- Клик на аватар открывает лайтбокс аватара
- Панель эмодзи с 60 символами
- Контекстное меню (правый клик на сообщении): Копировать / Редактировать / Удалить

---

## 14. Конвертеры (Converters)

В WPF **конвертеры** — это классы, реализующие `IValueConverter` или
`IMultiValueConverter`. Они преобразуют данные из одного формата в другой
в привязках (Binding).

### 14.1. SizeToRectConverter (IMultiValueConverter)

**Назначение:** Преобразует `ActualWidth` и `ActualHeight` элемента в `Rect`.

```csharp
// Вход: [width, height] → Выход: new Rect(0, 0, width, height)
```

**Применение:** Используется для `RectangleGeometry.Rect` в `Border.Clip` —
это нужно, чтобы содержимое карточки обрезалось по закруглённым углам.

**Зачем это нужно в WPF?** В отличие от CSS `overflow: hidden`, в WPF `Border`
с `CornerRadius` **не обрезает** дочерние элементы автоматически. Поэтому нужно
задавать `Clip` через `RectangleGeometry` с радиусами закругления.

### 14.2. WidthToColumnsConverter (IValueConverter)

**Назначение:** Определяет количество колонок `UniformGrid` в зависимости от
ширины контейнера.

```
width < 700px  → 1 колонка
width < 1100px → 2 колонки
width ≥ 1100px → 3 колонки
```

**Применение:** Адаптивная сетка KPI-карточек на IndicatorsPage.

### 14.3. ProgressValueToWidthConverter (IMultiValueConverter)

**Назначение:** Вычисляет ширину прогресс-бара.

```csharp
// Вход: [value, maximum, totalWidth] → Выход: totalWidth × (value / maximum)
```

### 14.4. CardIconBackgroundConverter (IMultiValueConverter)

**Назначение:** Возвращает фон иконки карточки модуля в зависимости от того,
наведена ли мышь.

```
Вход: [BorderBrush, IsMouseOver]
→ Hover:  полупрозрачный цвет бордюра (alpha 0x22)
→ Normal: очень прозрачный оттенок (alpha 0x12)
```

---

## 15. Тема оформления — PowerMetricsTheme.xaml

**Файл:** `Themes/PowerMetricsTheme.xaml`

Содержит все **кастомные стили** приложения.

### 15.1. Эффекты (Effects)

| Ключ | Описание |
|---|---|
| `PmShadowSoft` | Мягкая тень (BlurRadius=10) |
| `PmGlowPrimary` | Яркое свечение (фиолетовое, Opacity=0.35) |
| `PmGlowPrimarySoft` | Мягкое свечение (Opacity=0.22) |

Все эффекты имеют `x:Shared="False"` — это значит, что каждый элемент получает
свой экземпляр эффекта (иначе WPF выдаст ошибку «immutable target»).

### 15.2. Стили

| Ключ | TargetType | Описание |
|---|---|---|
| `PmTitleH1` | TextBlock | Заголовок H1 (24px, Bold, White) |
| `PmSubtitle` | TextBlock | Подзаголовок (13px, #9CA3AF) |
| `PmSectionHeader` | TextBlock | Заголовок секции (18px, Bold) |
| `PmSmallLabel` | TextBlock | Маленькая метка (10px, SemiBold) |
| `PmCardText` | TextBlock | Текст карточки с ClearType |
| `GlassPanelStyle` | Border | Стеклянная панель (glass-morphism) |
| `GlassCardStyle` | Border | Карточка модуля (с hover-анимацией) |
| `PmIconButton` | Button | Иконочная кнопка (сайдбар/тулбар) |
| `PmPrimaryGradientButton` | Button | Градиентная кнопка (фиолетовая) |
| `PmTag` | Border | Тег/бейдж |
| `CardIconWrapper` | Border | Обёртка иконки в карточке |
| `PmRiskIconWrapper` | Border | Иконка риска (красный фон) |
| `PmForecastCard` | Border | Карточка прогноза |

### 15.3. GlassCardStyle — подробнее

Стиль карточки модуля на главном экране. Особенности:
- `RenderTransform` с `ScaleTransform` + `TranslateTransform` (для анимаций)
- Trigger `IsMouseOver=True`:
  - Меняет `BorderBrush` на `PmPrimaryBrush` (фиолетовый)
  - Добавляет `PmGlowPrimarySoft` эффект свечения
- `Cursor="Hand"` — курсор-рука при наведении

---

## 16. Финансовые формулы — подробный разбор

### 16.1. Коэффициент текущей ликвидности

```
К_тл = Оборотные активы / Краткосрочные обязательства
```

**Норма:** 1.5 – 2.5

**Смысл:** Показывает, сколько рублей оборотных активов приходится на рубль
краткосрочных обязательств. Если К_тл < 1, предприятие не способно погасить
текущие долги за счёт оборотных средств.

**Пример (ТехноПром, декабрь 2023):**
```
К_тл = 61500 / 31000 = 1.98 → В норме ✅
```

### 16.2. Коэффициент быстрой ликвидности

```
К_бл = (Оборотные активы − Запасы) / Краткосрочные обязательства
```

**Норма:** ≥ 0.8

**Смысл:** Более строгий, чем К_тл. Исключает запасы, которые могут быть
неликвидными (трудно быстро продать).

### 16.3. Рентабельность активов (ROA)

```
ROA = Чистая прибыль / Валюта баланса × 100%
```

**Норма:** ≥ 5%

**Смысл:** Сколько копеек чистой прибыли приносит каждый рубль, вложенный
в активы предприятия.

### 16.4. Рентабельность собственного капитала (ROE)

```
ROE = Чистая прибыль / Собственный капитал × 100%
```

**Норма:** ≥ 10%

**Смысл:** Доходность для владельцев. Показывает эффективность использования
собственных средств.

### 16.5. Рентабельность продаж (ROS)

```
ROS = Чистая прибыль / Выручка × 100%
```

**Норма:** ≥ 12%

**Смысл:** Какая доля выручки остаётся в виде чистой прибыли.

### 16.6. Коэффициент автономии

```
К_авт = Собственный капитал / Валюта баланса
```

**Норма:** 0.5 – 0.8

**Смысл:** Доля собственных средств в общей структуре финансирования.
Чем выше — тем меньше зависимость от заёмного капитала.

### 16.7. Финансовый леверидж

```
Леверидж = (Долгосрочные обязательства + Краткосрочные обязательства) / Собственный капитал
```

**Норма:** ≤ 1.5

**Смысл:** Сколько рублей заёмного капитала приходится на рубль собственного.
**Инвертированная оценка** — чем меньше, тем лучше.

### 16.8. Обеспеченность собственными средствами

```
К_осс = (Собственный капитал − Внеоборотные активы) / Оборотные активы
```

**Норма:** ≥ 0.1

**Смысл:** Какая часть оборотных активов финансируется за счёт собственных средств.
Если < 0, значит даже часть внеоборотных активов покрывается заёмными средствами.

### 16.9. Оборачиваемость активов

```
К_оа = Выручка / Валюта баланса
```

**Норма:** ≥ 0.5

**Смысл:** Сколько раз за период активы «обернулись» через выручку. Показывает
интенсивность использования активов.

### 16.10. Оборачиваемость дебиторской задолженности

```
Дни = (Дебиторская задолженность / Выручка) × 30
```

**Норма:** ≤ 30 дней

**Смысл:** Среднее время, за которое покупатели оплачивают счета. Чем больше
дней — тем больше «замороженных» средств.

### 16.11. Коэффициент платёжеспособности

```
К_пл = (Собственный капитал + Долгосрочные обязательства) / Валюта баланса
```

**Норма:** ≥ 0.7

**Смысл:** Доля «стабильного» финансирования (собственные + долгосрочные) в
общей структуре. Показывает способность обслуживать долгосрочные обязательства.

---

## 17. Алгоритм сводного индекса

Индекс финансового здоровья — **скоринговая модель**, реализованная в
`CalculateOverallIndex`:

```
Индекс = Σ(баллы за каждый показатель) / (количество показателей × 100) × 100
```

**Весовая шкала:**

| Статус показателя | Баллы |
|---|---|
| Normal (в норме) | 100 |
| Warning (внимание) | 55 |
| Critical (критический) | 15 |

**Шкала оценки:**

| Индекс | Статус | Уровень риска |
|---|---|---|
| ≥ 80 | Устойчивое состояние | Низкий |
| 60–79 | Удовлетворительное | Средний |
| 40–59 | Неустойчивое | Повышенный |
| < 40 | Критическое | Высокий |

---

## 18. Система ролей и разграничение доступа

### Роли в системе

| Роль | Значение в БД | Доступ |
|---|---|---|
| Администратор | `"Administrator"` | Полный доступ + Админ-панель + Предприятия |
| Аналитик | `"Analyst"` | Все аналитические страницы |
| Менеджер | `"Manager"` | Все аналитические страницы |

### Реализация

В `MainWindow.xaml` элементы для администраторов имеют `Visibility="Collapsed"`:

```xml
<Border x:Name="AdminSeparator" Visibility="Collapsed" />
<StackPanel x:Name="AdminSidebarItem" Visibility="Collapsed">...</StackPanel>
<StackPanel x:Name="EnterprisesSidebarItem" Visibility="Collapsed">...</StackPanel>
```

В `PopulateUserInfo()`:
```csharp
if (role == "Administrator")
{
    AdminSeparator.Visibility = Visibility.Visible;
    AdminSidebarItem.Visibility = Visibility.Visible;
    EnterprisesSidebarItem.Visibility = Visibility.Visible;
}
```

---

## 19. Система аватаров

### Проблема

В WPF `Border` с `CornerRadius` **не обрезает** дочерний элемент `Image`.
Поэтому стандартный подход не работает для круглых аватаров.

### Решение — Ellipse + ImageBrush

```xml
<Ellipse Width="50" Height="50">
    <Ellipse.Fill>
        <ImageBrush ImageSource="..." Stretch="UniformToFill" />
    </Ellipse.Fill>
</Ellipse>
```

`Ellipse` гарантированно имеет круглую/овальную форму, а `ImageBrush` как
`Fill` обрезает изображение по контуру эллипса.

### Места использования

1. **ProfilePage** — большой аватар (92×92) с overlay-кнопкой смены
2. **MainWindow** — дашборд (50×50)
3. **AdminPage** — строки пользователей (32×32)
4. **MessengerPage** — список диалогов (42×42) + панель собеседника (80×80)
5. **MessengerPage** — пузыри сообщений (для аватара отправителя)

### Загрузка изображения

```csharp
var bitmap = new BitmapImage();
bitmap.BeginInit();
bitmap.CacheOption = BitmapCacheOption.OnLoad;  // загрузить сразу, не блокировать файл
bitmap.UriSource = new Uri(avatarPath, UriKind.Absolute);
bitmap.EndInit();
bitmap.Freeze();  // заморозить для thread-safety
```

**Freeze()** — делает объект неизменяемым и потокобезопасным. Это оптимизация
WPF для объектов, которые не будут меняться.

---

## 20. Навигация между страницами

### Паттерн Frame-навигации

Приложение использует `Frame` (элемент WPF) для отображения страниц (`Page`)
внутри главного окна. Это **SPA-подобная** навигация (Single Page Application).

```
MainWindow
├── MainScroll (дашборд) — Visibility: Visible/Collapsed
└── ContentFrame (страницы) — Visibility: Collapsed/Visible
```

**При переходе на страницу:**
1. `MainScroll.Visibility = Collapsed` (скрываем дашборд)
2. `ContentFrame.Visibility = Visible` (показываем фрейм)
3. `ContentFrame.Navigate(new SomePage())` (загружаем страницу)

**При возврате на главную:**
1. `ContentFrame.Content = null` + `Collapsed`
2. `MainScroll.Visibility = Visible`

### Маршрутизация

Реализована через текстовое сравнение лейбла в `SidebarLabel_Click`:

```csharp
if (label == "Профиль")  → new ProfilePage()
if (label == "Справка")  → new FAQPage()
if (label == "Админ-панель") → new AdminPage()
...
```

И через обработчики кликов карточек:
```csharp
Card1_Click → new IndicatorsPage()
Card2_Click → new ReportsPage()
Card3_Click → new DynamicsPage()
...
```

### SidebarButton_Click — хитрость

Когда кликают на иконку (Button), а не на текст (TextBlock), нужно найти
соседний TextBlock с тем же лейблом:

```csharp
// Поднимаемся по Visual Tree до StackPanel
// Ищем дочерний TextBlock с Tag="SidebarLabel"
// Вызываем SidebarLabel_Click(textBlock, null)
```

---

## 21. Анимации и визуальные эффекты

### 21.1. Анимация сайдбара

```csharp
var widthAnim = new DoubleAnimation(targetWidth, TimeSpan.FromMilliseconds(220))
{
    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
};
SidebarBorder.BeginAnimation(WidthProperty, widthAnim);
```

**CubicEase** — кубическая функция смягчения, придаёт анимации естественность.
**EaseInOut** — замедление в начале и в конце.

### 21.2. Glass-morphism (стеклянный эффект)

Достигается комбинацией:
- Полупрозрачный фон: `#B31E1B2E` (альфа = B3 ≈ 70%)
- Тонкая полупрозрачная граница: `#0DFFFFFF`
- Закруглённые углы: `CornerRadius="18"`
- Размытый фоновый эллипс (glow): `BlurEffect Radius="90"`

### 21.3. Свечение при наведении

```xml
<Trigger Property="IsMouseOver" Value="True">
    <Setter Property="Effect" Value="{DynamicResource PmGlowPrimarySoft}"/>
</Trigger>
```

`PmGlowPrimarySoft` — `DropShadowEffect` с `ShadowDepth="0"` (тень прямо под
элементом, создавая эффект свечения).

### 21.4. Круговой прогресс-бар

Использует `StreamGeometry` и `ArcTo` для рисования дуги окружности.
Анимируется через `DependencyProperty` + `DoubleAnimation`.

---

## 22. Часто задаваемые вопросы (FAQ для защиты)

### ❓ Почему выбран WPF, а не WinForms или Web?

WPF предоставляет:
- **XAML** — декларативный язык разметки для сложных интерфейсов
- **Data Binding** — привязка данных к UI
- **Стилизация и шаблоны** — переиспользуемые стили
- **Анимации** — встроенная система анимаций
- **Векторная графика** — чёткий рендеринг на любом DPI
- **Resolution independence** — автоматическое масштабирование

### ❓ Почему не MVVM?

Для дипломного проекта Code-Behind подход обеспечивает:
- Более низкий порог входа
- Прямой доступ к UI-элементам
- Меньший объём кода (нет необходимости в RelayCommand, ViewModelBase и т.д.)
- Достаточен для текущего масштаба приложения

### ❓ Как защищены пароли?

1. **В БД** — пароли хранятся в открытом виде (для учебного проекта)
2. **В LocalSettings** (функция «Запомнить меня») — пароль шифруется через
   **DPAPI** (`ProtectedData.Protect`) с привязкой к текущему пользователю Windows

### ❓ Что такое параметризованные SQL-запросы?

Вместо конкатенации:
```csharp
// ❌ ПЛОХО — уязвимо к SQL-инъекции
cmd.CommandText = $"SELECT * FROM Users WHERE Login='{login}'";
```

Используются параметры:
```csharp
// ✅ ХОРОШО — безопасно
cmd.CommandText = "SELECT * FROM Users WHERE Login = $login";
cmd.Parameters.AddWithValue("$login", login);
```

### ❓ Что означает `using var`?

Это **using declaration** (C# 8+). Объект будет автоматически вызван `Dispose()`
в конце текущей области видимости. Аналог классического `using (var x = ...) { }`,
но без дополнительных скобок.

### ❓ Что такое `=>` в свойствах?

Expression-bodied members (C# 6+):
```csharp
public double TotalAssets => CurrentAssets + NonCurrentAssets;
// Эквивалентно:
public double TotalAssets { get { return CurrentAssets + NonCurrentAssets; } }
```

### ❓ Что такое `switch expression`?

Новый синтаксис C# 8+:
```csharp
string status = index switch
{
    >= 80 => "Устойчивое",
    >= 60 => "Удовлетворительное",
    >= 40 => "Неустойчивое",
    _     => "Критическое"
};
```

### ❓ Зачем `Freeze()` для BitmapImage?

`Freeze()` делает объект **неизменяемым** и **потокобезопасным**. В WPF это
важно, потому что UI-поток и поток рендеринга работают параллельно. Замороженные
объекты не требуют проверки изменений, что повышает производительность.

### ❓ Что такое DependencyProperty?

Расширенная система свойств WPF. В отличие от обычных C# свойств,
DependencyProperty поддерживают:
- **Data Binding** — привязка к другим свойствам
- **Анимацию** — анимация значений через `BeginAnimation`
- **Наследование** — наследование значений от родительских элементов
- **Значения по умолчанию** — через `PropertyMetadata`
- **Callback** — вызов метода при изменении (`OnProgressPercentChanged`)

Пример в проекте:
```csharp
public static readonly DependencyProperty ProgressPercentProperty =
    DependencyProperty.Register(
        nameof(ProgressPercent),
        typeof(double),
        typeof(MainWindow),
        new PropertyMetadata(0.0, OnProgressPercentChanged));
```

### ❓ Как работает адаптивность интерфейса?

Через `WidthToColumnsConverter`:
```
Ширина < 700px  → 1 колонка
Ширина < 1100px → 2 колонки
Ширина ≥ 1100px → 3 колонки
```

Привязка: `UniformGrid.Columns` привязан к `ContentWrapper.ActualWidth`
через конвертер.

### ❓ Что такое Raw String Literal (`"""`)?

Новый синтаксис C# 11+ для многострочных строк без экранирования:
```csharp
cmd.CommandText =
"""
SELECT * FROM Users
WHERE Login = $login
  AND IsActive = 1;
""";
```

### ❓ Как работает экспорт в PDF?

QuestPDF использует fluent-API:
```csharp
Document.Create(doc => {
    doc.Page(page => {
        page.Size(PageSizes.A4);
        page.Header()...
        page.Content()...
        page.Footer()...
    });
}).GeneratePdf(path);
```

Это декларативный подход — описываем **что** хотим видеть, а не **как** рисовать.

### ❓ Что такое Visual Tree в WPF?

Это иерархия визуальных элементов. Каждый UI-элемент может содержать дочерние:

```
Window
└── Grid
    └── Border
        └── StackPanel
            ├── Button
            └── TextBlock
```

`FindVisualChildren<T>()` — рекурсивный обход этого дерева для поиска элементов
определённого типа (используется для анимации лейблов сайдбара).

### ❓ Что такое NuGet-пакеты?

Это менеджер пакетов для .NET (аналог npm для JavaScript). Зависимости
описаны в `.csproj`:

```xml
<PackageReference Include="MaterialDesignThemes" Version="5.3.0" />
<PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.3" />
```

При сборке проекта NuGet автоматически скачивает и подключает библиотеки.

### ❓ Что такое SDK-style проект?

Современный формат `.csproj` (с .NET Core / .NET 5+):
```xml
<Project Sdk="Microsoft.NET.Sdk">
```

Отличия от старого формата:
- Автоматическое включение файлов (не нужно перечислять каждый `.cs`)
- `ImplicitUsings` — автоматический импорт стандартных пространств имён
- `Nullable` — включение nullable reference types
- Более компактный и читаемый

---

> **Совет для защиты:** Преподаватели часто спрашивают про выбор технологий,
> архитектуру, базу данных и конкретные формулы. Убедитесь, что вы можете
> объяснить каждую формулу из раздела 16 своими словами, а также обосновать
> выбор SQLite, WPF и паттерна Code-Behind.

---

## 23. Мессенджер — MessengerPage

### 23.1. Архитектура мессенджера

Мессенджер реализован на странице `MessengerPage` как **трёхпанельная** структура
(аналог Telegram/WhatsApp для десктопа):

```
┌───────────────────┬──────────────────────────────┬──────────────────┐
│  Список диалогов  │         Область чата          │  Инфо о контакте │
│  (240px fixed)    │       (растягивается)         │  (260px fixed)   │
│                   │                               │                  │
│  Аватар + имя     │  Пузыри сообщений             │  Большой аватар  │
│  Последнее сообщ. │  (исходящие / входящие)       │  ФИО, роль       │
│  Время + бейдж    │                               │  Статус онлайн   │
│                   │  ──────────────────            │                  │
│                   │  [😀] [📎] [Текст...] [→]     │                  │
└───────────────────┴──────────────────────────────┴──────────────────┘
```

### 23.2. Ключевые технические решения

**Автообновление чата:**
```csharp
_refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
_refreshTimer.Tick += (_, _) => RefreshCurrentChat();
_refreshTimer.Start();
```

**Градиент исходящих сообщений:**
```csharp
private static Brush CreateOutgoingGradient()
{
    var brush = new LinearGradientBrush
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 1)
    };
    brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x59, 0x0D, 0xF2), 0));
    brush.GradientStops.Add(new GradientStop(Color.FromRgb(0x6D, 0x28, 0xD9), 1));
    brush.Freeze();
    return brush;
}
```

**Определение типа файла (изображение):**
```csharp
private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp" };

private static bool IsImageFile(string path)
    => !string.IsNullOrEmpty(path) && ImageExtensions.Contains(Path.GetExtension(path));
```

### 23.3. Вложение файлов

Файлы прикрепляются через кнопку «📎» (скрепка):
1. `OpenFileDialog` — пользователь выбирает файл
2. Файл копируется в папку `MessengerFiles/` рядом с `.exe`
3. Путь сохраняется в колонку `FilePath` таблицы Messages
4. В чате отображается:
   - **Изображения** → превью внутри пузыря (200×200 max) с кликом для лайтбокса
   - **Другие файлы** → карточка с иконкой папки и именем файла (клик → `Process.Start`)

### 23.4. Панель эмодзи

60 эмодзи в `WrapPanel` внутри `Popup`. При клике на эмодзи он добавляется
в текстовое поле ввода. Панель открывается/закрывается кнопкой «😀».

### 23.5. Контекстное меню сообщений

Правый клик на пузыре сообщения открывает `ContextMenu` с тремя действиями:

| Действие | Реализация |
|---|---|
| **Копировать** | `Clipboard.SetText(text)` |
| **Редактировать** | Модальный диалог → `Database.UpdateMessageText(id, newText)` |
| **Удалить** | `MessageBox` с подтверждением → `Database.DeleteMessage(id)` |

Редактирование и удаление доступны **только для собственных сообщений**.

### 23.6. Просмотр изображений (Лайтбокс)

При клике на изображение в чате открывается **полноэкранный оверлей**:
- `Grid` с `ZIndex=100` и полупрозрачным чёрным фоном (#CC000000)
- Изображение по центру с `MaxWidth=1200` и `MaxHeight=800`
- Кнопка закрытия (✕) в правом верхнем углу
- Клик на фон или кнопку закрытия скрывает лайтбокс
- Поддержка прозрачности PNG (через `Stretch="Uniform"`)

---

## 24. Система онлайн-статуса (LastSeen)

### Реализация

Колонка `LastSeen` (TEXT, ISO 8601) добавлена в таблицу `Users` через
`ALTER TABLE`. Обновляется двумя механизмами:

1. **Heartbeat в MainWindow** — `DispatcherTimer` каждые 30 секунд вызывает
   `Database.UpdateLastSeen(login)`
2. **При входе** — `Database.UpdateLastSeen()` вызывается сразу при открытии
   `MainWindow`

### Отображение

- **MessengerPage** — в заголовке чата и на панели контакта:
  - «онлайн» (зелёный) — если `LastSeen` < 2 минут назад
  - «был(а) X мин. назад» — если < 60 минут
  - «был(а) X ч. назад» — если < 24 часов
  - «был(а) дд.ММ в HH:mm» — если больше суток
- **ProfilePage** — поле «Последний вход» в детальной информации

---

## 25. Журнал аудита — AuditLogPage

### 25.1. Логирование действий

Метод `Database.LogAction()` вызывается из разных частей приложения:

| Категория | Где вызывается | Примеры действий |
|---|---|---|
| Авторизация | `LoginWindow` | Вход в систему, неудачная попытка |
| Админ | `AdminPage` | Добавление/удаление пользователя, блокировка |
| Данные | `DataEntryPage` | Добавление/удаление финансового периода |
| Система | `ReportsPage` | Генерация отчёта |

### 25.2. Интерфейс AuditLogPage

- **Статистика** — три карточки: всего записей, за сегодня, уникальных пользователей
- **Фильтры** — категория, пользователь (ComboBox), период дат (DatePicker)
- **Таблица** — строки с цветными бейджами категорий и деталями действий
- **Цветовое кодирование категорий:**
  - Авторизация → фиолетовый (#A78BFA)
  - Админ → розовый (#FB7185)
  - Данные → синий (#60A5FA)
  - Система → зелёный (#34D399)

---

## 26. Ввод данных — DataEntryPage

Страница позволяет вносить и редактировать финансовые данные предприятий.

### 26.1. Форма ввода

- **Компания** — ComboBox + текстовое поле для новой компании
- **Год** — числовое поле
- **Месяц** — ComboBox с русскими названиями месяцев
- **13 числовых полей** — все поля модели `FinancialPeriod`:
  - Оборотные активы, внеоборотные активы, запасы, дебиторка, денежные средства
  - Собственный капитал, долгосрочные обязательства, краткосрочные обязательства
  - Выручка, себестоимость, операционные расходы, чистая прибыль

### 26.2. Операции

- **Сохранение** — `Database.AddFinancialPeriod()` с UPSERT-семантикой
  (INSERT OR REPLACE). Если период уже существует — данные перезаписываются
- **Удаление** — `Database.DeleteFinancialPeriod()` с подтверждением
- Все действия записываются в журнал аудита

---

## 27. История отчётов — ReportsPage

Страница отчётов дополнена **секцией истории** — под формой генерации
отображается таблица ранее созданных отчётов.

### 27.1. Сохранение

При каждом экспорте в PDF или Excel вызывается `Database.SaveReportHistory()`,
который записывает: компанию, тип отчёта, период, формат, путь к файлу
и краткую сводку (индекс + статус).

### 27.2. Отображение

- Таблица с колонками: дата, компания, тип, период, формат
- Файл можно открыть из истории (если он ещё существует на диске)
- Кнопка «Очистить историю»

---

## 28. Динамический заголовок страницы

В хедере `MainWindow` (рядом с логотипом) отображается название текущей страницы.

### Реализация

1. В `MainWindow.xaml` добавлен `TextBlock` с `x:Name="HeaderPageTitle"`
2. Метод `UpdateHeaderTitle(Page page)` использует **switch expression** для
   определения заголовка по типу страницы
3. Вызывается из `ContentFrameNavigate()` при каждой навигации
4. При возврате на дашборд — сбрасывается на «Главная»

Поддерживается **13 типов страниц** с русскоязычными заголовками.

---

## 29. Профиль пользователя — расширенная версия

### 29.1. Двухколоночная верхняя панель

Вместо одного блока профиль теперь содержит два блока:

```
┌────────────────────────────────────┬────────────────────────────────────┐
│  АВАТАР + ОСНОВНАЯ ИНФОРМАЦИЯ      │  ДЕТАЛЬНАЯ ИНФОРМАЦИЯ              │
│                                    │                                    │
│  [🟣 Аватар 96×96]  ФИО (22px)    │  📋 Детальная информация          │
│  [📷]                Должность     │                                    │
│                      Роль          │  Логин         Роль в системе     │
│  🟢 Последняя активность: ...     │  Дата рег.     Статус аккаунта    │
│                                    │  Должность     Последний вход     │
└────────────────────────────────────┴────────────────────────────────────┘
```

### 29.2. Детальная информация

Правый блок содержит **6 полей** в сетке 3×2:

| Поле | Источник данных |
|---|---|
| Логин | `CurrentLogin` |
| Роль в системе | `Database.GetUserInfo()` → Role (локализовано) |
| Дата регистрации | `Database.GetAllUsers()` → CreatedAt |
| Статус аккаунта | `IsActive` → «Активен» (зелёный) / «Заблокирован» (красный) |
| Должность | `Database.GetUserInfo()` → Position |
| Последний вход | `Database.GetLastSeen(login)` |

### 29.3. Аватар с overlay-кнопкой

Кнопка смены аватара выполнена как круглая **иконка камеры** в правом нижнем
углу аватара (30×30, полупрозрачный фон с бордюром #8B5CF6). При клике
открывается `OpenFileDialog`, файл копируется в `avatars/`, путь сохраняется
в БД и аватар обновляется и в `ProfilePage`, и в `MainWindow` (дашборд).
