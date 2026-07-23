CREATE OR ALTER PROCEDURE [dbo].[sp_UpdateEmergencyLoan]
    @LoanId             INT,
    @LoanAmount         DECIMAL(18,2),
    @InterestRate       DECIMAL(5,2),
    @TotalEMIs          INT,
    @StartDate          DATE,
    @Reason             NVARCHAR(500),
    @IsActive           BIT,
    @UpdatedBy          NVARCHAR(256),

    @ResultCode         INT OUTPUT,
    @ResultMessage      NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        
        IF NOT EXISTS (SELECT 1 FROM EmergencyLoans WHERE Id = @LoanId AND IsDeleted = 0)
        BEGIN
            SET @ResultCode    = 1;
            SET @ResultMessage = 'Emergency Loan not found.';
            RETURN;
        END

        -- Check if there are any ledger entries (payments) already made.
        -- If so, updating LoanAmount or EMIs might lead to inconsistency, but for now we'll allow recalculation.
        
        DECLARE @Years DECIMAL(18,6) = @TotalEMIs / 12.0;
        DECLARE @TotalInterest DECIMAL(18,2) = ROUND((@LoanAmount * @InterestRate * @Years) / 100.0, 2);
        DECLARE @TotalPayable DECIMAL(18,2) = ROUND(@LoanAmount + @TotalInterest, 2);
        DECLARE @MonthlyEMI DECIMAL(18,2) = ROUND(@TotalPayable / @TotalEMIs, 2);
        DECLARE @EndDate DATE = DATEADD(MONTH, @TotalEMIs, @StartDate);
        
        UPDATE EmergencyLoans
        SET 
            LoanAmount = @LoanAmount,
            ApprovedAmount = @LoanAmount,
            InterestRate = @InterestRate,
            TotalEMIs = @TotalEMIs,
            MonthlyEMI = @MonthlyEMI,
            TotalPayable = @TotalPayable,
            StartDate = @StartDate,
            EndDate = @EndDate,
            Reason = @Reason,
            IsActive = @IsActive,
            UpdatedAt = GETDATE(),
            UpdatedBy = @UpdatedBy
        WHERE Id = @LoanId;

        SET @ResultCode    = 0;
        SET @ResultMessage = 'Emergency Loan updated successfully.';

    END TRY
    BEGIN CATCH
        SET @ResultCode    = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
GO

CREATE OR ALTER TRIGGER [dbo].[trg_EmergencyLoan_Update_Notification]
ON [dbo].[EmergencyLoans]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- We only want to trigger notification if there's an actual update on important fields,
    -- but for simplicity, we trigger on any update unless IsDeleted is changed to 1 (handled elsewhere maybe).
    
    INSERT INTO SystemNotifications (Title, Message, Module, Type, ReferenceId, IsRead, CreatedAt, CreatedBy)
    SELECT 
        'Emergency Loan Updated',
        CONCAT('Emergency Loan #', i.Id, ' for member ', m.MemberFullName, ' (', m.MemberCode, ') has been updated.'),
        'EmergencyLoan',
        0,  -- NotificationType.Info (Info = 0)
        i.Id,
        0,  
        GETDATE(),
        i.UpdatedBy
    FROM inserted i
    JOIN Members m ON i.MemberId = m.Id
    -- Optional: Only notify if UpdatedBy is set (to avoid triggering on internal system changes where UpdatedBy might be null)
    WHERE i.UpdatedBy IS NOT NULL;
END;
GO
