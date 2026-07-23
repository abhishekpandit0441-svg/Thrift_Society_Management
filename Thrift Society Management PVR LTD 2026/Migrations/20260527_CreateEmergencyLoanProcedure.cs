using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Thrift_Society_Management_PVR_LTD_2026.Migrations
{
    public partial class CreateEmergencyLoanProcedure : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"CREATE OR ALTER PROCEDURE [dbo].[sp_CreateEmergencyLoan]
    @MemberId           INT,
    @LoanAmount         DECIMAL(18,2),
    @InterestRate       DECIMAL(5,2),
    @TotalEMIs          INT,
    @StartDate          DATE,
    @Reason             NVARCHAR(500),
    @CreatedBy          NVARCHAR(256),

    @NewLoanId          INT OUTPUT,
    @ResultCode         INT OUTPUT,
    @ResultMessage      NVARCHAR(500) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        IF EXISTS (
            SELECT 1 FROM EmergencyLoans
            WHERE MemberId  = @MemberId
              AND IsActive  = 1
              AND IsClosed  = 0
              AND IsDeleted = 0
        )
        BEGIN
            SET @ResultCode    = 1;
            SET @ResultMessage = ''This member already has an active emergency loan. Please close it first.'';
            RETURN;
        END

        -- Calculation based on EmergencyLoan.cs logic
        DECLARE @Years DECIMAL(18,6) = @TotalEMIs / 12.0;
        DECLARE @TotalInterest DECIMAL(18,2) = ROUND((@LoanAmount * @InterestRate * @Years) / 100.0, 2);
        DECLARE @TotalPayable DECIMAL(18,2) = ROUND(@LoanAmount + @TotalInterest, 2);
        DECLARE @MonthlyEMI DECIMAL(18,2)   = ROUND(@TotalPayable / @TotalEMIs, 2);
        DECLARE @EndDate DATE = DATEADD(MONTH, @TotalEMIs, @StartDate);

        INSERT INTO EmergencyLoans
            (MemberId, LoanAmount, ApprovedAmount, InterestRate, TotalEMIs,
             MonthlyEMI, TotalPayable, StartDate, EndDate, Status,
             IsActive, IsClosed, IsDeleted, Reason, CreatedAt, CreatedBy)
        VALUES
            (@MemberId, @LoanAmount, @LoanAmount, @InterestRate, @TotalEMIs,
             @MonthlyEMI, @TotalPayable, @StartDate, @EndDate, 1,
             1, 0, 0, @Reason, GETDATE(), @CreatedBy);

        SET @NewLoanId = SCOPE_IDENTITY();

        -- Update Request if exists
        UPDATE EmergencyLoanRequests
        SET Status = 1,
            ActionAt = GETDATE(),
            ActionBy = @CreatedBy
        WHERE MemberId = @MemberId AND Status = 0;

        SET @ResultCode    = 0;
        SET @ResultMessage = ''Emergency Loan created successfully.'';
    END TRY
    BEGIN CATCH
        SET @ResultCode    = -1;
        SET @ResultMessage = ERROR_MESSAGE();
    END CATCH
END;")
;
            // Create trigger for notification
            migrationBuilder.Sql(@"CREATE OR ALTER TRIGGER [dbo].[trg_EmergencyLoan_Create_Notification]
ON [dbo].[EmergencyLoans]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO SystemNotifications (Title, Message, Module, Type, ReferenceId, IsRead, CreatedAt, CreatedBy)
    SELECT 
        'New Emergency Loan Created',
        CONCAT('An Emergency Loan of ₹', CAST(i.LoanAmount AS VARCHAR(20)), ' has been created for member ', m.MemberFullName, ' (', m.MemberCode, ').'),
        'EmergencyLoan',
        1,
        i.Id,
        0,
        GETDATE(),
        i.CreatedBy
    FROM inserted i
    JOIN Members m ON i.MemberId = m.Id;
END;")
;
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_CreateEmergencyLoan]");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [dbo].[trg_EmergencyLoan_Create_Notification]");
        }
    }
}
