using DinkToPdf;
using DinkToPdf.Contracts;
using Thrift_Society_Management_PVR_LTD_2026.Data;

using Thrift_Society_Management_PVR_LTD_2026.Interfaces;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Microsoft.EntityFrameworkCore;

using System;
using System.Linq;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Helpers;
using static System.Web.Razor.Parser.SyntaxConstants;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class ShareLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemberService _memberService;
        private readonly IConverter _converter;
        private readonly NotificationHelper _notificationHelper;
        public ShareLedgersController(ApplicationDbContext context, IMemberService memberService, IConverter converter, NotificationHelper notificationHelper)
        {
            _context = context;
            _memberService = memberService;
            _converter = converter;
            _notificationHelper = notificationHelper;
        }


        public async Task<IActionResult> Index(string? search, int? memberId)
        {
            var query = _context.ShareLedgers
                .Include(s => s.Member)
                .AsQueryable();

            if (memberId.HasValue && memberId.Value > 0)
                query = query.Where(x => x.MemberId == memberId.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(x => x.Particulars != null && x.Particulars.ToLower().Contains(search)
                                         || x.Member != null && x.Member.MemberFullName.ToLower().Contains(search)
                                         || x.Member.MemberCode.ToLower().Contains(search));
            }

            var list = await query.OrderByDescending(x => x.Date).ToListAsync();
            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName");
            return View(list);
        }

       



        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var ledger = await _context.ShareLedgers
                .Include(s => s.Member)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (ledger == null) return NotFound();

            return View(ledger);
        }





        public async Task<IActionResult> DetailsPdf(int id)
        {
            
            var ledger = await _context.ShareLedgers
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (ledger == null)
                return NotFound();

          
            var society = await _context.SocietyLeaders.FirstOrDefaultAsync();

           
            var model = new MemberLedgerVM
            {
                Ledger = ledger,
                Member = ledger.Member,
                Society = society
            };

         
            var html = await this.RenderViewAsync("DetailsPdf", model, true);

          
            var document = new HtmlToPdfDocument()
            {
                GlobalSettings =
                {
                   PaperSize = PaperKind.A4,
                   Orientation = Orientation.Portrait,
                   Margins = new MarginSettings { Top = 10, Bottom = 10 }
                },
              Objects =
              {
               new ObjectSettings
               {
                HtmlContent = html,
                WebSettings =
                {
                    DefaultEncoding = "utf-8",
                    LoadImages = true
                }
               }
              }
            };

            var pdf = _converter.Convert(document);

           
            var fileName = $"ShareLedger_{ledger.Member?.MemberCode}_{ledger.Id}.pdf";
            return File(pdf, "application/pdf", fileName);
        }



        [HttpGet]
        public async Task<IActionResult> Bond(int memberId)
        {
            if (memberId <= 0)
                return RedirectToAction("Dashboard", "Members");

            var member = await _context.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
                return RedirectToAction("Dashboard", "Members");

            ViewBag.Member = member;
            return View();
        }





        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId)
        //{
        //    ViewBag.Members = new SelectList(
        //        await _context.Members
        //            .OrderBy(m => m.MemberFullName)
        //            .ToListAsync(),
        //        "Id",
        //        "MemberFullName",
        //        memberId
        //    );

        //    ViewBag.ShareStatuses = new SelectList(
        //        Enum.GetValues(typeof(ShareStatus))
        //            .Cast<ShareStatus>(),
        //        selectedValue: ShareStatus.Active
        //    );

        //    var model = new ShareLedger
        //    {
        //        Date = DateTime.Today,
        //        Status = ShareStatus.Active
        //    };

        //    if (memberId.HasValue && memberId.Value > 0)
        //    {
        //        var member = await _context.Members
        //            .AsNoTracking()
        //            .FirstOrDefaultAsync(m => m.Id == memberId.Value);

        //        ViewBag.Member = member;

        //        if (member != null)
        //        {
        //            DateTime txnDate = model.Date;

        //            int fyEndYear = txnDate.Month >= 4
        //                ? txnDate.Year + 1
        //                : txnDate.Year;


        //            model.Particulars =
        //                $"Share Deposit | Member: {member.MemberFullName} | " +
        //                $"Amount: ₹0.00 | Interest: 0% | " +
        //                $"FY: {fyEndYear - 1}-{fyEndYear} | " +
        //                $"Date: {txnDate:dd-MM-yyyy}";
        //        }
        //    }



        //    return View(model);
        //}


        //[HttpGet]
        //public async Task<IActionResult> Create(int? memberId, bool bondAccepted = false)
        //{

        //    if (!memberId.HasValue || memberId.Value <= 0)
        //    {
        //        TempData["Error"] = "Please select a valid member.";
        //        return RedirectToAction("Dashboard", "Members");
        //    }


        //    if (!bondAccepted)
        //    {
        //        TempData["Error"] = "Please read and accept the bond before proceeding.";
        //        return RedirectToAction("Bond", "ShareLedgers", new { memberId = memberId });
        //    }


        //    var member = await _context.Members
        //        .AsNoTracking()
        //        .FirstOrDefaultAsync(m => m.Id == memberId.Value);

        //    if (member == null)
        //    {
        //        TempData["Error"] = "Member not found.";
        //        return RedirectToAction("Dashboard", "Members");
        //    }


        //    ViewBag.Members = new SelectList(
        //        await _context.Members
        //            .OrderBy(m => m.MemberFullName)
        //            .ToListAsync(),
        //        "Id",
        //        "MemberFullName",
        //        memberId
        //    );

        //    ViewBag.ShareStatuses = new SelectList(
        //        Enum.GetValues(typeof(ShareStatus)).Cast<ShareStatus>(),
        //        ShareStatus.Active
        //    );

        //    ViewBag.Member = member;


        //    var model = new ShareLedger
        //    {
        //        MemberId = memberId.Value,
        //        Date = DateTime.Today,
        //        Status = ShareStatus.Active
        //    };


        //    DateTime txnDate = model.Date;
        //    int fyEndYear = txnDate.Month >= 4 ? txnDate.Year + 1 : txnDate.Year;

        //    model.Particulars =
        //        $"Share Deposit | Member: {member.MemberFullName} | " +
        //        $"Amount: ₹0.00 | Interest: 0% | " +
        //        $"FY: {fyEndYear - 1}-{fyEndYear} | " +
        //        $"Date: {txnDate:dd-MM-yyyy}";

        //    return View(model);
        //}





        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(ShareLedger shareLedger)
        //{

        //    ViewBag.Members = new SelectList(await _context.Members
        //        .OrderBy(m => m.MemberFullName)
        //        .ToListAsync(), "Id", "MemberFullName", shareLedger.MemberId);

        //    ViewBag.ShareStatuses = new SelectList(Enum.GetValues(typeof(ShareStatus)).Cast<ShareStatus>());


        //    if (shareLedger.MemberId == null || shareLedger.MemberId <= 0)
        //    {
        //        ModelState.AddModelError(nameof(shareLedger.MemberId), "Member is required.");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        return View(shareLedger);
        //    }

        //    try
        //    {

        //        var last = await _context.ShareLedgers
        //            .Where(x => x.MemberId == shareLedger.MemberId && !x.IsDeleted)
        //            .OrderByDescending(x => x.Date)
        //            .ThenByDescending(x => x.Id)
        //            .FirstOrDefaultAsync();


        //        decimal interest = 0m;

        //        if (shareLedger.Credit > 0 && shareLedger.InterestRateApplied > 0)
        //        {
        //            decimal principal = shareLedger.Credit;           
        //            decimal rate = shareLedger.InterestRateApplied;   

        //            DateTime today = DateTime.Today;

        //            // Financial Year End (31 March)
        //            int fyEndYear = today.Month >= 4 ? today.Year + 1 : today.Year;
        //            DateTime fyEnd = new DateTime(fyEndYear, 3, 31);

        //            int days = (fyEnd - today).Days;
        //            if (days < 0) days = 0;

        //            interest = Math.Round(principal * rate * days / 36500m, 2);

        //            shareLedger.LastComputedInterestAmount = interest;
        //            shareLedger.AccruedInterest = interest;
        //            shareLedger.LastInterestAppliedDate = fyEnd;
        //            shareLedger.LastInterestAppliedFinancialYear = fyEndYear;
        //        }



        //        decimal lastBalance = last?.Balance ?? 0m;
        //        var newBalance = lastBalance - shareLedger.Debit + shareLedger.Credit;
        //        shareLedger.Balance = Math.Round(newBalance, 2);

               
        //        if (string.IsNullOrWhiteSpace(shareLedger.Particulars))
        //        {
        //            var memberName = await _context.Members
        //                .Where(m => m.Id == shareLedger.MemberId)
        //                .Select(m => m.MemberFullName)
        //                .FirstOrDefaultAsync();

        //            DateTime txnDate = shareLedger.Date == default
        //                ? DateTime.Today
        //                : shareLedger.Date;

        //            int fyEndYear = txnDate.Month >= 4 ? txnDate.Year + 1 : txnDate.Year;

        //            string txnType = shareLedger.Credit > 0 ? "Share Deposit" : "Share Withdraw";
        //            decimal amount = shareLedger.Credit > 0 ? shareLedger.Credit : shareLedger.Debit;

        //            shareLedger.Particulars =
        //                $"{txnType} | Member: {memberName} | " +
        //                $"Amount: ₹{amount:0.00} | " +
        //                $"Interest: {shareLedger.InterestRateApplied:0.##}% | " +
        //                $"FY: {fyEndYear - 1}-{fyEndYear} | " +
        //                $"Date: {txnDate:dd-MM-yyyy}";
        //        }



        //        shareLedger.CreatedAt = DateTime.UtcNow;
        //        shareLedger.CreatedBy =
        //           !string.IsNullOrWhiteSpace(User?.Identity?.Name)
        //               ? User.Identity.Name
        //           : "Thrift Society Pvr Ltd";

        //        _context.Add(shareLedger);
        //        await _context.SaveChangesAsync();

        //        TempData["SuccessMessage"] = $" Share ledger entry successfully recorded for member " +
        //                      $"'{shareLedger.Particulars}' on {shareLedger.Date:dd MMM yyyy}. " +
        //                      $"New balance: ₹{shareLedger.Balance:N2}.";

        //        return RedirectToAction(nameof(Details), new { id = shareLedger.Id });
        //    }
        //    catch (Exception ex)
        //    {

        //        ModelState.AddModelError(string.Empty, "Failed to create entry: " + ex.Message);
        //        return View(shareLedger);
        //    }


        //}




        [HttpGet]
        public async Task<IActionResult> PreviewShareInterest(
              int memberId,
             decimal amount,
              DateTime fromDate)
        {
            var member = await _context.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
                return BadRequest("Invalid member");

          
            DateTime fyEnd =
                fromDate.Month <= 3
                    ? new DateTime(fromDate.Year, 3, 31)
                    : new DateTime(fromDate.Year + 1, 3, 31);

            int financialYear = fyEnd.Year;

           
            decimal rate = await _context.MemberShareInterestPolicies
                .Where(x => x.MemberId == memberId
                         && x.FinancialYear == financialYear
                         && x.IsActive)
                .Select(x => (decimal?)x.InterestRate)
                .FirstOrDefaultAsync() ?? 0m;

            int days = (fyEnd.Date - fromDate.Date).Days;
            if (days < 0) days = 0;

            decimal interest =
                Math.Round(amount * rate * days / 36500m, 2);

            return Json(new
            {
                financialYear,
                rate,
                from = fromDate.ToString("dd-MM-yyyy"),
                to = fyEnd.ToString("dd-MM-yyyy"),
                days,
                interest
            });
        }



        [HttpPost]
        public async Task<IActionResult> PostShareInterest(int memberId)
        {
            DateTime today = DateTime.Today;
            int fyEndYear = today.Month >= 4 ? today.Year + 1 : today.Year;
            DateTime fyEnd = new DateTime(fyEndYear, 3, 31);

            bool alreadyPosted = await _context.CompulsoryDepositLedgers.AnyAsync(x =>
                x.MemberId == memberId &&
                x.Source == "ShareInterest" &&
                x.FinancialYear == fyEndYear &&
                !x.IsDeleted);

            if (alreadyPosted)
                return Json(new { success = false, message = "Interest already posted for this FY" });

            var lastShare = await _context.ShareLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .Include(x => x.Member)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (lastShare == null || lastShare.Balance <= 0)
                return Json(new { success = false, message = "No share balance found" });

            decimal principal = lastShare.Balance;
            decimal rate = lastShare.InterestRateApplied;
            int days = (fyEnd - today).Days;
            if (days < 0) days = 0;
            decimal interest = Math.Round(principal * rate * days / 36500m, 2);

            var lastCD = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            decimal lastBalance = lastCD?.Balance ?? 0m;

            var cdEntry = new CompulsoryDepositLedger
            {
                MemberId = memberId,
                Date = fyEnd,
                Deposit = interest,
                Withdraw = 0,
                Balance = lastBalance + interest,
                Particulars = $"Share Interest FY {fyEndYear - 1}-{fyEndYear}",
                Source = "ShareInterest",
                FinancialYear = fyEndYear,
                CreatedBy = User?.Identity?.Name ?? "Admin"
            };

            _context.CompulsoryDepositLedgers.Add(cdEntry);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                memberName = lastShare.Member?.MemberFullName,
                amount = interest,
                financialYear = fyEndYear,
                date = fyEnd.ToString("dd-MM-yyyy"),
                particulars = cdEntry.Particulars
            });
        }


        //[HttpPost]
        //public async Task<IActionResult> PostShareInterest(int memberId)
        //{
        //    DateTime today = DateTime.Today;

        //    // FY calculation (April to March)
        //    int fyEndYear = today.Month >= 4 ? today.Year + 1 : today.Year;
        //    DateTime fyStart = new DateTime(fyEndYear - 1, 4, 1);
        //    DateTime fyEnd = new DateTime(fyEndYear, 3, 31);

        //    // Get all eligible share entries
        //    var shareEntries = await _context.ShareLedgers
        //        .Where(x =>
        //            x.MemberId == memberId &&
        //            !x.IsDeleted &&
        //            x.Status == ShareStatus.Active &&
        //            x.Balance > 0 &&
        //            (x.LastInterestAppliedFinancialYear == null
        //             || x.LastInterestAppliedFinancialYear < fyEndYear))
        //        .Include(x => x.Member)
        //        .ToListAsync();

        //    if (!shareEntries.Any())
        //        return Json(new { success = false, message = "No eligible share entries for interest posting" });

        //    decimal totalInterest = 0m;

        //    foreach (var share in shareEntries)
        //    {
        //        decimal principal = share.Balance;
        //        decimal rate = share.InterestRateApplied;

        //        // 🔥 Interest calculation from deposit date or FY start (whichever is later)
        //        DateTime interestStartDate = share.Date < fyStart ? fyStart : share.Date;

        //        int days = (fyEnd - interestStartDate).Days;
        //        if (days < 0) days = 0;

        //        decimal interest = Math.Round(principal * rate * days / 36500m, 2);

        //        if (interest > 0)
        //        {
        //            share.LastComputedInterestAmount = interest;
        //            share.LastInterestAppliedFinancialYear = fyEndYear;
        //            share.LastInterestAppliedDate = DateTime.Now;

        //            totalInterest += interest;
        //        }
        //    }

        //    if (totalInterest <= 0)
        //        return Json(new { success = false, message = "Calculated interest is zero" });

        //    // Get last CD balance
        //    var lastCD = await _context.CompulsoryDepositLedgers
        //        .Where(x => x.MemberId == memberId && !x.IsDeleted)
        //        .OrderByDescending(x => x.Date)
        //        .ThenByDescending(x => x.Id)
        //        .FirstOrDefaultAsync();

        //    decimal lastBalance = lastCD?.Balance ?? 0m;

        //    var cdEntry = new CompulsoryDepositLedger
        //    {
        //        MemberId = memberId,
        //        Date = fyEnd,
        //        Deposit = totalInterest,
        //        Withdraw = 0,
        //        Balance = lastBalance + totalInterest,
        //        Particulars = $"Share Interest FY {fyEndYear - 1}-{fyEndYear}",
        //        Source = "ShareInterest",
        //        FinancialYear = fyEndYear,
        //        CreatedBy = User?.Identity?.Name ?? "Admin"
        //    };

        //    _context.CompulsoryDepositLedgers.Add(cdEntry);

        //    await _context.SaveChangesAsync();

        //    return Json(new
        //    {
        //        success = true,
        //        memberName = shareEntries.First().Member?.MemberFullName,
        //        amount = totalInterest,
        //        financialYear = fyEndYear,
        //        date = fyEnd.ToString("dd-MM-yyyy"),
        //        particulars = cdEntry.Particulars
        //    });
        //}








        [HttpPost]
        public async Task<IActionResult> WithdrawInterest(int shareLedgerId)
        {
            var ledger = await _context.ShareLedgers
                .Include(s => s.Member)
                .FirstOrDefaultAsync(s => s.Id == shareLedgerId && !s.IsDeleted);

            if (ledger == null || ledger.LastComputedInterestAmount <= 0)
                return Json(new { success = false, message = "Invalid ledger or interest zero" });

            // Get last CD entry balance
            var lastCD = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == ledger.MemberId && !x.IsDeleted)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            decimal lastBalance = lastCD?.Balance ?? 0m;

            var cdEntry = new CompulsoryDepositLedger
            {
                MemberId = ledger.MemberId,
                Date = DateTime.Today,
                Deposit = 0,
                Withdraw = ledger.LastComputedInterestAmount,
                Balance = lastBalance - ledger.LastComputedInterestAmount, // Deduct withdrawn interest
                Particulars = $"Withdraw Share Interest FY {ledger.LastInterestAppliedFinancialYear - 1}-{ledger.LastInterestAppliedFinancialYear}",
                Source = "ShareInterestWithdrawal",
                SourceReferenceId = ledger.Id,
                FinancialYear = ledger.LastInterestAppliedFinancialYear,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = User?.Identity?.Name ?? "System"
            };

            _context.CompulsoryDepositLedgers.Add(cdEntry);

            ledger.AccruedInterest = 0;
            ledger.LastComputedInterestAmount = 0;

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                memberName = ledger.Member?.MemberFullName,
                amount = cdEntry.Withdraw,
                date = cdEntry.Date.ToString("dd-MM-yyyy"),
                particulars = cdEntry.Particulars,
                balance = cdEntry.Balance // Return updated balance
            });
        }






        [HttpGet]
         public async Task<IActionResult> GetLastBalance(int memberId)
         {
            if (memberId <= 0)
                return Json(new { success = false, lastBalance = 0m });

            var last = await _context.ShareLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderByDescending(x => x.Date)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            decimal lastBalance = last?.Balance ?? 0m;
            return Json(new { success = true, lastBalance });
         }



        [HttpGet]
        public async Task<IActionResult> GetMemberDetails(int memberId)
        {
            var member = await _memberService.GetMemberDetailsAsync(memberId);

            if (member == null)
                return Json(new { success = false });

            return Json(new { success = true, member });
        }




        //[HttpGet]
        //public async Task<IActionResult> GetMemberDetails(int memberId)
        //{
        //    var member = await _context.Members
        //        .Where(m => m.Id == memberId)
        //        .Select(m => new
        //        {
        //            m.Id,
        //            m.MemberCode,
        //            m.MemberFullName,
        //            m.MobileNumber,
        //            m.AadharNumber,
        //            m.PanCardNumber,
        //            m.FatherOrHusbandName
        //        })
        //        .FirstOrDefaultAsync();

        //    if (member == null)
        //        return Json(new { success = false });

        //    return Json(new
        //    {
        //        success = true,
        //        member
        //    });
        //}



        [HttpGet]

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ledger = await _context.ShareLedgers.FindAsync(id);
            if (ledger == null) return NotFound();
            ViewBag.ShareStatuses = new SelectList(Enum.GetValues(typeof(ShareStatus)).Cast<ShareStatus>());

            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName", ledger.MemberId);
            ViewBag.Member = await _context.Members
         .FirstOrDefaultAsync(m => m.Id == ledger.MemberId);
            return View(ledger);
        }







        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ShareLedger model)
        {
            if (id != model.Id)
                return NotFound();

            ViewBag.Members = new SelectList(await _context.Members
                .OrderBy(m => m.MemberFullName)
                .ToListAsync(), "Id", "MemberFullName", model.MemberId);

            ViewBag.ShareStatuses = new SelectList(Enum.GetValues(typeof(ShareStatus)).Cast<ShareStatus>());

            if (!ModelState.IsValid)
                return View(model);

            using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                var existing = await _context.ShareLedgers
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (existing == null)
                    return NotFound();

                var previous = await _context.ShareLedgers
                    .Where(x => x.MemberId == model.MemberId && !x.IsDeleted &&
                           (x.Date < model.Date || (x.Date == model.Date && x.Id < model.Id)))
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                decimal prevBalance = previous?.Balance ?? 0m;

                existing.Date = model.Date;
                existing.Debit = model.Debit;
                existing.Credit = model.Credit;
                existing.Status = model.Status;
                existing.InterestRateApplied = model.InterestRateApplied;

                DateTime txnDate = existing.Date;
                int fyEndYear = txnDate.Month >= 4 ? txnDate.Year + 1 : txnDate.Year;
                DateTime fyEnd = new DateTime(fyEndYear, 3, 31);

                decimal interestAmount = 0;

                if (existing.Credit > 0 && existing.InterestRateApplied > 0)
                {
                    int days = Math.Max((fyEnd - txnDate).Days, 0);

                    interestAmount = Math.Round(
                        existing.Credit * existing.InterestRateApplied * days / 36500m, 2);

                    existing.LastComputedInterestAmount = interestAmount;
                    existing.AccruedInterest = interestAmount;
                    existing.LastInterestAppliedDate = fyEnd;
                    existing.LastInterestAppliedFinancialYear = fyEndYear;
                }

                existing.Balance = Math.Round(prevBalance - existing.Debit + existing.Credit, 2);

                await _context.SaveChangesAsync();

                // -------- UPDATE INTEREST POSTING --------

                var posting = await _context.ShareInterestPostings
                    .FirstOrDefaultAsync(x => x.ShareLedgerId == existing.Id);

                if (posting != null)
                {
                    posting.InterestAmount = interestAmount;
                    posting.InterestRate = existing.InterestRateApplied;
                    posting.PostedAt = DateTime.UtcNow;
                }

                // -------- UPDATE CD LEDGER --------

                if (posting != null)
                {
                    var cdEntry = await _context.CompulsoryDepositLedgers
                        .FirstOrDefaultAsync(x => x.SourceReferenceId == posting.Id);

                    if (cdEntry != null)
                    {
                        cdEntry.Deposit = interestAmount;
                        cdEntry.Date = fyEnd;
                        cdEntry.Particulars =
                            $"Share Interest FY {fyEndYear - 1}-{fyEndYear} " +
                            $"@ {existing.InterestRateApplied}% | Interest ₹{interestAmount}";
                    }
                }

                await _context.SaveChangesAsync();

                // -------- RECALCULATE NEXT BALANCES --------

                var nextEntries = await _context.ShareLedgers
                    .Where(x => x.MemberId == existing.MemberId &&
                                x.Date > existing.Date &&
                                !x.IsDeleted)
                    .OrderBy(x => x.Date)
                    .ThenBy(x => x.Id)
                    .ToListAsync();

                decimal runningBalance = existing.Balance;

                foreach (var item in nextEntries)
                {
                    runningBalance = Math.Round(runningBalance - item.Debit + item.Credit, 2);
                    item.Balance = runningBalance;
                }

                await _context.SaveChangesAsync();

                await tx.CommitAsync();


                var memberName = await _context.Members
                          .Where(m => m.Id == existing.MemberId)
                          .Select(m => m.MemberFullName)
                          .FirstOrDefaultAsync();

                await _notificationHelper.AddNotification(
                    "Share Ledger Updated",
                    $"Share ledger entry updated for member {memberName}. New balance: ₹{existing.Balance:N2}.",
                    NotificationType.Info
                );


                TempData["SuccessMessage"] = "Share ledger updated successfully.";

                return RedirectToAction(nameof(Details), new { id = model.Id });
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }







        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var ledger = await _context.ShareLedgers
                .Include(s => s.Member)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (ledger == null) return NotFound();

            return View(ledger);
        }




      
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ledger = await _context.ShareLedgers.FindAsync(id);
            if (ledger != null)
            {
              
                ledger.IsDeleted = true;
                _context.Update(ledger);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Entry deleted (soft).";
            }

            return RedirectToAction(nameof(Index));
        }

      
        public async Task<IActionResult> MemberLedger(int memberId)
        {
            var member = await _context.Members.FindAsync(memberId);
            if (member == null) return NotFound();

            var entries = await _context.ShareLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .ToListAsync();

            ViewBag.Member = member;
            return View("AllMemberShareLedgerView", entries);
        }

        private bool ShareLedgerExists(int id)
        {
            return _context.ShareLedgers.Any(e => e.Id == id);
        }


 

          
            private static (int fyEndYear, DateTime fyStart, DateTime fyEnd) GetFY(DateTime date)
            {
                int fyEndYear = date.Month >= 4 ? date.Year + 1 : date.Year;
                var fyStart = new DateTime(fyEndYear - 1, 4, 1);
                var fyEnd = new DateTime(fyEndYear, 3, 31);
                return (fyEndYear, fyStart, fyEnd);
            }

        
            private static decimal CalculateInterest(decimal principal, decimal annualRatePercent, int days)
            {
                if (principal <= 0 || annualRatePercent <= 0 || days <= 0)
                    return 0m;

                return Math.Round(principal * annualRatePercent * days / 36500m, 2);
            }

        
            private async Task<decimal> GetEffectiveInterestRate(int memberId, int fyEndYear, decimal fallbackRate)
            {
                var policy = await _context.MemberShareInterestPolicies
                    .Where(p => p.MemberId == memberId
                             && p.FinancialYear == fyEndYear
                             && p.IsActive)
                    .FirstOrDefaultAsync();

                return policy?.InterestRate > 0 ? policy.InterestRate : fallbackRate;
            }

           
            [HttpGet]
            public async Task<IActionResult> Create1(int? memberId)
            {
                await PopulateViewBag(memberId);

                var model = new ShareLedger
                {
                    Date = DateTime.Today,
                    Status = ShareStatus.Active,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = User?.Identity?.Name ?? "Admin"

                };

                if (memberId.HasValue && memberId.Value > 0)
                {
                    var member = await _context.Members
                        .AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Id == memberId.Value);

                    ViewBag.Member = member;

                    if (member != null)
                    {
                        model.MemberId = memberId.Value;

                       
                        var (fyEndYear, _, _) = GetFY(model.Date);
                        model.Particulars =
                            $"Share Deposit | Member: {member.MemberFullName} | " +
                            $"FY: {fyEndYear - 1}-{fyEndYear} | " +
                            $"Date: {model.Date:dd-MM-yyyy}";

                      
                        var lastEntry = await _context.ShareLedgers
                            .Where(x => x.MemberId == memberId.Value && !x.IsDeleted)
                            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                            .FirstOrDefaultAsync();

                        ViewBag.LastBalance = lastEntry?.Balance ?? 0m;

                       
                        var (fy, _, _) = GetFY(DateTime.Today);
                        var rate = await GetEffectiveInterestRate(memberId.Value, fy, 0m);
                        ViewBag.SuggestedRate = rate;
                    }
                }

                return View(model);
            }

           
            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Create1(ShareLedger shareLedger)
            {
                await PopulateViewBag(shareLedger.MemberId);

              
                if (shareLedger.MemberId == null || shareLedger.MemberId <= 0)
                    ModelState.AddModelError(nameof(shareLedger.MemberId), "Member select karna zaroori hai.");

                if (shareLedger.Credit <= 0 && shareLedger.Debit <= 0)
                    ModelState.AddModelError("", "Deposit ya Withdraw mein se ek amount daalni hogi.");

                if (shareLedger.Credit > 0 && shareLedger.Debit > 0)
                    ModelState.AddModelError("", "Ek time mein sirf Deposit ya Withdraw karo, dono nahi.");

                if (!ModelState.IsValid)
                    return View(shareLedger);

               
                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                  
                    var lastShare = await _context.ShareLedgers
                        .Where(x => x.MemberId == shareLedger.MemberId && !x.IsDeleted)
                        .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                        .FirstOrDefaultAsync();

                    decimal lastShareBalance = lastShare?.Balance ?? 0m;
                    shareLedger.Balance = Math.Round(lastShareBalance + shareLedger.Credit - shareLedger.Debit, 2);

                  
                    DateTime txnDate = shareLedger.Date == default ? DateTime.Today : shareLedger.Date;
                    var (fyEndYear, fyStart, fyEnd) = GetFY(txnDate);

                   
                    decimal interestAmount = 0m;
                    decimal effectiveRate = 0m;

                    if (shareLedger.Credit > 0 && shareLedger.InterestRateApplied > 0)
                    {
                        effectiveRate = await GetEffectiveInterestRate(
                            shareLedger.MemberId, fyEndYear, shareLedger.InterestRateApplied);

                       
                        int days = (fyEnd - txnDate).Days;
                        if (days < 0) days = 0;

                        interestAmount = CalculateInterest(shareLedger.Credit, effectiveRate, days);

                      
                        shareLedger.InterestRateApplied = effectiveRate;
                        shareLedger.LastComputedInterestAmount = interestAmount;
                        shareLedger.AccruedInterest = interestAmount;
                        shareLedger.LastInterestAppliedDate = fyEnd;
                        shareLedger.LastInterestAppliedFinancialYear = fyEndYear;
                    }

                   
                    if (string.IsNullOrWhiteSpace(shareLedger.Particulars))
                    {
                        var memberName = await _context.Members
                            .Where(m => m.Id == shareLedger.MemberId)
                            .Select(m => m.MemberFullName)
                            .FirstOrDefaultAsync();

                        string txnType = shareLedger.Credit > 0 ? "Share Deposit" : "Share Withdraw";
                        decimal amount = shareLedger.Credit > 0 ? shareLedger.Credit : shareLedger.Debit;

                        shareLedger.Particulars =
                            $"{txnType} | Member: {memberName} | " +
                            $"Amount: ₹{amount:0.00} | " +
                            $"Interest: {effectiveRate:0.##}% @ {interestAmount:0.00} | " +
                            $"FY: {fyEndYear - 1}-{fyEndYear} | " +
                            $"Date: {txnDate:dd-MM-yyyy}";
                    }

                    shareLedger.CreatedAt = DateTime.UtcNow;
                    shareLedger.CreatedBy = User?.Identity?.Name ?? "Admin";

                  
                    _context.ShareLedgers.Add(shareLedger);
                    await _context.SaveChangesAsync(); // ID generate hogi yahan
              
                //NotificationInsert
                 var memberNameForNotification = await _context.Members
                             .Where(m => m.Id == shareLedger.MemberId)
                             .Select(m => m.MemberFullName)
                             .FirstOrDefaultAsync();

                 if (shareLedger.Credit > 0)
                 {
                    await _notificationHelper.AddNotification(
                        "Share Deposit",
                        $"Member {memberNameForNotification} ne ₹{shareLedger.Credit:N2} share deposit kiya.",
                        NotificationType.Success
                    );
                 }

                 if (shareLedger.Debit > 0)
                 {
                    await _notificationHelper.AddNotification(
                        "Share Withdraw",
                        $"Member {memberNameForNotification} ne ₹{shareLedger.Debit:N2} share withdraw kiya.",
                        NotificationType.Warning
                    );
                 }



                if (interestAmount > 0)
                    {
                       
                        bool alreadyPosted = await _context.ShareInterestPostings.AnyAsync(p =>
                            p.MemberId == shareLedger.MemberId &&
                            p.FinancialYear == fyEndYear &&
                            p.ShareLedgerId == shareLedger.Id);

                        if (!alreadyPosted)
                        {
                           
                            var posting = new ShareInterestPosting
                            {
                                MemberId = shareLedger.MemberId,
                                ShareLedgerId = shareLedger.Id,
                                FinancialYear = fyEndYear,
                                InterestRate = effectiveRate,
                                InterestAmount = interestAmount,
                                PostedTo = "CompulsoryDeposit",
                                PostedAt = DateTime.UtcNow,
                                CreatedBy = User?.Identity?.Name ?? "Admin"
                            };
                            _context.ShareInterestPostings.Add(posting);
                             await _context.SaveChangesAsync();

                              await _notificationHelper.AddNotification(
                               "Share Interest Posted",
                                $"Interest of ₹{interestAmount:N2} has been posted to the Compulsory Deposit of member {memberNameForNotification} for the financial year {fyEndYear - 1}-{fyEndYear}.",
                                NotificationType.Info
                                    );

                        var lastCD = await _context.CompulsoryDepositLedgers
                                .Where(x => x.MemberId == shareLedger.MemberId && !x.IsDeleted)
                                .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                                .FirstOrDefaultAsync();

                            decimal lastCDBalance = lastCD?.Balance ?? 0m;

                           
                            var cdEntry = new CompulsoryDepositLedger
                            {
                                MemberId = shareLedger.MemberId,
                                Date = fyEnd,   // FY ke end date pe post karo (31 March)
                                Deposit = interestAmount,
                                Withdraw = 0m,
                                Balance = Math.Round(lastCDBalance + interestAmount, 2),
                                Particulars = $"Share Interest FY {fyEndYear - 1}-{fyEndYear} " +
                                                    $"@ {effectiveRate:0.##}% | " +
                                                    $"Principal: ₹{shareLedger.Credit:N2} | " +
                                                    $"Days: {(fyEnd - txnDate).Days} | " +
                                                    $"Interest: ₹{interestAmount:N2}",
                                Source = "ShareInterest",
                                SourceReferenceId = posting.Id,
                                FinancialYear = fyEndYear,
                                CreatedAt = DateTime.UtcNow,
                                CreatedBy = User?.Identity?.Name ?? "Admin"
                            };
                            _context.CompulsoryDepositLedgers.Add(cdEntry);

                            //  ShareInterestAccrual update/insert karo
                            var accrual = await _context.ShareInterestAccruals
                                .FirstOrDefaultAsync(a =>
                                    a.MemberId == shareLedger.MemberId &&
                                    a.FinancialYear == fyEndYear);

                            if (accrual == null)
                            {
                                _context.ShareInterestAccruals.Add(new ShareInterestAccrual
                                {
                                    MemberId = shareLedger.MemberId,
                                    ShareLedgerId = shareLedger.Id,
                                    FinancialYear = fyEndYear,
                                    AccruedAmount = interestAmount,
                                    UpdatedAt = DateTime.UtcNow
                                });
                            }
                            else
                            {
                                // Already kuch accrued tha toh add karo
                                accrual.AccruedAmount += interestAmount;
                                accrual.UpdatedAt = DateTime.UtcNow;
                                accrual.ShareLedgerId = shareLedger.Id;
                            }

                            await _context.SaveChangesAsync();
                        }
                    }

                  
                    await transaction.CommitAsync();

                await _notificationHelper.AddNotification(
        "Share Ledger Entry",
        $"Share ledger entry for member {memberNameForNotification} has been successfully saved. Current balance: ₹{shareLedger.Balance:N2}.",
        NotificationType.Success
    );
                TempData["SuccessMessage"] =
                        $"Share entry successfully saved! " +
                        $"Balance: ₹{shareLedger.Balance:N2}" +
                        (interestAmount > 0
                            ? $" | Interest ₹{interestAmount:N2} posted to CD for FY {fyEndYear - 1}-{fyEndYear}"
                            : "");

                    return RedirectToAction(nameof(Details), new { id = shareLedger.Id });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    ModelState.AddModelError("", "An error occurred while saving the entry: " + ex.Message);
                    return View(shareLedger);
                }
            }

          
            [HttpGet]
            public async Task<IActionResult> GetLastShareBalance(int memberId)
            {
                var last = await _context.ShareLedgers
                    .Where(x => x.MemberId == memberId && !x.IsDeleted)
                    .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                return Json(new { success = true, lastBalance = last?.Balance ?? 0m });
            }

           
            [HttpGet]
            public IActionResult PreviewInterest(decimal amount, decimal rate, string date)
            {
                if (!DateTime.TryParse(date, out DateTime txnDate))
                    txnDate = DateTime.Today;

                var (fyEndYear, fyStart, fyEnd) = GetFY(txnDate);
                int days = Math.Max(0, (fyEnd - txnDate).Days);
                decimal interest = CalculateInterest(amount, rate, days);

                return Json(new
                {
                    success = true,
                    interest = interest,
                    days = days,
                    fyEndYear = fyEndYear,
                    fyLabel = $"{fyEndYear - 1}-{fyEndYear}",
                    fyEnd = fyEnd.ToString("dd MMM yyyy"),
                    formula = $"₹{amount:N2} × {rate}% × {days} days ÷ 365 = ₹{interest:N2}"
                });
            }

           
            [HttpPost]
            public async Task<IActionResult> PostInterestToCD(int memberId, int? fyEndYear)
            {
                int targetFY = fyEndYear ?? GetFY(DateTime.Today).fyEndYear;

                
                bool alreadyPosted = await _context.CompulsoryDepositLedgers.AnyAsync(x =>
                    x.MemberId == memberId &&
                    x.Source == "ShareInterest" &&
                    x.FinancialYear == targetFY &&
                    !x.IsDeleted);

                 if (alreadyPosted)
                    return Json(new { success = false, message = $"Interest for FY {targetFY - 1}-{targetFY} has already been posted." });
         
            var lastShare = await _context.ShareLedgers
                    .Where(x => x.MemberId == memberId && !x.IsDeleted)
                    .Include(x => x.Member)
                    .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                if (lastShare == null || lastShare.Balance <= 0)
                    return Json(new { success = false, message = "No share balance found." });

                decimal rate = await GetEffectiveInterestRate(memberId, targetFY, lastShare.InterestRateApplied);
                if (rate <= 0)
                    return Json(new { success = false, message = "Interest rate set nahi hai." });

                var fyEnd = new DateTime(targetFY, 3, 31);
                var fyStart = new DateTime(targetFY - 1, 4, 1);

               
                int days = (fyEnd - fyStart).Days; // 365 ya 366
                decimal interest = CalculateInterest(lastShare.Balance, rate, days);

                await using var tx = await _context.Database.BeginTransactionAsync();
                try
                {
                    var posting = new ShareInterestPosting
                    {
                        MemberId = memberId,
                        ShareLedgerId = lastShare.Id,
                        FinancialYear = targetFY,
                        InterestRate = rate,
                        InterestAmount = interest,
                        PostedTo = "CompulsoryDeposit",
                        PostedAt = DateTime.UtcNow,
                        CreatedBy = User?.Identity?.Name ?? "Admin"
                    };
                    _context.ShareInterestPostings.Add(posting);
                    await _context.SaveChangesAsync();

                    var lastCD = await _context.CompulsoryDepositLedgers
                        .Where(x => x.MemberId == memberId && !x.IsDeleted)
                        .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id)
                        .FirstOrDefaultAsync();

                    decimal lastCDBalance = lastCD?.Balance ?? 0m;

                    _context.CompulsoryDepositLedgers.Add(new CompulsoryDepositLedger
                    {
                        MemberId = memberId,
                        Date = fyEnd,
                        Deposit = interest,
                        Withdraw = 0m,
                        Balance = Math.Round(lastCDBalance + interest, 2),
                        Particulars = $"Share Interest FY {targetFY - 1}-{targetFY} @ {rate:0.##}% | " +
                                            $"Balance: ₹{lastShare.Balance:N2} | Interest: ₹{interest:N2}",
                        Source = "ShareInterest",
                        SourceReferenceId = posting.Id,
                        FinancialYear = targetFY,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = User?.Identity?.Name ?? "Admin"
                    });

                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();

                    return Json(new
                    {
                        success = true,
                        memberName = lastShare.Member?.MemberFullName,
                        amount = interest,
                        rate = rate,
                        fyLabel = $"{targetFY - 1}-{targetFY}",
                        date = fyEnd.ToString("dd MMM yyyy"),
                        newCDBalance = lastCDBalance + interest
                    });
                }
                catch (Exception ex)
                {
                    await tx.RollbackAsync();
                    return Json(new { success = false, message = "Error: " + ex.Message });
                }
            }

           
            private async Task PopulateViewBag(int? selectedMemberId)
            {
                ViewBag.Members = new SelectList(
                    await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(),
                    "Id", "MemberFullName", selectedMemberId);

                ViewBag.ShareStatuses = new SelectList(
                    Enum.GetValues(typeof(ShareStatus)).Cast<ShareStatus>(),
                    selectedValue: ShareStatus.Active);
            }




      





        [HttpGet]
        public async Task<IActionResult> ShareLedger(
            int page = 1, int pageSize = 20,
            string? search = null, string? status = null,
            string? fromDate = null, string? toDate = null,
            string? sortBy = "Date", string? sortDir = "desc")
        {
            var query = _context.ShareLedgers
                .Where(s => !s.IsDeleted)
                .Include(s => s.Member)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(s =>
                    s.Member!.MemberFullName.Contains(search) ||
                    s.Member.MemberCode!.Contains(search) ||
                    (s.Particulars != null && s.Particulars.Contains(search)));

         
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ShareStatus>(status, out var st))
                query = query.Where(s => s.Status == st);

          
            if (DateTime.TryParse(fromDate, out var fd))
                query = query.Where(s => s.Date >= fd);
            if (DateTime.TryParse(toDate, out var td))
                query = query.Where(s => s.Date <= td.AddDays(1));

           
            query = (sortBy?.ToLower(), sortDir?.ToLower()) switch
            {
                ("date", "asc") => query.OrderBy(s => s.Date),
                ("date", _) => query.OrderByDescending(s => s.Date),
                ("credit", "asc") => query.OrderBy(s => s.Credit),
                ("credit", _) => query.OrderByDescending(s => s.Credit),
                ("balance", "asc") => query.OrderBy(s => s.Balance),
                ("balance", _) => query.OrderByDescending(s => s.Balance),
                ("member", _) => query.OrderBy(s => s.Member!.MemberFullName),
                _ => query.OrderByDescending(s => s.Date)
            };

            
            var all = await query.ToListAsync();
            ViewBag.TotalCredit = all.Sum(s => s.Credit);
            ViewBag.TotalDebit = all.Sum(s => s.Debit);
            ViewBag.TotalBalance = all.Sum(s => s.Balance);
            ViewBag.TotalAccrued = all.Sum(s => s.AccruedInterest);
            ViewBag.TotalCount = all.Count;
            ViewBag.ActiveCount = all.Count(s => s.Status == ShareStatus.Active);
            ViewBag.MaturedCount = all.Count(s => s.Status == ShareStatus.Matured);
            ViewBag.ClosedCount = all.Count(s => s.Status == ShareStatus.Closed);

            
            var pagedList = all
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling(all.Count / (double)pageSize);
            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            return View(pagedList);
        }


      
        [HttpGet]
        public async Task<IActionResult> CDLedger(
            int page = 1, int pageSize = 20,
            string? search = null, int? financialYear = null,
            string? fromDate = null, string? toDate = null,
            string? sortBy = "Date", string? sortDir = "desc")
        {
            var query = _context.CompulsoryDepositLedgers
                .Where(c => !c.IsDeleted)
                .Include(c => c.Member)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c =>
                    c.Member!.MemberFullName.Contains(search) ||
                    c.Member.MemberCode!.Contains(search) ||
                    (c.Particulars != null && c.Particulars.Contains(search)));

            if (financialYear.HasValue)
                query = query.Where(c => c.FinancialYear == financialYear);

            if (DateTime.TryParse(fromDate, out var fd))
                query = query.Where(c => c.Date >= fd);
            if (DateTime.TryParse(toDate, out var td))
                query = query.Where(c => c.Date <= td.AddDays(1));

            query = (sortBy?.ToLower(), sortDir?.ToLower()) switch
            {
                ("date", "asc") => query.OrderBy(c => c.Date),
                ("date", _) => query.OrderByDescending(c => c.Date),
                ("deposit", "asc") => query.OrderBy(c => c.Deposit),
                ("deposit", _) => query.OrderByDescending(c => c.Deposit),
                ("balance", _) => query.OrderByDescending(c => c.Balance),
                ("member", _) => query.OrderBy(c => c.Member!.MemberFullName),
                _ => query.OrderByDescending(c => c.Date)
            };

            var all = await query.ToListAsync();
            ViewBag.TotalDeposit = all.Sum(c => c.Deposit);
            ViewBag.TotalWithdraw = all.Sum(c => c.Withdraw);
            ViewBag.TotalBalance = all.Sum(c => c.Balance);
            ViewBag.TotalCount = all.Count;
            ViewBag.UniqueMembers = all.Where(c => c.MemberId.HasValue).Select(c => c.MemberId).Distinct().Count();

                
            ViewBag.FinancialYears = all
                .Where(c => c.FinancialYear.HasValue)
                .Select(c => c.FinancialYear!.Value)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            var pagedList = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling(all.Count / (double)pageSize);
            ViewBag.Search = search;
            ViewBag.FinancialYear = financialYear;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            return View(pagedList);
        }


       
        [HttpGet]
        public async Task<IActionResult> ODLedger(
            int page = 1, int pageSize = 20,
            string? search = null,
            string? fromDate = null, string? toDate = null,
            string? sortBy = "Date", string? sortDir = "desc")
        {
            var query = _context.OtherDepositLedgers
                .Where(o => !o.IsDeleted)
                .Include(o => o.Member)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(o =>
                    o.Member!.MemberFullName.Contains(search) ||
                    o.Member.MemberCode!.Contains(search) ||
                    (o.Particulars != null && o.Particulars.Contains(search)));

            if (DateTime.TryParse(fromDate, out var fd))
                query = query.Where(o => o.Date >= fd);
            if (DateTime.TryParse(toDate, out var td))
                query = query.Where(o => o.Date <= td.AddDays(1));

            query = (sortBy?.ToLower(), sortDir?.ToLower()) switch
            {
                ("date", "asc") => query.OrderBy(o => o.Date),
                ("date", _) => query.OrderByDescending(o => o.Date),
                ("deposit", "asc") => query.OrderBy(o => o.Deposit),
                ("deposit", _) => query.OrderByDescending(o => o.Deposit),
                ("balance", _) => query.OrderByDescending(o => o.Balance),
                ("member", _) => query.OrderBy(o => o.Member!.MemberFullName),
                _ => query.OrderByDescending(o => o.Date)
            };

            var all = await query.ToListAsync();
            ViewBag.TotalDeposit = all.Sum(o => o.Deposit);
            ViewBag.TotalWithdraw = all.Sum(o => o.Withdraw);
            ViewBag.TotalBalance = all.Sum(o => o.Balance);
            ViewBag.TotalCount = all.Count;
            ViewBag.UniqueMembers = all.Where(o => o.MemberId.HasValue).Select(o => o.MemberId).Distinct().Count();

            var pagedList = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling(all.Count / (double)pageSize);
            ViewBag.Search = search;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.SortBy = sortBy;
            ViewBag.SortDir = sortDir;

            return View(pagedList);
        }


     
        [HttpGet]
        public async Task<IActionResult> InterestBatch()
        {
            var batches = await _context.ShareInterestBatches
                .OrderByDescending(b => b.RunAt)
                .ToListAsync();

            var postings = await _context.ShareInterestPostings.ToListAsync();
            var accruals = await _context.ShareInterestAccruals.ToListAsync();

            // FY breakdown for postings
            var fyBreakdown = postings
                .GroupBy(p => p.FinancialYear)
                .Select(g => new
                {
                    FY = g.Key,
                    TotalAmount = g.Sum(x => x.InterestAmount),
                    MemberCount = g.Select(x => x.MemberId).Distinct().Count(),
                    PostingsCount = g.Count()
                })
                .OrderByDescending(x => x.FY)
                .ToList();

            ViewBag.TotalBatchRuns = batches.Count;
            ViewBag.TotalPostings = postings.Count;
            ViewBag.TotalInterestPosted = postings.Sum(p => p.InterestAmount);
            ViewBag.TotalAccrued = accruals.Sum(a => a.AccruedAmount);
            ViewBag.FYBreakdown = fyBreakdown;
            ViewBag.Postings = postings
                .OrderByDescending(p => p.PostedAt)
                .Take(20)
                .ToList();

            return View(batches);
        }















    }
}




