using BCrypt.Net;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model.TransactionType;



namespace Thrift_Society_Management_PVR_LTD_2026.Controllers.AccountController
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class AdminsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminsController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Dashboard()
        {
            //if (string.IsNullOrEmpty(HttpContext.Session.GetString("AdminName")))
            //{
            //    return RedirectToAction("AdminLogin", "Admins");
            //}
            var totalMembers = await _context.Members.CountAsync();
            var totalLoans = await _context.LoanMasters.CountAsync();
            var totalBankAccounts = await _context.BankAccounts.CountAsync();
            var totalBalance = await _context.BankTransactions.SumAsync(b => (decimal?)b.Amount) ?? 0;
          
            var totalDistributed = await _context.BankTransactions
                .Where(t => t.TransactionType == TransactionType.Credit)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

          
            var totalReceived = await _context.BankTransactions
                .Where(t => t.TransactionType == TransactionType.Debit)
                .SumAsync(t => (decimal?)t.Amount) ?? 0;

           
            var netBalance = totalReceived - totalDistributed;


            var recentTransactions = await _context.BankTransactions
                .Include(t => t.Member)
                .Include(t => t.LoanMaster)
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .ToListAsync();

           
            var today = DateTime.Today;

            var totalTodayEMI = await _context.MemberLoanLedger
             .Where(e => e.PaymentDate.Date == today && !e.IsDeleted)
             .SumAsync(e => (decimal?)(e.TotalPaidAmount - (e.Penalty ?? 0))) ?? 0;


            var totalEMIReceived = await _context.MemberLoanLedger
                        .Where(x => !x.IsDeleted)
                     .SumAsync(x => (decimal?)x.PayEMIAmount) ?? 0;


          
            var loantoday = DateTime.Today;

            var totalLoanGiven = await _context.LoanMasters
                .Where(l => l.TranstionDate.HasValue && l.TranstionDate.Value.Date == loantoday)
                .SumAsync(l => (decimal?)l.LoanAmount) ?? 0;


          
            List<string> labels = new List<string>();
            List<decimal> emiPaidData = new List<decimal>();

           
            for (int i = 5; i >= 0; i--)
            {
                var month = DateTime.Today.AddMonths(-i);
                labels.Add(month.ToString("MMM yyyy"));

                var monthlyPaid = await _context.MemberLoanLedger
                    .Where(x => x.PayEMIAmount > 0 &&
                                x.PaymentDate.Month == month.Month &&
                                x.PaymentDate.Year == month.Year)
                    .SumAsync(x => (decimal?)x.PayEMIAmount) ?? 0;

                emiPaidData.Add(monthlyPaid);
            }

            ViewBag.EMIChartLabels = labels;
            ViewBag.EMIChartData = emiPaidData;


           
          
           
            var pendingLoans = new List<object>();
            int totalPendingEmiCount = 0;
            decimal totalPendingEmiAmount = 0m;

           
            var activeLoans = await _context.LoanMasters
                .Where(l => !l.IsClosed)
                .Include(l => l.Member)
                .ToListAsync();

            foreach (var loan in activeLoans)
            {
                if (loan.StartDate == DateTime.MinValue) continue;

                var start = loan.StartDate.Date;
                if (start > DateTime.Today) continue;

               
                int monthsDiff = (DateTime.Today.Year - start.Year) * 12
                               + (DateTime.Today.Month - start.Month);
                if (DateTime.Today.Day >= start.Day)
                    monthsDiff += 1;

                int dueCount = Math.Max(0, monthsDiff);
                dueCount = Math.Min(dueCount, loan.DurationMonths); 

                if (dueCount <= 0) continue;

                
                var paidCount = await _context.MemberLoanLedger
                    .Where(x => !x.IsDeleted && x.LoanId == loan.Id && x.IsFullEMIPaid)
                    .Select(x => x.EMINumber)
                    .Distinct()
                    .CountAsync();

                int pendingCount = Math.Max(0, dueCount - paidCount);
                if (pendingCount <= 0) continue;

                decimal pendingAmount = pendingCount * loan.MonthlyEMI;

                totalPendingEmiCount += pendingCount;
                totalPendingEmiAmount += pendingAmount;

              
                DateTime nextDue = start.AddMonths(paidCount + 1);

                pendingLoans.Add(new
                {
                    LoanId = loan.Id,
                    MemberId = loan.MemberId,
                    MemberName = loan.Member?.MemberFullName,
                    MonthlyEMI = loan.MonthlyEMI,
                    DueCount = dueCount,
                    PaidCount = paidCount,
                    PendingCount = pendingCount,
                    PendingAmount = pendingAmount,
                    NextDueDate = nextDue.ToString("dd-MMM-yyyy")
                });
            }

            var pendingCounts = await _context.FDRequest
                           .CountAsync(x => x.Status == FDRequestStatus.Pending);

            ViewBag.PendingFDRequestsCount = pendingCounts;



            //var todayloanpending = DateTime.Today;
            //var pendingEMICount = await _context.MemberLoanLedger
            //    .Where(x => x.EMIDate < todayloanpending
            //             && !x.IsClosed
            //             && !x.IsDeleted
            //             && (x.LoanCr == 0 || x.LoanCr == null))
            //    .Select(x => new { x.LoanId, x.EMIDate })
            //    .Distinct()
            //    .CountAsync();

            //ViewBag.PendingEMICount = pendingEMICount;




            DateTime todayEl = DateTime.UtcNow.Date;

          
            var activeEmergencyLoans = await _context.EmergencyLoans
                .Where(l => l.IsActive && !l.IsClosed && !l.IsDeleted)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .ToListAsync();

            int emergencyPendingCount = 0;

            foreach (var loan in activeEmergencyLoans)
            {
                DateTime repayStart = loan.RepaymentStartDate?.Date ?? loan.StartDate.Date;

                if (repayStart > todayEl) continue;

               
                int monthsDiff = ((todayEl.Year - repayStart.Year) * 12)
                               + (todayEl.Month - repayStart.Month);

                if (todayEl.Day < repayStart.Day)
                    monthsDiff--;

                int dueCount = Math.Max(0, Math.Min(monthsDiff, loan.TotalEMIs));

                if (dueCount <= 0) continue;

              
                int paidCount = loan.Ledgers
                    .Count(x => x.Debit > 0 && !x.IsDeleted);

                int pending = Math.Max(0, dueCount - paidCount);
                emergencyPendingCount += pending;
            }

            ViewBag.EmergencyPendingEmiCount = emergencyPendingCount;

           
            var emergencyLoanRequestCount = await _context.EmergencyLoanRequests
                .Where(x => x.Status == LoanStatus.Pending)
                .CountAsync();

         


            ViewBag.LoanCount = await _context.LoanMasterRequest
                 .CountAsync(x => x.Status == "Pending");

           

            ViewBag.FDWithdrawalCount = await _context.FDWithdrawalRequests
                .CountAsync(x => x.Status == FDWithdrawalStatus.Pending);

           
           

            ViewBag.EmergencyPendingCount = emergencyLoanRequestCount;
          
            ViewBag.PendingEMICount = totalPendingEmiCount;

            ViewBag.PendingLoans = pendingLoans;
            ViewBag.TotalPendingEmiCount = totalPendingEmiCount;
            ViewBag.TotalPendingEmiAmount = totalPendingEmiAmount;

            ViewBag.TotalTodayEMI = totalTodayEMI;
            ViewBag.TotalLoanGiven = totalLoanGiven;
            ViewBag.TotalLoanRecived = totalEMIReceived;
            ViewBag.TotalMembers = totalMembers;
            ViewBag.TotalLoans = totalLoans;
            ViewBag.TotalBankAccounts = totalBankAccounts;
            ViewBag.TotalBalance = totalBalance;
            ViewBag.RecentTransactions = recentTransactions;

            var notifications = await _context.SystemNotifications
               .Where(x => !x.IsRead)
               .OrderByDescending(x => x.CreatedAt)
                 .Take(10)
                .ToListAsync();

            ViewBag.Notifications = notifications;


            return View();
        }



        //public async Task<IActionResult> AdminList()
        //{
        //    var admins = await _context.AdminAccounts
        //        .OrderByDescending(x => x.CreatedAt)
        //        .ToListAsync();
        //    return View(admins);
        //}


        [HttpGet]
        public IActionResult AdminList()
        {
            
            return View("AdminPasswordConfirm");
        }


        [HttpPost]
        public async Task<IActionResult> AdminPasswordConfirm(string password)
        {
           
            var accountId = User.FindFirst("AccountId")?.Value;

            var admin = await _context.AdminAccounts
                .FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsActive);

            if (admin == null || !BCrypt.Net.BCrypt.Verify(password, admin.Password))
            {
                TempData["Error"] = "Wrong password!";
                return View("AdminPasswordConfirm");
            }

            var admins = await _context.AdminAccounts
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return View("AdminList", admins);
        }

        [HttpGet]
        public async Task<IActionResult> AdminDetails(int id)
        {
            var admin = await _context.AdminAccounts.FindAsync(id);
            if (admin == null) return NotFound();
            return View(admin);
        }


        [AllowAnonymous]
        [HttpGet]
        public IActionResult CreateAdmin()
        {
            var model = new AdminAccount();

            var randomPart = Guid.NewGuid().ToString("N")
                                .Substring(0, 5)
                                .ToUpper();

            model.AccountId = $"THR{DateTime.Now:yy}{randomPart}";

            return View(model);
        }


        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CreateAdmin(AdminAccount model)
        {
            if (!ModelState.IsValid)
                return View(model);

           
          
            bool exists = await _context.AdminAccounts
                .AnyAsync(x => x.AccountId == model.AccountId);

            if (exists)
            {
               
                var randomPart = Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper();
                model.AccountId = $"THR{DateTime.Now:yy}{randomPart}";
            }

            model.Password = BCrypt.Net.BCrypt.HashPassword(model.Password);

            _context.AdminAccounts.Add(model);
            await _context.SaveChangesAsync();

            _context.SystemNotifications.Add(new SystemNotification
            {
                Title = "New Admin Added",
                Message = $"Admin {model.Name} (ID: {model.AccountId}) has been registered.",
                Module = "Admin",
                ReferenceId = null,
                IsRead = false,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = "true";
            TempData["CreatedId"] = model.AccountId + " · " + model.Role;

            return RedirectToAction("AdminLogin");
        }


        //[AllowAnonymous]
        //[HttpPost]
        //public async Task<IActionResult> CreateAdmin(AdminAccount model)
        //{
        //    if (!ModelState.IsValid)
        //        return View(model);

        //    string accountId;
        //    bool exists;

        //    do
        //    {
        //        var randomPart = Guid.NewGuid().ToString("N")
        //                            .Substring(0, 5)
        //                            .ToUpper();

        //        accountId = $"THR{DateTime.Now:yy}{randomPart}";

        //        exists = await _context.AdminAccounts
        //                    .AnyAsync(x => x.AccountId == accountId);

        //    } while (exists);

        //    model.AccountId = accountId;
        //    model.Password = BCrypt.Net.BCrypt.HashPassword(model.Password);

        //    _context.AdminAccounts.Add(model);
        //    await _context.SaveChangesAsync();

        //    _context.SystemNotifications.Add(new SystemNotification
        //    {
        //        Title = "New Admin Added",
        //        Message = $"Admin {model.Name} (ID: {model.AccountId}) has been registered.",
        //        Module = "Admin",
        //        ReferenceId = null,
        //        IsRead = false,
        //        CreatedAt = DateTime.Now
        //    });
        //    await _context.SaveChangesAsync();

        //    TempData["Success"] = "true";
        //    TempData["CreatedId"] = model.AccountId + " · " + model.Role;

        //    return RedirectToAction("AdminLogin");
        //}





        [AllowAnonymous]
        [HttpGet]
        public IActionResult AdminLogin()
        {
            GenerateCaptcha();
            return View();
        }




        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminLogin(AdminLogin login)
        {
            string captcha = HttpContext.Session.GetString("CaptchaCode");

            if (string.IsNullOrEmpty(captcha) ||
                        string.IsNullOrWhiteSpace(login.CaptchaAnswer) ||
                      !string.Equals(login.CaptchaAnswer.Trim(), captcha, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Invalid security code.";
                GenerateCaptcha();
                return View(login);
            }
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please fill all required fields.";
                GenerateCaptcha();
                return View(login);
            }

            var admin = await _context.AdminAccounts
                .FirstOrDefaultAsync(a => a.AccountId == login.AccountId);

            if (admin == null || !BCrypt.Net.BCrypt.Verify(login.Password, admin.Password))
            {
                TempData["Error"] = "Invalid Account ID or Password!";
                GenerateCaptcha();
                return View(login);
            }

          
            var claims = new List<Claim>
            {
              new Claim(ClaimTypes.Name, admin.Name),
              new Claim(ClaimTypes.Role, admin.Role),
              new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
              new Claim("AccountId", admin.AccountId)
            };

          
            var identity = new ClaimsIdentity(claims, "MyCookieAuth");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                      "MyCookieAuth",
                   principal,
                 new AuthenticationProperties
                 {
                   IsPersistent = true, 
                   ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8),
                   AllowRefresh = true
                 });


            HttpContext.Session.SetString("AdminName", admin.Name);
         

            TempData["Success"] = $"Welcome, {admin.Name}!";
            return RedirectToAction("Dashboard", "Admins");

        }





        private void GenerateCaptcha()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789@#$%";
            int length = 7;

            var bytes = new byte[length];
            RandomNumberGenerator.Fill(bytes);

            var captcha = new char[length];
            for (int i = 0; i < length; i++)
                captcha[i] = chars[bytes[i] % chars.Length];

            string code = new string(captcha);

            HttpContext.Session.SetString("CaptchaCode", code);  
            ViewBag.CaptchaQuestion = code;
        }







      





        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("MyCookieAuth");
            HttpContext.Session.Clear();


            Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            return RedirectToAction("AdminLogin", "Admins");
        }




    }
}
