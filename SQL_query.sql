
-- =====================================================
-- FREELANCING PLATFORM DATABASE
-- COMPLETE DATABASE SCRIPT
-- SQL SERVER
-- =====================================================

-- DATABASE CREATION

IF DB_ID('FreelancingPlatformDB') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE FreelancingPlatformDB');
END;

USE FreelancingPlatformDB;


-- =====================================================
-- 1. TABLE CREATION
-- =====================================================

-- USER TABLE

IF OBJECT_ID('dbo.User', 'U') IS NULL
BEGIN
    CREATE TABLE [User] (
        User_ID INT IDENTITY(1,1) PRIMARY KEY,
        Firstname NVARCHAR(50) NOT NULL,
        Lastname NVARCHAR(50) NOT NULL,
        Username NVARCHAR(50) NOT NULL UNIQUE,
        Email NVARCHAR(100) NOT NULL UNIQUE,
        Contact_Num NVARCHAR(20),
        [Password] NVARCHAR(255) NOT NULL,
        User_Type NVARCHAR(20) NOT NULL,

        CONSTRAINT CK_User_Type
        CHECK (User_Type IN
        ('Freelancer', 'Client', 'Admin', 'Manager'))
    );
END;


-- CLIENT TABLE

IF OBJECT_ID('dbo.Client', 'U') IS NULL
BEGIN
    CREATE TABLE Client (
        Client_ID INT PRIMARY KEY,

        CONSTRAINT FK_Client_User
        FOREIGN KEY (Client_ID)
        REFERENCES [User](User_ID)
    );
END;


-- FREELANCER TABLE

IF OBJECT_ID('dbo.Freelancer', 'U') IS NULL
BEGIN
    CREATE TABLE Freelancer (
        Freelancer_ID INT PRIMARY KEY,
        Freelancer_Description NVARCHAR(MAX),
        Git NVARCHAR(255),

        CONSTRAINT FK_Freelancer_User
        FOREIGN KEY (Freelancer_ID)
        REFERENCES [User](User_ID)
    );
END;


-- AI SKILL TABLE

IF OBJECT_ID('dbo.AI_Skill', 'U') IS NULL
BEGIN
    CREATE TABLE AI_Skill (
        Skill_ID INT IDENTITY(1,1) PRIMARY KEY,
        Skill NVARCHAR(100) NOT NULL UNIQUE
    );
END;


-- AI SERVICE TABLE

IF OBJECT_ID('dbo.AI_Service', 'U') IS NULL
BEGIN
    CREATE TABLE AI_Service (
        Service_ID INT IDENTITY(1,1) PRIMARY KEY,
        Service NVARCHAR(100) NOT NULL UNIQUE
    );
END;


-- FREELANCER SKILL TABLE

IF OBJECT_ID('dbo.Freelancer_Skill', 'U') IS NULL
BEGIN
    CREATE TABLE Freelancer_Skill (
        Freelancer_ID INT NOT NULL,
        Skill_ID INT NOT NULL,

        CONSTRAINT PK_Freelancer_Skill
        PRIMARY KEY (Freelancer_ID, Skill_ID),

        CONSTRAINT FK_Freelancer_Skill_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID),

        CONSTRAINT FK_Freelancer_Skill_Skill
        FOREIGN KEY (Skill_ID)
        REFERENCES AI_Skill(Skill_ID)
    );
END;


-- FREELANCER SERVICE TABLE

IF OBJECT_ID('dbo.Freelancer_Service', 'U') IS NULL
BEGIN
    CREATE TABLE Freelancer_Service (
        Freelancer_ID INT NOT NULL,
        Service_ID INT NOT NULL,

        CONSTRAINT PK_Freelancer_Service
        PRIMARY KEY (Freelancer_ID, Service_ID),

        CONSTRAINT FK_Freelancer_Service_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID),

        CONSTRAINT FK_Freelancer_Service_Service
        FOREIGN KEY (Service_ID)
        REFERENCES AI_Service(Service_ID)
    );
END;


-- =====================================================
-- 2. CLIENT PROJECT MODULE
-- =====================================================

-- PROJECT TABLE

IF OBJECT_ID('dbo.Project', 'U') IS NULL
BEGIN
    CREATE TABLE Project (
        Project_ID INT IDENTITY(1,1) PRIMARY KEY,
        Client_ID INT NOT NULL,
        Project_Title NVARCHAR(150) NOT NULL,
        Project_Description NVARCHAR(MAX) NOT NULL,
        Budget DECIMAL(10,2) NOT NULL,
        Deadline DATE NULL,
        Project_Status NVARCHAR(30) NOT NULL DEFAULT 'Open',
        Posted_Date DATETIME NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Project_Client
        FOREIGN KEY (Client_ID)
        REFERENCES Client(Client_ID),

        CONSTRAINT CK_Project_Budget
        CHECK (Budget > 0),

        CONSTRAINT CK_Project_Status
        CHECK (Project_Status IN
        ('Open', 'In Progress', 'Completed', 'Cancelled')),

        CONSTRAINT CK_Project_Deadline
        CHECK (
            Deadline IS NULL
            OR Deadline >= CAST(GETDATE() AS DATE)
        )
    );
END;


-- =====================================================
-- 3. COMPLAINT TABLE
-- =====================================================

IF OBJECT_ID('dbo.Complaint', 'U') IS NULL
BEGIN
    CREATE TABLE Complaint (
        Complaint_ID INT IDENTITY(1,1) PRIMARY KEY,
        User_ID INT NOT NULL,
        Admin_ID INT NULL,
        Complaint NVARCHAR(MAX) NOT NULL,
        Complaint_Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
        Complaint_Date DATETIME NOT NULL DEFAULT GETDATE(),

        CONSTRAINT FK_Complaint_User
        FOREIGN KEY (User_ID)
        REFERENCES [User](User_ID),

        CONSTRAINT FK_Complaint_Admin
        FOREIGN KEY (Admin_ID)
        REFERENCES [User](User_ID)
    );
END;


-- =====================================================
-- 4. PROPOSAL TABLE
-- =====================================================

IF OBJECT_ID('dbo.Proposal', 'U') IS NULL
BEGIN
    CREATE TABLE Proposal (
        Proposal_ID INT IDENTITY(1,1) PRIMARY KEY,
        Project_ID INT NOT NULL,
        Freelancer_ID INT NOT NULL,
        Proposal_Date DATE NOT NULL,
        Proposal_Description VARCHAR(MAX),
        Proposal_File VARBINARY(MAX),

        CONSTRAINT FK_Proposal_Project
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

        CONSTRAINT FK_Proposal_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID)
    );
END;


-- =====================================================
-- 5. PROJECT ASSIGNMENT TABLE
-- =====================================================

IF OBJECT_ID('dbo.Project_Assignment', 'U') IS NULL
BEGIN
    CREATE TABLE Project_Assignment (
        Project_ID INT NOT NULL,
        Freelancer_ID INT NOT NULL,
        Assigned_Date DATE NOT NULL,
        Price DECIMAL(10,2),
        Assignment_Status VARCHAR(50),

        CONSTRAINT PK_Project_Assignment
        PRIMARY KEY (Project_ID, Freelancer_ID),

        CONSTRAINT FK_Assignment_Project
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

        CONSTRAINT FK_Assignment_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID)
    );
END;


-- =====================================================
-- 6. FUNCTIONS
-- =====================================================

-- FUNCTION: CALCULATE AVERAGE FREELANCER RATING
-- Created only when Review table exists.

IF OBJECT_ID('dbo.Review', 'U') IS NOT NULL
BEGIN
    EXEC(N'
    CREATE OR ALTER FUNCTION dbo.fn_average_freelancer_rating
    (
        @User_ID INT
    )
    RETURNS DECIMAL(2,1)
    AS
    BEGIN
        DECLARE @Average_Rating DECIMAL(2,1);

        SELECT @Average_Rating = ROUND(AVG(Rating), 1)
        FROM dbo.Review
        WHERE Receiver_ID = @User_ID;

        RETURN @Average_Rating;
    END;
    ');
END;


-- MEMBER 5: FUNCTION TO CALCULATE TOTAL AI SERVICES

EXEC(N'
CREATE OR ALTER FUNCTION dbo.fn_GetTotalAIServices()
RETURNS INT
AS
BEGIN
    DECLARE @TotalServices INT;

    SELECT @TotalServices = COUNT(*)
    FROM dbo.AI_Service;

    RETURN @TotalServices;
END;
');


-- =====================================================
-- 7. TRIGGERS
-- =====================================================

-- TRIGGER: UPDATE ASSIGNMENT STATUS AFTER PAYMENT INSERT

-- Created only when Payment table exists.

IF OBJECT_ID('dbo.Payment', 'U') IS NOT NULL
BEGIN
    EXEC(N'
    CREATE OR ALTER TRIGGER dbo.trg_payment_after_insert
    ON dbo.Payment
    AFTER INSERT
    AS
    BEGIN
        SET NOCOUNT ON;

        UPDATE PA
        SET PA.Assignment_Status = ''Active''
        FROM dbo.Project_Assignment PA
        INNER JOIN inserted I
            ON PA.Project_ID = I.Project_ID;
    END;
    ');
END;


-- =====================================================
-- 8. CLIENT PROJECT MODULE STORED PROCEDURES
-- =====================================================


-- 1. ADD NEW PROJECT

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_AddProject
    @Client_ID INT,
    @Project_Title NVARCHAR(150),
    @Project_Description NVARCHAR(MAX),
    @Budget DECIMAL(10,2),
    @Deadline DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM Client C
        INNER JOIN [User] U
            ON C.Client_ID = U.User_ID
        WHERE C.Client_ID = @Client_ID
          AND U.User_Type = ''Client''
    )
    BEGIN
        THROW 50001, ''Invalid Client ID.'', 1;
    END;

    IF NULLIF(LTRIM(RTRIM(@Project_Title)), '''') IS NULL
    BEGIN
        THROW 50002, ''Project title is required.'', 1;
    END;

    IF NULLIF(LTRIM(RTRIM(@Project_Description)), '''') IS NULL
    BEGIN
        THROW 50003, ''Project description is required.'', 1;
    END;

    IF @Budget IS NULL OR @Budget <= 0
    BEGIN
        THROW 50004, ''Budget must be greater than zero.'', 1;
    END;

    IF @Deadline IS NOT NULL
       AND @Deadline < CAST(GETDATE() AS DATE)
    BEGIN
        THROW 50005, ''Deadline cannot be in the past.'', 1;
    END;

    INSERT INTO Project
    (
        Client_ID,
        Project_Title,
        Project_Description,
        Budget,
        Deadline
    )
    VALUES
    (
        @Client_ID,
        @Project_Title,
        @Project_Description,
        @Budget,
        @Deadline
    );

    SELECT
        SCOPE_IDENTITY() AS New_Project_ID,
        ''Project created successfully.'' AS Message;
END;
');


-- 2. UPDATE PROJECT

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_UpdateProject
    @Project_ID INT,
    @Client_ID INT,
    @Project_Title NVARCHAR(150),
    @Project_Description NVARCHAR(MAX),
    @Budget DECIMAL(10,2),
    @Deadline DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM Project
        WHERE Project_ID = @Project_ID
          AND Client_ID = @Client_ID
    )
    BEGIN
        THROW 50006, ''Project not found for this client.'', 1;
    END;

    IF NULLIF(LTRIM(RTRIM(@Project_Title)), '''') IS NULL
        THROW 50007, ''Project title is required.'', 1;

    IF NULLIF(LTRIM(RTRIM(@Project_Description)), '''') IS NULL
        THROW 50008, ''Project description is required.'', 1;

    IF @Budget IS NULL OR @Budget <= 0
        THROW 50009, ''Budget must be greater than zero.'', 1;

    IF @Deadline IS NOT NULL
       AND @Deadline < CAST(GETDATE() AS DATE)
        THROW 50010, ''Deadline cannot be in the past.'', 1;

    UPDATE Project
    SET
        Project_Title = @Project_Title,
        Project_Description = @Project_Description,
        Budget = @Budget,
        Deadline = @Deadline
    WHERE Project_ID = @Project_ID
      AND Client_ID = @Client_ID;

    SELECT ''Project updated successfully.'' AS Message;
END;
');


-- 3. VIEW ALL PROJECTS OF A CLIENT

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_GetClientProjects
    @Client_ID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM Project
    WHERE Client_ID = @Client_ID
    ORDER BY Posted_Date DESC;
END;
');


-- 4. VIEW PROJECT BY ID

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_GetProjectByID
    @Project_ID INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT *
    FROM Project
    WHERE Project_ID = @Project_ID;
END;
');


-- 5. UPDATE PROJECT STATUS

EXEC(N'
CREATE OR ALTER PROCEDURE dbo.usp_UpdateProjectStatus
    @Project_ID INT,
    @Client_ID INT,
    @Project_Status NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    IF @Project_Status IS NULL
       OR @Project_Status NOT IN
       (''Open'', ''In Progress'', ''Completed'', ''Cancelled'')
    BEGIN
        THROW 50011, ''Invalid project status.'', 1;
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM Project
        WHERE Project_ID = @Project_ID
          AND Client_ID = @Client_ID
    )
    BEGIN
        THROW 50012, ''Project not found for this client.'', 1;
    END;

    UPDATE Project
    SET Project_Status = @Project_Status
    WHERE Project_ID = @Project_ID
      AND Client_ID = @Client_ID;

    SELECT ''Project status updated successfully.'' AS Message;
END;
');


-- =====================================================
-- 9. VIEWS
-- =====================================================

-- VIEW: CLIENT PROJECT DETAILS

EXEC(N'
CREATE OR ALTER VIEW dbo.vw_ClientProjects
AS
SELECT
    P.Project_ID,
    P.Client_ID,
    U.Firstname,
    U.Lastname,
    P.Project_Title,
    P.Project_Description,
    P.Budget,
    P.Deadline,
    P.Project_Status,
    P.Posted_Date
FROM dbo.Project P
INNER JOIN dbo.Client C
    ON P.Client_ID = C.Client_ID
INNER JOIN dbo.[User] U
    ON C.Client_ID = U.User_ID;
');


-- =====================================================
-- END OF FREELANCING PLATFORM DATABASE SCRIPT
-- =====================================================
