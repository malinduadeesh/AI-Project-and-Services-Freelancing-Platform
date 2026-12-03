    -- Database Creation
CREATE DATABASE FreelancingPlatformDB;

USE FreelancingPlatformDB;


    -- Table Creation
--User Table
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
        CHECK (User_Type IN ('Freelancer', 'Client', 'Admin', 'Manager'))
);

--Freelancer Table
CREATE TABLE Freelancer (
    Freelancer_ID INT PRIMARY KEY,
    Freelancer_Description NVARCHAR(MAX),
    Git NVARCHAR(255),
    Earnings DECIMAL(10,2),

    CONSTRAINT FK_Freelancer_User
        FOREIGN KEY (Freelancer_ID)
        REFERENCES [User](User_ID)
);

--Client Table
CREATE TABLE Client (
    Client_ID INT PRIMARY KEY,
    Client_Description NVARCHAR(MAX),

    CONSTRAINT FK_Client_User
        FOREIGN KEY (Client_ID)
        REFERENCES [User](User_ID)
);

--AI_Skill Table
CREATE TABLE AI_Skill (
    Skill_ID INT IDENTITY(1,1) PRIMARY KEY,
    Skill NVARCHAR(100) NOT NULL UNIQUE
);

--Ai_Service Table
CREATE TABLE AI_Service (
    Service_ID INT IDENTITY(1,1) PRIMARY KEY,
    Service NVARCHAR(100) NOT NULL UNIQUE
);

--Freelancer_Skill Table
CREATE TABLE Freelancer_Skill (
    Freelancer_ID INT NOT NULL,
    Skill_ID INT NOT NULL,
    -- Primary Key
    CONSTRAINT PK_Freelancer_Skill
        PRIMARY KEY (Freelancer_ID, Skill_ID),

    CONSTRAINT FK_Freelancer_Skill_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID),

    CONSTRAINT FK_Freelancer_Skill_Skill
        FOREIGN KEY (Skill_ID)
        REFERENCES AI_Skill(Skill_ID)
);

--Freelancer_Service Table
CREATE TABLE Freelancer_Service (
    Freelancer_ID INT NOT NULL,
    Service_ID INT NOT NULL,
    -- Primary Key
    CONSTRAINT PK_Freelancer_Service
        PRIMARY KEY (Freelancer_ID, Service_ID),

    CONSTRAINT FK_Freelancer_Service_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID),

    CONSTRAINT FK_Freelancer_Service_Service
        FOREIGN KEY (Service_ID)
        REFERENCES AI_Service(Service_ID)
);

--Complaint Table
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

--Project Table
CREATE TABLE Project (
    Project_ID INT IDENTITY() PRIMARY KEY,
    Client_ID INT NOT NULL,
    Project_Title NVARCHAR(200) NOT NULL,
    Project_Description NVARCHAR(MAX),
    Project_Date DATETIME NOT NULL DEFAULT GETDATE(),
    Project_Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    Project_File VARBINARY(MAX)

    CONSTRAINT FK_Project_Client
        FOREIGN KEY (Client_ID)
        REFERENCES Client(Client_ID)
);

--Proposal Table
CREATE TABLE Proposal (
    Proposal_ID INT IDENTITY(1,1) PRIMARY KEY,
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Proposal_Date DATE NOT NULL,
    Proposal_Description VARCHAR(MAX),
    Proposal_File VARBINARY(MAX),

    CONSTRAINT FK_Freelancer_User
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID)
);

--Project_Assignment Table
CREATE TABLE Project_Assignment (
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Assigned_Date DATE NOT NULL,
    Price DECIMAL(10,2),
    Assignment_Status VARCHAR(50),
    -- Primary Key
    PRIMARY KEY (Project_ID, Freelancer_ID)

    CONSTRAINT FK_Project_Assignment
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID)

    CONSTRAINT FK_Freelancer_Assignment
        FOREIGN KEY (Freelancer_ID)
        REFERENCES [User](User_ID)
);


    -- Functions
--Function to Calculate Average Rating of a Freelancer or a Client
CREATE FUNCTION fn_average_freelancer_rating(@User_ID INT)
RETURNS DECIMAL(2,1)
AS
BEGIN
    DECLARE v_average_rating DECIMAL(2,1) DEFAULT NULL;

    SELECT ROUND(AVG(Rating), 1)
      INTO v_average_rating
      FROM Review
     WHERE Receiver_ID = @User_ID;

    -- Return NULL when the freelancer has not received any rated reviews.
    RETURN v_average_rating;
END;

-- Member 5: Function to Calculate Total AI Services
CREATE FUNCTION dbo.fn_GetTotalAIServices()
RETURNS INT
AS
BEGIN
    DECLARE @TotalServices INT;

    SELECT @TotalServices = COUNT(*)
    FROM dbo.AI_Service;

    RETURN @TotalServices;
END;


    -- Triggers
--Trigger on Payment Insertions
CREATE OR ALTER TRIGGER trg_payment_after_insert
AFTER INSERT
ON Payment P
BEGIN
    UPDATE Project_Assignment PA
    SET PA.Assignment_Status = 'Active'
    INNER JOIN inserted I
    ON PA.Project_ID = I.Project_ID;

    UPDATE Freelancer F
    SET F.Earnings = F.Earnings + P.Amount
    INNER JOIN inserted I
    ON F.Freelancer_ID = I.Freelancer_ID;
END;


    -- Stored Procedures
--Stored Procedure to add a freelancer
CREATE sp_AddFreelancer
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Git NVARCHAR(255),
    @Description NVARCHAR(MAX),
    User_Type NVARCHAR(20)
AS
BEGIN
    INSERT INTO [User] (
        Firstname,
        Lastname,
        Username,
        Email,
        Contact_Num,
        [Password],
        User_Type
    )
    VALUES (
        @Firstname,
        @Lastname,
        @Username,
        @Email,
        @Contact_Num,
        @Password,
        'Freelancer'
    );
    @DECLARE @User_ID INT;
    SET @User_ID = SCOPE_IDENTITY();
    INSERT INTO Freelancer (
        Freelancer_ID,
        Freelancer_Description,
        Git
    )
    VALUES (
        @User_ID,
        @Description,
        @Git
    );
END;

--Stored Procedure to add a client
CREATE sp_AddFreelancer
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Git NVARCHAR(255),
    @Description NVARCHAR(MAX),
    User_Type NVARCHAR(20)
AS
BEGIN
    INSERT INTO [User] (
        Firstname,
        Lastname,
        Username,
        Email,
        Contact_Num,
        [Password],
        User_Type
    )
    VALUES (
        @Firstname,
        @Lastname,
        @Username,
        @Email,
        @Contact_Num,
        @Password,
        'Client'
    );
    @DECLARE @User_ID INT;
    SET @User_ID = SCOPE_IDENTITY();
    INSERT INTO Client (
        Client_ID,
        Client_Description
    )
    VALUES (
        @User_ID,
        @Description
    );
END;


    -- Views
--View for User details
CREATE VIEW vw_User
AS
SELECT
    Username,
    CONCAT(Firstname, ' ', Lastname) AS [Name],
    Email,
    Contact_Num,
    User_Type AS [Role]
FROM User;

--View to Project Assignments
CREATE VIEW vw_ProjectAssignments
AS
SELECT
    C.Firstname + ' ' + C.Lastname AS Client_FullName,
    F.Firstname + ' ' + F.Lastname AS Freelancer_FullName,
    P.Project_Title,
    PA.Price,
    PA.Assigned_Date
FROM Project_Assignment PA
    INNER JOIN Project P
        ON PA.Project_ID = P.Project_ID
    INNER JOIN [User] C
        ON P.Client_ID = C.User_ID
    INNER JOIN [User] F
        ON PA.Freelancer_ID = F.User_ID;
ORDER BY PA.Assigned_Date DESC;


    -- Triggers
--Trigger on Payment Insertions
CREATE OR ALTER TRIGGER trg_payment_after_insert
AFTER INSERT
ON Payment P
BEGIN
    UPDATE Project_Assignment PA
    SET PA.Assignment_Status = 'Active'
    INNER JOIN inserted I
    ON PA.Project_ID = I.Project_ID;

    UPDATE Freelancer F
    SET F.Earnings = F.Earnings + P.Amount
    INNER JOIN inserted I
    ON F.Freelancer_ID = I.Freelancer_ID;
END;


    -- Stored Procedures
--Stored Procedure to add a freelancer
CREATE sp_AddFreelancer
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Git NVARCHAR(255),
    @Description NVARCHAR(MAX),
    User_Type NVARCHAR(20)
AS
BEGIN
    INSERT INTO [User] (
        Firstname,
        Lastname,
        Username,
        Email,
        Contact_Num,
        [Password],
        User_Type
    )
    VALUES (
        @Firstname,
        @Lastname,
        @Username,
        @Email,
        @Contact_Num,
        @Password,
        'Freelancer'
    );
    @DECLARE @User_ID INT;
    SET @User_ID = SCOPE_IDENTITY();
    INSERT INTO Freelancer (
        Freelancer_ID,
        Freelancer_Description,
        Git
    )
    VALUES (
        @User_ID,
        @Description,
        @Git
    );
END;

--Stored Procedure to add a client
CREATE sp_AddFreelancer
    @Firstname NVARCHAR(50),
    @Lastname NVARCHAR(50),
    @Username NVARCHAR(50),
    @Email NVARCHAR(100),
    @Contact_Num NVARCHAR(20),
    @Password NVARCHAR(255),
    @Git NVARCHAR(255),
    @Description NVARCHAR(MAX),
    User_Type NVARCHAR(20)
AS
BEGIN
    INSERT INTO [User] (
        Firstname,
        Lastname,
        Username,
        Email,
        Contact_Num,
        [Password],
        User_Type
    )
    VALUES (
        @Firstname,
        @Lastname,
        @Username,
        @Email,
        @Contact_Num,
        @Password,
        'Client'
    );
    @DECLARE @User_ID INT;
    SET @User_ID = SCOPE_IDENTITY();
    INSERT INTO Client (
        Client_ID,
        Client_Description
    )
    VALUES (
        @User_ID,
        @Description
    );
END;

--Stored Procedure to Add Projects
CREATE OR ALTER PROCEDURE sp_AddProject
    @Client_ID INT,
    @Project_Title NVARCHAR(150),
    @Project_Description NVARCHAR(MAX)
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


    -- Views
--View for User details
CREATE VIEW vw_User
AS
SELECT
    Username,
    CONCAT(Firstname, ' ', Lastname) AS [Name],
    Email,
    Contact_Num,
    User_Type AS [Role]
FROM User;

--View to Project Assignments
CREATE VIEW vw_ProjectAssignments
AS
SELECT
    C.Firstname + ' ' + C.Lastname AS Client_FullName,
    F.Firstname + ' ' + F.Lastname AS Freelancer_FullName,
    P.Project_Title,
    PA.Price,
    PA.Assigned_Date
FROM Project_Assignment PA
    INNER JOIN Project P
        ON PA.Project_ID = P.Project_ID
    INNER JOIN [User] C
        ON P.Client_ID = C.User_ID
    INNER JOIN [User] F
        ON PA.Freelancer_ID = F.User_ID;
ORDER BY PA.Assigned_Date DESC;

-- =============================================
-- MEMBER 3: PROPOSAL STATUS
-- =============================================

USE FreelancingPlatformDB;
GO

-- Add Proposal_Status column
IF COL_LENGTH('dbo.Proposal', 'Proposal_Status') IS NULL
BEGIN
    ALTER TABLE dbo.Proposal
    ADD Proposal_Status VARCHAR(20) NOT NULL
        CONSTRAINT DF_Proposal_Status DEFAULT 'Pending';
END;
GO


-- =============================================
-- MEMBER 3: ASSIGNMENT SQL TRIGGER
-- =============================================

CREATE OR ALTER TRIGGER trg_CreateAssignmentOnProposalAcceptance
ON dbo.Proposal
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Project_Assignment
    (
        Project_ID,
        Freelancer_ID,
        Assigned_Date,
        Assignment_Status
    )
    SELECT
        i.Project_ID,
        i.Freelancer_ID,
        CAST(GETDATE() AS DATE),
        'Assigned'
    FROM inserted i
    INNER JOIN deleted d
        ON i.Proposal_ID = d.Proposal_ID
    WHERE i.Proposal_Status = 'Accepted'
      AND d.Proposal_Status <> 'Accepted'
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.Project_Assignment a
          WHERE a.Project_ID = i.Project_ID

        -- =============================================
-- MEMBER 3: ASSIGNMENT TRACKING VALIDATION
-- =============================================

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = 'CK_ProjectAssignment_Status'
)
BEGIN
    ALTER TABLE dbo.Project_Assignment
    ADD CONSTRAINT CK_ProjectAssignment_Status
    CHECK (
        Assignment_Status IN (
            'Pending',
            'Assigned',
            'In Progress',
            'Completed',
            'Cancelled'
        )
    );
END;
GO
            AND a.Freelancer_ID = i.Freelancer_ID
      );
END;
GO
