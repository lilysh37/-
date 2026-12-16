USE [master];
GO

IF DB_ID(N'KipiaChecks') IS NOT NULL
BEGIN
    DROP DATABASE [KipiaChecks];
END
GO

CREATE DATABASE [KipiaChecks];
GO

USE [KipiaChecks];
GO


CREATE TABLE dbo.Roles (
    RoleId   int IDENTITY(1,1) NOT NULL,
    RoleName nvarchar(50)      NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY CLUSTERED (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

CREATE TABLE dbo.Users (
    UserId     int IDENTITY(1,1) NOT NULL,
    LastName   nvarchar(100)     NOT NULL,
    FirstName  nvarchar(100)     NOT NULL,
    MiddleName nvarchar(100)     NULL,
    Login      nvarchar(50)      NOT NULL,
    RoleId     int               NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId),
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId)
        REFERENCES dbo.Roles (RoleId)
        ON DELETE NO ACTION ON UPDATE NO ACTION
);
GO

CREATE TABLE dbo.Categories (
    CategoryId   int IDENTITY(1,1) NOT NULL,
    CategoryName nvarchar(100)     NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY CLUSTERED (CategoryId),
    CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName)
);
GO

-- Приборы (модели: КМ2, ТМ5, БТ3...)
CREATE TABLE dbo.Devices (
    DeviceId   int IDENTITY(1,1) NOT NULL,
    CategoryId int               NOT NULL,
    Model      nvarchar(150)     NOT NULL,
    CONSTRAINT PK_Devices PRIMARY KEY CLUSTERED (DeviceId),
    CONSTRAINT UQ_Devices_Model UNIQUE (Model),
    CONSTRAINT FK_Devices_Categories FOREIGN KEY (CategoryId)
        REFERENCES dbo.Categories (CategoryId)
        ON DELETE NO ACTION ON UPDATE NO ACTION
);
GO

-- Исполнения (предел + класс + резьба + шток/диаметр)
CREATE TABLE dbo.Variants (
    VariantId        int IDENTITY(1,1) NOT NULL,
    DeviceId         int               NOT NULL,
    MeasurementRange nvarchar(100)     NULL,
    AccuracyClass    decimal(5,2)      NULL,
    ThreadType       nvarchar(100)     NULL,
    StemLengthMm     int               NULL,
    StemDiameterMm   int               NULL,
    CONSTRAINT PK_Variants PRIMARY KEY CLUSTERED (VariantId),
    CONSTRAINT FK_Variants_Devices FOREIGN KEY (DeviceId)
        REFERENCES dbo.Devices (DeviceId)
        ON DELETE CASCADE ON UPDATE NO ACTION,
    CONSTRAINT CK_Variants_AccuracyClass CHECK (AccuracyClass IS NULL OR AccuracyClass > 0),
    CONSTRAINT CK_Variants_StemLength CHECK (StemLengthMm IS NULL OR StemLengthMm > 0),
    CONSTRAINT CK_Variants_StemDiameter CHECK (StemDiameterMm IS NULL OR StemDiameterMm > 0)
);
GO

-- Защита от дублирования исполнений
CREATE UNIQUE NONCLUSTERED INDEX UX_Variants_Params
    ON dbo.Variants (DeviceId, MeasurementRange, AccuracyClass, ThreadType, StemLengthMm, StemDiameterMm);
GO

CREATE TABLE dbo.Objects (
    ObjectId       int IDENTITY(1,1) NOT NULL,
    EnterpriseName nvarchar(200)     NOT NULL,
    Address        nvarchar(300)     NOT NULL,
    CONSTRAINT PK_Objects PRIMARY KEY CLUSTERED (ObjectId),
    CONSTRAINT UQ_Objects_Address UNIQUE (Address)
);
GO

-- Экземпляры (зав. № + объект + место + сроки)
CREATE TABLE dbo.Instances (
    InstanceId          int IDENTITY(1,1) NOT NULL,
    VariantId           int               NOT NULL,
    ObjectId            int               NOT NULL,
    SerialNumber        nvarchar(50)      NULL,
    InstallPlace        nvarchar(200)     NULL,
    LastCheckDate       date              NULL,
    CheckIntervalMonths int               NOT NULL CONSTRAINT DF_Instances_Interval DEFAULT (12),
    NextCheckDate       date              NULL,
    CONSTRAINT PK_Instances PRIMARY KEY CLUSTERED (InstanceId),
    CONSTRAINT FK_Instances_Variants FOREIGN KEY (VariantId)
        REFERENCES dbo.Variants (VariantId)
        ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Instances_Objects FOREIGN KEY (ObjectId)
        REFERENCES dbo.Objects (ObjectId)
        ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT CK_Instances_Interval CHECK (CheckIntervalMonths > 0),
    CONSTRAINT CK_Instances_Dates CHECK (
        NextCheckDate IS NULL OR LastCheckDate IS NULL OR NextCheckDate >= LastCheckDate
    )
);
GO

-- Защита от дублирования серийных номеров
CREATE UNIQUE NONCLUSTERED INDEX UX_Instances_Serial_Object
    ON dbo.Instances (SerialNumber, ObjectId)
    WHERE SerialNumber IS NOT NULL;
GO


CREATE TABLE dbo.Requests (
    RequestId   int IDENTITY(1,1) NOT NULL,
    RequestDate date              NOT NULL CONSTRAINT DF_Requests_Date DEFAULT (CAST(SYSDATETIME() AS date)),
    UserId      int               NOT NULL,
    ObjectId    int               NOT NULL,
    CONSTRAINT PK_Requests PRIMARY KEY CLUSTERED (RequestId),
    CONSTRAINT FK_Requests_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
        ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_Requests_Objects FOREIGN KEY (ObjectId)
        REFERENCES dbo.Objects (ObjectId)
        ON DELETE NO ACTION ON UPDATE NO ACTION
);
GO

CREATE TABLE dbo.RequestItems (
    RequestItemId int IDENTITY(1,1) NOT NULL,
    RequestId     int               NOT NULL,
    InstanceId    int               NOT NULL,
    Note          nvarchar(300)     NULL,
    CONSTRAINT PK_RequestItems PRIMARY KEY CLUSTERED (RequestItemId),
    CONSTRAINT FK_RequestItems_Requests FOREIGN KEY (RequestId)
        REFERENCES dbo.Requests (RequestId)
        ON DELETE CASCADE ON UPDATE NO ACTION,
    CONSTRAINT FK_RequestItems_Instances FOREIGN KEY (InstanceId)
        REFERENCES dbo.Instances (InstanceId)
        ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT UQ_RequestItems_Request_Instance UNIQUE (RequestId, InstanceId)
);
GO

-- История проверок (для отката дат при удалении заявки/позиции)
CREATE TABLE dbo.CheckHistory (
    HistoryId         int IDENTITY(1,1) NOT NULL,
    InstanceId        int               NOT NULL,
    RequestId         int               NULL,
    PrevLastCheckDate date              NULL,
    PrevNextCheckDate date              NULL,
    NewLastCheckDate  date              NULL,
    NewNextCheckDate  date              NULL,
    ChangedAt         datetime2(0)      NOT NULL CONSTRAINT DF_CheckHistory_ChangedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT PK_CheckHistory PRIMARY KEY CLUSTERED (HistoryId),
    CONSTRAINT FK_CheckHistory_Instances FOREIGN KEY (InstanceId)
        REFERENCES dbo.Instances (InstanceId)
        ON DELETE NO ACTION ON UPDATE NO ACTION,
    CONSTRAINT FK_CheckHistory_Requests FOREIGN KEY (RequestId)
        REFERENCES dbo.Requests (RequestId)
        ON DELETE SET NULL ON UPDATE NO ACTION
);
GO


SET IDENTITY_INSERT dbo.Roles ON;
INSERT dbo.Roles (RoleId, RoleName) VALUES
    (1, N'Администратор'),
    (2, N'Менеджер'),
    (3, N'Пользователь');
SET IDENTITY_INSERT dbo.Roles OFF;
GO

SET IDENTITY_INSERT dbo.Users ON;
INSERT dbo.Users (UserId, LastName, FirstName, MiddleName, Login, RoleId) VALUES
    (1,  N'Мальков',   N'Максим',  N'Юрьевич',      N'mmalkov',     1),
    (2,  N'Бурлаков',  N'Сергей',  N'Юрьевич',      N'sburlakov',   1),
    (3,  N'Суворов',   N'Алексей', N'Николаевич',   N'asuvorov',    2),
    (4,  N'Иванова',   N'Ольга',   N'Петровна',     N'oivanova',    2),
    (5,  N'Петров',    N'Дмитрий', N'Сергеевич',    N'dpetrov',     2),
    (6,  N'Сидорова',  N'Анна',    N'Игоревна',     N'asidorova',   3),
    (7,  N'Кузнецов',  N'Павел',   N'Андреевич',    N'pkuznetsov',  3),
    (8,  N'Смирнова',  N'Елена',   N'Владимировна', N'esmirnova',   3),
    (9,  N'Попов',     N'Артём',   N'Максимович',   N'apopov',      3),
    (10, N'Васильева', N'Татьяна', N'Юрьевна',      N'tvasileva',   3),
    (11, N'Соколов',   N'Роман',   N'Олегович',     N'rsokolov',    3),
    (12, N'Михайлова', N'Ирина',   N'Сергеевна',    N'imikhailova', 3),
    (13, N'Новиков',   N'Никита',  N'Денисович',    N'nnovikov',    3),
    (14, N'Фёдорова',  N'Юлия',    N'Александровна',N'yfedorova',   3),
    (15, N'Морозов',   N'Сергей',  N'Павлович',     N'smorozov',    3);
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Напоромеры'),
    (2, N'Манометры'),
    (3, N'Термометры'),
    (4, N'Сигнализаторы');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

-- Приборы (модели)
SET IDENTITY_INSERT dbo.Devices ON;
INSERT dbo.Devices (DeviceId, CategoryId, Model) VALUES
    (1,  1, N'КМ2'),
    (2,  1, N'НМ'),
    (3,  1, N'ФТ'),
    (4,  2, N'ТМ5'),
    (5,  2, N'ЭКМ'),
    (6,  2, N'EN 837-1'),
    (7,  3, N'БТ3'),
    (8,  3, N'БТ5'),
    (9,  3, N'ТБф'),
    (10, 4, N'СТГ-1 (БКС)'),
    (11, 4, N'СТГ-1 (БД)'),
    (12, 4, N'Seitron RGDCO0MP1'),
    (13, 4, N'Seitron RGDME5MP1');
SET IDENTITY_INSERT dbo.Devices OFF;
GO

-- Исполнения
-- У сигнализаторов MeasurementRange = NULL (предел не указан)
SET IDENTITY_INSERT dbo.Variants ON;
INSERT dbo.Variants (VariantId, DeviceId, MeasurementRange, AccuracyClass, ThreadType, StemLengthMm, StemDiameterMm) VALUES
    -- КМ2
    (1,  1,  N'0-60 кПа',    1.50, N'G1/2, радиальный',    NULL, NULL),
    (2,  1,  N'0-10 кПа',    1.50, N'G1/2, радиальный',    NULL, NULL),
    (3,  1,  N'0-6 кПа',     1.50, N'М20х1,5, радиальный', NULL, NULL),
    -- НМ
    (4,  2,  N'0-6 кПа',     1.50, N'М20х1,5, радиальный', NULL, NULL),
    -- ФТ
    (5,  3,  N'0-10 кПа',    1.50, N'М20х1,5, осевой',     NULL, NULL),
    -- ТМ5
    (6,  4,  N'0-0,6 МПа',   1.50, N'G1/2, радиальный',    NULL, NULL),
    (7,  4,  N'0-0,6 МПа',   1.50, N'G1/2, осевой',        NULL, NULL),
    (8,  4,  N'0-0,4 МПа',   1.50, N'G1/2, осевой',        NULL, NULL),
    (9,  4,  N'0-1,0 МПа',   1.50, N'М20х1,5, осевой',     NULL, NULL),
    (10, 4,  N'0-6 кгс/см2', 1.50, N'М20х1,5, радиальный', NULL, NULL),
    -- ЭКМ
    (11, 5,  N'0-4 кгс/см2', 1.50, N'М20х1,5, радиальный', NULL, NULL),
    -- EN 837-1 (WIKA)
    (12, 6,  N'0-10 bar',    1.60, N'G1/2, радиальный',    NULL, NULL),
    (13, 6,  N'0-6 bar',     1.60, N'G1/2, радиальный',    NULL, NULL),
    -- БТ3
    (14, 7,  N'0-120 °C',    2.50, N'Осевой, вставной',    46,   6),
    (15, 7,  N'0-120 °C',    2.50, N'Осевой, вставной',    64,   6),
    (16, 7,  N'0-100 °C',    2.50, N'Осевой, вставной',    64,   6),
    -- БТ5
    (17, 8,  N'0-120 °C',    1.50, N'Осевой, вставной',    64,   6),
    (18, 8,  N'0-350 °C',    1.50, N'Радиальный, вставной',100,  6),
    -- ТБф
    (19, 9,  N'0-160 °C',    1.50, N'Осевой, вставной',    64,   6),
    -- СТГ-1 (БКС) — угарный газ
    (20, 10, NULL,           NULL, N'Без резьбы',          NULL, NULL),
    -- СТГ-1 (БД) — метан
    (21, 11, NULL,           NULL, N'Без резьбы',          NULL, NULL),
    -- Seitron RGDCO0MP1 — угарный газ
    (22, 12, NULL,           NULL, N'Без резьбы',          NULL, NULL),
    -- Seitron RGDME5MP1 — метан
    (23, 13, NULL,           NULL, N'Без резьбы',          NULL, NULL);
SET IDENTITY_INSERT dbo.Variants OFF;
GO

SET IDENTITY_INSERT dbo.Objects ON;
INSERT dbo.Objects (ObjectId, EnterpriseName, Address) VALUES
    (1,  N'ООО "Вектор"',              N'г. Иваново, ул. Суздальская, д.1 (ИФаКТ)'),
    (2,  N'ООО "Аркадия плюс"',        N'г. Иваново, ул. Московская, д.55'),
    (3,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, ул. Парижской Коммуны, д.51'),
    (4,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, ул. Парижской Коммуны, д.55'),
    (5,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, ул. Парижской Коммуны, д.57'),
    (6,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, ул. Генерала Горбатова, д.23'),
    (7,  N'ООО "Новый город"',         N'г. Иваново, ул. Революционная, д.36, к.2'),
    (8,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, м-он Самоцветы, д.1'),
    (9,  N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, м-он Самоцветы, д.3'),
    (10, N'ООО "Шеф-монтаж Иваново"',  N'г. Иваново, м-он Самоцветы, д.4'),
    (11, N'ООО "Газобетон"',           N'г. Иваново, пер. 1-й Подъельновский, д.24'),
    (12, N'ООО "Шеф-монтаж Иваново"',  N'г. Кохма, Reschke.Rus 1');
SET IDENTITY_INSERT dbo.Objects OFF;
GO

SET IDENTITY_INSERT dbo.Instances ON;
INSERT dbo.Instances (InstanceId, VariantId, ObjectId, SerialNumber, InstallPlace, LastCheckDate, CheckIntervalMonths, NextCheckDate) VALUES
    -- Объект 1: Вектор (ИФаКТ)
    (1,  1,  1,  N'001ШМ',      N'Ввод газа в котельную',           '2025-06-11', 12, '2026-06-10'),
    (2,  3,  1,  N'45ИЭК1',     N'Котел №1 (газ)',                  '2025-04-22', 12, '2026-04-21'),
    (3,  6,  1,  N'001ИФАКТ',   N'Котел №1 прямая',                 '2025-06-11', 24, '2027-06-10'),
    (4,  7,  1,  N'С2507788',   N'Котел №1 рециркуляция напор',     '2025-06-11', 24, '2027-06-10'),
    (5,  14, 1,  N'В1594665',   N'Котел №1 прямая (t°)',            '2025-06-11', 24, '2027-06-10'),
    (6,  18, 1,  N'003ИФАКТ',   N'Котел №1, t° уходящих газов',     '2025-06-11', 24, '2027-06-10'),
    (7,  20, 1,  N'236743',     N'Сигнализатор CO (котельная)',     '2025-03-04', 12, '2026-03-03'),
    (8,  21, 1,  N'238652',     N'Сигнализатор CH4 (котельная)',    '2025-03-04', 12, '2026-03-03'),
    -- Объект 2: Аркадия плюс (Московская 55)
    (9,  2,  2,  N'10124',      N'Основной ввод (врем.)',           '2024-12-11', 12, '2025-12-10'),
    (10, 5,  2,  N'218526',     N'Второй котел',                    '2024-12-11', 24, '2026-12-10'),
    (11, 6,  2,  N'001472',     N'ЦН От №1 всас',                   '2025-03-27', 24, '2027-03-26'),
    (12, 7,  2,  N'18002879595',N'ЦН От №1 напор',                  '2025-03-27', 24, '2027-03-26'),
    (13, 8,  2,  N'18002879100',N'Обратка ГВС',                     '2025-03-27', 24, '2027-03-26'),
    (14, 20, 2,  N'4582',       N'Сигнализатор CO',                 '2024-10-11', 12, '2025-10-10'),
    (15, 21, 2,  N'5251',       N'Сигнализатор CH4',                '2024-10-11', 12, '2025-10-10'),
    -- Объект 3: ПК-51
    (16, 1,  3,  N'00079816',   N'Ввод газа перед счетчиком',       '2025-04-22', 12, '2026-04-21'),
    (17, 1,  3,  N'00079815',   N'Ввод газа после счетчика',        '2025-04-22', 12, '2026-04-21'),
    (18, 3,  3,  N'45ИЭК1',     N'Котел №1 (газ)',                  '2025-04-22', 12, '2026-04-21'),
    (19, 4,  3,  N'00073642',   N'Котел №2 (газ)',                  '2025-04-22', 12, '2026-04-21'),
    (20, 6,  3,  N'00382413',   N'ТО №1 вх. ТН',                    '2025-04-22', 24, '2027-04-21'),
    (21, 7,  3,  N'В0152737',   N'ТО №1 вых. ТН',                   '2025-04-22', 24, '2027-04-21'),
    (22, 8,  3,  N'00382414',   N'ТО №1 вх. ГВС',                   '2025-04-22', 24, '2027-04-21'),
    (23, 14, 3,  N'01239254',   N'Котел №2, прямая',                '2025-04-22', 24, '2027-04-21'),
    (24, 14, 3,  N'01184647',   N'Котел №1, прямая',                '2025-04-22', 24, '2027-04-21'),
    (25, 6,  3,  N'1602',       N'ЦН От №1 всас',                   '2025-04-22', 24, '2027-04-21'),
    (26, 10, 3,  N'284060',     N'ЦН От №1 напор',                  NULL,         12, NULL),
    (27, 6,  3,  N'2222',       N'ЦН От №2 всас',                   '2025-04-22', 24, '2027-04-21'),
    (28, 6,  3,  N'2221',       N'ЦН От №2 напор',                  '2025-04-22', 24, '2027-04-21'),
    (29, 12, 3,  N'54666559',   N'Ввод хол. воды',                  '2025-06-11', 24, '2027-06-10'),
    (30, 20, 3,  N'239769',     N'Сигнализатор CO',                 '2025-04-22', 12, '2026-04-21'),
    (31, 21, 3,  N'492908',     N'Сигнализатор CH4',                '2025-04-22', 12, '2026-04-21'),
    -- Объект 4: ПК-55
    (32, 2,  4,  N'Р1014904',   N'Основной ввод',                   '2023-08-01', 24, '2025-08-01'),
    (33, 14, 4,  N'В1472302',   N'ТО №1 вх. ТН',                    '2024-06-01', 24, '2026-06-01'),
    (34, 6,  4,  N'Н1815616',   N'Манометр ТМ5 (ПК-55)',            '2024-12-11', 24, '2026-12-10'),
    (35, 20, 4,  N'622866',     N'Сигнализатор CO',                 '2025-03-19', 12, '2026-03-18'),
    (36, 21, 4,  N'622868',     N'Сигнализатор CH4',                '2025-03-19', 12, '2026-03-18'),
    -- Объект 6: ГГ-23
    (37, 4,  6,  N'9918660044', N'Ввод в котельную',                '2025-02-21', 12, '2026-02-20'),
    (38, 1,  6,  N'008ШМ',      N'Перед фильтром',                  '2025-07-21', 12, '2026-07-20'),
    (39, 1,  6,  N'007ШМ',      N'После фильтра',                   '2025-07-21', 12, '2026-07-20'),
    (40, 4,  6,  N'00025058',   N'После счетчика',                  '2025-02-21', 12, '2026-02-20'),
    (41, 10, 6,  N'057121833',  N'Котел №1 прямая',                 '2025-02-21', 12, '2026-02-20'),
    (42, 10, 6,  N'057121826',  N'Котел №1 обратка',                '2025-02-21', 12, '2026-02-20'),
    (43, 17, 6,  N'059260101',  N'Котел №1 прямая (t°)',            '2025-02-21', 24, '2027-02-20'),
    -- Объект 7: Новый город (Революционная 36к2)
    (44, 5,  7,  N'218505',     N'Прямая к котлам сверху',          '2025-01-28', 24, '2027-01-27'),
    (45, 6,  7,  N'008749',     N'Обратка котловой контур',         '2025-01-28', 24, '2027-01-27'),
    (46, 7,  7,  N'009331',     N'Прямая котловой контур',          '2025-01-28', 24, '2027-01-27'),
    (47, 19, 7,  N'10001М',     N'Обратка котловой контур (t°)',    '2025-01-28', 36, '2028-01-27'),
    (48, 20, 7,  N'230941',     N'Сигнализатор CO',                 '2024-10-11', 12, '2025-10-10'),
    (49, 21, 7,  N'231242',     N'Сигнализатор CH4',                '2024-10-11', 12, '2025-10-10'),
    -- Объект 9: Самоцветы 3
    (50, 2,  9,  N'00079874',   N'Основной ввод газа',              NULL,         24, NULL),
    -- Объект 11: Газобетон
    (51, 1,  11, N'P1012892',   N'Вход газа',                       '2023-08-01', 24, '2025-08-01'),
    (52, 6,  11, N'Н1803618',   N'Холодная вода',                   '2023-12-01', 24, '2025-12-01'),
    -- Объект 12: Кохма Reschke.Rus 1
    (53, 1,  12, N'001ШМ-R1',   N'Ввод газа',                       '2025-06-11', 12, '2026-06-10'),
    (54, 6,  12, N'Росма-R1',   N'Котел №1',                        '2025-06-11', 24, '2027-06-10');
SET IDENTITY_INSERT dbo.Instances OFF;
GO

-- Заявки на поверку (30 шт. за 3 последних месяца)
DECLARE @today date = CAST(SYSDATETIME() AS date);
DECLARE @m1 date = DATEADD(month, -1, @today);
DECLARE @m2 date = DATEADD(month, -2, @today);
DECLARE @m3 date = DATEADD(month, -3, @today);

SET IDENTITY_INSERT dbo.Requests ON;
INSERT dbo.Requests (RequestId, RequestDate, UserId, ObjectId) VALUES
    (1,  @m1, 3,  1), (2,  @m1, 3,  2), (3,  @m1, 4,  3),
    (4,  @m1, 4,  4), (5,  @m1, 5,  6), (6,  @m1, 5,  7),
    (7,  @m1, 6,  1), (8,  @m1, 7,  2), (9,  @m1, 8,  3),
    (10, @m1, 9,  9),
    (11, @m2, 3,  1), (12, @m2, 3,  4), (13, @m2, 4,  5),
    (14, @m2, 4,  6), (15, @m2, 5,  7), (16, @m2, 6,  3),
    (17, @m2, 7,  1), (18, @m2, 8,  2), (19, @m2, 9,  6),
    (20, @m2, 10, 11),
    (21, @m3, 3,  1), (22, @m3, 4,  2), (23, @m3, 5,  3),
    (24, @m3, 6,  4), (25, @m3, 7,  5), (26, @m3, 8,  6),
    (27, @m3, 9,  7), (28, @m3, 10, 9), (29, @m3, 3,  11),
    (30, @m3, 4,  12);
SET IDENTITY_INSERT dbo.Requests OFF;
GO

-- Строки заявок
SET IDENTITY_INSERT dbo.RequestItems ON;
INSERT dbo.RequestItems (RequestItemId, RequestId, InstanceId, Note) VALUES
    (1,  1,  1,  NULL), (2,  1,  2,  NULL), (3,  1,  7,  NULL),
    (4,  2,  9,  NULL), (5,  2,  11, NULL),
    (6,  3,  16, NULL), (7,  3,  17, NULL), (8,  3,  18, NULL),
    (9,  4,  32, NULL), (10, 4,  33, NULL),
    (11, 5,  37, NULL), (12, 5,  38, NULL), (13, 5,  39, NULL),
    (14, 6,  44, NULL), (15, 6,  45, NULL),
    (16, 7,  3,  NULL), (17, 7,  4,  NULL),
    (18, 8,  10, NULL), (19, 8,  12, NULL),
    (20, 9,  19, NULL), (21, 9,  20, NULL),
    (22, 10, 50, NULL),
    (23, 11, 5,  NULL), (24, 11, 6,  NULL),
    (25, 12, 34, NULL),
    (26, 13, 35, NULL), (27, 13, 36, NULL),
    (28, 14, 40, NULL), (29, 14, 41, NULL), (30, 14, 42, NULL),
    (31, 15, 46, NULL),
    (32, 16, 21, NULL), (33, 16, 22, NULL),
    (34, 17, 8,  NULL),
    (35, 18, 13, NULL), (36, 18, 14, NULL), (37, 18, 15, NULL),
    (38, 19, 43, NULL),
    (39, 20, 51, NULL), (40, 20, 52, NULL),
    (41, 21, 23, NULL), (42, 21, 24, NULL),
    (43, 22, 25, NULL), (44, 22, 26, NULL),
    (45, 23, 27, NULL), (46, 23, 28, NULL),
    (47, 24, 29, NULL),
    (48, 25, 30, NULL), (49, 25, 31, NULL),
    (50, 26, 47, NULL),
    (51, 27, 48, NULL), (52, 27, 49, NULL),
    (53, 28, 50, NULL),
    (54, 29, 53, NULL),
    (55, 30, 54, NULL);
SET IDENTITY_INSERT dbo.RequestItems OFF;
GO