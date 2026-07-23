using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Thrift_Society_Management_PVR_LTD_2026.Migrations
{
    /// <inheritdoc />
    public partial class InseartModelcreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdminAccounts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Password = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Members",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MemberFullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PhotoPath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UplodeSignature = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FatherOrHusbandName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    JoinDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Education = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Occupation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Post = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OccupationAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Gender = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    MobileNumber = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    MonthlyIncome = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PropertyDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CurrentValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Property_Type = table.Column<int>(type: "int", nullable: true),
                    NameOfSuccessor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AgeOfSuccessor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Relationship = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AddressOfSuccessor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AadharNumber = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PanCardNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    UploadAdhar = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadPanCard = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadResidential = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadAgreement = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    State = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PinCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    IsMemberCreated = table.Column<bool>(type: "bit", nullable: false),
                    HasBankAccount = table.Column<bool>(type: "bit", nullable: false),
                    HasSecurityCheques = table.Column<bool>(type: "bit", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Members", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OfficeExpenses",
                columns: table => new
                {
                    ExpenseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Department = table.Column<int>(type: "int", nullable: false),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfficeExpenses", x => x.ExpenseId);
                });

            migrationBuilder.CreateTable(
                name: "ShareInterestAccruals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    ShareLedgerId = table.Column<int>(type: "int", nullable: true),
                    FinancialYear = table.Column<int>(type: "int", nullable: false),
                    AccruedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareInterestAccruals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShareInterestBatches",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FinancialYear = table.Column<int>(type: "int", nullable: false),
                    RunAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalMembersProcessed = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RunBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareInterestBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ShareInterestPostings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    ShareLedgerId = table.Column<int>(type: "int", nullable: true),
                    FinancialYear = table.Column<int>(type: "int", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    InterestAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PostedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareInterestPostings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SocietyLeaders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeaderName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Designation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MobileNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Photo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AadharNumber = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BranchName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IFSC = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AccountHolderName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ChequeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChequeDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ChequeIssuingBank = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ChequeRemarks = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    JoinedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SocietyLeaders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "States",
                columns: table => new
                {
                    StateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StateName = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_States", x => x.StateId);
                });

            migrationBuilder.CreateTable(
                name: "SystemNotifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Module = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReferenceId = table.Column<int>(type: "int", nullable: true),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemNotifications", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompulsoryDepositLedgers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Deposit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Withdraw = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Particulars = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SourceReferenceId = table.Column<int>(type: "int", nullable: true),
                    FinancialYear = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompulsoryDepositLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompulsoryDepositLedgers_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmergencyLoans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    LoanAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ApprovedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TotalEMIs = table.Column<int>(type: "int", nullable: false),
                    MonthlyEMI = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPayable = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RepaymentStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuarantorMemberId = table.Column<int>(type: "int", nullable: true),
                    DocumentPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmergencyLoans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmergencyLoans_Members_GuarantorMemberId",
                        column: x => x.GuarantorMemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmergencyLoans_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Guarantors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    GuarantorMemberId = table.Column<int>(type: "int", nullable: true),
                    GuarantorName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RelationWithMember = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MobileNumber = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AadharNumber = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    PhotoPath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AadharFilePath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsMemberOfSociety = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guarantors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Guarantors_Members_GuarantorMemberId",
                        column: x => x.GuarantorMemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Guarantors_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoanMasters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    LoanAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TranstionDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DurationMonths = table.Column<int>(type: "int", nullable: false),
                    MonthlyEMI = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalInterest = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalPayable = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PenaltyPerMonth = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LoanType = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PayLoanAmountActualy = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanMasters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoanMasters_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberExpenses",
                columns: table => new
                {
                    ExpenseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MemberId = table.Column<int>(type: "int", nullable: true),
                    IsReimbursable = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberExpenses", x => x.ExpenseId);
                    table.ForeignKey(
                        name: "FK_MemberExpenses_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberShareInterestPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    FinancialYear = table.Column<int>(type: "int", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberShareInterestPolicies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberShareInterestPolicies_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PaymentMode = table.Column<int>(type: "int", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BalanceAfterTransaction = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LedgerAccount = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberTransactions_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OtherDepositLedgers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Deposit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Withdraw = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Particulars = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OtherDepositLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OtherDepositLedgers_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityCheques",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: true),
                    ChequeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BranchName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ChequeDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChequeAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChequeImagePath = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityCheques", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SecurityCheques_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShareLedgers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Particulars = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    InterestRateApplied = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    LastComputedInterestAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AccruedInterest = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    LastInterestAppliedFinancialYear = table.Column<int>(type: "int", nullable: true),
                    LastInterestAppliedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShareLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShareLedgers_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmergencyLoanRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    LoanAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TotalEMIs = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RequestedLeaderId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ApprovedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    RepaymentStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuarantorMemberId = table.Column<int>(type: "int", nullable: true),
                    DocumentPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActionBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SocietyLeaderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmergencyLoanRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmergencyLoanRequests_Members_GuarantorMemberId",
                        column: x => x.GuarantorMemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmergencyLoanRequests_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmergencyLoanRequests_SocietyLeaders_SocietyLeaderId",
                        column: x => x.SocietyLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FDRequest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TenureMonths = table.Column<int>(type: "int", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    InterestCalculation = table.Column<int>(type: "int", nullable: false),
                    InterestFrequency = table.Column<int>(type: "int", nullable: false),
                    PaymentMode = table.Column<int>(type: "int", nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByLeaderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FDRequest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FDRequest_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDRequest_SocietyLeaders_CreatedByLeaderId",
                        column: x => x.CreatedByLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoanMasterRequest",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    LoanAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    DurationMonths = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedLeaderId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActionBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanMasterRequest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoanMasterRequest_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanMasterRequest_SocietyLeaders_RequestedLeaderId",
                        column: x => x.RequestedLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Cities",
                columns: table => new
                {
                    CityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CityName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StateId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cities", x => x.CityId);
                    table.ForeignKey(
                        name: "FK_Cities_States_StateId",
                        column: x => x.StateId,
                        principalTable: "States",
                        principalColumn: "StateId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmergencyLoanLedgers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmergencyLoanId = table.Column<int>(type: "int", nullable: false),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    EmiNumber = table.Column<int>(type: "int", nullable: true),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Debit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Penalty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaymentMode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TransactionRef = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Particulars = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmergencyLoanLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmergencyLoanLedgers_EmergencyLoans_EmergencyLoanId",
                        column: x => x.EmergencyLoanId,
                        principalTable: "EmergencyLoans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmergencyLoanLedgers_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LoanEMIPayments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    LoanId = table.Column<int>(type: "int", nullable: false),
                    EMIAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TransactionNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OldBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NewBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    LoanMasterId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanEMIPayments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoanEMIPayments_LoanMasters_LoanMasterId",
                        column: x => x.LoanMasterId,
                        principalTable: "LoanMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LoanEMIPayments_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberLoanLedger",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<int>(type: "int", nullable: true),
                    LoanId = table.Column<int>(type: "int", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VoucherNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LoanDr = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    LoanCr = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    InterestRate = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Penalty = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TransactionMode = table.Column<int>(type: "int", nullable: true),
                    PayEMIAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PrincipalPart = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    InterestPart = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    PrincipalBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TotalPaidAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CumulativePaid = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UpiId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpiReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IFSC = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChequeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChequeDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IssuingBank = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EMINumber = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    EMIDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    IsFullEMIPaid = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberLoanLedger", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberLoanLedger_LoanMasters_LoanId",
                        column: x => x.LoanId,
                        principalTable: "LoanMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberLoanLedger_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FDMasters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FDRequestId = table.Column<int>(type: "int", nullable: true),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    FDNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PrincipalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    InitialPrincipalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MaturityDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TenureMonths = table.Column<int>(type: "int", nullable: false),
                    InterestRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    InterestCalculation = table.Column<int>(type: "int", nullable: true),
                    InterestFrequency = table.Column<int>(type: "int", nullable: true),
                    AccruedInterest = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    MaturityAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrentBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    LastInterestAppliedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IsAutoRenewal = table.Column<bool>(type: "bit", nullable: false),
                    AutoRenewalTermMonths = table.Column<int>(type: "int", nullable: true),
                    EarlyWithdrawalPenaltyPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InterestEarned = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ParentFDId = table.Column<int>(type: "int", nullable: true),
                    RenewalType = table.Column<int>(type: "int", nullable: false),
                    VerifiedBy = table.Column<int>(type: "int", nullable: true),
                    VerifiedByLeaderId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FDMasters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FDMasters_FDMasters_ParentFDId",
                        column: x => x.ParentFDId,
                        principalTable: "FDMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDMasters_FDRequest_FDRequestId",
                        column: x => x.FDRequestId,
                        principalTable: "FDRequest",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDMasters_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDMasters_SocietyLeaders_VerifiedByLeaderId",
                        column: x => x.VerifiedByLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    EmployeeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProfileImagePath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    StateId = table.Column<int>(type: "int", nullable: true),
                    CityId = table.Column<int>(type: "int", nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Gender = table.Column<int>(type: "int", nullable: false),
                    Department = table.Column<int>(type: "int", nullable: false),
                    Designation = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EmploymentType = table.Column<int>(type: "int", nullable: false),
                    DateOfJoining = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DateOfResignation = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    BaseSalary = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Allowances = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Deductions = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IFSCCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.EmployeeId);
                    table.ForeignKey(
                        name: "FK_Employees_Cities_CityId",
                        column: x => x.CityId,
                        principalTable: "Cities",
                        principalColumn: "CityId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Employees_States_StateId",
                        column: x => x.StateId,
                        principalTable: "States",
                        principalColumn: "StateId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Vendor",
                columns: table => new
                {
                    VendorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendorCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VendorName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactPerson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StateId = table.Column<int>(type: "int", nullable: false),
                    CityId = table.Column<int>(type: "int", nullable: false),
                    Pincode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GSTNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PANNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CurrentBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vendor", x => x.VendorId);
                    table.ForeignKey(
                        name: "FK_Vendor_Cities_CityId",
                        column: x => x.CityId,
                        principalTable: "Cities",
                        principalColumn: "CityId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Vendor_States_StateId",
                        column: x => x.StateId,
                        principalTable: "States",
                        principalColumn: "StateId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FDLedgers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FDMasterId = table.Column<int>(type: "int", nullable: false),
                    EntryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreditAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DebitAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BalanceBefore = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TransactionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CheckNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    IsReversal = table.Column<bool>(type: "bit", nullable: false),
                    RelatedLedgerId = table.Column<int>(type: "int", nullable: true),
                    IsPosted = table.Column<bool>(type: "bit", nullable: false),
                    PostedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PostedByUserId = table.Column<int>(type: "int", nullable: true),
                    IsReconciled = table.Column<bool>(type: "bit", nullable: false),
                    ReconciledDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsRenewal = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FDLedgers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FDLedgers_FDMasters_FDMasterId",
                        column: x => x.FDMasterId,
                        principalTable: "FDMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankAccounts",
                columns: table => new
                {
                    BankAccountId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    BankPassbookImage = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrentBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PayLoanAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IFSC = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Branch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsSocietyAccount = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdateCount = table.Column<int>(type: "int", nullable: true),
                    OpeningBalanceHistoryJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VendorId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankAccounts", x => x.BankAccountId);
                    table.ForeignKey(
                        name: "FK_BankAccounts_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankAccounts_Vendor_VendorId",
                        column: x => x.VendorId,
                        principalTable: "Vendor",
                        principalColumn: "VendorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VendorTransaction",
                columns: table => new
                {
                    TransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendorId = table.Column<int>(type: "int", nullable: false),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    ReferenceNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VendorTransaction", x => x.TransactionId);
                    table.ForeignKey(
                        name: "FK_VendorTransaction_Vendor_VendorId",
                        column: x => x.VendorId,
                        principalTable: "Vendor",
                        principalColumn: "VendorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BankTransactions",
                columns: table => new
                {
                    BankTransactionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FromBankAccountId = table.Column<int>(type: "int", nullable: true),
                    ToBankAccountId = table.Column<int>(type: "int", nullable: true),
                    MemberId = table.Column<int>(type: "int", nullable: true),
                    LoanId = table.Column<int>(type: "int", nullable: true),
                    EmergencyLoanId = table.Column<int>(type: "int", nullable: true),
                    FDId = table.Column<int>(type: "int", nullable: true),
                    FDAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    TransactionType = table.Column<int>(type: "int", nullable: false),
                    TransactionMode = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpiId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpiReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AccountNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IFSC = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChequeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ChequeDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ChequePhoto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IssuingBank = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    BankAccountId = table.Column<int>(type: "int", nullable: true),
                    BankAccountId1 = table.Column<int>(type: "int", nullable: true),
                    LoanMasterId = table.Column<int>(type: "int", nullable: true),
                    SocietyLeaderId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankTransactions", x => x.BankTransactionId);
                    table.ForeignKey(
                        name: "FK_BankTransactions_BankAccounts_BankAccountId",
                        column: x => x.BankAccountId,
                        principalTable: "BankAccounts",
                        principalColumn: "BankAccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_BankAccounts_BankAccountId1",
                        column: x => x.BankAccountId1,
                        principalTable: "BankAccounts",
                        principalColumn: "BankAccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_BankAccounts_ToBankAccountId",
                        column: x => x.ToBankAccountId,
                        principalTable: "BankAccounts",
                        principalColumn: "BankAccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_EmergencyLoans_EmergencyLoanId",
                        column: x => x.EmergencyLoanId,
                        principalTable: "EmergencyLoans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_FDMasters_FDId",
                        column: x => x.FDId,
                        principalTable: "FDMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_LoanMasters_LoanId",
                        column: x => x.LoanId,
                        principalTable: "LoanMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_LoanMasters_LoanMasterId",
                        column: x => x.LoanMasterId,
                        principalTable: "LoanMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_SocietyLeaders_FromBankAccountId",
                        column: x => x.FromBankAccountId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BankTransactions_SocietyLeaders_SocietyLeaderId",
                        column: x => x.SocietyLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FDWithdrawalRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FDMasterId = table.Column<int>(type: "int", nullable: false),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    RequestAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ApprovedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    InterestPaid = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PrincipalPaid = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PenaltyAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NetPayout = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PenaltyPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequestedLeaderId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActionBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TransactionMode = table.Column<int>(type: "int", nullable: false),
                    ToBankAccountId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FDWithdrawalRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FDWithdrawalRequests_BankAccounts_ToBankAccountId",
                        column: x => x.ToBankAccountId,
                        principalTable: "BankAccounts",
                        principalColumn: "BankAccountId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDWithdrawalRequests_FDMasters_FDMasterId",
                        column: x => x.FDMasterId,
                        principalTable: "FDMasters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDWithdrawalRequests_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FDWithdrawalRequests_SocietyLeaders_RequestedLeaderId",
                        column: x => x.RequestedLeaderId,
                        principalTable: "SocietyLeaders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "AdminAccounts",
                columns: new[] { "Id", "AccountId", "CreatedAt", "IsActive", "Name", "Password", "Role" },
                values: new object[] { 1, "ABCabc123@#", new DateTime(2026, 2, 6, 0, 0, 0, 0, DateTimeKind.Unspecified), true, "ABHISHEK", "$2a$11$ueuxbDPwe6cVVnJJnkXyIeGRAw6E.3W6Ut9pVjF8oamGA8if/1RuC", "Admin" });

            migrationBuilder.InsertData(
                table: "States",
                columns: new[] { "StateId", "StateName" },
                values: new object[,]
                {
                    { 1, "Andhra Pradesh" },
                    { 2, "Arunachal Pradesh" },
                    { 3, "Assam" },
                    { 4, "Bihar" },
                    { 5, "Chhattisgarh" },
                    { 6, "Goa" },
                    { 7, "Gujarat" },
                    { 8, "Haryana" },
                    { 9, "Himachal Pradesh" },
                    { 10, "Jharkhand" },
                    { 11, "Karnataka" },
                    { 12, "Kerala" },
                    { 13, "Madhya Pradesh" },
                    { 14, "Maharashtra" },
                    { 15, "Manipur" },
                    { 16, "Meghalaya" },
                    { 17, "Mizoram" },
                    { 18, "Nagaland" },
                    { 19, "Odisha" },
                    { 20, "Punjab" },
                    { 21, "Rajasthan" },
                    { 22, "Sikkim" },
                    { 23, "Tamil Nadu" },
                    { 24, "Telangana" },
                    { 25, "Tripura" },
                    { 26, "Uttar Pradesh" },
                    { 27, "Uttarakhand" },
                    { 28, "West Bengal" },
                    { 29, "Andaman and Nicobar Islands" },
                    { 30, "Chandigarh" },
                    { 31, "Dadra and Nagar Haveli and Daman and Diu" },
                    { 32, "Delhi" },
                    { 33, "Jammu and Kashmir" },
                    { 34, "Ladakh" },
                    { 35, "Lakshadweep" },
                    { 36, "Puducherry" }
                });

            migrationBuilder.InsertData(
                table: "Cities",
                columns: new[] { "CityId", "CityName", "StateId" },
                values: new object[,]
                {
                    { 1, "Visakhapatnam", 1 },
                    { 2, "Vijayawada", 1 },
                    { 3, "Guntur", 1 },
                    { 4, "Tirupati", 1 },
                    { 5, "Nellore", 1 },
                    { 6, "Kurnool", 1 },
                    { 7, "Rajahmundry", 1 },
                    { 8, "Kakinada", 1 },
                    { 9, "Kadapa", 1 },
                    { 10, "Anantapur", 1 },
                    { 11, "Eluru", 1 },
                    { 12, "Ongole", 1 },
                    { 13, "Machilipatnam", 1 },
                    { 14, "Nandyal", 1 },
                    { 15, "Vizianagaram", 1 },
                    { 16, "Itanagar", 2 },
                    { 17, "Naharlagun", 2 },
                    { 18, "Tawang", 2 },
                    { 19, "Ziro", 2 },
                    { 20, "Pasighat", 2 },
                    { 21, "Bomdila", 2 },
                    { 22, "Tezu", 2 },
                    { 23, "Along", 2 },
                    { 24, "Roing", 2 },
                    { 25, "Changlang", 2 },
                    { 26, "Guwahati", 3 },
                    { 27, "Silchar", 3 },
                    { 28, "Dibrugarh", 3 },
                    { 29, "Jorhat", 3 },
                    { 30, "Nagaon", 3 },
                    { 31, "Tinsukia", 3 },
                    { 32, "Tezpur", 3 },
                    { 33, "Bongaigaon", 3 },
                    { 34, "Dhubri", 3 },
                    { 35, "Karimganj", 3 },
                    { 36, "Hailakandi", 3 },
                    { 37, "North Lakhimpur", 3 },
                    { 38, "Goalpara", 3 },
                    { 39, "Sivasagar", 3 },
                    { 40, "Patna", 4 },
                    { 41, "Gaya", 4 },
                    { 42, "Muzaffarpur", 4 },
                    { 43, "Bhagalpur", 4 },
                    { 44, "Darbhanga", 4 },
                    { 45, "Purnia", 4 },
                    { 46, "Arrah", 4 },
                    { 47, "Begusarai", 4 },
                    { 48, "Katihar", 4 },
                    { 49, "Munger", 4 },
                    { 50, "Chapra", 4 },
                    { 51, "Hajipur", 4 },
                    { 52, "Bihar Sharif", 4 },
                    { 53, "Sasaram", 4 },
                    { 54, "Motihari", 4 },
                    { 55, "Samastipur", 4 },
                    { 56, "Siwan", 4 },
                    { 57, "Sitamarhi", 4 },
                    { 58, "Buxar", 4 },
                    { 59, "Aurangabad", 4 },
                    { 60, "Raipur", 5 },
                    { 61, "Bhilai", 5 },
                    { 62, "Bilaspur", 5 },
                    { 63, "Durg", 5 },
                    { 64, "Korba", 5 },
                    { 65, "Rajnandgaon", 5 },
                    { 66, "Raigarh", 5 },
                    { 67, "Ambikapur", 5 },
                    { 68, "Jagdalpur", 5 },
                    { 69, "Dhamtari", 5 },
                    { 70, "Mahasamund", 5 },
                    { 71, "Chirmiri", 5 },
                    { 72, "Panaji", 6 },
                    { 73, "Margao", 6 },
                    { 74, "Vasco da Gama", 6 },
                    { 75, "Mapusa", 6 },
                    { 76, "Ponda", 6 },
                    { 77, "Bicholim", 6 },
                    { 78, "Curchorem", 6 },
                    { 79, "Sanquelim", 6 },
                    { 80, "Canacona", 6 },
                    { 81, "Ahmedabad", 7 },
                    { 82, "Surat", 7 },
                    { 83, "Vadodara", 7 },
                    { 84, "Rajkot", 7 },
                    { 85, "Gandhinagar", 7 },
                    { 86, "Bhavnagar", 7 },
                    { 87, "Jamnagar", 7 },
                    { 88, "Junagadh", 7 },
                    { 89, "Anand", 7 },
                    { 90, "Mehsana", 7 },
                    { 91, "Navsari", 7 },
                    { 92, "Morbi", 7 },
                    { 93, "Nadiad", 7 },
                    { 94, "Surendranagar", 7 },
                    { 95, "Bharuch", 7 },
                    { 96, "Amreli", 7 },
                    { 97, "Vapi", 7 },
                    { 98, "Porbandar", 7 },
                    { 99, "Gondal", 7 },
                    { 100, "Botad", 7 },
                    { 101, "Gurgaon", 8 },
                    { 102, "Faridabad", 8 },
                    { 103, "Panipat", 8 },
                    { 104, "Ambala", 8 },
                    { 105, "Hisar", 8 },
                    { 106, "Rohtak", 8 },
                    { 107, "Karnal", 8 },
                    { 108, "Yamunanagar", 8 },
                    { 109, "Sirsa", 8 },
                    { 110, "Sonipat", 8 },
                    { 111, "Panchkula", 8 },
                    { 112, "Bahadurgarh", 8 },
                    { 113, "Bhiwani", 8 },
                    { 114, "Rewari", 8 },
                    { 115, "Kaithal", 8 },
                    { 116, "Kurukshetra", 8 },
                    { 117, "Jhajjar", 8 },
                    { 118, "Narnaul", 8 },
                    { 119, "Palwal", 8 },
                    { 120, "Shimla", 9 },
                    { 121, "Dharamsala", 9 },
                    { 122, "Manali", 9 },
                    { 123, "Solan", 9 },
                    { 124, "Mandi", 9 },
                    { 125, "Kullu", 9 },
                    { 126, "Nahan", 9 },
                    { 127, "Hamirpur", 9 },
                    { 128, "Una", 9 },
                    { 129, "Bilaspur", 9 },
                    { 130, "Chamba", 9 },
                    { 131, "Kangra", 9 },
                    { 132, "Palampur", 9 },
                    { 133, "Baddi", 9 },
                    { 134, "Sundernagar", 9 },
                    { 135, "Ranchi", 10 },
                    { 136, "Jamshedpur", 10 },
                    { 137, "Dhanbad", 10 },
                    { 138, "Bokaro", 10 },
                    { 139, "Deoghar", 10 },
                    { 140, "Hazaribagh", 10 },
                    { 141, "Giridih", 10 },
                    { 142, "Ramgarh", 10 },
                    { 143, "Phusro", 10 },
                    { 144, "Medininagar", 10 },
                    { 145, "Dumka", 10 },
                    { 146, "Chaibasa", 10 },
                    { 147, "Chakradharpur", 10 },
                    { 148, "Bengaluru", 11 },
                    { 149, "Mysuru", 11 },
                    { 150, "Hubli", 11 },
                    { 151, "Mangaluru", 11 },
                    { 152, "Belagavi", 11 },
                    { 153, "Davanagere", 11 },
                    { 154, "Ballari", 11 },
                    { 155, "Vijayapura", 11 },
                    { 156, "Shivamogga", 11 },
                    { 157, "Tumkur", 11 },
                    { 158, "Raichur", 11 },
                    { 159, "Bidar", 11 },
                    { 160, "Udupi", 11 },
                    { 161, "Hassan", 11 },
                    { 162, "Dharwad", 11 },
                    { 163, "Gadag", 11 },
                    { 164, "Bagalkot", 11 },
                    { 165, "Chitradurga", 11 },
                    { 166, "Kolar", 11 },
                    { 167, "Mandya", 11 },
                    { 168, "Thiruvananthapuram", 12 },
                    { 169, "Kochi", 12 },
                    { 170, "Kozhikode", 12 },
                    { 171, "Thrissur", 12 },
                    { 172, "Kollam", 12 },
                    { 173, "Kannur", 12 },
                    { 174, "Alappuzha", 12 },
                    { 175, "Palakkad", 12 },
                    { 176, "Malappuram", 12 },
                    { 177, "Kottayam", 12 },
                    { 178, "Kasaragod", 12 },
                    { 179, "Pathanamthitta", 12 },
                    { 180, "Idukki", 12 },
                    { 181, "Wayanad", 12 },
                    { 182, "Bhopal", 13 },
                    { 183, "Indore", 13 },
                    { 184, "Gwalior", 13 },
                    { 185, "Jabalpur", 13 },
                    { 186, "Ujjain", 13 },
                    { 187, "Sagar", 13 },
                    { 188, "Ratlam", 13 },
                    { 189, "Satna", 13 },
                    { 190, "Murwara", 13 },
                    { 191, "Chhindwara", 13 },
                    { 192, "Rewa", 13 },
                    { 193, "Burhanpur", 13 },
                    { 194, "Khandwa", 13 },
                    { 195, "Bhind", 13 },
                    { 196, "Shivpuri", 13 },
                    { 197, "Vidisha", 13 },
                    { 198, "Sehore", 13 },
                    { 199, "Hoshangabad", 13 },
                    { 200, "Mandsour", 13 },
                    { 201, "Neemuch", 13 },
                    { 202, "Dewas", 13 },
                    { 203, "Mumbai", 14 },
                    { 204, "Pune", 14 },
                    { 205, "Nagpur", 14 },
                    { 206, "Nashik", 14 },
                    { 207, "Aurangabad", 14 },
                    { 208, "Solapur", 14 },
                    { 209, "Thane", 14 },
                    { 210, "Kolhapur", 14 },
                    { 211, "Amravati", 14 },
                    { 212, "Nanded", 14 },
                    { 213, "Sangli", 14 },
                    { 214, "Jalgaon", 14 },
                    { 215, "Akola", 14 },
                    { 216, "Latur", 14 },
                    { 217, "Dhule", 14 },
                    { 218, "Ahmednagar", 14 },
                    { 219, "Chandrapur", 14 },
                    { 220, "Parbhani", 14 },
                    { 221, "Ichalkaranji", 14 },
                    { 222, "Jalna", 14 },
                    { 223, "Bhiwandi", 14 },
                    { 224, "Panvel", 14 },
                    { 225, "Kalyan", 14 },
                    { 226, "Vasai-Virar", 14 },
                    { 227, "Malegaon", 14 },
                    { 228, "Wardha", 14 },
                    { 229, "Yavatmal", 14 },
                    { 230, "Osmanabad", 14 },
                    { 231, "Imphal", 15 },
                    { 232, "Thoubal", 15 },
                    { 233, "Bishnupur", 15 },
                    { 234, "Churachandpur", 15 },
                    { 235, "Senapati", 15 },
                    { 236, "Ukhrul", 15 },
                    { 237, "Chandel", 15 },
                    { 238, "Jiribam", 15 },
                    { 239, "Kakching", 15 },
                    { 240, "Kangpokpi", 15 },
                    { 241, "Shillong", 16 },
                    { 242, "Tura", 16 },
                    { 243, "Jowai", 16 },
                    { 244, "Nongstoin", 16 },
                    { 245, "Williamnagar", 16 },
                    { 246, "Nongpoh", 16 },
                    { 247, "Baghmara", 16 },
                    { 248, "Cherrapunji", 16 },
                    { 249, "Aizawl", 17 },
                    { 250, "Lunglei", 17 },
                    { 251, "Champhai", 17 },
                    { 252, "Serchhip", 17 },
                    { 253, "Kolasib", 17 },
                    { 254, "Saiha", 17 },
                    { 255, "Lawngtlai", 17 },
                    { 256, "Mamit", 17 },
                    { 257, "Kohima", 18 },
                    { 258, "Dimapur", 18 },
                    { 259, "Mokokchung", 18 },
                    { 260, "Tuensang", 18 },
                    { 261, "Wokha", 18 },
                    { 262, "Zunheboto", 18 },
                    { 263, "Mon", 18 },
                    { 264, "Phek", 18 },
                    { 265, "Peren", 18 },
                    { 266, "Bhubaneswar", 19 },
                    { 267, "Cuttack", 19 },
                    { 268, "Rourkela", 19 },
                    { 269, "Berhampur", 19 },
                    { 270, "Sambalpur", 19 },
                    { 271, "Puri", 19 },
                    { 272, "Balasore", 19 },
                    { 273, "Bhadrak", 19 },
                    { 274, "Baripada", 19 },
                    { 275, "Jharsuguda", 19 },
                    { 276, "Jeypore", 19 },
                    { 277, "Kendujhar", 19 },
                    { 278, "Angul", 19 },
                    { 279, "Dhenkanal", 19 },
                    { 280, "Balangir", 19 },
                    { 281, "Koraput", 19 },
                    { 282, "Ludhiana", 20 },
                    { 283, "Amritsar", 20 },
                    { 284, "Jalandhar", 20 },
                    { 285, "Patiala", 20 },
                    { 286, "Bathinda", 20 },
                    { 287, "Mohali", 20 },
                    { 288, "Hoshiarpur", 20 },
                    { 289, "Pathankot", 20 },
                    { 290, "Moga", 20 },
                    { 291, "Firozpur", 20 },
                    { 292, "Sangrur", 20 },
                    { 293, "Fazilka", 20 },
                    { 294, "Muktsar", 20 },
                    { 295, "Barnala", 20 },
                    { 296, "Gurdaspur", 20 },
                    { 297, "Rupnagar", 20 },
                    { 298, "Nawanshahr", 20 },
                    { 299, "Jaipur", 21 },
                    { 300, "Udaipur", 21 },
                    { 301, "Jodhpur", 21 },
                    { 302, "Kota", 21 },
                    { 303, "Bikaner", 21 },
                    { 304, "Ajmer", 21 },
                    { 305, "Alwar", 21 },
                    { 306, "Bhilwara", 21 },
                    { 307, "Bharatpur", 21 },
                    { 308, "Sikar", 21 },
                    { 309, "Pali", 21 },
                    { 310, "Sri Ganganagar", 21 },
                    { 311, "Jaisalmer", 21 },
                    { 312, "Churu", 21 },
                    { 313, "Jhunjhunu", 21 },
                    { 314, "Nagaur", 21 },
                    { 315, "Tonk", 21 },
                    { 316, "Sawai Madhopur", 21 },
                    { 317, "Barmer", 21 },
                    { 318, "Hanumangarh", 21 },
                    { 319, "Bundi", 21 },
                    { 320, "Jhalawar", 21 },
                    { 321, "Dungarpur", 21 },
                    { 322, "Banswara", 21 },
                    { 323, "Sirohi", 21 },
                    { 324, "Gangtok", 22 },
                    { 325, "Namchi", 22 },
                    { 326, "Mangan", 22 },
                    { 327, "Gyalshing", 22 },
                    { 328, "Rangpo", 22 },
                    { 329, "Jorethang", 22 },
                    { 330, "Ravangla", 22 },
                    { 331, "Singtam", 22 },
                    { 332, "Chennai", 23 },
                    { 333, "Coimbatore", 23 },
                    { 334, "Madurai", 23 },
                    { 335, "Tiruchirappalli", 23 },
                    { 336, "Salem", 23 },
                    { 337, "Tirunelveli", 23 },
                    { 338, "Vellore", 23 },
                    { 339, "Erode", 23 },
                    { 340, "Thoothukudi", 23 },
                    { 341, "Dindigul", 23 },
                    { 342, "Tiruppur", 23 },
                    { 343, "Cuddalore", 23 },
                    { 344, "Kanchipuram", 23 },
                    { 345, "Thanjavur", 23 },
                    { 346, "Nagercoil", 23 },
                    { 347, "Kumbakonam", 23 },
                    { 348, "Hosur", 23 },
                    { 349, "Karaikudi", 23 },
                    { 350, "Sivakasi", 23 },
                    { 351, "Pollachi", 23 },
                    { 352, "Udhagamandalam", 23 },
                    { 353, "Krishnagiri", 23 },
                    { 354, "Nagapattinam", 23 },
                    { 355, "Viluppuram", 23 },
                    { 356, "Hyderabad", 24 },
                    { 357, "Warangal", 24 },
                    { 358, "Nizamabad", 24 },
                    { 359, "Karimnagar", 24 },
                    { 360, "Khammam", 24 },
                    { 361, "Mahbubnagar", 24 },
                    { 362, "Nalgonda", 24 },
                    { 363, "Adilabad", 24 },
                    { 364, "Suryapet", 24 },
                    { 365, "Miryalaguda", 24 },
                    { 366, "Siddipet", 24 },
                    { 367, "Jagtial", 24 },
                    { 368, "Mancherial", 24 },
                    { 369, "Kothagudem", 24 },
                    { 370, "Ramagundam", 24 },
                    { 371, "Sangareddy", 24 },
                    { 372, "Medak", 24 },
                    { 373, "Agartala", 25 },
                    { 374, "Udaipur", 25 },
                    { 375, "Dharmanagar", 25 },
                    { 376, "Kailashahar", 25 },
                    { 377, "Belonia", 25 },
                    { 378, "Ambassa", 25 },
                    { 379, "Sabroom", 25 },
                    { 380, "Sonamura", 25 },
                    { 381, "Kamalpur", 25 },
                    { 382, "Khowai", 25 },
                    { 383, "Lucknow", 26 },
                    { 384, "Kanpur", 26 },
                    { 385, "Noida", 26 },
                    { 386, "Ghaziabad", 26 },
                    { 387, "Agra", 26 },
                    { 388, "Varanasi", 26 },
                    { 389, "Meerut", 26 },
                    { 390, "Allahabad", 26 },
                    { 391, "Bareilly", 26 },
                    { 392, "Aligarh", 26 },
                    { 393, "Moradabad", 26 },
                    { 394, "Gorakhpur", 26 },
                    { 395, "Mathura", 26 },
                    { 396, "Saharanpur", 26 },
                    { 397, "Firozabad", 26 },
                    { 398, "Rampur", 26 },
                    { 399, "Shahjahanpur", 26 },
                    { 400, "Muzaffarnagar", 26 },
                    { 401, "Jhansi", 26 },
                    { 402, "Hapur", 26 },
                    { 403, "Bulandshahr", 26 },
                    { 404, "Etah", 26 },
                    { 405, "Badaun", 26 },
                    { 406, "Sitapur", 26 },
                    { 407, "Hardoi", 26 },
                    { 408, "Fatehpur", 26 },
                    { 409, "Raebareli", 26 },
                    { 410, "Unnao", 26 },
                    { 411, "Barabanki", 26 },
                    { 412, "Sultanpur", 26 },
                    { 413, "Azamgarh", 26 },
                    { 414, "Mau", 26 },
                    { 415, "Ballia", 26 },
                    { 416, "Jaunpur", 26 },
                    { 417, "Ghazipur", 26 },
                    { 418, "Mirzapur", 26 },
                    { 419, "Sonbhadra", 26 },
                    { 420, "Banda", 26 },
                    { 421, "Dehradun", 27 },
                    { 422, "Haridwar", 27 },
                    { 423, "Roorkee", 27 },
                    { 424, "Nainital", 27 },
                    { 425, "Rishikesh", 27 },
                    { 426, "Haldwani", 27 },
                    { 427, "Rudrapur", 27 },
                    { 428, "Kashipur", 27 },
                    { 429, "Kotdwar", 27 },
                    { 430, "Ramnagar", 27 },
                    { 431, "Pithoragarh", 27 },
                    { 432, "Tehri", 27 },
                    { 433, "Mussoorie", 27 },
                    { 434, "Ranikhet", 27 },
                    { 435, "Kolkata", 28 },
                    { 436, "Howrah", 28 },
                    { 437, "Durgapur", 28 },
                    { 438, "Asansol", 28 },
                    { 439, "Siliguri", 28 },
                    { 440, "Bardhaman", 28 },
                    { 441, "Malda", 28 },
                    { 442, "Barasat", 28 },
                    { 443, "Krishnanagar", 28 },
                    { 444, "Jalpaiguri", 28 },
                    { 445, "Kharagpur", 28 },
                    { 446, "Haldia", 28 },
                    { 447, "Raiganj", 28 },
                    { 448, "Bankura", 28 },
                    { 449, "Purulia", 28 },
                    { 450, "Cooch Behar", 28 },
                    { 451, "Balurghat", 28 },
                    { 452, "Medinipur", 28 },
                    { 453, "Nabadwip", 28 },
                    { 454, "Ranaghat", 28 },
                    { 455, "Serampore", 28 },
                    { 456, "Chandannagar", 28 },
                    { 457, "Kalyani", 28 },
                    { 458, "Barrackpore", 28 },
                    { 459, "Santiniketan", 28 },
                    { 460, "Port Blair", 29 },
                    { 461, "Diglipur", 29 },
                    { 462, "Rangat", 29 },
                    { 463, "Mayabunder", 29 },
                    { 464, "Hut Bay", 29 },
                    { 465, "Car Nicobar", 29 },
                    { 466, "Chandigarh", 30 },
                    { 467, "Daman", 31 },
                    { 468, "Silvassa", 31 },
                    { 469, "Diu", 31 },
                    { 470, "Naroli", 31 },
                    { 471, "New Delhi", 32 },
                    { 472, "Dwarka", 32 },
                    { 473, "Rohini", 32 },
                    { 474, "Shahdara", 32 },
                    { 475, "Pitampura", 32 },
                    { 476, "Janakpuri", 32 },
                    { 477, "Laxmi Nagar", 32 },
                    { 478, "Saket", 32 },
                    { 479, "Karol Bagh", 32 },
                    { 480, "Punjabi Bagh", 32 },
                    { 481, "Vasant Kunj", 32 },
                    { 482, "Mayur Vihar", 32 },
                    { 483, "Preet Vihar", 32 },
                    { 484, "Srinagar", 33 },
                    { 485, "Jammu", 33 },
                    { 486, "Anantnag", 33 },
                    { 487, "Baramulla", 33 },
                    { 488, "Sopore", 33 },
                    { 489, "Kathua", 33 },
                    { 490, "Udhampur", 33 },
                    { 491, "Rajouri", 33 },
                    { 492, "Punch", 33 },
                    { 493, "Pulwama", 33 },
                    { 494, "Shopian", 33 },
                    { 495, "Budgam", 33 },
                    { 496, "Bandipora", 33 },
                    { 497, "Ganderbal", 33 },
                    { 498, "Leh", 34 },
                    { 499, "Kargil", 34 },
                    { 500, "Diskit", 34 },
                    { 501, "Padum", 34 },
                    { 502, "Khalsi", 34 },
                    { 503, "Kavaratti", 35 },
                    { 504, "Agatti", 35 },
                    { 505, "Amini", 35 },
                    { 506, "Andrott", 35 },
                    { 507, "Kalpeni", 35 },
                    { 508, "Kadmat", 35 },
                    { 509, "Minicoy", 35 },
                    { 510, "Puducherry", 36 },
                    { 511, "Karaikal", 36 },
                    { 512, "Mahe", 36 },
                    { 513, "Yanam", 36 },
                    { 514, "Oulgaret", 36 },
                    { 515, "Ariyankuppam", 36 },
                    { 516, "Villianur", 36 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankAccounts_MemberId",
                table: "BankAccounts",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_BankAccounts_VendorId",
                table: "BankAccounts",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_BankAccountId",
                table: "BankTransactions",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_BankAccountId1",
                table: "BankTransactions",
                column: "BankAccountId1");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_EmergencyLoanId",
                table: "BankTransactions",
                column: "EmergencyLoanId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_FDId",
                table: "BankTransactions",
                column: "FDId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_FromBankAccountId",
                table: "BankTransactions",
                column: "FromBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_LoanId",
                table: "BankTransactions",
                column: "LoanId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_LoanMasterId",
                table: "BankTransactions",
                column: "LoanMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_MemberId",
                table: "BankTransactions",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_SocietyLeaderId",
                table: "BankTransactions",
                column: "SocietyLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_BankTransactions_ToBankAccountId",
                table: "BankTransactions",
                column: "ToBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Cities_StateId",
                table: "Cities",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_CompulsoryDepositLedgers_MemberId",
                table: "CompulsoryDepositLedgers",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoanLedgers_EmergencyLoanId",
                table: "EmergencyLoanLedgers",
                column: "EmergencyLoanId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoanLedgers_MemberId",
                table: "EmergencyLoanLedgers",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoanRequests_GuarantorMemberId",
                table: "EmergencyLoanRequests",
                column: "GuarantorMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoanRequests_MemberId",
                table: "EmergencyLoanRequests",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoanRequests_SocietyLeaderId",
                table: "EmergencyLoanRequests",
                column: "SocietyLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoans_GuarantorMemberId",
                table: "EmergencyLoans",
                column: "GuarantorMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyLoans_MemberId",
                table: "EmergencyLoans",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_CityId",
                table: "Employees",
                column: "CityId");

            migrationBuilder.CreateIndex(
                name: "IX_Employees_StateId",
                table: "Employees",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_FDLedgers_FDMasterId",
                table: "FDLedgers",
                column: "FDMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_FDMasters_FDRequestId",
                table: "FDMasters",
                column: "FDRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_FDMasters_MemberId",
                table: "FDMasters",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FDMasters_ParentFDId",
                table: "FDMasters",
                column: "ParentFDId");

            migrationBuilder.CreateIndex(
                name: "IX_FDMasters_VerifiedByLeaderId",
                table: "FDMasters",
                column: "VerifiedByLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_FDRequest_CreatedByLeaderId",
                table: "FDRequest",
                column: "CreatedByLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_FDRequest_MemberId",
                table: "FDRequest",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FDWithdrawalRequests_FDMasterId",
                table: "FDWithdrawalRequests",
                column: "FDMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_FDWithdrawalRequests_MemberId",
                table: "FDWithdrawalRequests",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_FDWithdrawalRequests_RequestedLeaderId",
                table: "FDWithdrawalRequests",
                column: "RequestedLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_FDWithdrawalRequests_ToBankAccountId",
                table: "FDWithdrawalRequests",
                column: "ToBankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Guarantors_GuarantorMemberId",
                table: "Guarantors",
                column: "GuarantorMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Guarantors_MemberId",
                table: "Guarantors",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanEMIPayments_LoanMasterId",
                table: "LoanEMIPayments",
                column: "LoanMasterId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanEMIPayments_MemberId",
                table: "LoanEMIPayments",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanMasterRequest_MemberId",
                table: "LoanMasterRequest",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanMasterRequest_RequestedLeaderId",
                table: "LoanMasterRequest",
                column: "RequestedLeaderId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanMasters_MemberId",
                table: "LoanMasters",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberExpenses_MemberId",
                table: "MemberExpenses",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberLoanLedger_LoanId",
                table: "MemberLoanLedger",
                column: "LoanId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberLoanLedger_MemberId",
                table: "MemberLoanLedger",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberShareInterestPolicies_MemberId",
                table: "MemberShareInterestPolicies",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberTransactions_MemberId",
                table: "MemberTransactions",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_OtherDepositLedgers_MemberId",
                table: "OtherDepositLedgers",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityCheques_MemberId",
                table: "SecurityCheques",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_ShareLedgers_MemberId",
                table: "ShareLedgers",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Vendor_CityId",
                table: "Vendor",
                column: "CityId");

            migrationBuilder.CreateIndex(
                name: "IX_Vendor_StateId",
                table: "Vendor",
                column: "StateId");

            migrationBuilder.CreateIndex(
                name: "IX_VendorTransaction_VendorId",
                table: "VendorTransaction",
                column: "VendorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminAccounts");

            migrationBuilder.DropTable(
                name: "BankTransactions");

            migrationBuilder.DropTable(
                name: "CompulsoryDepositLedgers");

            migrationBuilder.DropTable(
                name: "EmergencyLoanLedgers");

            migrationBuilder.DropTable(
                name: "EmergencyLoanRequests");

            migrationBuilder.DropTable(
                name: "Employees");

            migrationBuilder.DropTable(
                name: "FDLedgers");

            migrationBuilder.DropTable(
                name: "FDWithdrawalRequests");

            migrationBuilder.DropTable(
                name: "Guarantors");

            migrationBuilder.DropTable(
                name: "LoanEMIPayments");

            migrationBuilder.DropTable(
                name: "LoanMasterRequest");

            migrationBuilder.DropTable(
                name: "MemberExpenses");

            migrationBuilder.DropTable(
                name: "MemberLoanLedger");

            migrationBuilder.DropTable(
                name: "MemberShareInterestPolicies");

            migrationBuilder.DropTable(
                name: "MemberTransactions");

            migrationBuilder.DropTable(
                name: "OfficeExpenses");

            migrationBuilder.DropTable(
                name: "OtherDepositLedgers");

            migrationBuilder.DropTable(
                name: "SecurityCheques");

            migrationBuilder.DropTable(
                name: "ShareInterestAccruals");

            migrationBuilder.DropTable(
                name: "ShareInterestBatches");

            migrationBuilder.DropTable(
                name: "ShareInterestPostings");

            migrationBuilder.DropTable(
                name: "ShareLedgers");

            migrationBuilder.DropTable(
                name: "SystemNotifications");

            migrationBuilder.DropTable(
                name: "VendorTransaction");

            migrationBuilder.DropTable(
                name: "EmergencyLoans");

            migrationBuilder.DropTable(
                name: "BankAccounts");

            migrationBuilder.DropTable(
                name: "FDMasters");

            migrationBuilder.DropTable(
                name: "LoanMasters");

            migrationBuilder.DropTable(
                name: "Vendor");

            migrationBuilder.DropTable(
                name: "FDRequest");

            migrationBuilder.DropTable(
                name: "Cities");

            migrationBuilder.DropTable(
                name: "Members");

            migrationBuilder.DropTable(
                name: "SocietyLeaders");

            migrationBuilder.DropTable(
                name: "States");
        }
    }
}
