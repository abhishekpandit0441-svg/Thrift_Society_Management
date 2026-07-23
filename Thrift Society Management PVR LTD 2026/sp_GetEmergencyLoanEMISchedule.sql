CREATE OR ALTER PROCEDURE [dbo].[sp_GetEmergencyLoanEMISchedule]
    @LoanId INT
AS
BEGIN
    SET NOCOUNT ON;

  
    DECLARE @LoanAmount      DECIMAL(18,2),
            @InterestRate    DECIMAL(5,2),
            @TotalEMIs       INT,
            @MonthlyEMI      DECIMAL(18,2),
            @TotalPayable    DECIMAL(18,2),
            @StartDate       DATE,
            @EndDate         DATE,
            @RepayStartDate  DATE,
            @MemberId        INT,
            @MemberName      NVARCHAR(200),
            @MemberCode      NVARCHAR(50),
            @Status          NVARCHAR(50),
            @IsClosed        BIT;

   
    SELECT
        @LoanAmount     = el.LoanAmount,
        @InterestRate   = el.InterestRate,
        @TotalEMIs      = el.TotalEMIs,
        @MonthlyEMI     = el.MonthlyEMI,
        @TotalPayable   = el.TotalPayable,
        @StartDate      = el.StartDate,
        @EndDate        = el.EndDate,
        @RepayStartDate = ISNULL(el.RepaymentStartDate, el.StartDate),
        @MemberId       = el.MemberId,
        @Status         = CAST(el.Status AS NVARCHAR(50)),
        @IsClosed       = el.IsClosed,
        @MemberName     = ISNULL(m.MemberFullName, ''),
        @MemberCode     = ISNULL(m.MemberCode, '')
    FROM EmergencyLoans el
    LEFT JOIN Members m ON m.Id = el.MemberId
    WHERE el.Id = @LoanId AND el.IsDeleted = 0;

    IF @TotalEMIs IS NULL
    BEGIN
      
        SELECT 0 AS LoanId, '' AS MemberName, '' AS MemberCode,
               0 AS LoanAmount, 0 AS MonthlyEMI, 0 AS TotalPayable,
               0 AS TotalPaid, 0 AS TotalPenalty, 0 AS Remaining,
               GETDATE() AS StartDate, GETDATE() AS EndDate,
               '' AS Status, 0 AS IsClosed;

        SELECT 0 AS EMINumber, GETDATE() AS DueDate, 0 AS EMIAmount,
               0 AS PaidAmount, 0 AS PenaltyAmount, 0 AS PenaltyPaid,
               'Pending' AS Status, NULL AS PaymentMode, NULL AS PaidDate
        WHERE 1 = 0;
        RETURN;
    END

  
    CREATE TABLE #EMISchedule (
        EMINumber       INT,
        DueDate         DATE,
        EMIAmount       DECIMAL(18,2),
        PaidAmount      DECIMAL(18,2) DEFAULT 0,
        PenaltyAmount   DECIMAL(18,2) DEFAULT 0,
        PenaltyPaid     DECIMAL(18,2) DEFAULT 0,
        Status          NVARCHAR(20)  DEFAULT 'Pending',
        PaymentMode     NVARCHAR(50)  NULL,
        PaidDate        DATE          NULL
    );

    DECLARE @i INT = 1;
    DECLARE @dueDate DATE;
    DECLARE @daysLate INT;
    DECLARE @monthsLate INT;
    DECLARE @penalty DECIMAL(18,2);

    WHILE @i <= @TotalEMIs
    BEGIN
        SET @dueDate = DATEADD(MONTH, @i-1, @RepayStartDate);

       
        SET @penalty = 0;
        IF CAST(GETDATE() AS DATE) > @dueDate
        BEGIN
            SET @daysLate = DATEDIFF(DAY, @dueDate, CAST(GETDATE() AS DATE));
            SET @monthsLate = CEILING(@daysLate / 30.0);
            IF @monthsLate < 1 SET @monthsLate = 1;
            SET @penalty = ROUND(@MonthlyEMI * 0.03 * @monthsLate, 2);
        END

        INSERT INTO #EMISchedule (EMINumber, DueDate, EMIAmount, PenaltyAmount)
        VALUES (@i, @dueDate, @MonthlyEMI, @penalty);

        SET @i = @i + 1;
    END

  
    UPDATE s
    SET s.PaidAmount  = s.PaidAmount + sub.TotalCredit,
        s.PenaltyPaid = s.PenaltyPaid + sub.TotalPenalty,
        s.PaidDate    = sub.LastDate,
        s.PaymentMode = sub.LastMode
    FROM #EMISchedule s
    INNER JOIN (
        SELECT 
            EmiNumber,
            SUM(Credit) AS TotalCredit,
            SUM(Penalty) AS TotalPenalty,
            MAX([Date]) AS LastDate,
            MAX(PaymentMode) AS LastMode
        FROM EmergencyLoanLedgers
        WHERE EmergencyLoanId = @LoanId
          AND IsDeleted = 0
          AND Credit > 0
          AND EmiNumber IS NOT NULL
        GROUP BY EmiNumber
    ) sub ON s.EMINumber = sub.EmiNumber;


    DECLARE @remainingCredit DECIMAL(18,2);
    DECLARE @ledgerId INT, @ledgerCredit DECIMAL(18,2), @ledgerDate DATE, @ledgerMode NVARCHAR(50), @ledgerPenalty DECIMAL(18,2);

    DECLARE ledger_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT Id, Credit, [Date], PaymentMode, Penalty
        FROM EmergencyLoanLedgers
        WHERE EmergencyLoanId = @LoanId
          AND IsDeleted = 0
          AND Credit > 0
          AND EmiNumber IS NULL
        ORDER BY [Date], Id;

    OPEN ledger_cursor;
    FETCH NEXT FROM ledger_cursor INTO @ledgerId, @ledgerCredit, @ledgerDate, @ledgerMode, @ledgerPenalty;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @remainingCredit = @ledgerCredit;

        
        DECLARE @emiNum INT, @emiAmt DECIMAL(18,2), @emiPaid DECIMAL(18,2);

        DECLARE emi_cursor CURSOR LOCAL FAST_FORWARD FOR
            SELECT EMINumber, EMIAmount, PaidAmount
            FROM #EMISchedule
            WHERE PaidAmount < EMIAmount
            ORDER BY EMINumber;

        OPEN emi_cursor;
        FETCH NEXT FROM emi_cursor INTO @emiNum, @emiAmt, @emiPaid;

        WHILE @@FETCH_STATUS = 0 AND @remainingCredit > 0
        BEGIN
            DECLARE @pending DECIMAL(18,2) = @emiAmt - @emiPaid;
            DECLARE @applied DECIMAL(18,2);

            IF @remainingCredit >= @pending
                SET @applied = @pending;
            ELSE
                SET @applied = @remainingCredit;

            UPDATE #EMISchedule
            SET PaidAmount = PaidAmount + @applied,
                PaidDate   = CASE WHEN PaidDate IS NULL THEN @ledgerDate ELSE PaidDate END,
                PaymentMode = CASE WHEN PaymentMode IS NULL THEN @ledgerMode ELSE PaymentMode END
            WHERE EMINumber = @emiNum;

            SET @remainingCredit = @remainingCredit - @applied;

            FETCH NEXT FROM emi_cursor INTO @emiNum, @emiAmt, @emiPaid;
        END

        CLOSE emi_cursor;
        DEALLOCATE emi_cursor;

        FETCH NEXT FROM ledger_cursor INTO @ledgerId, @ledgerCredit, @ledgerDate, @ledgerMode, @ledgerPenalty;
    END

    CLOSE ledger_cursor;
    DEALLOCATE ledger_cursor;

  
    UPDATE #EMISchedule
    SET Status = CASE
        WHEN PaidAmount >= EMIAmount                          THEN 'Paid'
        WHEN PaidAmount > 0 AND PaidAmount < EMIAmount        THEN 'Partial'
        WHEN DueDate = CAST(GETDATE() AS DATE)                THEN 'DueToday'
        WHEN CAST(GETDATE() AS DATE) > DueDate                THEN 'Overdue'
        ELSE 'Pending'
    END;

  
    DECLARE @TotalPaid    DECIMAL(18,2);
    DECLARE @TotalPenalty DECIMAL(18,2);

    SELECT @TotalPaid = ISNULL(SUM(Credit), 0),
           @TotalPenalty = ISNULL(SUM(Penalty), 0)
    FROM EmergencyLoanLedgers
    WHERE EmergencyLoanId = @LoanId AND IsDeleted = 0;

    SELECT
        @LoanId      AS LoanId,
        @MemberName  AS MemberName,
        @MemberCode  AS MemberCode,
        @MemberId    AS MemberId,
        @LoanAmount  AS LoanAmount,
        @MonthlyEMI  AS MonthlyEMI,
        @TotalPayable AS TotalPayable,
        @TotalPaid   AS TotalPaid,
        @TotalPenalty AS TotalPenalty,
        (@TotalPayable - @TotalPaid) AS Remaining,
        @StartDate   AS StartDate,
        @EndDate     AS EndDate,
        @Status      AS Status,
        @IsClosed    AS IsClosed;


    SELECT
        EMINumber,
        DueDate,
        EMIAmount,
        PaidAmount,
        PenaltyAmount,
        PenaltyPaid,
        Status,
        PaymentMode,
        PaidDate
    FROM #EMISchedule
    ORDER BY EMINumber;

    DROP TABLE #EMISchedule;
END;
