
USE FreelancingPlatformDB;
GO

-- CLIENT PROJECT MODULE TESTING
-- Test 1: Invalid Budget
BEGIN TRY
    EXEC dbo.usp_AddProject
        @Client_ID = 1,
        @Project_Title = 'Test Project',
        @Project_Description = 'Testing invalid budget',
        @Budget = 0,
        @Deadline = NULL;

    PRINT 'TEST 1 FAILED: Invalid budget accepted.';
END TRY
BEGIN CATCH
    PRINT 'TEST 1 PASSED: Invalid budget rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;
GO

-- Test 2: Invalid Project Status
BEGIN TRY
    EXEC dbo.usp_UpdateProjectStatus
        @Project_ID = 1,
        @Client_ID = 1,
        @Project_Status = 'Invalid Status';

    PRINT 'TEST 2 FAILED: Invalid status accepted.';
END TRY
BEGIN CATCH
    PRINT 'TEST 2 PASSED: Invalid status rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;
GO

-- Test 3: Invalid Client ID
BEGIN TRY
    EXEC dbo.usp_AddProject
        @Client_ID = 999999,
        @Project_Title = 'Test Project',
        @Project_Description = 'Testing invalid client',
        @Budget = 5000,
        @Deadline = NULL;

    PRINT 'TEST 3 FAILED: Invalid client accepted.';
END TRY
BEGIN CATCH
    PRINT 'TEST 3 PASSED: Invalid client rejected.';
    PRINT ERROR_MESSAGE();
END CATCH;
GO

-- Test 4: Retrieve Client Projects
EXEC dbo.usp_GetClientProjects
    @Client_ID = 1;
GO

-- Test 5: Retrieve Project By ID
EXEC dbo.usp_GetProjectByID
    @Project_ID = 1;
GO

PRINT 'CLIENT PROJECT MODULE TESTING COMPLETED.';
GO
