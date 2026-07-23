CREATE OR ALTER PROCEDURE [dbo].[sp_FullEMIPayment]
    @LoanId                 INT,
    @MemberId               INT,
    @EMINumber              INT,
    @InterestPart           DECIMAL(18,2),
    @PrincipalPart          DECIMAL(18,2),
    @Penalty                DECIMAL(18,2),
    @FinalPayable           DECIMAL(18,2),
    @CumulativePaid         DECIMAL(18,2),
    @EMIDate                DATE,
    @VoucherNo              NVARCHAR(50),
    @TransactionMode        INT,          -- 1=Cash, 2=UPI, 3=BankTransfer, 4=Cheque
    @Remarks                NVARCHAR(100) = NULL,
    @UpiId                  NVARCHAR(100) = NULL,
    @UpiReferenceNumber     NVARCHAR(100) = NULL,
    @BankName               NVARCHAR(100) = NULL,
    @AccountNumber          NVARCHAR(50)  = NULL,
    @IFSC                   NVARCHAR(50)  = NULL,
    @ChequeNumber           NVARCHAR(50)  = NULL,
    @ChequeDate             DATE          = NULL,
    @IssuingBank            NVARCHAR(100) = NULL,
    @Description            NVARCHAR(250),
    @NotificationMessage    NVARCHAR(500),
    @CreatedBy              NVARCHAR(256),

    @ResultCode             INT OUTPUT,
    @ResultMessage          NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

      
        IF NOT EXISTS (
            SELECT 1 FROM LoanMasters
            WHERE Id = @LoanId AND IsDeleted = 0 AND IsClosed = 0
        )
        BEGIN
            SET @ResultCode = 1;
            SET @ResultMessage = 'Loan not found or already closed.';
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- STEP 2: Insert into MemberLoanLedger (Closing Entry)
        INSERT INTO MemberLoanLedger
            (LoanId, MemberId, EMINumber, InterestPart, PrincipalPart, Penalty,
             PayEMIAmount, TotalPaidAmount, LoanCr, LoanDr, Balance, PrincipalBalance,
             CumulativePaid, IsClosed, IsFullEMIPaid, PaymentDate, EMIDate,
             VoucherNo, Description, TransactionMode,
             UpiId, UpiReferenceNumber, BankName, AccountNumber, IFSC,
             ChequeNumber, ChequeDate, IssuingBank, Remarks,
             IsDeleted, CreatedAt, CreatedBy)
        VALUES
            (@LoanId, @MemberId, @EMINumber, @InterestPart, @PrincipalPart, @Penalty,
             @FinalPayable, @FinalPayable, @FinalPayable, 0, 0, 0,
             @CumulativePaid, 1, 1, GETDATE(), @EMIDate,
             @VoucherNo, @Description, @TransactionMode,
             @UpiId, @UpiReferenceNumber, @BankName, @AccountNumber, @IFSC,
             @ChequeNumber, @ChequeDate, @IssuingBank, @Remarks,
             0, GETDATE(), @CreatedBy);

       
        INSERT INTO BankTransactions
            (MemberId, LoanId, Amount, TransactionType, TransactionMode, Description,
             UpiId, UpiReferenceNumber, BankName, AccountNumber, IFSC,
             ChequeNumber, ChequeDate, IssuingBank, IsDeleted, CreatedAt, TransactionDate)
        VALUES
            (@MemberId, @LoanId, @FinalPayable, 1 /* Credit */, @TransactionMode, @Description,
             @UpiId, @UpiReferenceNumber, @BankName, @AccountNumber, @IFSC,
             @ChequeNumber, @ChequeDate, @IssuingBank, 0, GETDATE(), GETDATE());

        -- STEP 4: Update LoanMasters
        UPDATE LoanMasters
        SET IsClosed = 1,
            IsActive = 0,
            UpdatedAt = GETDATE(),
            UpdatedBy = @CreatedBy
        WHERE Id = @LoanId;

        
        UPDATE LoanMasterRequest
        SET Status = 'Closed',
            ActionAt = GETDATE(),
            ActionBy = @CreatedBy
        WHERE MemberId = @MemberId AND Status = 'Disbursed';

        -- STEP 6: Insert Notification
        INSERT INTO SystemNotifications
            (Title, Message, IsRead, CreatedAt)
        VALUES
            ('Loan Fully Settled', @NotificationMessage, 0, GETDATE());

        COMMIT TRANSACTION;

        SET @ResultCode = 0;
        SET @ResultMessage = 'Loan fully settled and closed successfully.';

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @ResultCode = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;
