CREATE OR ALTER PROCEDURE [dbo].[sp_CreateLoanMaster]
    @MemberId           INT,
    @LoanAmount         DECIMAL(18,2),
    @InterestRate       DECIMAL(5,2),
    @DurationMonths     INT,
    @StartDate          DATE,
    @CreatedBy          NVARCHAR(256),
    @TranstionDate      DATE = NULL,
    @PayLoanAmountActualy DECIMAL(18,2) = 0,

    @NewLoanId          INT OUTPUT,
    @ResultCode         INT OUTPUT,
    @ResultMessage      NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        IF EXISTS (
            SELECT 1 FROM LoanMasters
            WHERE MemberId  = @MemberId
              AND IsActive  = 1
              AND IsClosed  = 0
              AND IsDeleted = 0
        )
        BEGIN
            SET @ResultCode    = 1;
           SET @ResultMessage = 'This member already has an active loan. Please close the existing loan first.';
            RETURN;
        END

        DECLARE @T          DECIMAL(18,6) = @DurationMonths / 12.0;
        DECLARE @Interest   DECIMAL(18,2) = ROUND((@LoanAmount * @InterestRate * @T) / 100.0, 2);
        DECLARE @TotalPay   DECIMAL(18,2) = ROUND(@LoanAmount + @Interest, 2);
        DECLARE @RawEMI     DECIMAL(18,2) = ROUND(@TotalPay / @DurationMonths, 2);
        DECLARE @Difference DECIMAL(18,2) = @TotalPay - (@RawEMI * @DurationMonths);
        DECLARE @MonthlyEMI DECIMAL(18,2) = ROUND(@RawEMI + (@Difference / @DurationMonths), 2);
        DECLARE @EndDate    DATE          = DATEADD(MONTH, @DurationMonths, @StartDate);

        INSERT INTO LoanMasters
            (MemberId, LoanAmount, InterestRate, DurationMonths,
             MonthlyEMI, TotalInterest, TotalPayable,
             StartDate, EndDate, TranstionDate,
             IsActive, IsClosed, IsDeleted,
             LoanType, PayLoanAmountActualy, PenaltyPerMonth,
             CreatedAt, CreatedBy)
        VALUES
            (@MemberId, @LoanAmount, @InterestRate, @DurationMonths,
             @MonthlyEMI, @Interest, @TotalPay,
             @StartDate, @EndDate, @TranstionDate,
             1, 0, 0,
             1, @PayLoanAmountActualy, 0,
             GETDATE(), @CreatedBy);

        SET @NewLoanId = SCOPE_IDENTITY();

        INSERT INTO MemberLoanLedger
            (LoanId, MemberId, PaymentDate, EMIDate,
             LoanDr, LoanCr, Balance, PayEMIAmount,
             TotalPaidAmount, CumulativePaid,
             VoucherNo, Description,
             IsDeleted, IsClosed, IsFullEMIPaid,
             CreatedAt, CreatedBy)
        VALUES
            (@NewLoanId, @MemberId, GETDATE(), @StartDate,
             @LoanAmount, 0, @TotalPay, 0,
             0, 0,
             CONCAT('VCH-DISB-', FORMAT(GETDATE(), 'yyyyMMdd'), '-', @NewLoanId),
             'Loan Disbursement',
             0, 0, 0,
             GETDATE(), @CreatedBy);

        UPDATE LoanMasterRequest
        SET Status   = 'Disbursed',
            ActionAt = GETDATE(),
            ActionBy = @CreatedBy
        WHERE MemberId = @MemberId
          AND Status   = 'Pending';

        SET @ResultCode    = 0;
         SET @ResultMessage = 'Loan has been created successfully.';

    END TRY
    BEGIN CATCH
        SET @ResultCode    = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
