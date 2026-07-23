CREATE OR ALTER PROCEDURE [dbo].[sp_CreateEmergencyLoanLedger]
    @EmergencyLoanId INT,
    @Date DATE,
    @Credit DECIMAL(18,2),
    @PaymentMode NVARCHAR(50),
    @TransactionRef NVARCHAR(100),
    @Particulars NVARCHAR(500),
    @CreatedBy NVARCHAR(100),
    @ResultCode INT OUTPUT,
    @ResultMessage NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

      
        DECLARE @MemberId INT, @MonthlyEMI DECIMAL(18,2), @TotalPayable DECIMAL(18,2);
        DECLARE @RepaymentStartDate DATE, @StartDate DATE, @IsClosed BIT, @IsActive BIT;
        
        SELECT 
            @MemberId = MemberId, 
            @MonthlyEMI = MonthlyEMI, 
            @TotalPayable = TotalPayable,
            @RepaymentStartDate = RepaymentStartDate,
            @StartDate = StartDate,
            @IsClosed = IsClosed,
            @IsActive = IsActive
        FROM EmergencyLoans 
        WHERE Id = @EmergencyLoanId AND IsDeleted = 0;

        IF @MemberId IS NULL
        BEGIN
            SET @ResultCode = 1;
            SET @ResultMessage = 'Emergency Loan not found.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        IF @IsClosed = 1 OR @IsActive = 0
        BEGIN
            SET @ResultCode = 2;
            SET @ResultMessage = 'Emergency Loan is already closed or inactive.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

       
        DECLARE @paidEmiCount INT;
        SELECT @paidEmiCount = COUNT(Id) 
        FROM EmergencyLoanLedgers 
        WHERE EmergencyLoanId = @EmergencyLoanId AND Debit > 0 AND IsDeleted = 0;

        DECLARE @DueDate DATE = DATEADD(month, @paidEmiCount, ISNULL(@RepaymentStartDate, @StartDate));
        DECLARE @EmiNumber INT = @paidEmiCount + 1;

     
        DECLARE @Penalty DECIMAL(18,2) = 0;
        IF @Date > @DueDate
        BEGIN
            DECLARE @daysLate INT = DATEDIFF(day, @DueDate, @Date);
            DECLARE @monthsLate INT = CEILING(CAST(@daysLate AS FLOAT) / 30.0);
            IF @monthsLate < 1 SET @monthsLate = 1;
            SET @Penalty = ROUND(@MonthlyEMI * 0.03 * @monthsLate, 2);
        END

     
        DECLARE @lastBalance DECIMAL(18,2);
        SELECT TOP 1 @lastBalance = Balance
        FROM EmergencyLoanLedgers
        WHERE EmergencyLoanId = @EmergencyLoanId AND IsDeleted = 0
        ORDER BY [Date] DESC, Id DESC;

        IF @lastBalance IS NULL SET @lastBalance = @TotalPayable;

        DECLARE @NewBalance DECIMAL(18,2) = ROUND(@lastBalance - @Credit, 2);

     
        IF @Particulars IS NULL OR LTRIM(RTRIM(@Particulars)) = ''
        BEGIN
            DECLARE @emiMonthName NVARCHAR(20) = FORMAT(@DueDate, 'MMM yyyy');
            SET @Particulars = 'EMI #' + CAST(@EmiNumber AS NVARCHAR(10)) + ' for ' + @emiMonthName + 
                               ' | Due: ' + FORMAT(@DueDate, 'dd-MMM-yyyy') + 
                               ' | EMI: ?' + CAST(@MonthlyEMI AS NVARCHAR(20)) + 
                               ' | Penalty: ?' + CAST(@Penalty AS NVARCHAR(20));
        END

       
        INSERT INTO EmergencyLoanLedgers
        (
            EmergencyLoanId, MemberId, EmiNumber, DueDate, [Date], 
            Debit, Credit, Penalty, PaymentMode, TransactionRef, 
            Balance, Particulars, IsDeleted, CreatedAt, CreatedBy
        )
        VALUES
        (
            @EmergencyLoanId, @MemberId, @EmiNumber, @DueDate, @Date, 
            @MonthlyEMI, @Credit, @Penalty, @PaymentMode, @TransactionRef, 
            @NewBalance, @Particulars, 0, GETUTCDATE(), @CreatedBy
        );

      
        IF @NewBalance <= 0
        BEGIN
            UPDATE EmergencyLoans
            SET IsClosed = 1, IsActive = 0, UpdatedAt = GETUTCDATE(), UpdatedBy = @CreatedBy
            WHERE Id = @EmergencyLoanId;
            
            SET @ResultMessage = 'Loan fully paid and closed!';
        END
        ELSE
        BEGIN
            SET @ResultMessage = 'EMI #' + CAST(@EmiNumber AS NVARCHAR(10)) + ' recorded successfully.';
        END

        COMMIT TRANSACTION;
        SET @ResultCode = 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @ResultCode = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
