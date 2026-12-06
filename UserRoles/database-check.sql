-- Run after applying InitialUsers to a DEVELOPMENT SQL Server database.
-- Every inserted test row is rolled back.
SET XACT_ABORT OFF;
BEGIN TRANSACTION;
DECLARE @UserId uniqueidentifier = NEWID();
INSERT INTO dbo.Users (UserId, Name, Role) VALUES (@UserId, N'Role test', 2);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId AND Role = 2)
BEGIN
    ROLLBACK TRANSACTION;
    THROW 51000, 'Valid role was not persisted.', 1;
END;
BEGIN TRY
    INSERT INTO dbo.Users (UserId, Name, Role) VALUES (NEWID(), N'Invalid role', 3);
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 547
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END;
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'PASS: valid role persisted and invalid role rejected.';
    RETURN;
END CATCH;
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
THROW 51001, 'Invalid role was accepted.', 1;
