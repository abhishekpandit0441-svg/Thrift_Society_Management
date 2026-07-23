using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Helpers;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;



namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class EmergencyLoansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationHelper _notificationHelper;
        public EmergencyLoansController(ApplicationDbContext context, NotificationHelper notificationHelper)
        {
            _context = context;
            _notificationHelper = notificationHelper;

        }


     
          public async Task<IActionResult> EmergencyDashboard()
          {
            var vm = new EmergencyLoanDashboardVM();

         
            var requests = await _context.EmergencyLoanRequests
                .Where(r => !_context.EmergencyLoans
                                .Any(l => l.IsDeleted && l.MemberId == r.MemberId)) 
                .ToListAsync();

            vm.TotalRequests = requests.Count;
            vm.PendingRequests = requests.Count(r => r.Status == LoanStatus.Pending);
            vm.ApprovedRequests = requests.Count(r => r.Status == LoanStatus.Approved);
            vm.RejectedRequests = requests.Count(r => r.Status == LoanStatus.Rejected);

          
            var loans = await _context.EmergencyLoans
                .Where(l => !l.IsDeleted)
                .Include(l => l.Member)
                .Include(l => l.Ledgers)
                .ToListAsync();

            vm.ActiveLoans = loans.Count(l => l.IsActive && !l.IsClosed);
            vm.ClosedLoans = loans.Count(l => l.IsClosed);
            vm.DefaultedLoans = loans.Count(l => l.Status == LoanStatus.Defaulted);
            vm.DisbursedLoans = loans.Count(l => l.Status == LoanStatus.Disbursed);

          
            vm.TotalDisbursed = loans
                .Where(l => l.IsActive || l.Status == LoanStatus.Disbursed || l.IsClosed)
                .Sum(l => l.LoanAmount);

            vm.TotalPayable = loans.Where(l => l.IsActive && !l.IsClosed).Sum(l => l.TotalPayable);

            vm.TotalCollected = loans
                .SelectMany(l => l.Ledgers.Where(x => !x.IsDeleted))
                .Sum(x => x.Credit);

            vm.TotalPenalty = loans
                .SelectMany(l => l.Ledgers.Where(x => !x.IsDeleted))
                .Sum(x => x.Penalty);

            vm.TotalOutstanding = loans
                .Where(l => l.IsActive && !l.IsClosed)
                .Sum(l => l.RemainingBalance);

           
            vm.RecentRequests = await _context.EmergencyLoanRequests
                .Where(r => r.Member != null)
                .Include(r => r.Member)
                .Include(r => r.SocietyLeader)
                .OrderByDescending(r => r.RequestedAt)
                .Take(8)
                .Select(r => new RecentRequestRow
                {
                    Id = r.Id,
                 
                    MemberName = r.Member!.MemberFullName,
                    MemberCode = r.Member.MemberCode,
                    LoanAmount = r.LoanAmount,
                    Status = r.Status,
                    RequestedAt = r.RequestedAt,
                    LeaderName = r.SocietyLeader != null ? r.SocietyLeader.LeaderName : null,
                    InterestRate = r.InterestRate,
                    TotalEMIs = r.TotalEMIs
                })
                .ToListAsync();

           
            vm.OverdueEmis = loans
                .Where(l => l.IsActive && !l.IsClosed && l.RemainingBalance > 0)
                .OrderByDescending(l => l.RemainingBalance)
                .Take(6)
                .Select(l => new OverdueEmiRow
                {
                    LoanId = l.Id,
                    MemberName = l.Member?.MemberFullName ?? "—",
                    MemberCode = l.Member?.MemberCode ?? "—",
                    Outstanding = l.RemainingBalance,
                    Penalty = l.Ledgers.Where(x => !x.IsDeleted).Sum(x => x.Penalty),
                    DueDate = l.Ledgers.Where(x => !x.IsDeleted && x.DueDate.HasValue)
                                   .OrderByDescending(x => x.DueDate).FirstOrDefault()?.DueDate,
                    EMIsPaid = l.Ledgers.Where(x => !x.IsDeleted && x.Credit > 0).Count(),
                    TotalEMIs = l.TotalEMIs
                })
                .ToList();

         
            vm.StatusBreakdown = new List<StatusCount>
            {
              new() { Label="Pending",   Count=vm.PendingRequests,  Color="#f59e0b" },
              new() { Label="Approved",  Count=vm.ApprovedRequests, Color="#10b981" },
              new() { Label="Rejected",  Count=vm.RejectedRequests, Color="#ef4444" },
              new() { Label="Active",    Count=vm.ActiveLoans,       Color="#3b82f6" },
              new() { Label="Closed",    Count=vm.ClosedLoans,       Color="#6b7280" },
              new() { Label="Defaulted", Count=vm.DefaultedLoans,    Color="#dc2626" },
            };

          
            var sixMonthsAgo = DateTime.Today.AddMonths(-5);
            var monthStart = new DateTime(sixMonthsAgo.Year, sixMonthsAgo.Month, 1);

            var monthlyDisb = loans
                .Where(l => l.CreatedAt >= monthStart)
                .GroupBy(l => new { l.CreatedAt.Year, l.CreatedAt.Month })
                .Select(g => new MonthlyData
                {
                    Month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yy"),
                    Amount = g.Sum(l => l.LoanAmount)
                })
                .ToList();

         
            vm.MonthlyDisbursement = Enumerable.Range(0, 6)
                .Select(i => {
                    var d = monthStart.AddMonths(i);
                    var lbl = d.ToString("MMM yy");
                    var found = monthlyDisb.FirstOrDefault(x => x.Month == lbl);
                    return new MonthlyData { Month = lbl, Amount = found?.Amount ?? 0 };
                })
                .ToList();

           
            var allLedgers = loans.SelectMany(l => l.Ledgers.Where(x => !x.IsDeleted)).ToList();
            var monthlyCol = allLedgers
                .Where(x => x.Date >= monthStart)
                .GroupBy(x => new { x.Date.Year, x.Date.Month })
                .Select(g => new MonthlyData
                {
                    Month = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yy"),
                    Amount = g.Sum(x => x.Credit)
                })
                .ToList();

            vm.MonthlyCollection = Enumerable.Range(0, 6)
                .Select(i => {
                    var d = monthStart.AddMonths(i);
                    var lbl = d.ToString("MMM yy");
                    var found = monthlyCol.FirstOrDefault(x => x.Month == lbl);
                    return new MonthlyData { Month = lbl, Amount = found?.Amount ?? 0 };
                })
                .ToList();

            return View(vm);
          }


        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var loan = await _context.EmergencyLoans
                .Include(l => l.Member)
                .Include(l => l.Guarantor)
                .Include(l => l.Ledgers
                    .Where(x => !x.IsDeleted)
                    .OrderBy(x => x.Date))
                .Include(l => l.BankTransactions)
                .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);

            if (loan == null) return NotFound();

          
            var vm = new EmergencyLoanDetailsVM
            {
                Loan = loan,
                Ledgers = loan.Ledgers.ToList(),
                BankTransactions = loan.BankTransactions.ToList(),
                Schedule = new List<EmergencyLoanEMIScheduleRow>() 
            };

            return View(vm); 
        }


        //public async Task<IActionResult> Details(int? id)
        //{
        //    if (id == null)
        //        return NotFound();

        //    var loan = await _context.EmergencyLoans
        //        .Include(l => l.Member)                  
        //        .Include(l => l.Guarantor)              
        //        .Include(l => l.Ledgers
        //            .Where(x => !x.IsDeleted)
        //            .OrderBy(x => x.Date))             
        //        .Include(l => l.BankTransactions)      
        //        .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);

        //    if (loan == null)
        //        return NotFound();

        //    return View(loan);
        //}

        [HttpGet]
        public async Task<IActionResult> Create(int? memberId)
        {
            EmergencyLoanRequest? request = null;
            EmergencyLoan model = new EmergencyLoan { StartDate = DateTime.Today };

            // ✅ Always load members list
            var members = await _context.Members
                .AsNoTracking()
                .OrderBy(m => m.MemberFullName)
                .ToListAsync();

            ViewBag.Members = new SelectList(members, "Id", "MemberFullName");

            if (memberId.HasValue)
            {
                var member = await _context.Members
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == memberId.Value);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("GetAllMember", "Members");
                }

                
                ViewBag.Member = member;

                request = await _context.EmergencyLoanRequests
                    .AsNoTracking()
                    .Include(r => r.Member)
                    .Include(r => r.SocietyLeader)
                    .FirstOrDefaultAsync(r =>
                        r.MemberId == memberId.Value &&
                        r.Status == LoanStatus.Pending);

                if (request != null)
                {
                    model.MemberId = request.MemberId;
                    model.LoanAmount = request.LoanAmount;
                    model.InterestRate = request.InterestRate;
                    model.TotalEMIs = request.TotalEMIs;
                    model.Reason = request.Reason;
                    ViewBag.LoanRequest = request;
                }
                else
                {
                    model.MemberId = member.Id;
                }
            }
            else
            {
                    
                ViewBag.Member = new Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model.Member
                {
                    MemberFullName = "",
                    MemberCode = ""
                };
            }

            return View(model);
        }

        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId)
        //{
        //    EmergencyLoanRequest? request = null;
        //    EmergencyLoan model = new EmergencyLoan { StartDate = DateTime.Today };



        //    if (memberId.HasValue)
        //    {
        //        var member = await _context.Members
        //            .AsNoTracking()
        //            .FirstOrDefaultAsync(m => m.Id == memberId.Value);

        //        if (member == null)
        //        {
        //            TempData["ErrorMessage"] = "Member not found.";
        //            return RedirectToAction("GetAllMember", "Members");
        //        }

        //        ViewBag.Member = member;

        //        request = await _context.EmergencyLoanRequests
        //            .AsNoTracking()
        //            .Include(r => r.Member)
        //            .Include(r => r.SocietyLeader)
        //            .FirstOrDefaultAsync(r =>
        //                r.MemberId == memberId.Value &&
        //                r.Status == LoanStatus.Pending);

        //        if (request != null)
        //        {
        //            model.MemberId = request.MemberId;
        //            model.LoanAmount = request.LoanAmount;
        //            model.InterestRate = request.InterestRate;
        //            model.TotalEMIs = request.TotalEMIs;
        //            model.Reason = request.Reason;

        //            ViewBag.LoanRequest = request;
        //        }
        //        else
        //        {
        //            model.MemberId = member.Id;
        //        }

        //        return View(model);
        //    }

        //    var members = await _context.Members
        //        .AsNoTracking()
        //        .OrderBy(m => m.MemberFullName)
        //        .ToListAsync();

        //    ViewBag.Members = new SelectList(members, "Id", "MemberFullName");
        //    ViewBag.Member = new Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model.Member();
        //    return View(model);
        //}







        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmergencyLoan loan)
        {
            loan.Id = 0;
            ModelState.Remove("Id");

            
            if (loan.MemberId > 0)
            {
                ViewBag.Member = await _context.Members
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == loan.MemberId);
            }
            else
            {
                var members = await _context.Members
                    .AsNoTracking()
                    .OrderBy(m => m.MemberFullName)
                    .ToListAsync();
                ViewBag.Members = new SelectList(members, "Id", "MemberFullName");
            }

            if (!ModelState.IsValid)
                return View(loan);

            var createdBy = User?.Identity?.Name ?? "Thrift Society Pvr Ltd";

            
            var pMemberId    = new SqlParameter("@MemberId",    loan.MemberId);
            var pLoanAmount  = new SqlParameter("@LoanAmount",  loan.LoanAmount);
            var pInterest    = new SqlParameter("@InterestRate", loan.InterestRate);
            var pTotalEMIs   = new SqlParameter("@TotalEMIs",   loan.TotalEMIs);
            var pStartDate   = new SqlParameter("@StartDate",   loan.StartDate.Date);
            var pReason      = new SqlParameter("@Reason",      loan.Reason ?? string.Empty);
            var pCreatedBy   = new SqlParameter("@CreatedBy",   createdBy);

            var pNewLoanId   = new SqlParameter("@NewLoanId",   System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
            var pResultCode  = new SqlParameter("@ResultCode",  System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
            var pResultMsg   = new SqlParameter("@ResultMessage", System.Data.SqlDbType.NVarChar, 500) { Direction = System.Data.ParameterDirection.Output };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_CreateEmergencyLoan @MemberId, @LoanAmount, @InterestRate, @TotalEMIs, @StartDate, @Reason, @CreatedBy, @NewLoanId OUTPUT, @ResultCode OUTPUT, @ResultMessage OUTPUT",
                pMemberId, pLoanAmount, pInterest, pTotalEMIs, pStartDate, pReason, pCreatedBy, pNewLoanId, pResultCode, pResultMsg);

            int resultCode = (int)pResultCode.Value;
            string resultMsg = pResultMsg.Value?.ToString() ?? string.Empty;

            if (resultCode != 0)
            {
                TempData["ErrorMessage"] = resultMsg;
                return View(loan);
            }

            int newLoanId = (int)pNewLoanId.Value;

            
            var createdLoan = await _context.EmergencyLoans
                .AsNoTracking()
                .Include(l => l.Member)
                .FirstOrDefaultAsync(l => l.Id == newLoanId);

            string memberDisplay = createdLoan?.Member != null
                ? $"{createdLoan.Member.MemberFullName} ({createdLoan.Member.MemberCode})"
                : $"MemberId: {loan.MemberId}";

            TempData["SuccessMessage"] =
                $@"<div class='loan-summary'>
            <h5 class='mb-2'>✅ Emergency Loan Created Successfully</h5>
            <hr/>
            <div class='row' style='display:grid;grid-template-columns:1fr 1fr;gap:5px;font-size:0.95rem;'>
                <span><strong>Member:</strong></span>       <span>{memberDisplay}</span>
                <span><strong>Loan Amount:</strong></span>  <span>₹{(createdLoan?.LoanAmount ?? loan.LoanAmount):N2}</span>
                <span><strong>Interest Rate:</strong></span><span>{(createdLoan?.InterestRate ?? loan.InterestRate)}% p.a.</span>
                <span><strong>Total EMIs:</strong></span>   <span>{(createdLoan?.TotalEMIs ?? loan.TotalEMIs)}</span>
                <span class='text-primary'><strong>Monthly EMI:</strong></span>
                <span class='text-primary'><strong>₹{(createdLoan?.MonthlyEMI ?? 0):N2}</strong></span>
                <hr style='grid-column:span 2;margin:5px 0;'/>
                <span><strong>Total Payable:</strong></span><span>₹{(createdLoan?.TotalPayable ?? 0):N2}</span>
                <span><strong>Duration:</strong></span>     <span>{(createdLoan?.StartDate ?? loan.StartDate):dd MMM yyyy} – {(createdLoan?.EndDate ?? loan.StartDate):dd MMM yyyy}</span>
            </div>
        </div>";

            return RedirectToAction("EmergencyLoanBankTransactionCreate", "BankTransactions", new
            {
                emergencyLoanId = newLoanId,
                memberId        = loan.MemberId,
                amount          = loan.LoanAmount
            });
        }


      
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var loan = await _context.EmergencyLoans
                .AsNoTracking()
                .Include(l => l.Member)
                .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "Emergency Loan not found.";
                return RedirectToAction("Index");
            }

            ViewBag.Member = loan.Member;
            return View(loan);
        }


       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmergencyLoan loan)
        {
            ModelState.Remove("Member");
            ModelState.Remove("Guarantor");
            ModelState.Remove("Ledgers");
            ModelState.Remove("BankTransactions");

        
            ViewBag.Member = await _context.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == loan.MemberId);

            if (!ModelState.IsValid)
                return View(loan);

            var updatedBy = User?.Identity?.Name ?? "Thrift Society Pvr Ltd";

            
            var pLoanId      = new SqlParameter("@LoanId",      loan.Id);
            var pLoanAmount  = new SqlParameter("@LoanAmount",  loan.LoanAmount);
            var pInterest    = new SqlParameter("@InterestRate", loan.InterestRate);
            var pTotalEMIs   = new SqlParameter("@TotalEMIs",   loan.TotalEMIs);
            var pStartDate   = new SqlParameter("@StartDate",   loan.StartDate.Date);
            var pReason      = new SqlParameter("@Reason",      loan.Reason ?? string.Empty);
            var pIsActive    = new SqlParameter("@IsActive",    loan.IsActive);
            var pUpdatedBy   = new SqlParameter("@UpdatedBy",   updatedBy);

            var pResultCode  = new SqlParameter("@ResultCode",   System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
            var pResultMsg   = new SqlParameter("@ResultMessage", System.Data.SqlDbType.NVarChar, 500) { Direction = System.Data.ParameterDirection.Output };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_UpdateEmergencyLoan @LoanId, @LoanAmount, @InterestRate, @TotalEMIs, @StartDate, @Reason, @IsActive, @UpdatedBy, @ResultCode OUTPUT, @ResultMessage OUTPUT",
                pLoanId, pLoanAmount, pInterest, pTotalEMIs, pStartDate, pReason, pIsActive, pUpdatedBy, pResultCode, pResultMsg);

            int resultCode = (int)pResultCode.Value;
            string resultMsg = pResultMsg.Value?.ToString() ?? string.Empty;

            if (resultCode != 0)
            {
                TempData["ErrorMessage"] = resultMsg;
                return View(loan);
            }

            
            await _notificationHelper.AddNotification(
                "Emergency Loan Updated",
                $"Emergency Loan #{loan.Id} has been updated by {updatedBy}. " +
                $"Amount: ₹{loan.LoanAmount:N2} | Rate: {loan.InterestRate}% | EMIs: {loan.TotalEMIs}.",
                NotificationType.Info
            );

            TempData["SuccessMessage"] = $"✅ Emergency Loan #{loan.Id} updated successfully.";
            return RedirectToAction("Details", new { id = loan.Id });
        }



        [HttpGet]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.EmergencyLoanRequests
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (request == null)
                return NotFound();

            return View(request);
        }


        [HttpPost]
        public async Task<IActionResult> Approve(EmergencyLoanRequest model)
        {
            var request = await _context.EmergencyLoanRequests
                .FirstOrDefaultAsync(x => x.Id == model.Id);

            if (request == null)
                return NotFound();

            request.LoanAmount = model.LoanAmount;
            request.InterestRate = model.InterestRate;
            request.TotalEMIs = model.TotalEMIs;
            request.Status = LoanStatus.Approved;

            request.ActionBy = User.Identity.Name;
            request.ActionAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Loan Request Approved";

            return RedirectToAction("Index");
        }


        [HttpGet]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.EmergencyLoanRequests.FindAsync(id);

            request.Status = LoanStatus.Rejected;
            request.ActionBy = User.Identity.Name;
            request.ActionAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }








        [HttpGet]
        public async Task<IActionResult> PendingEMIs()
        {
            DateTime today = DateTime.Today;

            var loans = await _context.EmergencyLoans
                .Include(l => l.Member)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .Where(l =>
                    !l.IsDeleted &&
                    !l.IsClosed &&
                    l.IsActive &&
                    l.Status == LoanStatus.Approved &&
                    l.RepaymentStartDate.HasValue)
                .ToListAsync();

            var pendingEMIs = new List<PendingEMIViewModel>();

            foreach (var loan in loans)
            {
                DateTime startDate = loan.RepaymentStartDate.Value.Date;

                decimal totalPaid = loan.Ledgers.Sum(x => x.Credit);

                int paidEMIs = loan.MonthlyEMI > 0
                    ? (int)Math.Floor(totalPaid / loan.MonthlyEMI)
                    : 0;

                int totalEMIs = loan.TotalEMIs;

                if (paidEMIs >= totalEMIs)
                    continue;

                DateTime nextDueDate = startDate.AddMonths(paidEMIs);

             
                if (nextDueDate.Date <= today)
                {
                    int overdueDays = (today - nextDueDate.Date).Days;

                    int overdueMonths = overdueDays > 0
                        ? (int)Math.Ceiling(overdueDays / 30.0)
                        : 0;

                    decimal penalty = overdueMonths > 0
                        ? Math.Round(loan.MonthlyEMI * 0.02m * overdueMonths, 2)
                        : 0;

                    pendingEMIs.Add(new PendingEMIViewModel
                    {
                        LoanId = loan.Id,
                        MemberId = loan.MemberId,
                        MemberName = loan.Member?.MemberFullName ?? "",

                        EMIAmount = loan.MonthlyEMI,
                        DueDate = nextDueDate,

                        OverdueDays = overdueDays,
                        PenaltyAmount = penalty,
                        TotalDue = loan.MonthlyEMI + penalty,

                        PaidEMIs = paidEMIs,
                        RemainingEMIs = totalEMIs - paidEMIs,
                        TotalEMIs = totalEMIs
                    });
                }
            }

            return View(pendingEMIs.OrderByDescending(x => x.OverdueDays).ToList());
        }




















        [HttpGet]
        public async Task<IActionResult> Index(
    string search = "",
    string memberCode = "",
    string fromDate = "",
    string toDate = "",
    int pageNumber = 1,
    int pageSize = 10)
        {
            var query = _context.EmergencyLoans
                .Include(e => e.Member)
                .Include(e => e.BankTransactions)
                .Include(e => e.Ledgers)
                .Where(e => !e.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(e =>
                    e.Member.MemberFullName.Contains(search) ||
                    e.Member.MemberCode.Contains(search));

            if (!string.IsNullOrEmpty(memberCode))
                query = query.Where(e => e.Member.MemberCode.Contains(memberCode));

            if (!string.IsNullOrEmpty(fromDate) && DateTime.TryParse(fromDate, out DateTime from))
                query = query.Where(e => e.CreatedAt >= from);

            if (!string.IsNullOrEmpty(toDate) && DateTime.TryParse(toDate, out DateTime to))
                query = query.Where(e => e.CreatedAt <= to.AddDays(1));

            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var data = await query
                .OrderByDescending(e => e.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

          
            foreach (var loan in data)
            {
                loan.BankTransactions = await _context.BankTransactions
                    .Where(b => b.EmergencyLoanId == loan.Id && !b.IsDeleted)
                    .ToListAsync();
            }

          
            var allActiveLoans = await _context.EmergencyLoans
                .Include(e => e.Member)
                .Where(e => !e.IsDeleted && !e.IsClosed)
                .ToListAsync();

            var pendingTransferLoans = allActiveLoans
                .Where(l => !_context.BankTransactions
                    .Any(t => t.EmergencyLoanId == l.Id && !t.IsDeleted))
                .Select(l => new
                {
                    LoanId = l.Id,
                    MemberCode = l.Member?.MemberCode,
                    MemberName = l.Member?.MemberFullName,
                    LoanAmount = l.LoanAmount,
                    CreatedAt = l.CreatedAt,
                    PendingDays = (DateTime.Now - l.CreatedAt).Days
                })
                .OrderByDescending(x => x.PendingDays)
                .ToList();

            ViewBag.PendingTransferLoans = pendingTransferLoans;
            ViewBag.PendingCount = pendingTransferLoans.Count;
            ViewBag.CurrentSearch = search;
            ViewBag.FilterMemberCode = memberCode;
            ViewBag.FilterFromDate = fromDate;
            ViewBag.FilterToDate = toDate;
            ViewBag.PageNumber = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;

            return View(data);
        }




        [HttpGet]
        public async Task<JsonResult> GetLoansForMember(int? memberId)
        {
            if (!memberId.HasValue)
                return Json(Array.Empty<object>());

            var loans = await _context.EmergencyLoans
                .AsNoTracking()
                .Where(l => l.MemberId == memberId.Value && !l.IsDeleted)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new
                {
                    id = l.Id,
                    loanAmount = l.LoanAmount,
                    totalPayable = l.TotalPayable,
                    monthlyEMI = l.MonthlyEMI,
                    startDate = l.StartDate.ToString("yyyy-MM-dd"),
                    endDate = l.EndDate == default ? null : l.EndDate.ToString("yyyy-MM-dd"),
                    isClosed = l.IsClosed,
                    display = $"#{l.Id} - {l.LoanAmount:F2} ({(l.IsClosed ? "Closed" : "Open")})"
                })
                .ToListAsync();

            return Json(loans);
        }


        [HttpGet]
        public async Task<IActionResult> EmergencyLoanLedger(int memberId)
        {
            var loan = await _context.EmergencyLoans
                .Include(l => l.Member)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .FirstOrDefaultAsync(l =>
                    l.MemberId == memberId &&
                    l.IsActive &&
                    !l.IsClosed &&
                    !l.IsDeleted);

            if (loan == null)
                return NotFound("No active emergency loan found for this member.");

            decimal runningBalance = loan.TotalPayable;

            var ledgerRows = new List<EmergencyLoanLedgerRow>();

            foreach (var x in loan.Ledgers.OrderBy(x => x.Date))
            {
                runningBalance -= (x.Debit + x.Penalty);

                ledgerRows.Add(new EmergencyLoanLedgerRow
                {
                    Date = x.Date,
                    DueDate = x.DueDate,
                    Debit = x.Debit,
                    Credit = x.Credit,
                    Penalty = x.Penalty,
                    Balance = Math.Max(0, runningBalance),
                    Particulars = x.Particulars
                });
            }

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

                Ledgers = ledgerRows
            };

            return View(vm);
        }


        [HttpGet]
        public async Task<IActionResult> CheckActiveLoan(int memberId)
        {
            bool hasActiveLoan = await _context.EmergencyLoans
                .AnyAsync(l =>
                    l.MemberId == memberId &&
                    l.IsActive &&
                    !l.IsClosed &&
                    !l.IsDeleted);

            return Json(new
            {
                hasActiveLoan
            });
        }



        [HttpGet]
        public async Task<IActionResult> EMISchedule(int id)
        {
            var loan = await _context.EmergencyLoans
                .Include(x => x.Member)
                .Include(x => x.Ledgers.Where(x => !x.IsDeleted))
                .FirstOrDefaultAsync(x => x.Id == id);

            if (loan == null) return NotFound();

            loan.RecalculateTotals();

            var schedule = BuildEMISchedule(loan);


            var payments = loan.Ledgers
                .Where(x => !x.IsDeleted && x.Credit > 0)
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Id)
                .ToList();


            foreach (var ledger in payments)
            {
                if (ledger.EmiNumber.HasValue)
                {
                    var emi = schedule.FirstOrDefault(s => s.EMINumber == ledger.EmiNumber.Value);
                    if (emi != null)
                    {
                        emi.PaidAmount += ledger.Credit;
                        emi.PaidDate = ledger.Date;
                        emi.PaymentMode = ledger.PaymentMode;
                        emi.PenaltyPaid = ledger.Penalty;
                    }
                }
                else
                {

                    decimal remaining = ledger.Credit;
                    foreach (var emi in schedule.Where(s => s.PaidAmount < s.EMIAmount))
                    {
                        if (remaining <= 0) break;
                        decimal pending = emi.EMIAmount - emi.PaidAmount;
                        decimal applied = Math.Min(pending, remaining);
                        emi.PaidAmount += applied;
                        remaining -= applied;
                        if (emi.PaidDate == null) emi.PaidDate = ledger.Date;
                    }
                }
            }


            foreach (var emi in schedule)
            {
                if (emi.PaidAmount >= emi.EMIAmount)
                    emi.Status = "Paid";
                else if (emi.PaidAmount > 0)
                    emi.Status = "Partial";
                else if (DateTime.Today > emi.DueDate)
                    emi.Status = "Overdue";
                else if (DateTime.Today == emi.DueDate.Date)
                    emi.Status = "DueToday";
                else
                    emi.Status = "Pending";
            }

            var vm = new EmergencyLoanLedgerVM
            {
                LoanId = loan.Id,
                Member = loan.Member,
                MemberName = loan.Member?.MemberFullName,
                MemberCode = loan.Member?.MemberCode,
                LoanAmount = loan.LoanAmount,
                MonthlyEMI = loan.MonthlyEMI,
                TotalPayable = loan.TotalPayable,
                TotalPaid = loan.Ledgers.Where(x => !x.IsDeleted).Sum(x => x.Credit),
                TotalPenalty = loan.Ledgers.Where(x => !x.IsDeleted).Sum(x => x.Penalty),
                Remaining = loan.TotalPayable - loan.Ledgers.Where(x => !x.IsDeleted).Sum(x => x.Credit),
                StartDate = loan.StartDate,
                EndDate = loan.EndDate,
                Status = loan.Status,
                IsClosed = loan.IsClosed,

               
                EMISchedule = schedule.Select(s => new EmergencyLoanEMIScheduleRow
                {
                    EMI_No = s.EMINumber,
                    EMINumber = s.EMINumber,
                    DueDate = s.DueDate,
                    OpeningBalance = s.OpeningBalance,   
                    InterestAmount = s.InterestAmount,  
                    PrincipalAmount = s.PrincipalAmount,
                    ClosingBalance = s.ClosingBalance,   
                    EMIAmount = s.EMIAmount,
                    PaidAmount = s.PaidAmount,
                    PenaltyAmount = s.PenaltyAmount,
                    PenaltyPaid = s.PenaltyPaid,
                    PaymentMode = s.PaymentMode,
                    PaidDate = s.PaidDate
                }).ToList()
            };

            return View(vm);
        }


        private List<EMIScheduleRow> BuildEMISchedule(EmergencyLoan loan)
        {
            var schedule = new List<EMIScheduleRow>();

            
            DateTime startDate = loan.RepaymentStartDate ?? loan.StartDate;

            decimal balance = loan.LoanAmount;
            decimal monthlyRate = loan.InterestRate / 100m / 12m;   

            for (int i = 1; i <= loan.TotalEMIs; i++)
            {
                DateTime dueDate = startDate.AddMonths(i - 1);


                decimal interest = Math.Round(balance * monthlyRate, 2);
                decimal principal = Math.Round(loan.MonthlyEMI - interest, 2);
                decimal closing = Math.Round(balance - principal, 2);

                
                decimal penalty = 0;
                if (DateTime.Today.Date > dueDate.Date)
                {
                    int daysLate = (DateTime.Today.Date - dueDate.Date).Days;
                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30m));
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

                schedule.Add(new EMIScheduleRow
                {
                    EMINumber = i,
                    DueDate = dueDate,
                    OpeningBalance = balance,
                    InterestAmount = interest,
                    PrincipalAmount = principal,
                    ClosingBalance = closing < 0 ? 0 : closing,
                    EMIAmount = loan.MonthlyEMI,
                    PaidAmount = 0,
                    PenaltyAmount = penalty,
                    PenaltyPaid = 0,
                    Status = "Pending",
                    PaymentMode = null,
                    PaidDate = null
                });

                balance = closing < 0 ? 0 : closing;
            }

            return schedule;
        }








        //[HttpGet]
        //public async Task<IActionResult> EMISchedule(int id)
        //{
        //    var loan = await _context.EmergencyLoans
        //        .Include(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (loan == null) return NotFound();

        //    var vm = new EmergencyLoanLedgerVM
        //    {
        //        LoanId = loan.Id,
        //        Member = loan.Member,
        //        MemberName = loan.Member?.MemberFullName,
        //        MemberCode = loan.Member?.MemberCode,
        //    };

        //    var schedule = new List<EmergencyLoanEMIScheduleRow>();

        //    using (var connection = new SqlConnection(_context.Database.GetConnectionString()))
        //    {
        //        await connection.OpenAsync();
        //        using (var command = connection.CreateCommand())
        //        {
        //            command.CommandText = "sp_GetEmergencyLoanEMISchedule";
        //            command.CommandType = System.Data.CommandType.StoredProcedure;
        //            command.Parameters.Add(new SqlParameter("@LoanId", id));

        //            using (var reader = await command.ExecuteReaderAsync())
        //            {
        //                if (await reader.ReadAsync())
        //                {
        //                    vm.LoanAmount = reader.GetDecimal(reader.GetOrdinal("LoanAmount"));
        //                    vm.MonthlyEMI = reader.GetDecimal(reader.GetOrdinal("MonthlyEMI"));
        //                    vm.TotalPayable = reader.GetDecimal(reader.GetOrdinal("TotalPayable"));
        //                    vm.TotalPaid = reader.GetDecimal(reader.GetOrdinal("TotalPaid"));
        //                    vm.TotalPenalty = reader.GetDecimal(reader.GetOrdinal("TotalPenalty"));
        //                    vm.Remaining = reader.GetDecimal(reader.GetOrdinal("Remaining"));

        //                    if (!reader.IsDBNull(reader.GetOrdinal("StartDate")))
        //                        vm.StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate"));
        //                    if (!reader.IsDBNull(reader.GetOrdinal("EndDate")))
        //                        vm.EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate"));

        //                    var statusStr = reader.GetString(reader.GetOrdinal("Status"));
        //                    if (Enum.TryParse<LoanStatus>(statusStr, out var parsedStatus))
        //                        vm.Status = parsedStatus;

        //                    vm.IsClosed = reader.GetBoolean(reader.GetOrdinal("IsClosed"));
        //                }

        //                if (await reader.NextResultAsync())
        //                {
        //                    decimal runningOpening = vm.TotalPayable;
        //                    var rawSchedule = new List<dynamic>();

        //                    while (await reader.ReadAsync())
        //                    {
        //                        rawSchedule.Add(new {
        //                            EMI_No = reader.GetInt32(reader.GetOrdinal("EMINumber")),
        //                            DueDate = reader.GetDateTime(reader.GetOrdinal("DueDate")),
        //                            EMIAmount = reader.GetDecimal(reader.GetOrdinal("EMIAmount")),
        //                            PaidAmount = reader.GetDecimal(reader.GetOrdinal("PaidAmount")),
        //                            PenaltyAmount = reader.GetDecimal(reader.GetOrdinal("PenaltyAmount")),
        //                            PenaltyPaid = reader.GetDecimal(reader.GetOrdinal("PenaltyPaid")),
        //                            Status = reader.GetString(reader.GetOrdinal("Status")),
        //                            PaymentMode = reader.IsDBNull(reader.GetOrdinal("PaymentMode")) ? null : reader.GetString(reader.GetOrdinal("PaymentMode")),
        //                            PaidDate = reader.IsDBNull(reader.GetOrdinal("PaidDate")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("PaidDate"))
        //                        });
        //                    }

        //                    int totalEmis = rawSchedule.Count;
        //                    decimal principalPerEmi = totalEmis > 0 ? Math.Round(vm.LoanAmount / totalEmis, 2) : 0;
        //                    decimal interestPerEmi = totalEmis > 0 ? Math.Round((vm.TotalPayable - vm.LoanAmount) / totalEmis, 2) : 0;

        //                    foreach (var item in rawSchedule)
        //                    {
        //                        decimal closing = runningOpening - item.EMIAmount;

        //                        schedule.Add(new EmergencyLoanEMIScheduleRow
        //                        {
        //                            EMI_No = item.EMI_No,
        //                            DueDate = item.DueDate,
        //                            OpeningBalance = runningOpening,
        //                            EMIAmount = item.EMIAmount,
        //                            InterestAmount = interestPerEmi,
        //                            PrincipalAmount = principalPerEmi,
        //                            PaidAmount = item.PaidAmount,
        //                            PenaltyAmount = item.PenaltyAmount,
        //                            PenaltyPaid = item.PenaltyPaid,
        //                            ClosingBalance = Math.Max(0, closing),
        //                            PaymentMode = item.PaymentMode,
        //                            PaidDate = item.PaidDate
        //                        });

        //                        runningOpening = closing;
        //                    }
        //                }
        //            }
        //        }
        //    }

        //    vm.EMISchedule = schedule;
        //    return View(vm);
        //}







        //public async Task<IActionResult> EmergencyPendingLoans()
        //{
        //    var today = DateTime.Now.Date;
        //    var loans = await _context.EmergencyLoans
        //        .Include(l => l.Member)
        //        .Include(l => l.Ledgers)
        //        .Where(l => !l.IsDeleted && !l.IsClosed)
        //        .ToListAsync();

        //    var pendingList = loans.Select(l =>
        //    {
        //        var vm = new EmergencyLoanLedgerVM
        //        {
        //            LoanId = l.Id,
        //            MemberName = l.Member?.MemberFullName,
        //            MemberCode = l.Member?.MemberCode,
        //            LoanAmount = l.LoanAmount,
        //            MonthlyEMI = l.MonthlyEMI,
        //            TotalPayable = l.TotalPayable,
        //            StartDate = l.StartDate,
        //            EndDate = l.EndDate,

        //            Ledgers = l.Ledgers.Select(x => new EmergencyLoanLedgerRow
        //            {
        //                Date = x.Date,
        //                Credit = x.Credit,
        //                Penalty = x.Penalty,
        //                Particulars = x.Particulars
        //            }).ToList()
        //        };

        //        decimal totalPaidSoFar = l.Ledgers.Sum(x => x.Credit);


        //        for (int i = 1; i <= l.TotalEMIs; i++)
        //        {
        //            var dueDate = l.StartDate.AddMonths(i);
        //            decimal requiredUpToThisEMI = l.MonthlyEMI * i;


        //            bool isPaid = totalPaidSoFar >= requiredUpToThisEMI;


        //            decimal previousEMIsRequirement = l.MonthlyEMI * (i - 1);
        //            decimal amountAllocatedToThisEMI = 0;

        //            if (totalPaidSoFar > previousEMIsRequirement)
        //            {
        //                amountAllocatedToThisEMI = Math.Min(l.MonthlyEMI, totalPaidSoFar - previousEMIsRequirement);
        //            }

        //            vm.EMISchedule.Add(new EmergencyLoanEMIScheduleRow
        //            {
        //                EMI_No = i,
        //                DueDate = dueDate,
        //                EMIAmount = l.MonthlyEMI,
        //                IsPaid = isPaid,
        //                PaidAmount = amountAllocatedToThisEMI
        //            });
        //        }
        //        return vm;
        //    })
        //    .Where(x => x.Remaining > 0)
        //    .OrderByDescending(x => x.EMISchedule.Any(e => e.Status == "Overdue"))
        //    .ToList();

        //    return View(pendingList);
        //}



        [HttpGet]
        public async Task<IActionResult> EmergencyALLEMIPending()
        {
            DateTime today = DateTime.Today;

            var activeLoans = await _context.EmergencyLoans
                .Where(l => l.IsActive && !l.IsClosed && !l.IsDeleted)
                .Include(l => l.Member)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .ToListAsync();

            var pendingRecords = new List<object>();

            foreach (var loan in activeLoans)
            {
                if (loan.StartDate == DateTime.MinValue) continue;

                DateTime repayStart = loan.RepaymentStartDate?.Date ?? loan.StartDate.Date;

                if (repayStart > today) continue;

                
                int monthsDiff = ((today.Year - repayStart.Year) * 12)
                               + (today.Month - repayStart.Month);

                    
                if (today.Day < repayStart.Day)
                    monthsDiff--;

                int dueCount = Math.Max(0, Math.Min(monthsDiff, loan.TotalEMIs));

                if (dueCount <= 0) continue;

                
                int paidCount = loan.Ledgers
                    .Count(x => x.Debit > 0 && !x.IsDeleted);

                int pendingCount = Math.Max(0, dueCount - paidCount);

                if (pendingCount <= 0) continue;

                
                DateTime nextDue = (loan.RepaymentStartDate ?? loan.StartDate)
                    .AddMonths(paidCount);

                decimal penalty = 0;
                if (today > nextDue.Date)
                {
                    int daysLate = (today - nextDue.Date).Days;
                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30m));
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

                decimal pendingAmount = pendingCount * loan.MonthlyEMI;
                decimal totalWithPenalty = pendingAmount + penalty;

                
                var lastPaidDate = loan.Ledgers
                    .Where(x => x.Credit > 0 && !x.IsDeleted)
                    .OrderByDescending(x => x.Date)
                    .Select(x => (DateTime?)x.Date)
                    .FirstOrDefault();

                
                int daysOverdue = today > nextDue.Date
                    ? (today - nextDue.Date).Days
                    : 0;

                pendingRecords.Add(new
                {
                    loan.Id,
                    loan.MemberId,
                    MemberName = loan.Member?.MemberFullName ?? "N/A",
                    MemberCode = loan.Member?.MemberCode ?? "",
                    LoanId = loan.Id,
                    LoanAmount = loan.LoanAmount,
                    MonthlyEMI = loan.MonthlyEMI,
                    TotalEMIs = loan.TotalEMIs,
                    DueCount = dueCount,
                    PaidCount = paidCount,
                    PendingCount = pendingCount,
                    PendingAmount = pendingAmount,
                    Penalty = penalty,
                    TotalWithPenalty = totalWithPenalty,
                    NextDueDate = nextDue.ToString("dd MMM yyyy"),
                    LastPaidDate = lastPaidDate.HasValue
                                        ? lastPaidDate.Value.ToString("dd MMM yyyy")
                                        : "Never",
                    DaysOverdue = daysOverdue,
                    Severity = daysOverdue >= 90 ? "Critical"
                                    : daysOverdue >= 30 ? "High"
                                    : daysOverdue >= 15 ? "Medium"
                                    : "Low"
                });
            }

            
            var membersPending = pendingRecords
                .Cast<dynamic>()
                .GroupBy(x => new { MemberId = (int)x.MemberId, MemberName = (string)x.MemberName, MemberCode = (string)x.MemberCode })
                .Select(g => new
                {
                    MemberId = g.Key.MemberId,
                    MemberName = g.Key.MemberName,
                    MemberCode = g.Key.MemberCode,
                    TotalPendingCount = g.Sum(x => (int)x.PendingCount),
                    TotalPendingAmount = g.Sum(x => (decimal)x.PendingAmount),
                    TotalPenalty = g.Sum(x => (decimal)x.Penalty),
                    TotalDue = g.Sum(x => (decimal)x.TotalWithPenalty),
                    MaxDaysOverdue = g.Max(x => (int)x.DaysOverdue),
                    Severity = g.Max(x => (int)x.DaysOverdue) >= 90 ? "Critical"
                                       : g.Max(x => (int)x.DaysOverdue) >= 30 ? "High"
                                       : g.Max(x => (int)x.DaysOverdue) >= 15 ? "Medium"
                                       : "Low",
                    Loans = g.Select(x => new
                    {
                        LoanId = (int)x.LoanId,
                        LoanAmount = (decimal)x.LoanAmount,
                        MonthlyEMI = (decimal)x.MonthlyEMI,
                        TotalEMIs = (int)x.TotalEMIs,
                        DueCount = (int)x.DueCount,
                        PaidCount = (int)x.PaidCount,
                        PendingCount = (int)x.PendingCount,
                        PendingAmount = (decimal)x.PendingAmount,
                        Penalty = (decimal)x.Penalty,
                        TotalWithPenalty = (decimal)x.TotalWithPenalty,
                        NextDueDate = (string)x.NextDueDate,
                        LastPaidDate = (string)x.LastPaidDate,
                        DaysOverdue = (int)x.DaysOverdue,
                        Severity = (string)x.Severity
                    })
                    .OrderByDescending(l => l.PendingAmount)
                    .ToList()
                })
                .OrderByDescending(m => m.TotalDue)
                .ToList();

            ViewBag.MembersPending = membersPending;
            ViewBag.TotalPendingEmiCount = membersPending.Sum(m => m.TotalPendingCount);
            ViewBag.TotalPendingEmiAmount = membersPending.Sum(m => m.TotalPendingAmount);
            ViewBag.TotalPenaltyAmount = membersPending.Sum(m => m.TotalPenalty);
            ViewBag.TotalDueWithPenalty = membersPending.Sum(m => m.TotalDue);
            ViewBag.CriticalCount = membersPending.Count(m => m.Severity == "Critical");
            ViewBag.HighCount = membersPending.Count(m => m.Severity == "High");

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CollectEMI(int LoanId, decimal AmountPaid, string PaymentMode, string Remarks)
        {
            var loan = await _context.EmergencyLoans
                .Include(l => l.Ledgers)
                .FirstOrDefaultAsync(l => l.Id == LoanId);

            if (loan == null || AmountPaid <= 0)
                return Json(new { success = false, message = "Invalid payment details." });

           
            var ledger = new EmergencyLoanLedger
            {
                EmergencyLoanId = loan.Id,
                Date = DateTime.Now,
                Credit = AmountPaid, 
                Debit = 0,
                Penalty = 0,
                Particulars = $"EMI Collection - {PaymentMode}. {Remarks}",
                Balance = loan.RemainingBalance - AmountPaid,
                CreatedAt = DateTime.Now,
                CreatedBy = User.Identity.Name
            };

            _context.EmergencyLoanLedgers.Add(ledger);

            
            if (loan.RemainingBalance - AmountPaid <= 0)
            {
                loan.IsClosed = true;
                loan.IsActive = false;
                loan.UpdatedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Payment processed successfully!" });
        }





        [HttpGet]
        public async Task<IActionResult> FullEMIPay(int id)
        {
            var loan = await _context.EmergencyLoans
                .Include(l => l.Member)
                .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);

            if (loan == null)
                return NotFound("Loan not found.");

            loan.RecalculateTotals();

            
            decimal totalPaid = loan.Ledgers
                .Where(x => !x.IsDeleted && x.Credit > 0)
                .Sum(x => x.Credit);

            decimal remaining = Math.Max(0, Math.Round(loan.TotalPayable - totalPaid, 2));

            if (remaining <= 0 || loan.IsClosed)
            {
                TempData["ErrorMessage"] = "Loan is already fully paid or closed.";
                return RedirectToAction("Details", "EmergencyLoans", new { id = loan.Id });
            }

            
            ViewBag.RemainingBalance = remaining;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.TotalPenalty = loan.Ledgers
                .Where(x => !x.IsDeleted)
                .Sum(x => x.Penalty);

            
            int paidEmiCount = loan.Ledgers.Count(x => x.Debit > 0 && !x.IsDeleted);
            ViewBag.PaidEmiCount = paidEmiCount;
            ViewBag.PendingEmiCount = loan.TotalEMIs - paidEmiCount;

            return View(loan);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FullEMIPay(int id, string PaymentMode, string? Remarks)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var loan = await _context.EmergencyLoans
                    .Include(l => l.Member)
                    .Include(l => l.Ledgers.Where(x => !x.IsDeleted))
                    .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);

                if (loan == null)
                {
                    TempData["ErrorMessage"] = "Loan not found.";
                    return RedirectToAction("Index");
                }

                if (loan.IsClosed)
                {
                    TempData["ErrorMessage"] = "This loan is already closed.";
                    return RedirectToAction("Details", "EmergencyLoans", new { id = loan.Id });
                }

                if (string.IsNullOrWhiteSpace(PaymentMode))
                {
                    TempData["ErrorMessage"] = "Payment mode required.";
                    return RedirectToAction("FullEMIPay", new { id });
                }

                loan.RecalculateTotals();

                
                decimal totalPaid = loan.Ledgers
                    .Where(x => !x.IsDeleted && x.Credit > 0)
                    .Sum(x => x.Credit);

                decimal amountToPay = Math.Max(0, Math.Round(loan.TotalPayable - totalPaid, 2));

                if (amountToPay <= 0)
                {
                    TempData["ErrorMessage"] = "No outstanding amount to pay.";
                    return RedirectToAction("Details", "EmergencyLoans", new { id = loan.Id });
                }

                var userName = User?.Identity?.Name ?? "System";

                
                int paidEmiCount = loan.Ledgers.Count(x => x.Debit > 0 && !x.IsDeleted);
                int nextEmiNumber = paidEmiCount + 1;

                
                DateTime dueDate = (loan.RepaymentStartDate ?? loan.StartDate)
                    .AddMonths(paidEmiCount);

                
                decimal penalty = 0;
                if (DateTime.Today > dueDate)
                {
                    int daysLate = (DateTime.Today.Date - dueDate.Date).Days;
                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30m));
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

                string particulars =
                    $"Full Settlement | EMI #{nextEmiNumber} onwards | " +
                    $"Mode: {PaymentMode} | " +
                    $"Amount: ₹{amountToPay:N2}" +
                    (string.IsNullOrWhiteSpace(Remarks) ? "" : $" | {Remarks.Trim()}");

                var ledger = new EmergencyLoanLedger
                {
                    EmergencyLoanId = loan.Id,
                    MemberId = loan.MemberId,
                    EmiNumber = nextEmiNumber,
                    DueDate = dueDate,
                    Date = DateTime.Today,
                    Debit = amountToPay,    
                    Credit = amountToPay,   
                    Penalty = penalty,
                    Balance = 0,                
                    PaymentMode = PaymentMode,
                    Particulars = particulars,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = userName
                };

                _context.EmergencyLoanLedgers.Add(ledger);

                
                loan.IsClosed = true;
                loan.IsActive = false;
                loan.Status = LoanStatus.Closed;
                loan.UpdatedAt = DateTime.UtcNow;
                loan.UpdatedBy = userName;
                _context.EmergencyLoans.Update(loan);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();


                var request = await _context.EmergencyLoanRequests
                        .FirstOrDefaultAsync(x =>
                            x.MemberId == loan.MemberId &&
                           x.Status != LoanStatus.Closed);

                if (request != null)
                {
                    request.Status = LoanStatus.Closed;
                    request.ActionAt = DateTime.UtcNow;
                    request.ActionBy = userName;
                    _context.EmergencyLoanRequests.Update(request);
                    await _context.SaveChangesAsync();
                }


                await _notificationHelper.AddNotification(
                       "Emergency Loan Closed",
                       $"Emergency Loan #{loan.Id} for member {loan.Member?.MemberFullName ?? loan.MemberId.ToString()} has been fully settled. " +
                       $"Total Amount: ₹{loan.TotalPayable:N2} | Paid: ₹{amountToPay:N2} | Status: Closed.",
                  NotificationType.Success
                 );
                TempData["SuccessMessage"] =
                    $"✅ Full settlement of ₹{amountToPay:N2} processed successfully. Loan #{loan.Id} is now closed.";

                return RedirectToAction("Details", "EmergencyLoans", new { id = loan.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Error processing payment: " + ex.Message;
                return RedirectToAction("FullEMIPay", new { id });
            }
        }

    }
}
