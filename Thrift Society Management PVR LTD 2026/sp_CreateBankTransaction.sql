CREATE OR ALTER PROCEDURE [dbo].[sp_CreateBankTransaction]
    @MemberId               INT,
    @LoanId                 INT = NULL,
    @FDId                   INT = NULL,
    @EmergencyLoanId        INT = NULL,
    @Amount                 DECIMAL(18,2),
    @TransactionType        INT,          -- 1=Credit, 2=Debit
    @TransactionMode        INT,          -- 0=None,1=Cash,2=UPI,3=BankTransfer,4=Cheque
    @Description            NVARCHAR(250) = NULL,
    @UpiId                  NVARCHAR(100) = NULL,
    @UpiReferenceNumber     NVARCHAR(100) = NULL,
    @BankName               NVARCHAR(100) = NULL,
    @AccountNumber          NVARCHAR(50)  = NULL,
    @IFSC                   NVARCHAR(50)  = NULL,
    @ChequeNumber           NVARCHAR(50)  = NULL,
    @ChequeDate             DATE          = NULL,
    @ChequePhoto            NVARCHAR(500) = NULL,
    @IssuingBank            NVARCHAR(100) = NULL,
    @CreatedBy              NVARCHAR(256) = NULL,

    @NewTransactionId       INT OUTPUT,
    @ResultCode             INT OUTPUT,       -- 0=Success, 1=Duplicate, 2=Error
    @ResultMessage          NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY

        -- STEP 1: Duplicate Check
        IF EXISTS (
            SELECT 1 FROM BankTransactions
            WHERE IsDeleted = 0
              AND (
                    (@LoanId          IS NOT NULL AND LoanId          = @LoanId)
                 OR (@FDId            IS NOT NULL AND FDId            = @FDId)
                 OR (@EmergencyLoanId IS NOT NULL AND EmergencyLoanId = @EmergencyLoanId)
              )
        )
        BEGIN
            SET @ResultCode    = 1;
          SET @ResultMessage = '⚠️ A transaction already exists for this record.';
            RETURN;
        END

       
        INSERT INTO BankTransactions
            (MemberId, LoanId, FDId, EmergencyLoanId,
             Amount, TransactionType, TransactionMode,
             Description,
             UpiId, UpiReferenceNumber,
             BankName, AccountNumber, IFSC,
             ChequeNumber, ChequeDate, ChequePhoto, IssuingBank,
             IsDeleted, CreatedAt, TransactionDate)
        VALUES
            (@MemberId, @LoanId, @FDId, @EmergencyLoanId,
             @Amount, @TransactionType, @TransactionMode,
             @Description,
             @UpiId, @UpiReferenceNumber,
             @BankName, @AccountNumber, @IFSC,
             @ChequeNumber, @ChequeDate, @ChequePhoto, @IssuingBank,
             0, GETDATE(), GETDATE());

        SET @NewTransactionId = SCOPE_IDENTITY();

       
        SET @ResultCode    = 0;
       SET @ResultMessage = 'Transaction has been recorded successfully.';

    END TRY
    BEGIN CATCH
        SET @ResultCode    = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
