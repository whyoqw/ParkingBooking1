/* ============================================================
   Бронирование парковочных мест в жилом комплексе
   СУБД: Microsoft SQL Server (в т.ч. LocalDB)
   ВНИМАНИЕ: скрипт пересоздаёт базу ParkingDb с нуля.
   ============================================================ */
USE master;
GO
IF DB_ID(N'ParkingDb') IS NOT NULL
BEGIN
    ALTER DATABASE ParkingDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE ParkingDb;
END
GO
CREATE DATABASE ParkingDb;
GO
USE ParkingDb;
GO

/* ---------- Таблицы ---------- */

CREATE TABLE dbo.Users (
    UserId       INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    Login        NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Login UNIQUE,
    PasswordHash VARCHAR(64)   NOT NULL,              -- SHA-256, hex
    FullName     NVARCHAR(150) NOT NULL,
    Phone        NVARCHAR(20)  NULL,
    Apartment    NVARCHAR(10)  NULL,                  -- номер квартиры
    Role         NVARCHAR(20)  NOT NULL
                 CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Resident')),
    IsActive     BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1
);

CREATE TABLE dbo.Vehicles (
    VehicleId   INT IDENTITY(1,1) CONSTRAINT PK_Vehicles PRIMARY KEY,
    UserId      INT          NOT NULL
                CONSTRAINT FK_Vehicles_Users REFERENCES dbo.Users(UserId),
    PlateNumber NVARCHAR(15) NOT NULL CONSTRAINT UQ_Vehicles_Plate UNIQUE,
    Brand       NVARCHAR(50) NOT NULL,
    Model       NVARCHAR(50) NOT NULL,
    Color       NVARCHAR(30) NULL
);

CREATE TABLE dbo.ParkingZones (
    ZoneId      INT IDENTITY(1,1) CONSTRAINT PK_ParkingZones PRIMARY KEY,
    Name        NVARCHAR(60)  NOT NULL CONSTRAINT UQ_ParkingZones_Name UNIQUE,
    Description NVARCHAR(200) NULL
);

CREATE TABLE dbo.ParkingSpots (
    SpotId       INT IDENTITY(1,1) CONSTRAINT PK_ParkingSpots PRIMARY KEY,
    ZoneId       INT           NOT NULL
                 CONSTRAINT FK_ParkingSpots_Zones REFERENCES dbo.ParkingZones(ZoneId),
    SpotNumber   NVARCHAR(10)  NOT NULL,
    SpotType     NVARCHAR(20)  NOT NULL
                 CONSTRAINT CK_ParkingSpots_Type CHECK (SpotType IN (N'Standard', N'Electric', N'Disabled')),
    PricePerHour DECIMAL(10,2) NOT NULL CONSTRAINT CK_ParkingSpots_Price CHECK (PricePerHour >= 0),
    IsActive     BIT           NOT NULL CONSTRAINT DF_ParkingSpots_IsActive DEFAULT 1,
    CONSTRAINT UQ_ParkingSpots_ZoneNumber UNIQUE (ZoneId, SpotNumber)
);

CREATE TABLE dbo.Bookings (
    BookingId  INT IDENTITY(1,1) CONSTRAINT PK_Bookings PRIMARY KEY,
    SpotId     INT           NOT NULL CONSTRAINT FK_Bookings_Spots    REFERENCES dbo.ParkingSpots(SpotId),
    VehicleId  INT           NOT NULL CONSTRAINT FK_Bookings_Vehicles REFERENCES dbo.Vehicles(VehicleId),
    UserId     INT           NOT NULL CONSTRAINT FK_Bookings_Users    REFERENCES dbo.Users(UserId),
    StartTime  DATETIME2(0)  NOT NULL,
    EndTime    DATETIME2(0)  NOT NULL,
    Status     NVARCHAR(20)  NOT NULL CONSTRAINT DF_Bookings_Status DEFAULT N'Active'
               CONSTRAINT CK_Bookings_Status CHECK (Status IN (N'Active', N'Cancelled')),
    TotalPrice DECIMAL(10,2) NOT NULL,
    CreatedAt  DATETIME2(0)  NOT NULL CONSTRAINT DF_Bookings_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Bookings_Period CHECK (EndTime > StartTime)
);

CREATE INDEX IX_Bookings_Spot_Period ON dbo.Bookings (SpotId, StartTime, EndTime) WHERE Status = N'Active';
CREATE INDEX IX_Bookings_User        ON dbo.Bookings (UserId);
GO

/* ---------- Представление ---------- */

CREATE VIEW dbo.vw_BookingDetails
AS
SELECT b.BookingId,
       b.UserId,
       u.FullName,
       u.Apartment,
       v.PlateNumber,
       z.Name       AS ZoneName,
       s.SpotNumber,
       b.StartTime,
       b.EndTime,
       b.TotalPrice,
       b.Status,
       CASE
           WHEN b.Status = N'Cancelled'        THEN N'Отменено'
           WHEN b.EndTime   < SYSDATETIME()    THEN N'Завершено'
           WHEN b.StartTime <= SYSDATETIME()   THEN N'Идёт сейчас'
           ELSE N'Ожидается'
       END AS DisplayStatus
FROM dbo.Bookings b
JOIN dbo.Users        u ON u.UserId    = b.UserId
JOIN dbo.Vehicles     v ON v.VehicleId = b.VehicleId
JOIN dbo.ParkingSpots s ON s.SpotId    = b.SpotId
JOIN dbo.ParkingZones z ON z.ZoneId    = s.ZoneId;
GO

/* ---------- Процедуры ---------- */

-- Свободные места на период (необязательно по зоне)
CREATE PROCEDURE dbo.sp_GetFreeSpots
    @Start  DATETIME2,
    @End    DATETIME2,
    @ZoneId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.SpotId, s.ZoneId, z.Name, s.SpotNumber, s.SpotType, s.PricePerHour, s.IsActive
    FROM dbo.ParkingSpots s
    JOIN dbo.ParkingZones z ON z.ZoneId = s.ZoneId
    WHERE s.IsActive = 1
      AND (@ZoneId IS NULL OR s.ZoneId = @ZoneId)
      AND NOT EXISTS (SELECT 1 FROM dbo.Bookings b
                      WHERE b.SpotId = s.SpotId
                        AND b.Status = N'Active'
                        AND b.StartTime < @End
                        AND b.EndTime   > @Start)
    ORDER BY z.Name, s.SpotNumber;
END
GO

-- Создание бронирования с защитой от пересечений
CREATE PROCEDURE dbo.sp_CreateBooking
    @UserId    INT,
    @VehicleId INT,
    @SpotId    INT,
    @StartTime DATETIME2,
    @EndTime   DATETIME2,
    @BookingId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @EndTime <= @StartTime
        THROW 50001, N'Время окончания должно быть позже времени начала.', 1;
    IF @StartTime < DATEADD(MINUTE, -5, SYSDATETIME())
        THROW 50002, N'Нельзя бронировать на прошедшее время.', 1;
    IF DATEADD(DAY, 30, @StartTime) < @EndTime
        THROW 50003, N'Максимальный срок бронирования — 30 суток.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Vehicles WHERE VehicleId = @VehicleId AND UserId = @UserId)
        THROW 50004, N'Автомобиль не принадлежит пользователю.', 1;

    DECLARE @Price DECIMAL(10,2);
    SELECT @Price = PricePerHour FROM dbo.ParkingSpots WHERE SpotId = @SpotId AND IsActive = 1;
    IF @Price IS NULL
        THROW 50005, N'Парковочное место недоступно.', 1;

    BEGIN TRAN;

    IF EXISTS (SELECT 1 FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
               WHERE SpotId = @SpotId AND Status = N'Active'
                 AND StartTime < @EndTime AND EndTime > @StartTime)
        THROW 50006, N'Место уже занято на выбранное время.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
               WHERE VehicleId = @VehicleId AND Status = N'Active'
                 AND StartTime < @EndTime AND EndTime > @StartTime)
        THROW 50007, N'Этот автомобиль уже забронирован на выбранное время.', 1;

    INSERT INTO dbo.Bookings (SpotId, VehicleId, UserId, StartTime, EndTime, TotalPrice)
    VALUES (@SpotId, @VehicleId, @UserId, @StartTime, @EndTime,
            CEILING(DATEDIFF(MINUTE, @StartTime, @EndTime) / 60.0) * @Price);

    SET @BookingId = SCOPE_IDENTITY();
    COMMIT;
END
GO

-- Отчёт по зонам за период
CREATE PROCEDURE dbo.sp_ZoneReport
    @From DATETIME2,
    @To   DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SELECT z.Name AS ZoneName,
           COUNT(DISTINCT s.SpotId) AS SpotsCount,
           COUNT(b.BookingId)       AS BookingsCount,
           CAST(ISNULL(SUM(DATEDIFF(MINUTE, b.StartTime, b.EndTime)), 0) / 60.0 AS DECIMAL(10,1)) AS HoursBooked,
           CAST(ISNULL(SUM(b.TotalPrice), 0) AS DECIMAL(12,2)) AS Revenue
    FROM dbo.ParkingZones z
    LEFT JOIN dbo.ParkingSpots s ON s.ZoneId = z.ZoneId
    LEFT JOIN dbo.Bookings b ON b.SpotId = s.SpotId
                            AND b.Status = N'Active'
                            AND b.StartTime >= @From AND b.StartTime < @To
    GROUP BY z.ZoneId, z.Name
    ORDER BY z.Name;
END
GO

/* ---------- Тестовые данные ---------- */

-- Пароли: admin123 и user123 (SHA-256, hex в верхнем регистре)
INSERT INTO dbo.Users (Login, PasswordHash, FullName, Phone, Apartment, Role) VALUES
 (N'admin',   CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2), N'Администратор ЖК',        N'+7 (835) 200-00-00', NULL,  N'Admin'),
 (N'ivanov',  CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'user123'),  2), N'Иванов Сергей Петрович',  N'+7 (900) 111-22-33', N'12', N'Resident'),
 (N'petrova', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'user123'),  2), N'Петрова Анна Игоревна',   N'+7 (900) 222-33-44', N'45', N'Resident'),
 (N'sidorov', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'user123'),  2), N'Сидоров Алексей Олегович', N'+7 (900) 333-44-55', N'78', N'Resident');

INSERT INTO dbo.Vehicles (UserId, PlateNumber, Brand, Model, Color) VALUES
 ((SELECT UserId FROM dbo.Users WHERE Login = N'ivanov'),  N'А123ВС21', N'Lada',   N'Vesta',   N'Белый'),
 ((SELECT UserId FROM dbo.Users WHERE Login = N'petrova'), N'К777МР21', N'Kia',    N'Rio',     N'Красный'),
 ((SELECT UserId FROM dbo.Users WHERE Login = N'petrova'), N'Е555ОО21', N'Toyota', N'Camry',   N'Чёрный'),
 ((SELECT UserId FROM dbo.Users WHERE Login = N'sidorov'), N'Т001ТТ21', N'Skoda',  N'Octavia', N'Серый');

INSERT INTO dbo.ParkingZones (Name, Description) VALUES
 (N'Подземный паркинг', N'Охраняемый крытый паркинг, въезд по пропуску'),
 (N'Гостевая парковка', N'Открытая площадка у въезда в комплекс'),
 (N'Двор',              N'Парковка во внутреннем дворе');

DECLARE @i INT = 1;
WHILE @i <= 10
BEGIN
    INSERT INTO dbo.ParkingSpots (ZoneId, SpotNumber, SpotType, PricePerHour) VALUES
     ((SELECT ZoneId FROM dbo.ParkingZones WHERE Name = N'Подземный паркинг'),
      N'A-' + RIGHT('0' + CAST(@i AS VARCHAR(2)), 2),
      CASE WHEN @i = 1 THEN N'Disabled' WHEN @i IN (9, 10) THEN N'Electric' ELSE N'Standard' END,
      CASE WHEN @i = 1 THEN 30 WHEN @i IN (9, 10) THEN 80 ELSE 50 END);
    SET @i += 1;
END

SET @i = 1;
WHILE @i <= 6
BEGIN
    INSERT INTO dbo.ParkingSpots (ZoneId, SpotNumber, SpotType, PricePerHour) VALUES
     ((SELECT ZoneId FROM dbo.ParkingZones WHERE Name = N'Гостевая парковка'),
      N'G-' + RIGHT('0' + CAST(@i AS VARCHAR(2)), 2),
      CASE WHEN @i = 1 THEN N'Disabled' ELSE N'Standard' END,
      20);
    SET @i += 1;
END

SET @i = 1;
WHILE @i <= 8
BEGIN
    INSERT INTO dbo.ParkingSpots (ZoneId, SpotNumber, SpotType, PricePerHour) VALUES
     ((SELECT ZoneId FROM dbo.ParkingZones WHERE Name = N'Двор'),
      N'D-' + RIGHT('0' + CAST(@i AS VARCHAR(2)), 2),
      N'Standard', 30);
    SET @i += 1;
END
GO

-- Несколько бронирований для демонстрации
DECLARE @base DATETIME2 = DATEADD(HOUR, DATEDIFF(HOUR, 0, SYSDATETIME()) + 1, 0);
DECLARE @id INT, @u INT, @v INT, @s INT, @st DATETIME2, @en DATETIME2;

SELECT @u = UserId FROM dbo.Users WHERE Login = N'ivanov';
SELECT @v = VehicleId FROM dbo.Vehicles WHERE PlateNumber = N'А123ВС21';
SELECT @s = s.SpotId FROM dbo.ParkingSpots s JOIN dbo.ParkingZones z ON z.ZoneId = s.ZoneId
 WHERE z.Name = N'Подземный паркинг' AND s.SpotNumber = N'A-02';
SET @st = @base;
SET @en = DATEADD(HOUR, 4, @base);
EXEC dbo.sp_CreateBooking @u, @v, @s, @st, @en, @id OUTPUT;

SELECT @u = UserId FROM dbo.Users WHERE Login = N'petrova';
SELECT @v = VehicleId FROM dbo.Vehicles WHERE PlateNumber = N'К777МР21';
SELECT @s = s.SpotId FROM dbo.ParkingSpots s JOIN dbo.ParkingZones z ON z.ZoneId = s.ZoneId
 WHERE z.Name = N'Двор' AND s.SpotNumber = N'D-03';
SET @st = DATEADD(DAY, 1, @base);
SET @en = DATEADD(HOUR, 30, @base);
EXEC dbo.sp_CreateBooking @u, @v, @s, @st, @en, @id OUTPUT;

-- Завершённое бронирование (в прошлом) вставляется напрямую
SELECT @u = UserId FROM dbo.Users WHERE Login = N'sidorov';
SELECT @v = VehicleId FROM dbo.Vehicles WHERE PlateNumber = N'Т001ТТ21';
SELECT @s = s.SpotId FROM dbo.ParkingSpots s JOIN dbo.ParkingZones z ON z.ZoneId = s.ZoneId
 WHERE z.Name = N'Гостевая парковка' AND s.SpotNumber = N'G-02';
SET @st = DATEADD(DAY, -2, @base);
SET @en = DATEADD(HOUR, 3, @st);
INSERT INTO dbo.Bookings (SpotId, VehicleId, UserId, StartTime, EndTime, TotalPrice)
VALUES (@s, @v, @u, @st, @en, 60);
GO
