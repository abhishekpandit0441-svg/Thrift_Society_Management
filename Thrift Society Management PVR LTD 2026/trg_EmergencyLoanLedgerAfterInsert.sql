CREATE OR ALTER TRIGGER [dbo].[trg_EmergencyLoanLedgerAfterInsert]
ON [dbo].[EmergencyLoanLedgers]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    -- We only want to trigger notifications if a payment (Credit > 0) was made.
    IF EXISTS (SELECT 1 FROM inserted WHERE Credit > 0)
    BEGIN
        -- Insert a notification for the EMI payment
        INSERT INTO SystemNotifications (Title, Message, Module, Type, ReferenceId, IsRead, CreatedAt, CreatedBy)
        SELECT 
            'Emergency Loan EMI Payment Received',
            'EMI Payment of ?' + CAST(i.Credit AS NVARCHAR(20)) + ' received for Emergency Loan ID: ' + CAST(i.EmergencyLoanId AS NVARCHAR(20)) + '. Balance remaining: ?' + CAST(i.Balance AS NVARCHAR(20)),
            'EmergencyLoan',
            5, -- 'LoanEMI' is 5
            i.EmergencyLoanId,
            0,
            GETUTCDATE(),
            i.CreatedBy
        FROM inserted i
        WHERE i.Credit > 0;

        -- Check if the balance became 0 (loan closed)
        IF EXISTS (SELECT 1 FROM inserted WHERE Balance <= 0)
        BEGIN
            INSERT INTO SystemNotifications (Title, Message, Module, Type, ReferenceId, IsRead, CreatedAt, CreatedBy)
            SELECT 
                'Emergency Loan Fully Settled',
                'Emergency Loan ID: ' + CAST(i.EmergencyLoanId AS NVARCHAR(20)) + ' for Member ID: ' + CAST(i.MemberId AS NVARCHAR(20)) + ' has been fully paid and closed.',
                'EmergencyLoan',
                1, -- 'Success' is 1
                i.EmergencyLoanId,
                0,
                GETUTCDATE(),
                i.CreatedBy
            FROM inserted i
            WHERE i.Balance <= 0;
        END
    END
END;
