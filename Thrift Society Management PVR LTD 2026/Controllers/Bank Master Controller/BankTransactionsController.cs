using DinkToPdf;
using DinkToPdf.Contracts;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model.TransactionType;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class BankTransactionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConverter _converter;
        private readonly IWebHostEnvironment _hostEnvironment;
        public BankTransactionsController(ApplicationDbContext context, IConverter converter, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _converter = converter;
            _hostEnvironment = hostEnvironment;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
                       int? memberId,
                       string? searchString,
                       string? type,
                       string? status,
                       DateTime? fromDate,
                       DateTime? toDate,
                       int page = 1)
        {
            int pageSize = 10;

            IQueryable<BankTransaction> query = _context.BankTransactions
                .Include(b => b.FromBankAccount)
                .Include(b => b.LoanMaster)
                .Include(b => b.Member)
                .Include(b => b.ToBankAccount);

           
            if (memberId.HasValue)
            {
                query = query.Where(x => x.MemberId == memberId.Value);
            }

         
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(b =>
                    (b.Member != null && b.Member.MemberFullName.Contains(searchString)) ||
                    (b.FromBankAccount != null && b.FromBankAccount.AccountHolderName.Contains(searchString)) ||
                    (b.ToBankAccount != null && b.ToBankAccount.AccountName.Contains(searchString)) ||
                    (!string.IsNullOrEmpty(b.Description) && b.Description.Contains(searchString))
                );
            }

           
            if (!string.IsNullOrEmpty(type))
            {
                if (Enum.TryParse(type, out TransactionType transactionType))
                {
                    query = query.Where(x => x.TransactionType == transactionType);
                }
            }

        
            if (!string.IsNullOrEmpty(status))
            {
                if (status == "Pending")
                    query = query.Where(x => !x.IsBankTransactionDone && !x.IsDeleted);

                else if (status == "Completed")
                    query = query.Where(x => x.IsBankTransactionDone && !x.IsDeleted);

                else if (status == "Deleted")
                    query = query.Where(x => x.IsDeleted);
            }

          
            if (fromDate.HasValue)
            {
                query = query.Where(x => x.TransactionDate.Date >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                query = query.Where(x => x.TransactionDate.Date <= toDate.Value.Date);
            }

            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var pagedTransactions = await query
                .OrderByDescending(b => b.TransactionDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.MemberId = memberId;

            ViewBag.Type = type;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            return View(pagedTransactions);
        }





        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
           
            if (id <= 0)
                return NotFound();

         
            var bankTransaction = await _context.BankTransactions
                .AsNoTracking()
                .Include(x => x.FromBankAccount)
                .Include(x => x.ToBankAccount)
                .Include(x => x.Member)
                .Include(x => x.LoanMaster)
                .Include(x => x.FDMaster)
                .FirstOrDefaultAsync(x => x.BankTransactionId == id);

         
            if (bankTransaction == null)
                return NotFound();

          
            return View(bankTransaction);
        }





        [HttpGet]
        public IActionResult CreateForLoan(int loanId)
        {
            var loan = _context.LoanMasters
                .Include(l => l.Member)
                .FirstOrDefault(l => l.Id == loanId && !l.IsDeleted);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "Loan nahi mila.";
                return RedirectToAction("Index", "LoanMasters");
            }

          
            var existingTransaction = _context.BankTransactions
                .FirstOrDefault(t => t.LoanId == loanId && !t.IsDeleted);

            if (existingTransaction != null)
            {
                TempData["ErrorMessage"] = "⚠️ Is loan ke liye transaction already ho chuka hai.";
                return RedirectToAction(nameof(LoanAndTransactionDetails), new { id = loanId });
            }

            var model = new BankTransaction
            {
                LoanId = loanId,
                MemberId = loan.MemberId,
                Amount = loan.LoanAmount,
                TransactionType = TransactionType.Debit,
                TransactionDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            var memberBank = _context.BankAccounts
                .FirstOrDefault(b => b.MemberId == loan.MemberId
                                  && b.IsActive
                                  && !b.IsSocietyAccount);

            var adminBank = _context.BankAccounts
                .FirstOrDefault(b => b.IsSocietyAccount && b.IsActive);

            LoadDropdowns();

            ViewBag.StepLoanDone = true;
            ViewBag.StepBankDone = false;
            ViewBag.StepReviewDone = false;
            ViewBag.LoanDetails = loan;
            ViewBag.MemberBank = memberBank;
            ViewBag.AdminBank = adminBank;

            return View("Create", model);
        }


        [HttpGet]
        public IActionResult Create(int id)
        {
            
            var existingTransaction = _context.BankTransactions
                .FirstOrDefault(t => t.FDId == id && !t.IsDeleted);

            if (existingTransaction != null)
            {
                TempData["ErrorMessage"] = "⚠️ Is FD ke liye transaction already ho chuka hai.";
                return RedirectToAction("Index");
            }

            var model = new BankTransaction
            {
                FDId = id,
                TransactionDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            LoadDropdowns();

            ViewBag.StepLoanDone = true;
            ViewBag.StepBankDone = false;
            ViewBag.StepReviewDone = false;

            return View(model);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BankTransaction bankTransaction)
        {
            if (!ModelState.IsValid)
            {
                LoadDropdowns(bankTransaction);
                return View(bankTransaction);
            }

            if (bankTransaction.LoanId == null
                && bankTransaction.FDId == null
                && bankTransaction.EmergencyLoanId == null)
            {
                TempData["ErrorMessage"] = "Loan, FD, or Emergency Loan must be specified.";
                LoadDropdowns(bankTransaction);
                return View(bankTransaction);
            }

            try
            {
                // Transaction Type set karo
                if (bankTransaction.LoanId != null)
                    bankTransaction.TransactionType = TransactionType.Debit;
                else if (bankTransaction.FDId != null)
                    bankTransaction.TransactionType = TransactionType.Credit;

                // Cheque photo save karo
                if (bankTransaction.ChequePhotoFile != null)
                {
                    string photoDir = Path.Combine(_hostEnvironment.WebRootPath,
                                      "uploads", "TransferChequePhotos");
                    Directory.CreateDirectory(photoDir);

                    string fileName = $"{Guid.NewGuid()}" +
                                      $"{Path.GetExtension(bankTransaction.ChequePhotoFile.FileName)}";
                    string filePath = Path.Combine(photoDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await bankTransaction.ChequePhotoFile.CopyToAsync(stream);

                    bankTransaction.ChequePhoto = "/uploads/TransferChequePhotos/" + fileName;
                }

                // Description build karo
                bankTransaction.Description = BuildTransactionDescription(bankTransaction);

                // SP Parameters
                var newTxIdParam = new SqlParameter("@NewTransactionId", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var resultCodeParam = new SqlParameter("@ResultCode", SqlDbType.Int)
                { Direction = ParameterDirection.Output };

                var resultMsgParam = new SqlParameter("@ResultMessage", SqlDbType.NVarChar, 500)
                { Direction = ParameterDirection.Output };

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC sp_CreateBankTransaction " +
                    "@MemberId, @LoanId, @FDId, @EmergencyLoanId, " +
                    "@Amount, @TransactionType, @TransactionMode, @Description, " +
                    "@UpiId, @UpiReferenceNumber, " +
                    "@BankName, @AccountNumber, @IFSC, " +
                    "@ChequeNumber, @ChequeDate, @ChequePhoto, @IssuingBank, " +
                    "@CreatedBy, " +
                    "@NewTransactionId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",

                    new SqlParameter("@MemberId", bankTransaction.MemberId ?? (object)DBNull.Value),
                    new SqlParameter("@LoanId", bankTransaction.LoanId ?? (object)DBNull.Value),
                    new SqlParameter("@FDId", bankTransaction.FDId ?? (object)DBNull.Value),
                    new SqlParameter("@EmergencyLoanId", bankTransaction.EmergencyLoanId ?? (object)DBNull.Value),
                    new SqlParameter("@Amount", bankTransaction.Amount),
                    new SqlParameter("@TransactionType", (int)bankTransaction.TransactionType),
                    new SqlParameter("@TransactionMode", (int)bankTransaction.TransactionMode),
                    new SqlParameter("@Description", (object?)bankTransaction.Description ?? DBNull.Value),
                    new SqlParameter("@UpiId", (object?)bankTransaction.UpiId ?? DBNull.Value),
                    new SqlParameter("@UpiReferenceNumber", (object?)bankTransaction.UpiReferenceNumber ?? DBNull.Value),
                    new SqlParameter("@BankName", (object?)bankTransaction.BankName ?? DBNull.Value),
                    new SqlParameter("@AccountNumber", (object?)bankTransaction.AccountNumber ?? DBNull.Value),
                    new SqlParameter("@IFSC", (object?)bankTransaction.IFSC ?? DBNull.Value),
                    new SqlParameter("@ChequeNumber", (object?)bankTransaction.ChequeNumber ?? DBNull.Value),
                    new SqlParameter("@ChequeDate", bankTransaction.ChequeDate ?? (object)DBNull.Value),
                    new SqlParameter("@ChequePhoto", (object?)bankTransaction.ChequePhoto ?? DBNull.Value),
                    new SqlParameter("@IssuingBank", (object?)bankTransaction.IssuingBank ?? DBNull.Value),
                    new SqlParameter("@CreatedBy", User.Identity?.Name ?? "Admin"),
                    newTxIdParam, resultCodeParam, resultMsgParam
                );

                int resultCode = (int)resultCodeParam.Value;

                if (resultCode != 0)
                {
                    TempData["ErrorMessage"] = resultMsgParam.Value?.ToString() ?? "Everything is wrong.";
                    LoadDropdowns(bankTransaction);
                    return View(bankTransaction);
                }

                // Notification
                var member = await _context.Members
                    .FirstOrDefaultAsync(x => x.Id == bankTransaction.MemberId);

                if (member != null)
                {
                    _context.SystemNotifications.Add(new SystemNotification
                    {
                        Title = "Bank Transaction Recorded",
                        Message = $"{member.MemberFullName} ka ₹{bankTransaction.Amount:N2} " +
                                    $"transaction record ho gaya ({bankTransaction.TransactionType}).",
                        CreatedAt = DateTime.Now,
                        IsRead = false
                    });
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Transaction successfully recorded.";

                string memberCode = await _context.Members
                    .Where(m => m.Id == bankTransaction.MemberId)
                    .Select(m => m.MemberCode)
                    .FirstOrDefaultAsync() ?? "";

                if (bankTransaction.LoanId != null)
                    return RedirectToAction(nameof(LoanAndTransactionDetails),
                           new { id = bankTransaction.LoanId, memberCode });

                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                LoadDropdowns(bankTransaction);
                return View(bankTransaction);
            }
        }



        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(BankTransaction bankTransaction)
        //{

        //    var isDuplicate = await _context.BankTransactions.AnyAsync(t =>
        //        (!t.IsDeleted) &&
        //        (
        //            (bankTransaction.LoanId != null && t.LoanId == bankTransaction.LoanId) ||
        //            (bankTransaction.FDId != null && t.FDId == bankTransaction.FDId) ||
        //            (bankTransaction.EmergencyLoanId != null && t.EmergencyLoanId == bankTransaction.EmergencyLoanId)
        //        )
        //    );

        //    if (isDuplicate)
        //    {
        //        TempData["ErrorMessage"] = "⚠️ Transaction already exist for this record!";
        //        return RedirectToAction("Index");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        LoadDropdowns(bankTransaction);
        //        return View(bankTransaction);
        //    }

        //    if (bankTransaction.LoanId == null
        //        && bankTransaction.FDId == null
        //        && bankTransaction.EmergencyLoanId == null)
        //    {
        //        TempData["ErrorMessage"] = "Loan, FD, or Emergency Loan must be specified.";
        //        LoadDropdowns(bankTransaction);
        //        return View(bankTransaction);
        //    }


        //    if (bankTransaction.MemberId != null)
        //    {
        //        bankTransaction.Member = await _context.Members
        //            .FirstOrDefaultAsync(m => m.Id == bankTransaction.MemberId);
        //    }


        //    if (bankTransaction.LoanId != null)
        //        bankTransaction.TransactionType = TransactionType.Debit;
        //    else if (bankTransaction.FDId != null)
        //        bankTransaction.TransactionType = TransactionType.Credit;

        //    bankTransaction.Description = BuildTransactionDescription(bankTransaction);


        //    if (bankTransaction.ChequePhotoFile != null)
        //    {
        //        string baseDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads");
        //        string photoDir = Path.Combine(baseDir, "TransferChequePhotos");
        //        Directory.CreateDirectory(photoDir);

        //        string fileName = $"{Guid.NewGuid()}{Path.GetExtension(bankTransaction.ChequePhotoFile.FileName)}";
        //        string filePath = Path.Combine(photoDir, fileName);

        //        using (var stream = new FileStream(filePath, FileMode.Create))
        //        {
        //            await bankTransaction.ChequePhotoFile.CopyToAsync(stream);
        //        }

        //        bankTransaction.ChequePhoto = "/uploads/TransferChequePhotos/" + fileName;
        //    }

        //    bankTransaction.IsDeleted = false;

        //    bankTransaction.CreatedAt = DateTime.UtcNow;


        //    _context.BankTransactions.Add(bankTransaction);
        //    await _context.SaveChangesAsync();

        //    var member = await _context.Members
        //   .FirstOrDefaultAsync(x => x.Id == bankTransaction.MemberId);

        //    if (member != null)
        //    {
        //        var notification = new SystemNotification
        //        {
        //            Title = "Bank Transaction Recorded",
        //            Message = $"{member.MemberFullName} transaction of ₹{bankTransaction.Amount:N2} recorded ({bankTransaction.TransactionType}).",
        //            CreatedAt = DateTime.Now,
        //            IsRead = false
        //        };

        //        _context.SystemNotifications.Add(notification);
        //        await _context.SaveChangesAsync();
        //    }


        //    TempData["SuccessMessage"] = "Transaction successfully recorded.";

        //    string memberCode = await _context.Members
        //         .Where(m => m.Id == bankTransaction.MemberId)
        //             .Select(m => m.MemberCode)
        //               .FirstOrDefaultAsync();

        //    if (bankTransaction.LoanId != null)
        //        return RedirectToAction(nameof(LoanAndTransactionDetails), new { id = bankTransaction.LoanId, memberCode = memberCode });

        //    return RedirectToAction("MemberDashboard", "Members", new { memberCode = memberCode });
        //}







        private string BuildTransactionDescription(BankTransaction t)
        {
            var parts = new List<string>();

          
            if (t.Member != null)
                parts.Add($"Member: {t.Member.MemberFullName}");

           
            if (t.LoanId.HasValue && t.LoanMaster != null)
            {
                parts.Add("Transaction: Loan Disbursement");
                parts.Add($"Loan ID: {t.LoanId}");
                parts.Add($"Loan No: {t.LoanMaster.LoanAmount}");
                parts.Add($"Loan Type: {t.LoanMaster.LoanType}");
            }
            else if (t.LoanId.HasValue)
            {
                parts.Add("Transaction: Loan Disbursement");
                parts.Add($"Loan ID: {t.LoanId}");
            }

          
            else if (t.FDId.HasValue)
            {
                parts.Add("Transaction: FD Withdrawal");
                parts.Add($"FD ID: {t.FDId}");

                if (t.FDAmount.HasValue)
                    parts.Add($"FD Amount: ₹{t.FDAmount:N2}");
            }

           
            else if (t.EmergencyLoanId.HasValue)
            {
                parts.Add("Transaction: Emergency Loan");
                parts.Add($"Emergency Loan ID: {t.EmergencyLoanId}");
            }

           
            if (t.Amount > 0)
                parts.Add($"Amount: ₹{t.Amount:N2}");

           
            parts.Add($"Mode: {t.TransactionMode}");

           
            if (t.TransactionMode == TransactionMode.UPI)
            {
                if (!string.IsNullOrWhiteSpace(t.UpiId))
                    parts.Add($"UPI ID: {t.UpiId}");

                if (!string.IsNullOrWhiteSpace(t.UpiReferenceNumber))
                    parts.Add($"Ref No: {t.UpiReferenceNumber}");
            }
            else if (t.TransactionMode == TransactionMode.BankTransfer)
            {
                parts.Add($"Bank: {t.BankName}");
                parts.Add($"A/C: {t.AccountNumber}");
                parts.Add($"IFSC: {t.IFSC}");
            }
            else if (t.TransactionMode == TransactionMode.Cheque)
            {
                parts.Add($"Cheque No: {t.ChequeNumber}");

                if (t.ChequeDate.HasValue)
                    parts.Add($"Cheque Date: {t.ChequeDate:dd-MM-yyyy}");

                parts.Add($"Bank: {t.IssuingBank}");
            }

            return string.Join(" | ", parts);
        }






        [HttpGet]
        public async Task<IActionResult> CreateFDWithdrawToBankTransaction(int fdId)
        {
            var fd = await _context.FDMasters
                                   .Include(x => x.Member)
                                   .FirstOrDefaultAsync(x => x.Id == fdId);

            if (fd == null)
                return NotFound();

            var alreadyPaid = await _context.FDWithdrawalRequests
           .AnyAsync(x => x.Id == fdId && x.Status == FDWithdrawalStatus.Paid);

            if (alreadyPaid)
            {
                return BadRequest("Withdrawal already processed.");
            }


            decimal withdrawAmount = CalculateFDWithdrawAmount(fd);

            var model = new BankTransaction
            {
                FDId = fd.Id,
                MemberId = fd.MemberId,
                Member = fd.Member,
                TransactionType = TransactionType.Debit,
                TransactionMode = TransactionMode.BankTransfer,
                TransactionDate = DateTime.Now,
                CreatedAt = DateTime.Now,
                Amount = withdrawAmount,
                FDAmount = withdrawAmount,
                Description = $"FD Withdraw (FD No: {fd.FDNumber})"
            };


            model.Description = BuildTransactionDescription(model);

            LoadDropdowns();

            var memberBanks = await _context.BankAccounts
                   .Where(b => b.MemberId == fd.MemberId && !b.IsActive)
                   .Select(b => new SelectListItem
                   {
                       Value = b.BankAccountId.ToString(),
                       Text = $"{b.BankName} - {b.AccountNumber}",
                       
                   })
                   .ToListAsync();

          

            ViewBag.FDNo = fd.FDNumber;
            ViewBag.Source = "FDWithdraw";

            return View("CreateFDWithdrawToBankTransaction", model);
        }


        private decimal CalculateFDWithdrawAmount(FDMaster fd)
        {
            bool isPremature = DateTime.Today < fd.MaturityDate;

            decimal baseAmount =
                    (fd.CurrentBalance ?? 0) > 0
                   ? fd.CurrentBalance ?? fd.PrincipalAmount
                   : fd.PrincipalAmount;


            if (isPremature)
            {
                int days = (DateTime.Today - fd.StartDate).Days;
                if (days < 0) days = 0;

                decimal interestEarned =
                    baseAmount * fd.InterestRate / 100 * days / 365;

                decimal penaltyRate = 3; // fixed penalty
                decimal penalty = interestEarned * penaltyRate / 100;

                return Math.Round(baseAmount + interestEarned - penalty, 2);
            }
            else
            {
                return fd.MaturityAmount ?? baseAmount;
            }
        }

       

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFDWithdrawToBankTransaction(BankTransaction model)
        {
            ModelState.Remove("Amount");

           
            var fd = await _context.FDMasters
                                   .Include(x => x.Member)
                                   .FirstOrDefaultAsync(x => x.Id == model.FDId);

            if (fd == null)
                return NotFound("FD not found.");

           
            var withdrawal = await _context.FDWithdrawalRequests
                .FirstOrDefaultAsync(x => x.FDMasterId == model.FDId);

            if (withdrawal == null)
                return BadRequest("Withdrawal request not found.");

           
            var bankEntryExists = await _context.BankTransactions
                .AnyAsync(x => x.FDId == model.FDId && x.TransactionType == TransactionType.Debit);

            if (bankEntryExists)
                return BadRequest("Bank transfer already created.");

           
            decimal withdrawAmount = CalculateFDWithdrawAmount(fd);

            model.Amount = withdrawAmount;
            model.FDAmount = withdrawAmount;
            model.TransactionType = TransactionType.Debit;
            model.TransactionDate = DateTime.Now;
            model.CreatedAt = DateTime.Now;
            model.Member = fd.Member;

            if (model.TransactionMode == TransactionMode.BankTransfer && !model.ToBankAccountId.HasValue)
            {
                ModelState.AddModelError("ToBankAccountId", "Select destination bank.");
            }

            if (!ModelState.IsValid)
            {
                LoadDropdowns();
                ViewBag.Source = "FDWithdraw";
                return View("CreateFDWithdrawToBankTransaction", model);
            }

            model.Description = BuildTransactionDescription(model);

           
            using var dbTransaction = await _context.Database.BeginTransactionAsync();
            try
            {
              
                _context.BankTransactions.Add(model);

               
                withdrawal.Status = FDWithdrawalStatus.Paid;
                withdrawal.UpdatedAt = DateTime.Now;
                _context.FDWithdrawalRequests.Update(withdrawal);

               
                decimal principalLeft = fd.CurrentBalance ?? fd.PrincipalAmount;
                decimal interestLeft = fd.AccruedInterest ?? 0m;

                bool fullyWithdrawn = principalLeft <= 0m && interestLeft <= 0m;

                if (fullyWithdrawn)
                {
                    fd.Status = FDStatus.Closed;
                    fd.CurrentBalance = 0;
                    fd.AccruedInterest = 0;
                }
                else
                {
                    fd.Status = FDStatus.Active;
                }

                fd.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();
                await dbTransaction.CommitAsync();

                //  Notification for FD Withdrawal
                var notification = new SystemNotification
                {
                    Title = "FD Withdrawal Processed",
                    Message = $"{fd.Member?.MemberFullName} FD #{fd.FDNumber} withdrawal of ₹{withdrawAmount:N2} transferred to bank.",
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.SystemNotifications.Add(notification);
                await _context.SaveChangesAsync();
            }
            catch
            {
                await dbTransaction.RollbackAsync();
                throw;
            }

           
            TempData["WithdrawSuccess"] = true;
            TempData["FDNumber"] = fd.FDNumber;
            TempData["WithdrawAmount"] = withdrawAmount.ToString("N2");
            TempData["TransactionDate"] = model.TransactionDate.ToString("dd-MMM-yyyy");
            TempData["TransactionMode"] = model.TransactionMode.ToString();
            TempData["Description"] = model.Description;

            if (model.ToBankAccountId.HasValue)
            {
                var bank = await _context.BankAccounts
                    .Where(x => x.BankAccountId == model.ToBankAccountId)
                    .Select(x => x.BankName + " - " + x.AccountNumber)
                    .FirstOrDefaultAsync();

                TempData["ToBank"] = bank;
            }
            else
            {
                TempData["ToBank"] = "-";
            }
            ViewBag.SocietyName = "Thrift Society Loan Management System";
            ViewBag.SocietyRegNo = "REG-2024-001";
            ViewBag.SocietyBranch = "New Delhi";
            ViewBag.SocietyContact = "9876543210";
            return RedirectToAction("FDWithdrawConfirm", "FDMasters", new { fdId = model.FDId });
        }














        [HttpGet]
        public async Task<IActionResult> ValidateBankAccount(int bankAccountId, int memberId)
        {
            var account = await _context.BankAccounts
                .Where(b => b.BankAccountId == bankAccountId && b.MemberId == memberId)
                .FirstOrDefaultAsync();

            if (account != null)
                return Json(new { success = true });
            else
                return Json(new { success = false, message = "Selected bank account does not belong to this member." });
        }



        [HttpGet]
        public async Task<IActionResult> GetBankAccountsByMember(int memberId)
        {
            var accounts = await _context.BankAccounts
                .Where(b => b.MemberId == memberId)
                .Select(b => new { id = b.BankAccountId, text = b.AccountNumber + " (" + b.BankName + ")" })
                .ToListAsync();

            return Json(accounts);
        }


       
        [HttpGet]
        public async Task<IActionResult> EmergencyLoanBankTransactionCreate(
                  int? emergencyLoanId, int? memberId, decimal? amount)
        {
            if (emergencyLoanId == null || memberId == null)
                return BadRequest();


            bool alreadyExists = await _context.BankTransactions
                .AnyAsync(x => x.EmergencyLoanId == emergencyLoanId && !x.IsDeleted);

            if (alreadyExists)
            {
                TempData["WarningMessage"] = " Emergency Loan  disbursement transaction already Saved .";
                return RedirectToAction("EmergencyLoanBankTransactionDetails",
                    "BankTransactions", new { id = emergencyLoanId });
            }

            var model = new BankTransaction
            {
                EmergencyLoanId = emergencyLoanId,
                MemberId = memberId,
                Amount = amount ?? 0,
                TransactionType = TransactionType.Debit,
                TransactionMode = TransactionMode.BankTransfer,
                TransactionDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            model.Description = $"Emergency Loan Disbursement | LoanId: {emergencyLoanId} | Amount: ₹{model.Amount:N2}";
            ViewBag.TransactionTypes = new SelectList(Enum.GetValues(typeof(TransactionType)));
            ViewBag.StepLoanDone = true;
            ViewBag.StepBankDone = false;
            ViewBag.StepReviewDone = false;
            LoadDropdowns();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmergencyLoanBankTransactionCreate(BankTransaction model)
        {
            if (model.EmergencyLoanId == null)
            {
                ModelState.AddModelError("EmergencyLoanId", "Emergency Loan is required.");
            }


            bool alreadyExists = await _context.BankTransactions
                .AnyAsync(x => x.EmergencyLoanId == model.EmergencyLoanId && !x.IsDeleted);

            if (alreadyExists)
            {
                TempData["WarningMessage"] = "Is Emergency Loan ka disbursement transaction already save ho chuka hai. Dobara save nahi kiya ja sakta.";
                return RedirectToAction("EmergencyLoanBankTransactionDetails",
                    "BankTransactions", new { id = model.EmergencyLoanId });
            }

            if (!ModelState.IsValid)
            {
                LoadDropdowns(model);
                return View(model);
            }

            var loan = await _context.EmergencyLoans
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == model.EmergencyLoanId);

            if (loan == null)
                return NotFound();

            if (model.ChequePhotoFile != null && model.ChequePhotoFile.Length > 0)
            {
                string folder = Path.Combine("wwwroot", "uploads", "ChequePhotos");
                Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid().ToString()
                                + Path.GetExtension(model.ChequePhotoFile.FileName);
                string filePath = Path.Combine(folder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ChequePhotoFile.CopyToAsync(stream);
                }

                model.ChequePhoto = "/uploads/ChequePhotos/" + fileName;
               
            }

            model.MemberId = loan.MemberId;
            model.Description = $"Emergency Loan Disbursement | LoanId: {model.EmergencyLoanId} | Amount: ₹{model.Amount:N2}";
            model.TransactionType = TransactionType.Debit;
            model.CreatedAt = DateTime.UtcNow;

            _context.BankTransactions.Add(model);
            await _context.SaveChangesAsync();

            var notification = new SystemNotification
            {
                Title = "Emergency Loan Disbursed",
                Message = $"{loan.Member?.MemberFullName} received Emergency Loan of ₹{model.Amount:N2}.",
                CreatedAt = DateTime.Now,
                IsRead = false
            };

            _context.SystemNotifications.Add(notification);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Emergency Loan Transaction saved successfully.";
            return RedirectToAction("EmergencyLoanBankTransactionDetails",
                "BankTransactions", new { id = model.EmergencyLoanId });
        }




        [HttpGet]
        public async Task<IActionResult> EmergencyLoanBankTransactionDetails(int id)
        {
            var loan = await _context.EmergencyLoans
                .Include(x => x.Member)
                .Include(x => x.BankTransactions)
                    .ThenInclude(bt => bt.FromBankAccount)
                .Include(x => x.BankTransactions)
                    .ThenInclude(bt => bt.ToBankAccount)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loan == null)
                return NotFound();

            var vm = new EmergencyLoanLedgerVM
            {
                LoanId = loan.Id,
                MemberName = loan.Member?.MemberFullName,
                MemberCode = loan.Member?.MemberCode,
                LoanAmount = loan.LoanAmount,
                MonthlyEMI = loan.MonthlyEMI,
                TotalPayable = loan.TotalPayable,
                StartDate = loan.StartDate,
                EndDate = loan.EndDate,
                Member = loan.Member,
                BankTransactions = loan.BankTransactions?.ToList() ?? new List<BankTransaction>()
            };

            return View(vm);
        }









        private void LoadDropdowns(BankTransaction? bt = null)
        {
            ViewBag.FromBankAccountId = new SelectList(
                                 _context.SocietyLeaders
                                 .AsNoTracking()
                                 .Where(s => !s.IsDeleted && s.IsActive) // Only active leaders
                                 .Select(s => new
                                 {
                                  s.Id,
                                   Text = s.AccountHolderName + " (" + s.BankName + " - " + s.AccountNumber + ")"
                                    })
                                  .ToList(),
                                  "Id",
                                   "Text"
            );



            // To (Member bank accounts) - only when member is known
            //int? memberId = bt?.MemberId;
            //var memberBankAccounts = new List<dynamic>();

            //if (memberId.HasValue)
            //{
            //    memberBankAccounts = await _context.BankAccounts
            //        .AsNoTracking()
            //        .Where(a =>
            //            a.MemberId == memberId.Value &&
            //            !a.IsSocietyAccount &&
            //            a.IsActive)
            //        .Select(a => new
            //        {
            //            a.BankAccountId,
            //            Text = a.AccountName + " (" + a.AccountNumber + ")"
            //        })
            //        .ToListAsync<dynamic>();
            //}

            //int? selectedAccountId = (memberBankAccounts?.Count == 1)
            //    ? (int?)memberBankAccounts.First().BankAccountId
            //    : null;

            //ViewBag.ToBankAccountId = new SelectList(memberBankAccounts, "BankAccountId", "Text", selectedAccountId);



            ViewBag.ToBankAccountId = new SelectList(
                                      _context.BankAccounts
                                        .AsNoTracking()
                                        .Where(a => !a.IsSocietyAccount && a.IsActive)
                                        .Select(a => new
                                        {
                                            a.BankAccountId,
                                            Text = a.AccountName + " (" + a.AccountNumber + ")"
                                        })
                                       .ToList(),
                                       "BankAccountId",
                                       "Text"
            );



            ViewBag.TransactionTypes = Enum.GetValues(typeof(TransactionType))
                                            .Cast<TransactionType>()
                                            .Select(e => new SelectListItem
                                            {
                                                Value = ((int)e).ToString(),
                                                Text = e.ToString()
                                            });

           
            ViewData["EmergencyLoanId"] = new SelectList(
                _context.EmergencyLoans
                    .AsNoTracking()
                    .Include(l => l.Member)
                    .Where(l => !l.IsDeleted && l.IsActive)
                    .Select(l => new
                    {
                        l.Id,
                        Text = "EL-" + l.Id
                               + " | ₹" + l.LoanAmount
                               + " | " + l.Member.MemberCode
                    }),
                "Id",
                "Text",
                bt?.EmergencyLoanId
            );

            //ViewBag.TransactionModes = Enum.GetValues(typeof(TransactionMode))
            //                               .Cast<TransactionMode>()
            //                               .Select(e => new SelectListItem
            //                               {
            //                                 Value = ((int)e).ToString(),
            //                                 Text = e.ToString()
            //                               });


            ViewData["LoanId"] = new SelectList(
                              _context.LoanMasters
                                .Include(l => l.Member)
                                .Select(l => new
                                {
                                 l.Id,
                                 Text = "Loan #" + l.Id + " - ₹" + l.LoanAmount + " (" + l.Member.MemberCode + ")"
                                }),
                                "Id",
                                "Text",
                                 bt?.LoanId
            );

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", bt?.MemberId);

            ViewData["LoanId"] = new SelectList(_context.LoanMasters, "Id", "LoanAmount");

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode");



        }





        [HttpGet]
        public async Task<JsonResult> GetBankAccountByMember(int bankAccountId)
        {
            if (bankAccountId <= 0)
                return Json(null);

            var bankAccount = await _context.BankAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.BankAccountId == bankAccountId);

            if (bankAccount == null)
                return Json(null);

            return Json(bankAccount.MemberId);
        }







        [HttpGet]
        public async Task<JsonResult> GetLoansByMember(int memberId)
        {
            if (memberId <= 0)
                return Json(new List<object>());

            var loans = await _context.LoanMasters
                .AsNoTracking()
                .Where(l =>
                    l.MemberId == memberId &&
                    l.IsClosed == false &&              
                    l.TotalPayable -                    
                    (_context.MemberLoanLedger
                        .Where(x => x.LoanId == l.Id)
                        .Sum(x => (decimal?)x.LoanCr) ?? 0) > 0
                )
                .Select(l => new
                {
                    l.Id,
                    Text = "LoanID = " + l.Id +
                           " Amount = " + l.LoanAmount
                })
                .ToListAsync();

            return Json(loans);
        }



        [HttpGet]
        public JsonResult GetBankAccountDetails(int accountId)
        {
            var account = _context.BankAccounts
                .Where(b => b.BankAccountId == accountId)
                .Select(b => new
                {
                    b.BankName,
                    b.AccountNumber,
                    b.IFSC
                })
                .FirstOrDefault();

            if (account == null)
                return Json(new { success = false });

            return Json(new { success = true, data = account });
        }




        [HttpGet]
        public async Task<JsonResult> GetLoanAmount(int loanId)
        {
          
            var loan = await _context.LoanMasters
                .AsNoTracking()
                .Where(l => l.Id == loanId)
                .Select(l => new
                {
                    l.LoanAmount,
                    l.MemberId,
                    PayLoanAmountFromLoan = l.PayLoanAmountActualy
                })
                .FirstOrDefaultAsync();

            if (loan == null)
                return Json(new { success = false });

           
            var bankPay = await _context.BankAccounts
                .AsNoTracking()
                .Where(b => b.MemberId == loan.MemberId && !b.IsSocietyAccount)
                .OrderByDescending(b => b.BankAccountId)
                .Select(b => (decimal?)b.OpeningBalance)
                .FirstOrDefaultAsync();

            decimal payLoanAmount = bankPay ?? loan.PayLoanAmountFromLoan;

            return Json(new
            {
                success = true,
                loanAmount = loan.LoanAmount,
                payLoanAmount = payLoanAmount
            });
        }

        //[HttpGet]
        //public JsonResult GetLoanAmount(int loanId)
        //{
        //    var loan = _context.LoanMasters
        //        .Where(l => l.Id == loanId)
        //        .Select(l => l.LoanAmount)
        //        .FirstOrDefault();

        //    if (loan == null)
        //        return Json(new { success = false });

        //    return Json(new { success = true, amount = loan });
        //}




        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bankTransaction = await _context.BankTransactions
            .Include(t => t.Member)
           .FirstOrDefaultAsync(t => t.BankTransactionId == id);

            if (bankTransaction == null)
            {
                return NotFound();
            }




            var model = new BankTransaction
            {
                TransactionDate = DateTime.Now 
            };

            ViewBag.FromBankAccountId = new SelectList(
                                  _context.BankAccounts
                                  .Where(a => a.IsSocietyAccount == true)   // only Admin accounts
                                  .Select(a => new
                                  {
                                      a.BankAccountId,
                                      Text = a.AccountName + " (" + a.AccountNumber + ")"
                                  }),
                                   "BankAccountId",
                                   "Text"
            );



            ViewData["LoanId"] = new SelectList(_context.LoanMasters, "Id", "Id", bankTransaction.LoanId);
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", bankTransaction.MemberId);



           
            ViewBag.ToBankAccountId = new SelectList(
                            _context.BankAccounts
                             .Where(a => a.IsSocietyAccount == false)
                             .Select(a => new
                             {
                                a.BankAccountId,
                                Text = a.AccountName + " (" + a.AccountNumber + ")"
                             }),
                               "BankAccountId",
                               "Text"
            );




            ViewBag.TransactionTypes = Enum.GetValues(typeof(TransactionType))
                                           .Cast<TransactionType>()
                                           .Select(e => new SelectListItem
                                           {
                                              Value = ((int)e).ToString(),
                                              Text = e.ToString()
                                           });



            ViewBag.TransactionModes = Enum.GetValues(typeof(TransactionMode))
                                           .Cast<TransactionMode>()
                                           .Select(e => new SelectListItem
                                           {
                                               Value = ((int)e).ToString(),
                                               Text = e.ToString()
                                           });


            bankTransaction.UpdatedAt ??= DateTime.Now;

            return View(bankTransaction);
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BankTransaction bankTransaction)
        {


            if (id != bankTransaction.BankTransactionId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    string baseDir = Path.Combine(_hostEnvironment.WebRootPath, "uploads");
                    Directory.CreateDirectory(baseDir);

                  
                    if (bankTransaction.ChequePhotoFile != null)
                    {
                        string photoDir = Path.Combine(baseDir, "TransferChequePhotos");
                        Directory.CreateDirectory(photoDir);

                        string fileName = $"{Guid.NewGuid()}_{bankTransaction.ChequePhotoFile.FileName}";
                        string filePath = Path.Combine(photoDir, fileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await bankTransaction.ChequePhotoFile.CopyToAsync(stream);
                        }

                        bankTransaction.ChequePhoto = "/uploads/TransferChequePhotos/" + fileName;
                    }

                    bankTransaction.UpdatedAt = DateTime.Now;
                    _context.Update(bankTransaction);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BankTransactionExists(bankTransaction.BankTransactionId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.FromBankAccountId = new SelectList(
                                  _context.BankAccounts
                                  .Where(a => a.IsSocietyAccount == true)   // only Admin accounts
                                  .Select(a => new
                                  {
                                      a.BankAccountId,
                                      Text = a.AccountName + " (" + a.AccountNumber + ")"
                                  }),
                                   "BankAccountId",
                                   "Text"
            );

            ViewData["LoanId"] = new SelectList(_context.LoanMasters, "Id", "Id", bankTransaction.LoanId);
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", bankTransaction.MemberId);

            ViewBag.ToBankAccountId = new SelectList(
                            _context.BankAccounts
                             .Where(a => a.IsSocietyAccount == false)
                             .Select(a => new
                             {
                                 a.BankAccountId,
                                 Text = a.AccountName + " (" + a.AccountNumber + ")"
                             }),
                               "BankAccountId",
                               "Text"
            );

            ViewBag.TransactionTypes = Enum.GetValues(typeof(TransactionType))
                                           .Cast<TransactionType>()
                                           .Select(e => new SelectListItem
                                           {
                                             Value = ((int)e).ToString(),
                                             Text = e.ToString()
                                           });

            ViewBag.TransactionModes = Enum.GetValues(typeof(TransactionMode))
                                           .Cast<TransactionMode>()
                                           .Select(e => new SelectListItem
                                           {
                                              Value = ((int)e).ToString(),
                                              Text = e.ToString()
                                           });



            return View(bankTransaction);
        }

       



        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bankTransaction = await _context.BankTransactions
                .Include(b => b.FromBankAccount)
                .Include(b => b.LoanMaster)
                .Include(b => b.Member)
                .Include(b => b.ToBankAccount)
                .FirstOrDefaultAsync(m => m.BankTransactionId == id);
            if (bankTransaction == null)
            {
                return NotFound();
            }

            return View(bankTransaction);
        }





        public async Task<IActionResult> LoanAndTransactionDetails(int? id, string memberCode)
        {
            if (id == null || id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid Loan ID.";
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

            var loan = await _context.LoanMasters
                .Include(l => l.Member)
                .Include(l => l.BankTransactions)
                .Include(l => l.MemberLoanLedgers)
                .FirstOrDefaultAsync(l => l.Id == id && l.Member.MemberCode == memberCode);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "This Loan does not belong to the selected Member.";
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

            var bankTransaction = await _context.BankTransactions
                .Include(b => b.FromBankAccount)
                .Include(b => b.ToBankAccount)
                .Include(b => b.Member)
                .FirstOrDefaultAsync(b => b.LoanId == id);

            var isBankTransferDone = await _context.BankTransactions.AnyAsync(x =>
                x.LoanId == loan.Id &&
                !x.IsDeleted &&
                x.TransactionType == TransactionType.Debit
            );

            ViewBag.IsBankTransferDone = isBankTransferDone;

            ViewBag.ActualLoan = loan.LoanAmount;
            ViewBag.TotalPayable = loan.TotalPayable;

            ViewBag.TotalPaid = _context.MemberLoanLedger
                .Where(x => x.LoanId == loan.Id && x.LoanCr > 0)
                .Sum(x => (decimal?)x.LoanCr) ?? 0;

            ViewBag.RemainingBalance = (ViewBag.TotalPayable - ViewBag.TotalPaid);

            ViewBag.StepLoanDone = true;
            ViewBag.StepBankDone = (bankTransaction != null);
            ViewBag.StepReviewDone = (bankTransaction != null);

            var model = new Tuple<LoanMaster, BankTransaction>(
                loan,
                bankTransaction ?? new BankTransaction()
            );

            return View(model);
        }

        //       public async Task<IActionResult> LoanAndTransactionDetails(int? id)
        //       {
        //           if (id == null || id <= 0)
        //           {
        //               TempData["ErrorMessage"] = "Invalid Loan ID.";
        //               return RedirectToAction("Index");
        //           }


        //           var loan = await _context.LoanMasters
        //               .Include(l => l.Member)
        //               .Include(l => l.BankTransactions)
        //               .Include(l => l.MemberLoanLedgers)
        //               .FirstOrDefaultAsync(l => l.Id == id);

        //           if (loan == null)
        //           {
        //               TempData["ErrorMessage"] = "Loan not found.";
        //               return RedirectToAction("Index");
        //           }


        //           var bankTransaction = await _context.BankTransactions
        //               .Include(b => b.FromBankAccount)
        //               .Include(b => b.ToBankAccount)
        //               .Include(b => b.Member)
        //               .FirstOrDefaultAsync(b => b.LoanId == id);

        //           var isBankTransferDone = await _context.BankTransactions.AnyAsync(x =>
        //    x.LoanId == loan.Id &&
        //    !x.IsDeleted &&
        //    x.TransactionType == TransactionType.Debit
        //);

        //           ViewBag.IsBankTransferDone = isBankTransferDone;

        //           ViewBag.ActualLoan = loan.LoanAmount;
        //           ViewBag.TotalPayable = loan.TotalPayable;
        //           ViewBag.TotalPaid = _context.MemberLoanLedger
        //               .Where(x => x.LoanId == loan.Id && x.LoanCr > 0)
        //               .Sum(x => (decimal?)x.LoanCr) ?? 0;

        //           ViewBag.RemainingBalance = (ViewBag.TotalPayable - ViewBag.TotalPaid);


        //           ViewBag.StepLoanDone = true;
        //           ViewBag.StepBankDone = (bankTransaction != null);
        //           ViewBag.StepReviewDone = (bankTransaction != null);


        //           var model = new Tuple<LoanMaster, BankTransaction>(
        //               loan,
        //               bankTransaction ?? new BankTransaction()
        //           );

        //           return View(model);
        //       }













        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bankTransaction = await _context.BankTransactions.FindAsync(id);
            if (bankTransaction != null)
            {
                _context.BankTransactions.Remove(bankTransaction);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }



        public async Task<IActionResult> GetLoanByBank(int id)
        {
            var loan = await _context.LoanMasters
                .Include(l => l.Member)
                .Include(l => l.BankTransactions)
                    .ThenInclude(t => t.ToBankAccount)
                .Include(l => l.MemberLoanLedgers)
                .Where(l => l.Id == id)     
                .Select(l => new
                {
                    LoanId = l.Id,
                    
                    LoanAmount = l.LoanAmount,
                    InterestRate = l.InterestRate,
                    DurationMonths = l.DurationMonths,
                    MonthlyEMI = l.MonthlyEMI,
                    TotalInterest = l.TotalInterest,
                    TotalPayable = l.TotalPayable,
                    StartDate = l.StartDate,
                    EndDate = l.EndDate,

                    
                    DistributedAmount = l.BankTransactions
                        .Where(t => t.TransactionType == TransactionType.Debit)
                        .Sum(t => (decimal?)t.Amount) ?? 0,

                    
                    BankAccounts = l.BankTransactions
                        .Where(t => t.TransactionType == TransactionType.Debit)
                        .Select(t => new
                        {
                            BankName = t.ToBankAccount != null ? t.ToBankAccount.BankName : t.BankName,
                            AccountNumber = t.ToBankAccount != null ? t.ToBankAccount.AccountNumber : t.AccountNumber,
                            t.Amount,
                            Date = t.TransactionDate
                        }),

                    
                    Ledgers = l.MemberLoanLedgers.Select(x => new
                    {
                        x.PaymentDate,
                        x.LoanDr,
                        x.LoanCr,
                        x.Balance,
                        x.TransactionMode,
                        x.Description,
                        x.Remarks
                    })
                })
                .FirstOrDefaultAsync();     

            if (loan == null)
                return NotFound();

            return View(loan);
        }




        [HttpGet]
        public async Task<IActionResult> GetMemberTransactions(int memberId)
        {
            var transactions = await _context.BankTransactions
                .Where(t => t.MemberId == memberId)
                .Select(t => new {
                    transactionDate = t.TransactionDate.ToString("dd-MMM-yyyy"),
                    transactionType = t.TransactionType.ToString(),
                    amount = t.Amount,
                    description = t.Description
                })
                .ToListAsync();

            return Json(transactions);
        }










        [HttpGet]
        public async Task<IActionResult> DownloadLoanBankDetailsPdf(int? loanId, int? transactionId)
        {
            var loan = await _context.LoanMasters
                .Include(l => l.Member)
                .FirstOrDefaultAsync(l => l.Id == loanId);

            var transaction = await _context.BankTransactions
                .Include(t => t.ToBankAccount)
                .Include(t => t.FromBankAccount)
                .Include(t => t.Member)
                .FirstOrDefaultAsync(t => t.BankTransactionId == transactionId && t.LoanId == loanId);

            if (loan == null || transaction == null)
                return NotFound();

            var toBank = transaction.ToBankAccount;
            var fromBank = transaction.FromBankAccount;

            var logoPath = $"{Request.Scheme}://{Request.Host}/images/logosociety.png";
            var profilePhotoPath = loan.Member?.PhotoPath != null
                                ? $"{Request.Scheme}://{Request.Host}/uploads/members/{loan.Member.PhotoPath}"
                               : $"{Request.Scheme}://{Request.Host}/images/default-profile.png";

            // --- ENHANCED HTML/CSS STARTS HERE ---
            var html = $@"
<html>
<head>
<style>
/* Base Styles */
body {{
    font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
    margin: 25px; /* Increased margin */
    color: #374151; /* Darker text */
    font-size: 10.5pt;
}}

/* Header Section */
.header {{ 
    display: flex; 
    align-items: center; 
    border-bottom: 3px solid #047857; /* Bold line for brand color (Green) */
    padding-bottom: 15px; 
    margin-bottom: 25px; 
}}
.logo {{ 
    height: 60px; 
    width: 60px; 
    object-fit: contain; 
}}
.company {{ 
    margin-left: 20px; 
}}
.company h2 {{ 
    margin: 0; 
    color: #1E3A8A; /* Society Blue */
    font-size: 18pt;
}}
.company p {{ 
    margin: 0; 
    font-size: 11pt; 
    color: #6B7280; 
}}

/* Card/Section Styles */
.card {{ 
    border: 1px solid #E0E0E0; 
    border-left: 5px solid #1E3A8A; /* Accent border */
    border-radius: 4px; 
    padding: 15px 20px; 
    margin-top: 20px; 
    background-color: #f9fafb; /* Light background tint */
    page-break-inside: avoid; /* Helps keep sections intact when printing */
}}
.card-title {{ 
    font-weight: 700; 
    color: #047857; /* Section Title Green */
    margin-bottom: 12px; 
    font-size: 13pt; 
    border-bottom: 1px solid #E5E7EB;
    padding-bottom: 5px;
}}
.row {{ 
    display: flex; 
    justify-content: space-between; 
    font-size: 10.5pt; 
    margin: 5px 0; 
}}
.row span:first-child {{ 
    font-weight: 500; 
    color: #4B5563; 
    width: 40%;
}}
.row span:last-child {{
    width: 55%;
    text-align: right;
    font-weight: 600;
}}

/* Specific Elements */
.amount {{ 
    color: #B91C1C; /* Red for emphasis on financial figures */
    font-weight: 700 !important; 
    font-size: 11pt;
}}
.profile-photo {{ 
    height: 70px; 
    width: 70px; 
    border-radius: 50%; 
    object-fit: cover; 
    border: 3px solid #1E3A8A; 
    margin-right: 15px;
}}
.member-header {{
    display:flex; 
    align-items:center; 
    gap:15px; 
    margin-bottom:10px;
    padding: 10px 0;
    border-bottom: 1px dashed #E5E7EB;
}}
.member-details div {{
    line-height: 1.5;
}}

/* Transaction Flow Columns */
.from-to {{ 
    display: flex; 
    justify-content: space-between; 
    gap: 30px; 
    margin-top: 15px;
}}
.from-to .column {{ 
    width: 48%; 
    border: 1px solid #D1D5DB;
    padding: 10px;
    border-radius: 4px;
}}
.column-title {{
    font-weight: 700;
    color: #1E3A8A;
    margin-bottom: 8px;
    border-bottom: 1px solid #D1D5DB;
    padding-bottom: 4px;
    font-size: 11pt;
    text-align: center;
}}
.column .row span:last-child {{
    text-align: left; /* Override row alignment for column content */
}}

hr {{ 
    border: none; 
    border-top: 1px dashed #D1D5DB; 
    margin: 15px 0; 
}}

/* Footer */
.footer {{ 
    margin-top: 40px; 
    padding-top: 10px;
    border-top: 1px solid #D1D5DB;
    text-align: center; 
    font-size: 9pt; 
    color: #9CA3AF; 
}}
</style>
</head>
<body>

<div class='header'>
    <img src='{logoPath}' class='logo' alt='Society Logo' />
    <div class='company'>
        <h2>Thrift Society</h2>
        <p>Loan & Bank Transaction Statement</p>
    </div>
</div>

<h2>Loan & Member Overview</h2>

<div class='card'>
    <div class='card-title'>Member & Loan Details</div>

    <div class='member-header'>
        <img src='{profilePhotoPath}' class='profile-photo' alt='Profile Photo' />
        <div class='member-details'>
            <div><strong>Member: </strong> {loan.Member?.MemberFullName} ({loan.Member?.MemberCode})</div>
            <div><strong>Mobile: </strong> {loan.Member?.MobileNumber}</div>
            <div><strong>Aadhar: </strong> {loan.Member?.AadharNumber}</div>
            <div><strong>Pan Card: </strong> {loan.Member?.PanCardNumber}</div>
            <div><strong>Address: </strong> {loan.Member?.Address}</div>
        </div>
    </div>

    <div class='row'><span>Loan Amount </span><span class='amount'>₹ {loan.LoanAmount:N2}</span></div>
    <div class='row'><span>Interest Rate </span><span>{loan.InterestRate}%</span></div>
    <div class='row'><span>Total Payable </span><span class='amount'>₹ {loan.TotalPayable:N2}</span></div>
    <div class='row'><span>Duration </span><span>{loan.DurationMonths} Months</span></div>
    <div class='row'><span>Monthly EMI </span><span>₹ {loan.MonthlyEMI:N2}</span></div>
    <div class='row'><span>Start Date </span><span>{loan.StartDate:dd-MMM-yyyy}</span></div>
    <div class='row'><span>End Date </span><span>{loan.EndDate:dd-MMM-yyyy}</span></div>
    <div class='row'><span>Status </span><span>{(loan.IsClosed ? "Closed" : "Active")}</span></div>
</div>

<h2>Transaction Details</h2>

<div class='card'>
    <div class='card-title'>Bank Transaction Details</div>

    <div class='from-to'>
        <div class='column'>
            <div class='column-title'>Source Account (FROM)</div>
            <div class='row'><span>Bank </span><span>{fromBank?.BankName ?? "—"}</span></div>
            <div class='row'><span>Account No </span><span>{fromBank?.AccountNumber ?? "—"}</span></div>
            <div class='row'><span>IFSC </span><span>{fromBank?.IFSC ?? "—"}</span></div>
            <div class='row'><span>Branch </span><span>{fromBank?.BranchName ?? "—"}</span></div>
        </div>
        <div class='column'>
            <div class='column-title'>Destination Account (TO)</div>
            <div class='row'><span>Bank </span><span>{toBank?.BankName ?? "—"}</span></div>
            <div class='row'><span>Account No </span><span>{toBank?.AccountNumber ?? "—"}</span></div>
            <div class='row'><span>IFSC </span><span>{toBank?.IFSC ?? "—"}</span></div>
            <div class='row'><span>Branch </span><span>{toBank?.Branch ?? "—"}</span></div>
        </div>
    </div>

    <hr />
    
    <div class='row'><span>**Transaction Amount** </span><span class='amount' style='font-size: 13pt;'>₹ {transaction.Amount:N2}</span></div>
    <hr />

    <div class='row'><span>Transaction ID </span><span>{transaction.BankTransactionId}</span></div>
    <div class='row'><span>Date & Time </span><span>{transaction.TransactionDate:dd-MMM-yyyy} @ {transaction.CreatedAt:hh:mm tt}</span></div>
    <div class='row'><span>Type / Mode </span><span>{transaction.TransactionType} / {transaction.TransactionMode}</span></div>
    <div class='row'><span>Description </span><span>{transaction.Description ?? "—"}</span></div>
    
    <hr />

    <div class='row'><span>UPI ID / Ref No </span><span>{(transaction.UpiId ?? "—")} / {(transaction.UpiReferenceNumber ?? "—")}</span></div>
    <div class='row'><span>Cheque No / Date </span><span>{(transaction.ChequeNumber ?? "—")} / {(transaction.ChequeDate?.ToString("dd-MMM-yyyy") ?? "—")}</span></div>
    <div class='row'><span>Issuing Bank </span><span>{transaction.IssuingBank ?? "—"}</span></div>

</div>


<div class='footer'>
    <p>Generated on {DateTime.Now:dd-MMM-yyyy hh:mm tt} | ERP Thrift Society System</p>
    <p>This document is subject to verification. Errors and omissions excepted.</p>
</div>

</body>
</html>";
          

            var doc = new HtmlToPdfDocument()
            {
                GlobalSettings =
        {
            PaperSize = PaperKind.A4,
            Orientation = Orientation.Portrait
        },
                Objects =
        {
            new ObjectSettings
            {
                HtmlContent = html,
                WebSettings = { DefaultEncoding = "utf-8" }
            }
        }
            };

            var pdf = _converter.Convert(doc);
            return File(pdf, "application/pdf", $"Loan_{loan.Id}_BankDetails.pdf");
        }










        //        [HttpGet]
        //        public async Task<IActionResult> DownloadLoanBankDetailsPdf(int? loanId, int? transactionId)
        //        {
        //            var loan = await _context.LoanMasters
        //                .Include(l => l.Member)
        //                .FirstOrDefaultAsync(l => l.Id == loanId);

        //            var transaction = await _context.BankTransactions
        //                .Include(t => t.ToBankAccount)
        //                .Include(t => t.FromBankAccount)
        //                .FirstOrDefaultAsync(t => t.BankTransactionId == transactionId && t.LoanId == loanId);

        //            if (loan == null || transaction == null)
        //                return NotFound();

        //            var bank = transaction.ToBankAccount;
        //            var fromBank = transaction.FromBankAccount;

        //            var logoPath = $"{Request.Scheme}://{Request.Host}/images/logosociety.png";

        //            var profilePhotoPath = loan.Member?.ProfilePhoto != null
        //        ? $"{Request.Scheme}://{Request.Host}/uploads/members/{loan.Member.ProfilePhoto}"
        //        : $"{Request.Scheme}://{Request.Host}/images/default-profile.png";


        //            var html = $@"
        //<html>
        //<head>
        //<style>
        //body {{
        //    font-family: Arial, sans-serif;
        //    margin: 30px;
        //    color: #111827;
        //}}

        //.header {{
        //    display: flex;
        //    align-items: center;
        //    border-bottom: 2px solid #1E3A8A;
        //    padding-bottom: 10px;
        //    margin-bottom: 20px;
        //}}

        //.logo {{
        //    height: 70px;
        //}}

        //.company {{
        //    margin-left: 15px;
        //}}

        //.company h2 {{
        //    margin: 0;
        //    color: #1E3A8A;
        //}}

        //.company p {{
        //    margin: 0;
        //    font-size: 12px;
        //    color: #6B7280;
        //}}

        //.card {{
        //    border: 1px solid #E5E7EB;
        //    border-radius: 8px;
        //    padding: 15px;
        //    margin-top: 20px;
        //}}

        //.card-title {{
        //    font-weight: bold;
        //    color: #065F46;
        //    margin-bottom: 10px;
        //    font-size: 15px;
        //}}

        //.row {{
        //    display: flex;
        //    justify-content: space-between;
        //    font-size: 13px;
        //    margin: 6px 0;
        //}}

        //.row span:first-child {{
        //    font-weight: 600;
        //    color: #374151;
        //}}

        //.amount {{
        //    color: #047857;
        //    font-weight: bold;
        //}}

        //hr {{
        //    border: none;
        //    border-top: 1px dashed #D1D5DB;
        //    margin: 20px 0;
        //}}

        //.footer {{
        //    margin-top: 40px;
        //    text-align: center;
        //    font-size: 11px;
        //    color: gray;
        //}}
        //</style>
        //</head>

        //<body>

        //<div class='header'>
        //    <img src='{logoPath}' class='logo' />
        //    <div class='company'>
        //        <h2> Thrift Society</h2>
        //        <p>Loan & Bank Transaction Statement</p>
        //    </div>
        //</div>

        //<div class='card'>
        //    <div class='card-title'>Member & Loan Details</div>

        // <div style='display:flex; align-items:center; gap:15px; margin-bottom:10px;'>
        //        <img src='{profilePhotoPath}' class='profile-photo' />
        //     <div>

        //    <div class='row'><span>Member </span><span>{loan.Member?.MemberFullName} ({loan.Member?.MemberCode})</span></div>
        //    <div class='row'><span>Mobile </span><span>{loan.Member?.MobileNumber}</span></div>
        //    <div class='row'><span>Aadhar </span><span>{loan.Member?.AadharNumber}</span></div>
        //    <div class='row'><span>Pan Card </span><span>{loan.Member?.PanCardNumber}</span></div>
        //    <div class='row'><span>Address </span><span>{loan.Member?.Address}</span></div>
        //  </div>
        //    </div>
        //    <hr />

        //    <div class='row'><span>Loan Amount </span><span class='amount'>₹ {loan.LoanAmount:N2}</span></div>
        //    <div class='row'><span>Interest Rate </span><span>{loan.InterestRate}%</span></div>
        //    <div class='row'><span>Total Payable </span><span class='amount'>₹ {loan.TotalPayable:N2}</span></div>
        //    <div class='row'><span>Duration </span><span>{loan.DurationMonths} Months</span></div>
        //    <div class='row'><span>Monthly EMI </span><span>₹ {loan.MonthlyEMI:N2}</span></div>
        //    <div class='row'><span>Start Date </span><span>{loan.StartDate:dd-MMM-yyyy}</span></div>
        //    <div class='row'><span>End Date </span><span>{loan.EndDate:dd-MMM-yyyy}</span></div>
        //    <div class='row'><span>Status </span><span>{(loan.IsClosed ? "Closed" : "Active")}</span></div>
        //</div>

        //<<div class='card'>
        //    <div class='card-title'>Bank Transaction Details</div>

        //    <div class='from-to'>
        //        <div class='column'>
        //            <div class='row'><span>From Bank</span><span>{fromBank?.BankName ?? "—"}</span></div>
        //            <div class='row'><span>Account No</span><span>{fromBank?.AccountNumber ?? "—"}</span></div>
        //            <div class='row'><span>IFSC</span><span>{fromBank?.IFSC ?? "—"}</span></div>
        //            <div class='row'><span>Branch</span><span>{fromBank?.BranchName ?? "—"}</span></div>
        //        </div>
        //        <div class='column'>
        //            <div class='row'><span>To Bank</span><span>{bank?.BankName ?? "—"}</span></div>
        //            <div class='row'><span>Account No</span><span>{bank?.AccountNumber ?? "—"}</span></div>
        //            <div class='row'><span>IFSC</span><span>{bank?.IFSC ?? "—"}</span></div>
        //            <div class='row'><span>Branch</span><span>{bank?.Branch ?? "—"}</span></div>
        //        </div>
        //    </div>

        //    <hr />

        //    <div class='row'><span>Transaction ID</span><span>{transaction.BankTransactionId}</span></div>
        //    <div class='row'><span>Date</span><span>{transaction.TransactionDate:dd-MMM-yyyy}</span></div>
        //    <div class='row'><span>Type</span><span>{transaction.TransactionType}</span></div>
        //    <div class='row'><span>Mode</span><span>{transaction.TransactionMode}</span></div>
        //    <div class='row'><span>Amount</span><span class='amount'>₹ {transaction.Amount:N2}</span></div>
        //    <div class='row'><span>Description</span><span>{transaction.Description ?? "—"}</span></div>
        //</div>

        //<div class='card'>
        //    <div class='card-title'>Bank Account Details</div>

        //    <div class='row'><span>Bank Name </span><span>{bank?.BankName ?? "—"}</span></div>
        //    <div class='row'><span>Account No </span><span>{bank?.AccountNumber ?? "—"}</span></div>
        //    <div class='row'><span>IFSC </span><span>{bank?.IFSC ?? "—"}</span></div>
        //    <div class='row'><span>Branch </span><span>{bank?.Branch ?? "—"}</span></div>
        //</div>

        //<div class='footer'>
        //    <p>Generated on {DateTime.Now:dd-MMM-yyyy hh:mm tt}</p>
        //    <p>Thrift Society </p>
        //</div>

        //</body>
        //</html>";


        //            var doc = new HtmlToPdfDocument()
        //            {
        //                GlobalSettings =
        //        {
        //            PaperSize = PaperKind.A4,
        //            Orientation = Orientation.Portrait
        //        },
        //                Objects =
        //        {
        //            new ObjectSettings
        //            {
        //                HtmlContent = html,
        //                WebSettings = { DefaultEncoding = "utf-8" }
        //            }
        //        }
        //            };

        //            var pdf = _converter.Convert(doc);
        //            return File(pdf, "application/pdf", $"Loan_{loan.Id}_BankDetails.pdf");
        //        }



        private bool BankTransactionExists(int id)
        {
            return _context.BankTransactions.Any(e => e.BankTransactionId == id);
        }
    }
}
