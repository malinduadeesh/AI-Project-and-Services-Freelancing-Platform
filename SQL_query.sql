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

    CONSTRAINT FK_Freelancer_User
        FOREIGN KEY (Freelancer_ID)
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
        REFERENCES [User](User_ID)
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
ON Payment
BEGIN
    UPDATE Project_Assignment PA
    SET PA.Assignment_Status = 'Active'
    INNER JOIN inserted I
    ON PA.Project_ID = I.Project_ID;
END;


    -- Stored Procedures



    -- Views
