/*
    ChargingStation: the full database in its final shape (fresh install).
    Run once from SSMS (F5) on a server that doesn't have a database with this name.

    First owner account (after install):
        Email:    owner@shahna.local
        Password: Owner#2026
    You'll be asked to change the password on first sign-in.

    Design notes:
    - "Deleting" a station, admin or staff member disables it (IsActive), so past sessions and reports are kept.
    - Optional Phone/Email are unique through filtered indexes (WHERE NOT NULL),
      because a plain UNIQUE constraint in SQL Server allows only one NULL.
    - MustChangePassword, FailedLoginCount/LockoutEnd/LastFailedLogin and PasswordVersion:
      temporary passwords, a lock after 5 failed attempts within 15 minutes, and signing out
      other devices after a password change.
*/

IF DB_ID('ChargingStation') IS NULL
    CREATE DATABASE ChargingStation;
GO

USE ChargingStation;
GO

/* ======================= Tables ======================= */

CREATE TABLE Owner (
    OwnerId  INT IDENTITY(1,1) PRIMARY KEY,
    Name     NVARCHAR(100) NOT NULL,
    Email    NVARCHAR(100) NOT NULL CONSTRAINT UQ_Owner_Email UNIQUE,
    Password NVARCHAR(255) NOT NULL,
    MustChangePassword BIT NOT NULL CONSTRAINT DF_Owner_MustChangePassword DEFAULT (0),
    FailedLoginCount   INT NOT NULL CONSTRAINT DF_Owner_FailedLoginCount DEFAULT (0),
    LockoutEnd         DATETIME NULL,
    LastFailedLogin    DATETIME NULL,
    PasswordVersion    INT NOT NULL CONSTRAINT DF_Owner_PasswordVersion DEFAULT (0)
);

CREATE TABLE StationAdmin (
    AdminId            INT IDENTITY(1,1) PRIMARY KEY,
    Name               NVARCHAR(100) NOT NULL,
    Phone              NVARCHAR(10) NULL,
    Email              NVARCHAR(100) NOT NULL CONSTRAINT UQ_StationAdmin_Email UNIQUE,
    Password           NVARCHAR(255) NOT NULL,
    SubscriptionStatus NVARCHAR(20) NOT NULL CHECK (SubscriptionStatus IN ('Active','Inactive')),
    OwnerId            INT NULL,
    IsActive           BIT NOT NULL CONSTRAINT DF_StationAdmin_IsActive DEFAULT (1),
    MustChangePassword BIT NOT NULL CONSTRAINT DF_StationAdmin_MustChangePassword DEFAULT (0),
    FailedLoginCount   INT NOT NULL CONSTRAINT DF_StationAdmin_FailedLoginCount DEFAULT (0),
    LockoutEnd         DATETIME NULL,
    LastFailedLogin    DATETIME NULL,
    PasswordVersion    INT NOT NULL CONSTRAINT DF_StationAdmin_PasswordVersion DEFAULT (0),
    CONSTRAINT FK_StationAdmin_Owner FOREIGN KEY (OwnerId) REFERENCES Owner(OwnerId)
);
CREATE UNIQUE NONCLUSTERED INDEX UQ_StationAdmin_Phone ON StationAdmin(Phone) WHERE Phone IS NOT NULL;

CREATE TABLE Station (
    StationId           INT IDENTITY(1,1) PRIMARY KEY,
    StationName         NVARCHAR(100) NOT NULL,
    LocationCoordinates NVARCHAR(100) NULL,
    kWhPrice            DECIMAL(10,2) NOT NULL,
    AdminId             INT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Station_IsActive DEFAULT (1),
    CONSTRAINT FK_Station_StationAdmin FOREIGN KEY (AdminId) REFERENCES StationAdmin(AdminId)
);

CREATE TABLE Staff (
    StaffId   INT IDENTITY(1,1) PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL,
    Phone     NVARCHAR(10) NULL,
    Email     NVARCHAR(100) NULL,
    Password  NVARCHAR(255) NOT NULL,
    AdminId   INT NULL,
    StationId INT NULL,
    IsActive  BIT NOT NULL CONSTRAINT DF_Staff_IsActive DEFAULT (1),
    MustChangePassword BIT NOT NULL CONSTRAINT DF_Staff_MustChangePassword DEFAULT (0),
    FailedLoginCount   INT NOT NULL CONSTRAINT DF_Staff_FailedLoginCount DEFAULT (0),
    LockoutEnd         DATETIME NULL,
    LastFailedLogin    DATETIME NULL,
    PasswordVersion    INT NOT NULL CONSTRAINT DF_Staff_PasswordVersion DEFAULT (0),
    CONSTRAINT FK_Staff_StationAdmin FOREIGN KEY (AdminId) REFERENCES StationAdmin(AdminId),
    CONSTRAINT FK_Staff_Station FOREIGN KEY (StationId) REFERENCES Station(StationId)
);
CREATE UNIQUE NONCLUSTERED INDEX UQ_Staff_Phone ON Staff(Phone) WHERE Phone IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UQ_Staff_Email ON Staff(Email) WHERE Email IS NOT NULL;

CREATE TABLE Customer (
    CustomerId  INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Phone       NVARCHAR(10) NULL,
    Email       NVARCHAR(100) NULL,
    Password    NVARCHAR(255) NOT NULL,
    PlateNumber NVARCHAR(20) NULL,
    MustChangePassword BIT NOT NULL CONSTRAINT DF_Customer_MustChangePassword DEFAULT (0),
    FailedLoginCount   INT NOT NULL CONSTRAINT DF_Customer_FailedLoginCount DEFAULT (0),
    LockoutEnd         DATETIME NULL,
    LastFailedLogin    DATETIME NULL,
    PasswordVersion    INT NOT NULL CONSTRAINT DF_Customer_PasswordVersion DEFAULT (0)
);
CREATE UNIQUE NONCLUSTERED INDEX UQ_Customer_Phone ON Customer(Phone) WHERE Phone IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UQ_Customer_Email ON Customer(Email) WHERE Email IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UQ_Customer_PlateNumber ON Customer(PlateNumber) WHERE PlateNumber IS NOT NULL;

CREATE TABLE LoyaltyProgram (
    LoyaltyId      INT IDENTITY(1,1) PRIMARY KEY,
    TotalPoints    INT NULL CONSTRAINT DF_LoyaltyProgram_TotalPoints DEFAULT (0),
    LifetimePoints INT NULL CONSTRAINT DF_LoyaltyProgram_LifetimePoints DEFAULT (0),
    CurrentTier    NVARCHAR(20) NULL CONSTRAINT DF_LoyaltyProgram_CurrentTier DEFAULT ('Bronze'),
    LastUpdated    DATETIME NULL CONSTRAINT DF_LoyaltyProgram_LastUpdated DEFAULT (GETDATE()),
    CustomerId     INT NULL CONSTRAINT UQ_LoyaltyProgram_Customer UNIQUE,
    CONSTRAINT FK_LoyaltyProgram_Customer FOREIGN KEY (CustomerId) REFERENCES Customer(CustomerId)
);

CREATE TABLE TierConfig (
    TierId      INT IDENTITY(1,1) PRIMARY KEY,
    TierName    NVARCHAR(20) NOT NULL,
    MinPoints   INT NOT NULL,
    BonusPoints INT NOT NULL CONSTRAINT DF_TierConfig_BonusPoints DEFAULT (0)
);

CREATE TABLE ChargingSession (
    SessionId      INT IDENTITY(1,1) PRIMARY KEY,
    StartTime      DATETIME NULL CONSTRAINT DF_ChargingSession_StartTime DEFAULT (GETDATE()),
    EndTime        DATETIME NULL,
    kWhConsumed    DECIMAL(10,2) NULL CONSTRAINT DF_ChargingSession_kWh DEFAULT (0),
    TotalPrice     DECIMAL(10,3) NULL CONSTRAINT DF_ChargingSession_TotalPrice DEFAULT (0),
    PointsEarned   INT NULL CONSTRAINT DF_ChargingSession_Points DEFAULT (0),
    SessionStatus  NVARCHAR(20) NULL CONSTRAINT DF_ChargingSession_Status DEFAULT ('InProgress')
                   CHECK (SessionStatus IN ('InProgress','Completed','Cancelled')),
    StaffId        INT NULL,
    CustomerId     INT NULL,
    StationId      INT NULL,
    MeterPhotoPath NVARCHAR(255) NULL,
    CONSTRAINT FK_ChargingSession_Staff FOREIGN KEY (StaffId) REFERENCES Staff(StaffId),
    CONSTRAINT FK_ChargingSession_Customer FOREIGN KEY (CustomerId) REFERENCES Customer(CustomerId),
    CONSTRAINT FK_ChargingSession_Station FOREIGN KEY (StationId) REFERENCES Station(StationId)
);
-- One session in progress per car: closes the race when two staff start a session for the same plate at once
CREATE UNIQUE NONCLUSTERED INDEX UQ_ChargingSession_InProgress ON ChargingSession(CustomerId) WHERE SessionStatus = 'InProgress';
-- Station reports and dashboards filter by station and start time
CREATE NONCLUSTERED INDEX IX_ChargingSession_Station_StartTime ON ChargingSession(StationId, StartTime) INCLUDE (SessionStatus, kWhConsumed, TotalPrice);

CREATE TABLE RewardPartner (
    RewardId          INT IDENTITY(1,1) PRIMARY KEY,
    PartnerName       NVARCHAR(100) NOT NULL,
    RewardDescription NVARCHAR(MAX) NULL,
    PointsRequired    INT NOT NULL,
    PartnerCode       NVARCHAR(20) NULL,
    StartDate         DATETIME NULL,
    ExpiredDate       DATETIME NULL
);

CREATE TABLE CustomerCoupon (
    CouponId     INT IDENTITY(1,1) PRIMARY KEY,
    Status       NVARCHAR(20) NOT NULL CHECK (Status IN ('Valid','Used','Expired')),
    RedeemedDate DATETIME NULL CONSTRAINT DF_CustomerCoupon_RedeemedDate DEFAULT (GETDATE()),
    CustomerId   INT NULL,
    RewardId     INT NULL,
    CONSTRAINT FK_CustomerCoupon_Customer FOREIGN KEY (CustomerId) REFERENCES Customer(CustomerId),
    CONSTRAINT FK_CustomerCoupon_RewardPartner FOREIGN KEY (RewardId) REFERENCES RewardPartner(RewardId)
);

CREATE TABLE SupportTicket (
    TicketId    INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    Status      NVARCHAR(20) NULL CONSTRAINT DF_SupportTicket_Status DEFAULT ('Open')
                CHECK (Status IN ('Open','InProgress','Closed')),
    CreatedAt   DATETIME NULL CONSTRAINT DF_SupportTicket_CreatedAt DEFAULT (GETDATE()),
    ResolvedAt  DATETIME NULL,
    AdminId     INT NULL,
    CustomerId  INT NULL,
    CONSTRAINT FK_SupportTicket_StationAdmin FOREIGN KEY (AdminId) REFERENCES StationAdmin(AdminId),
    CONSTRAINT FK_SupportTicket_Customer FOREIGN KEY (CustomerId) REFERENCES Customer(CustomerId)
);

CREATE TABLE HappyHour (
    HappyHourId      INT IDENTITY(1,1) PRIMARY KEY,
    StartTime        TIME NOT NULL,
    EndTime          TIME NOT NULL,
    PointsMultiplier DECIMAL(3,1) NULL CONSTRAINT DF_HappyHour_Multiplier DEFAULT (2.0),
    DayOfWeek        NVARCHAR(20) NULL,
    IsActive         BIT NULL CONSTRAINT DF_HappyHour_IsActive DEFAULT (1),
    StationId        INT NULL,
    CONSTRAINT FK_HappyHour_Station FOREIGN KEY (StationId) REFERENCES Station(StationId)
);

CREATE TABLE Review (
    ReviewId   INT IDENTITY(1,1) PRIMARY KEY,
    Rating     INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment    NVARCHAR(500) NULL,
    CreatedAt  DATETIME NULL CONSTRAINT DF_Review_CreatedAt DEFAULT (GETDATE()),
    CustomerId INT NULL,
    StaffId    INT NULL,
    StationId  INT NULL,
    SessionId  INT NULL,
    CONSTRAINT FK_Review_Customer FOREIGN KEY (CustomerId) REFERENCES Customer(CustomerId),
    CONSTRAINT FK_Review_Staff FOREIGN KEY (StaffId) REFERENCES Staff(StaffId),
    CONSTRAINT FK_Review_Station FOREIGN KEY (StationId) REFERENCES Station(StationId),
    CONSTRAINT FK_Review_Session FOREIGN KEY (SessionId) REFERENCES ChargingSession(SessionId)
);
CREATE UNIQUE NONCLUSTERED INDEX UQ_Review_Session ON Review(SessionId) WHERE SessionId IS NOT NULL;

CREATE TABLE PricingSchedule (
    PriceId       INT IDENTITY(1,1) PRIMARY KEY,
    StationId     INT NOT NULL,
    EffectiveDate DATE NOT NULL,
    StartTime     TIME NOT NULL,
    EndTime       TIME NOT NULL,
    PricePerKwh   DECIMAL(10,2) NOT NULL,
    Label         NVARCHAR(50) NULL,
    CONSTRAINT FK_Pricing_Station FOREIGN KEY (StationId) REFERENCES Station(StationId)
);

CREATE TABLE OtpRequest (
    OtpId     INT IDENTITY(1,1) PRIMARY KEY,
    Email     NVARCHAR(100) NOT NULL,
    OtpCode   NVARCHAR(6) NOT NULL,
    Purpose   NVARCHAR(30) NOT NULL,
    Status    NVARCHAR(10) NOT NULL CONSTRAINT DF_OtpRequest_Status DEFAULT ('Active'),
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_OtpRequest_CreatedAt DEFAULT (GETDATE()),
    ExpiresAt DATETIME NOT NULL
);

CREATE TABLE SystemSettings (
    SettingId      INT IDENTITY(1,1) PRIMARY KEY,
    PointsPerDinar INT NOT NULL CONSTRAINT DF_SystemSettings_PointsPerDinar DEFAULT (10)
);

CREATE TABLE ConnectorType (
    ConnectorTypeId INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(100) NOT NULL,
    Code            NVARCHAR(30) NOT NULL CONSTRAINT UQ_ConnectorType_Code UNIQUE
);

CREATE TABLE StationConnectorType (
    StationConnectorId INT IDENTITY(1,1) PRIMARY KEY,
    StationId          INT NOT NULL,
    ConnectorTypeId    INT NOT NULL,
    CONSTRAINT FK_StationConnectorType_Station FOREIGN KEY (StationId) REFERENCES Station(StationId),
    CONSTRAINT FK_StationConnectorType_ConnectorType FOREIGN KEY (ConnectorTypeId) REFERENCES ConnectorType(ConnectorTypeId),
    CONSTRAINT UQ_Station_Connector UNIQUE (StationId, ConnectorTypeId)
);
GO

/* ======================= Starter data ======================= */

-- Points per dinar (the owner changes it from "Points settings")
INSERT INTO SystemSettings (PointsPerDinar) VALUES (10);

-- First owner. Password Owner#2026 (BCrypt hash); must be changed on first sign-in
INSERT INTO Owner (Name, Email, Password, MustChangePassword)
VALUES (N'مالك النظام', N'owner@shahna.local', N'$2a$11$dKOzLK6fEDzz6IS4cZr4IeLUDwYkVga8qNydxV1RrxoHFNkm8xjR.', 1);

-- Loyalty tiers (the owner edits them from "Loyalty tiers")
INSERT INTO TierConfig (TierName, MinPoints, BonusPoints) VALUES
    (N'Bronze', 0, 0), (N'Silver', 500, 5), (N'Gold', 1000, 10), (N'Platinum', 1500, 20);

-- Common connector types (the owner adds/removes them from "Connector types")
INSERT INTO ConnectorType (Name, Code) VALUES
    (N'شحن أوروبي سريع', N'CCS2'),
    (N'شحن أوروبي عادي', N'Type2'),
    (N'شحن ياباني سريع', N'CHAdeMO'),
    (N'شحن صيني سريع', N'GB/T');
GO
