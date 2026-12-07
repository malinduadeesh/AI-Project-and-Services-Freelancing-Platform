IF COL_LENGTH('dbo.User', 'IsActive') IS NULL
BEGIN
    ALTER TABLE dbo.[User]
    ADD IsActive BIT NOT NULL
        CONSTRAINT DF_User_IsActive DEFAULT (1);
END;