CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateEmergencyLoanRequest]
    @Id                 INT,
    @LoanAmount         DECIMAL(18,2),
    @InterestRate       DECIMAL(5,2),
    @TotalEMIs          INT,
    @Reason             NVARCHAR(500),
    @RequestedLeaderId  INT = NULL,
    @ActionBy           NVARCHAR(256) = NULL,

    @ResultCode         INT OUTPUT,
    @ResultMessage      NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
       
        IF NOT EXISTS (SELECT 1 FROM EmergencyLoanRequests WHERE Id = @Id)
        BEGIN
            SET @ResultCode = 1;
            SET @ResultMessage = 'Emergency Loan Request not found.';
            RETURN;
        END

       
        DECLARE @MemberId INT;
        SELECT @MemberId = MemberId FROM EmergencyLoanRequests WHERE Id = @Id;

      
        IF EXISTS (
            SELECT 1 FROM EmergencyLoans 
            WHERE MemberId = @MemberId AND IsClosed = 0 AND IsDeleted = 0
        )
        BEGIN
            SET @ResultCode = 2;
            SET @ResultMessage = 'Cannot update request. Member already has an active loan.';
            RETURN;
        END

      
        UPDATE EmergencyLoanRequests
        SET 
            LoanAmount = @LoanAmount,
            InterestRate = @InterestRate,
            TotalEMIs = @TotalEMIs,
            Reason = @Reason,
            RequestedLeaderId = @RequestedLeaderId,
            ActionAt = GETDATE(),
            ActionBy = @ActionBy
        WHERE Id = @Id;

        SET @ResultCode = 0;
        SET @ResultMessage = 'Emergency Loan Request Updated Successfully';

    END TRY
    BEGIN CATCH
        SET @ResultCode = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
GO
