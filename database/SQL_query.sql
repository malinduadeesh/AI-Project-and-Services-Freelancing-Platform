/*
 Corrected SQL Server script based on the supplied SQL_query.sql.
 Target: existing database AI_Freelancing_Platform.
 Run on a new/empty database. Existing tables are not dropped.
 No GO statements: programmable objects use EXEC(N'...') to create separate compilation scopes.
 Payment trigger and rating function are intentionally not created:
 their required Payment and Review tables are absent from the supplied schema.
*/
USE [AI_Freelancing_Platform];


-- Tables (dependency order)
CREATE TABLE dbo.[User] (
    User_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Firstname NVARCHAR(50) NOT NULL,
    Lastname NVARCHAR(50) NOT NULL,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    Contact_Num NVARCHAR(20) NULL,
    [Password] NVARCHAR(255) NOT NULL,
    User_Type NVARCHAR(20) NOT NULL,
    CONSTRAINT CK_User_Type CHECK (User_Type IN ('Freelancer','Client','Admin','Manager'))
);


CREATE TABLE dbo.Freelancer (
    Freelancer_ID INT NOT NULL PRIMARY KEY,
    Freelancer_Description NVARCHAR(MAX) NULL,
    Git NVARCHAR(255) NULL,
    Earnings DECIMAL(10,2) NULL,
    CONSTRAINT FK_Freelancer_User FOREIGN KEY (Freelancer_ID) REFERENCES dbo.[User](User_ID)
);


CREATE TABLE dbo.Client (
    Client_ID INT NOT NULL PRIMARY KEY,
    Client_Description NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Client_User FOREIGN KEY (Client_ID) REFERENCES dbo.[User](User_ID)
);


CREATE TABLE dbo.AI_Skill (
    Skill_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Skill NVARCHAR(100) NOT NULL UNIQUE
);


CREATE TABLE dbo.AI_Service (
    Service_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Service NVARCHAR(100) NOT NULL UNIQUE
);


CREATE TABLE dbo.Freelancer_Skill (
    Freelancer_ID INT NOT NULL,
    Skill_ID INT NOT NULL,
    CONSTRAINT PK_Freelancer_Skill PRIMARY KEY (Freelancer_ID, Skill_ID),
    CONSTRAINT FK_Freelancer_Skill_Freelancer FOREIGN KEY (Freelancer_ID) REFERENCES dbo.Freelancer(Freelancer_ID),
    CONSTRAINT FK_Freelancer_Skill_Skill FOREIGN KEY (Skill_ID) REFERENCES dbo.AI_Skill(Skill_ID)
);


CREATE TABLE dbo.Freelancer_Service (
    Freelancer_ID INT NOT NULL,
    Service_ID INT NOT NULL,
    CONSTRAINT PK_Freelancer_Service PRIMARY KEY (Freelancer_ID, Service_ID),
    CONSTRAINT FK_Freelancer_Service_Freelancer FOREIGN KEY (Freelancer_ID) REFERENCES dbo.Freelancer(Freelancer_ID),
    CONSTRAINT FK_Freelancer_Service_Service FOREIGN KEY (Service_ID) REFERENCES dbo.AI_Service(Service_ID)
);


CREATE TABLE dbo.Complaint (
    Complaint_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    User_ID INT NOT NULL,
    Admin_ID INT NULL,
    Complaint NVARCHAR(MAX) NOT NULL,
    Complaint_Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    Complaint_Date DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Complaint_User FOREIGN KEY (User_ID) REFERENCES dbo.[User](User_ID),
    CONSTRAINT FK_Complaint_Admin FOREIGN KEY (Admin_ID) REFERENCES dbo.[User](User_ID)
);


CREATE TABLE dbo.Project (
    Project_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Client_ID INT NOT NULL,
    Project_Title NVARCHAR(200) NOT NULL,
    Project_Description NVARCHAR(MAX) NULL,
    Project_Date DATETIME NOT NULL DEFAULT GETDATE(),
    Project_Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    Project_File VARBINARY(MAX) NULL,
    CONSTRAINT FK_Project_Client FOREIGN KEY (Client_ID) REFERENCES dbo.Client(Client_ID)
);


CREATE TABLE dbo.Proposal (
    Proposal_ID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Proposal_Date DATE NOT NULL,
    Proposal_Description VARCHAR(MAX) NULL,
    Proposal_File VARBINARY(MAX) NULL,
    CONSTRAINT FK_Proposal_Project FOREIGN KEY (Project_ID) REFERENCES dbo.Project(Project_ID),
    CONSTRAINT FK_Proposal_Freelancer FOREIGN KEY (Freelancer_ID) REFERENCES dbo.Freelancer(Freelancer_ID)
);


CREATE TABLE dbo.Project_Assignment (
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Assigned_Date DATE NOT NULL,
    Price DECIMAL(10,2) NULL,
    Assignment_Status VARCHAR(50) NULL,
    CONSTRAINT PK_Project_Assignment PRIMARY KEY (Project_ID, Freelancer_ID),
    CONSTRAINT FK_Project_Assignment_Project FOREIGN KEY (Project_ID) REFERENCES dbo.Project(Project_ID),
    CONSTRAINT FK_Project_Assignment_Freelancer FOREIGN KEY (Freelancer_ID) REFERENCES dbo.Freelancer(Freelancer_ID)
);


-- Function: total AI services
EXEC(N'CREATE OR ALTER FUNCTION dbo.fn_GetTotalAIServices()
RETURNS INT
AS
BEGIN
    DECLARE @TotalServices INT;
    SELECT @TotalServices = COUNT(*) FROM dbo.AI_Service;
    RETURN @TotalServices;
END;');


-- Stored procedure: register a freelancer
EXEC(N'CREATE OR ALTER PROCEDURE dbo.sp_AddFreelancer
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Git NVARCHAR(255),
    @Description NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        INSERT INTO dbo.[User] (Firstname, Lastname, Username, Email, Contact_Num, [Password], User_Type)
        VALUES (@Firstname, @Lastname, @Username, @Email, @Contact_Num, @Password, ''Freelancer'');
        DECLARE @User_ID INT = CONVERT(INT, SCOPE_IDENTITY());
        INSERT INTO dbo.Freelancer (Freelancer_ID, Freelancer_Description, Git)
        VALUES (@User_ID, @Description, @Git);
        COMMIT TRANSACTION;
        SELECT @User_ID AS New_Freelancer_ID;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;');


-- Stored procedure: register a client (fixed duplicate procedure name)
EXEC(N'CREATE OR ALTER PROCEDURE dbo.sp_AddClient
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Description NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        INSERT INTO dbo.[User] (Firstname, Lastname, Username, Email, Contact_Num, [Password], User_Type)
        VALUES (@Firstname, @Lastname, @Username, @Email, @Contact_Num, @Password, ''Client'');
        DECLARE @User_ID INT = CONVERT(INT, SCOPE_IDENTITY());
        INSERT INTO dbo.Client (Client_ID, Client_Description)
        VALUES (@User_ID, @Description);
        COMMIT TRANSACTION;
        SELECT @User_ID AS New_Client_ID;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;');


-- Stored procedure: add a project using columns that actually exist in Project
EXEC(N'CREATE OR ALTER PROCEDURE dbo.sp_AddProject
    @Client_ID INT,
    @Project_Title NVARCHAR(200),
    @Project_Description NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.Client AS C
        INNER JOIN dbo.[User] AS U ON C.Client_ID = U.User_ID
        WHERE C.Client_ID = @Client_ID AND U.User_Type = ''Client''
    )
        THROW 50001, ''Invalid Client ID.'', 1;

    IF NULLIF(LTRIM(RTRIM(@Project_Title)), '''') IS NULL
        THROW 50002, ''Project title is required.'', 1;

    INSERT INTO dbo.Project (Client_ID, Project_Title, Project_Description)
    VALUES (@Client_ID, @Project_Title, @Project_Description);

    SELECT CONVERT(INT, SCOPE_IDENTITY()) AS New_Project_ID,
           ''Project created successfully.'' AS Message;
END;');


-- Views
EXEC(N'CREATE OR ALTER VIEW dbo.vw_User
AS
SELECT Username, CONCAT(Firstname, '' '', Lastname) AS [Name],
       Email, Contact_Num, User_Type AS [Role]
FROM dbo.[User];');


EXEC(N'CREATE OR ALTER VIEW dbo.vw_ProjectAssignments
AS
SELECT C.Firstname + '' '' + C.Lastname AS Client_FullName,
       F.Firstname + '' '' + F.Lastname AS Freelancer_FullName,
       P.Project_Title, PA.Price, PA.Assigned_Date
FROM dbo.Project_Assignment AS PA
INNER JOIN dbo.Project AS P ON PA.Project_ID = P.Project_ID
INNER JOIN dbo.[User] AS C ON P.Client_ID = C.User_ID
INNER JOIN dbo.[User] AS F ON PA.Freelancer_ID = F.User_ID;');


/*
 NOT CREATED: dbo.fn_average_freelancer_rating
 The original references Review(Receiver_ID, Rating), but Review is not
 defined in the supplied file. Add after the real Review schema is available.

 NOT CREATED: dbo.trg_payment_after_insert
 The original references Payment(Project_ID, Freelancer_ID, Amount), but
 Payment is not defined in the supplied file. The original trigger also
 uses invalid SQL Server trigger syntax and repeats twice.
 Add after the real Payment schema and business rules are available.

 SECURITY NOTE: [Password] must contain a securely hashed password, never
 plaintext. Application code must hash passwords before calling procedures.
*/

-- Verification (read-only)
SELECT DB_NAME() AS CurrentDatabase;
SELECT name AS TableName FROM sys.tables ORDER BY name;
SELECT name AS ProcedureName FROM sys.procedures ORDER BY name;
SELECT name AS ViewName FROM sys.views ORDER BY name;
-- SELECT dbo.fn_GetTotalAIServices() AS TotalAIServices;
