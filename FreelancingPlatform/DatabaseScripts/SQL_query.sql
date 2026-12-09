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
    Email NVARCHAR(100) UNIQUE,
    Contact_Num NVARCHAR(20),
    [Password] NVARCHAR(255) NOT NULL,
    User_Type NVARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL
        CONSTRAINT DF_User_IsActive DEFAULT (1),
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
    Skill_ID INT IDENTITY(50,1) PRIMARY KEY,
    Skill NVARCHAR(100) NOT NULL UNIQUE
);

--AI_Service Table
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

--Review Table
CREATE TABLE Review(
    Review_ID INT IDENTITY(50,1) PRIMARY KEY,
    Sender_ID INT NOT NULL,
    Receiver_ID INT NOT NULL,
    Review NVARCHAR(MAX),
    Review_Rating DECIMAL(2,1) NOT NULL,

    CONSTRAINT FK_Review_User
        FOREIGN KEY (Sender_ID)
        REFERENCES [User](User_ID),

    CONSTRAINT FK_Review_Usr
        FOREIGN KEY (Receiver_ID)
        REFERENCES [User](User_ID)
);

--Project Table
CREATE TABLE Project (
    Project_ID INT IDENTITY(1,1) PRIMARY KEY,
    Client_ID INT NOT NULL,
    Project_Title NVARCHAR(200) NOT NULL,
    Project_Description NVARCHAR(MAX),
    Project_Date DATE NOT NULL DEFAULT GETDATE(),
    Project_Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    Project_File VARBINARY(MAX)

    CONSTRAINT FK_Project_Client
        FOREIGN KEY (Client_ID)
        REFERENCES Client(Client_ID)
);

--Project_Required_Skill Table
CREATE TABLE Project_Required_Skill (
    Project_ID INT,
    Skill_ID INT,

    CONSTRAINT PK_Project_Skill
        PRIMARY KEY (Project_ID, Skill_ID),

    CONSTRAINT FK_Project_Skill
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

    CONSTRAINT FK_Skill_Project
        FOREIGN KEY (Skill_ID)
        REFERENCES AI_Skill(Skill_ID)
);

--Project_Service Table
CREATE TABLE Project_Service (
    Project_ID INT,
    Service_ID INT,

    CONSTRAINT PK_Project_Service
        PRIMARY KEY (Project_ID, Service_ID),

    CONSTRAINT FK_Project_Service
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

    CONSTRAINT FK_Service_Project
        FOREIGN KEY (Service_ID)
        REFERENCES AI_Service(Service_ID)
);

--Proposal Table
CREATE TABLE Proposal (
    Proposal_ID INT IDENTITY(100,1) PRIMARY KEY,
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Proposal_Date DATE NOT NULL,
    Proposal_Description VARCHAR(MAX),
    Proposal_File VARBINARY(MAX),

    CONSTRAINT FK_Proposal_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID),

    CONSTRAINT FK_Proposal_Project
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID)
);

--Project_Assignment Table
CREATE TABLE Project_Assignment (
    Project_ID INT NOT NULL,
    Freelancer_ID INT NOT NULL,
    Assigned_Date DATE NOT NULL DEFAULT GETDATE(),
    Price DECIMAL(10,2),
    Assignment_Status NVARCHAR(50) NOT NULL DEFAULT 'Pending',
    -- Primary Key
    PRIMARY KEY (Project_ID, Freelancer_ID),

    CONSTRAINT FK_Assignment_Project
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

    CONSTRAINT FK_Assignment_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID)
);

--Paymnet Table
CREATE TABLE Payment (
    Payment_ID INT PRIMARY KEY IDENTITY(1,1),
    Freelancer_ID INT NOT NULL,
    Project_ID INT NOT NULL,
    Amount DECIMAL(8,2) NOT NULL,
    Payment_Date DATE NOT NULL DEFAULT GETDATE(),
    Payment_Status NVARCHAR(50),

    CONSTRAINT FK_Payment_Project
        FOREIGN KEY (Project_ID)
        REFERENCES Project(Project_ID),

    CONSTRAINT FK_Payment_Freelancer
        FOREIGN KEY (Freelancer_ID)
        REFERENCES Freelancer(Freelancer_ID)
);


    -- Functions
--Function to Calculate Average Rating of a Freelancer or a Client
CREATE FUNCTION fn_average_freelancer_rating (@User_ID INT)
RETURNS DECIMAL(2,1)
AS
BEGIN
    DECLARE @average_rating DECIMAL(2,1);

    SELECT @average_rating = ROUND(AVG(Review_Rating), 1)
      FROM Review
     WHERE Receiver_ID = @User_ID;

    -- Return NULL when the freelancer has not received any rated reviews.
    RETURN @average_rating;
END;

--Function to Calculate Total AI Services
CREATE FUNCTION fn_GetTotalAIServices()
RETURNS INT
AS
BEGIN
    DECLARE @TotalServices INT;

    SELECT @TotalServices = COUNT(*)
    FROM dbo.AI_Service;

    RETURN @TotalServices;
END;


    -- Triggers
-- Maintain assignment status and freelancer payment totals for every payment change.
-- The delta calculation is set-based, so it also handles multi-row statements,
-- amount edits, freelancer/project reassignment, and payment deletion.
CREATE OR ALTER TRIGGER trg_payment_after_insert
ON Payment
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- A recorded or edited payment activates its matching project assignment.
    UPDATE PA
    SET PA.Assignment_Status = 'Active'
    FROM Project_Assignment AS PA
    INNER JOIN (SELECT DISTINCT Project_ID, Freelancer_ID FROM inserted) AS I
        ON I.Project_ID = PA.Project_ID
       AND I.Freelancer_ID = PA.Freelancer_ID;

    -- Keep Earnings synchronized with the net payment-row amount change.
    ;WITH PaymentDeltas AS
    (
        SELECT Freelancer_ID, SUM(Amount) AS Amount_Delta
        FROM inserted
        GROUP BY Freelancer_ID

        UNION ALL

        SELECT Freelancer_ID, -SUM(Amount) AS Amount_Delta
        FROM deleted
        GROUP BY Freelancer_ID
    ), NetDeltas AS
    (
        SELECT Freelancer_ID, SUM(Amount_Delta) AS Amount_Delta
        FROM PaymentDeltas
        GROUP BY Freelancer_ID
    )
    UPDATE F
    SET F.Earnings = ISNULL(F.Earnings, 0) + D.Amount_Delta
    FROM Freelancer AS F
    INNER JOIN NetDeltas AS D ON D.Freelancer_ID = F.Freelancer_ID
    WHERE D.Amount_Delta <> 0;
END;

--Trigger for Project Assignment deleting
CREATE OR ALTER TRIGGER trg_assignment_after_delete
ON Project_Assignment
AFTER DELETE
AS
BEGIN
    --Withdraw from Freelancer Earnings
    UPDATE F
    SET F.Earnings = F.Earnings - D.Price
    FROM Freelancer F
    INNER JOIN deleted D
    ON F.Freelancer_ID = D.Freelancer_ID;
    --Change the Status if Project has no Assignments
    UPDATE P
    SET P.Project_Status = 'Reassignment Required'
    FROM Project P
    WHERE NOT EXISTS (
        SELECT 1
        FROM Project_Assignment PA
        WHERE PA.Project_ID = P.Project_ID
    );
END;


    -- Stored Procedures
--Stored Procedure to add a freelancer
CREATE PROCEDURE sp_AddFreelancer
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
    DECLARE @User_ID INT;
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
CREATE PROCEDURE sp_AddClient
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
    DECLARE @User_ID INT;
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
    @Project_Description NVARCHAR(MAX),
    @Project_File VARBINARY(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM Client C
        INNER JOIN [User] U
            ON C.Client_ID = U.User_ID
        WHERE C.Client_ID = @Client_ID
          AND U.User_Type = 'Client'
    )
    INSERT INTO Project
    (
        Client_ID,
        Project_Title,
        Project_Description,
        Project_File
    )
    VALUES
    (
        @Client_ID,
        @Project_Title,
        @Project_Description,
        @Project_File
    );

    SELECT
        SCOPE_IDENTITY() AS New_Project_ID,
        'Project created successfully.' AS Message;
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
FROM [User];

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