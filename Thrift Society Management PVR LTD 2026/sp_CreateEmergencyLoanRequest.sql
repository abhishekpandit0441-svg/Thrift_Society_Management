CREATE OR ALTER PROCEDURE [dbo].[sp_CreateEmergencyLoanRequest]
    @MemberId           INT,
    @LoanAmount         DECIMAL(18,2),
    @InterestRate       DECIMAL(5,2),
    @TotalEMIs          INT,
    @Reason             NVARCHAR(500),
    @RequestedLeaderId  INT = NULL,
    @ActionBy           NVARCHAR(256) = NULL,

    @NewRequestId       INT OUTPUT,
    @ResultCode         INT OUTPUT,
    @ResultMessage      NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        
        IF NOT EXISTS (SELECT 1 FROM Members WHERE Id = @MemberId)
        BEGIN
            SET @ResultCode = 1;
            SET @ResultMessage = 'Invalid Member';
            RETURN;
        END

        
        IF EXISTS (
            SELECT 1 FROM EmergencyLoans 
            WHERE MemberId = @MemberId AND IsClosed = 0 AND IsDeleted = 0
        )
        BEGIN
            SET @ResultCode = 2;
            SET @ResultMessage = 'Cannot create request. Member already has an active loan.';
            RETURN;
        END

        
        IF EXISTS (
            SELECT 1 FROM EmergencyLoanRequests
            WHERE MemberId = @MemberId AND Status = 0   
        )
        BEGIN
            SET @ResultCode = 3;
            SET @ResultMessage = 'Emergency loan request already submitted.';
            RETURN;
        END

        
        INSERT INTO EmergencyLoanRequests
            (MemberId, LoanAmount, InterestRate, TotalEMIs, Reason, RequestedLeaderId, Status, RequestedAt, ActionAt, ActionBy, DocumentPath)
        VALUES
            (@MemberId, @LoanAmount, @InterestRate, @TotalEMIs, @Reason, @RequestedLeaderId, 0, GETDATE(), GETDATE(), @ActionBy, NULL);

        SET @NewRequestId = SCOPE_IDENTITY();
        SET @ResultCode = 0;
        SET @ResultMessage = 'Emergency Loan Request Submitted Successfully';

    END TRY
    BEGIN CATCH
        SET @ResultCode = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
GO

    
CREATE OR ALTER TRIGGER [dbo].[trg_EmergencyLoanRequest_Notification]
ON [dbo].[EmergencyLoanRequests]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    
    INSERT INTO SystemNotifications (Title, Message, Module, Type, ReferenceId, IsRead, CreatedAt, CreatedBy)
    SELECT 
        'New Emergency Loan Request',
        CONCAT('Member ', m.MemberFullName, ' (', m.MemberCode, ') has requested an emergency loan of ₹', CAST(i.LoanAmount AS VARCHAR(20)), '.'),
        'EmergencyLoan',
        4,  
        i.Id,
        0,  
        GETDATE(),
        i.ActionBy
    FROM inserted i
    JOIN Members m ON i.MemberId = m.Id;
END;
GO
