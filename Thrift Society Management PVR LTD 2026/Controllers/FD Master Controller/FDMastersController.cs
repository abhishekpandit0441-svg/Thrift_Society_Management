using DinkToPdf;
using DinkToPdf.Contracts;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

using TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model.TransactionType;
using Thrift_Society_Management_PVR_LTD_2026.Helpers;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class FDMastersController : Controller
    {
        private readonly ApplicationDbContext _context;      
        private readonly FDService _fdService;
        private readonly IConverter _converter;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly ITempDataProvider _tempDataProvider;
        private readonly ViewRenderService _viewRenderService;
        private readonly NotificationHelper _notificationHelper;



        public FDMastersController(ApplicationDbContext context, FDService fdService, IConverter converter, 
            ICompositeViewEngine viewEngine, ITempDataProvider tempDataProvider, ViewRenderService viewRenderService, NotificationHelper notificationHelper)
        {
            _viewEngine = viewEngine;
            _tempDataProvider = tempDataProvider;
            _context = context;
            _fdService = fdService;
            _converter = converter;
            _viewRenderService = viewRenderService;
            _notificationHelper = notificationHelper;
        }


        //public async Task<IActionResult> Index(string? q, string? status, DateTime? fromDate, DateTime? toDate)
        //{
        //    await CheckFDMaturity(); 


        //    var query = _context.FDMasters
        //                .Include(f => f.Member)
        //                .AsQueryable();


        //    if (!string.IsNullOrWhiteSpace(q))
        //    {
        //        var search = q.Trim();
        //        query = query.Where(f =>
        //            (f.Member != null && f.Member.MemberFullName.Contains(search)) ||
        //            (f.Member != null && f.Member.MemberCode.Contains(search)) ||
        //            f.FDNumber.Contains(search));
        //    }


        //    if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<FDStatus>(status, true, out var parsedStatus))
        //    {
        //        query = query.Where(f => f.Status == parsedStatus);
        //    }


        //    if (fromDate.HasValue)
        //    {
        //        var start = fromDate.Value.Date;
        //        query = query.Where(f => f.StartDate >= start);
        //    }

        //    if (toDate.HasValue)
        //    {
        //        var end = toDate.Value.Date.AddDays(1).AddTicks(-1);
        //        query = query.Where(f => f.StartDate <= end);
        //    }


        //    ViewBag.Q = q;
        //    ViewBag.Status = status;
        //    ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        //    ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        //    ViewBag.Statuses = Enum.GetValues(typeof(FDStatus))
        //                           .Cast<FDStatus>()
        //                           .Select(s => new SelectListItem { Value = s.ToString(), Text = s.ToString() })
        //                           .ToList();

        //    var list = await query.OrderByDescending(f => f.StartDate).ToListAsync();
        //    return View(list);
        //}

        public async Task<IActionResult> Index(
                                   int? memberId,
                                   string? q,
                                   string? status,
                                   DateTime? fromDate,
                                   DateTime? toDate)
        {
            await CheckFDMaturity();

            var query = _context.FDMasters
                                .Include(f => f.Member)
                                .AsQueryable();

           
            if (memberId.HasValue && memberId.Value > 0)
            {
                query = query.Where(f => f.MemberId == memberId.Value);
            }

         
            if (!string.IsNullOrWhiteSpace(q))
            {
                var search = q.Trim();
                query = query.Where(f =>
                    (f.Member != null && f.Member.MemberFullName.Contains(search)) ||
                    (f.Member != null && f.Member.MemberCode.Contains(search)) ||
                    f.FDNumber.Contains(search));
            }

           
            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<FDStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(f => f.Status == parsedStatus);
            }

          
            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;
                query = query.Where(f => f.StartDate >= start);
            }

            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(f => f.StartDate <= end);
            }

          
            ViewBag.MemberId = memberId;
            ViewBag.Q = q;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            ViewBag.Statuses = Enum.GetValues(typeof(FDStatus))
                                   .Cast<FDStatus>()
                                   .Select(s => new SelectListItem
                                   {
                                       Value = s.ToString(),
                                       Text = s.ToString()
                                   })
                                   .ToList();

            var list = await query
                .OrderByDescending(f => f.StartDate)
                .ToListAsync();

            return View(list);
        }







        public async Task<IActionResult> RunMaturityCheck()
        {
            await CheckFDMaturity(); 
            TempData["Success"] = "FD Maturity check completed successfully!";
            return RedirectToAction("Index");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunFDMaturity(int fdId)
        {
            var fd = await _context.FDMasters
                .Include(x => x.Ledgers)
                .FirstOrDefaultAsync(x => x.Id == fdId);

            if (fd == null)
            {
                TempData["Error"] = "FD not found.";
                return RedirectToAction("Details", new { id = fdId });
            }

            if (fd.Status != FDStatus.Active)
            {
                TempData["Error"] = "Only active FDs can be updated.";
                return RedirectToAction("Details", new { id = fdId });
            }

           
            fd.Status = FDStatus.Matured;
            fd.MaturityAmount = CalculateMaturity(fd);

           
            if (fd.IsAutoRenewal)
            {
                AutoRenewFD(fd);
            }

            fd.UpdatedAt = DateTime.Now;

           
            var ledger = new FDLedger
            {
                FDMasterId = fd.Id,
                EntryDate = DateTime.Now,
                CreditAmount = 0,
                DebitAmount = fd.MaturityAmount ?? 0,
                BalanceBefore = fd.CurrentBalance ?? fd.PrincipalAmount,
                BalanceAfter = fd.CurrentBalance ?? fd.PrincipalAmount,
                Remarks = "FD Maturity Updated",
                CreatedAt = DateTime.Now,
                TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model.TransactionType.Adjustment

            };


            _context.FDLedgers.Add(ledger);
            _context.FDMasters.Update(fd);
            await _context.SaveChangesAsync();

            TempData["Success"] = "FD updated successfully!";
            return RedirectToAction("Details", new { id = fd.Id });
        }




        private async Task CheckFDMaturity()
        {
            var fds = await _context.FDMasters
                        .Where(x => x.Status == FDStatus.Active &&
                                    x.MaturityDate <= DateTime.Today)
                        .ToListAsync();

            foreach (var fd in fds)
            {
                
                fd.Status = FDStatus.Matured;

             
                fd.MaturityAmount = CalculateMaturity(fd);

            
                if (fd.IsAutoRenewal)
                {
                    AutoRenewFD(fd);
                }

                fd.UpdatedAt = DateTime.Now;
                _context.FDMasters.Update(fd);
            }

            await _context.SaveChangesAsync();
        }








        private decimal CalculateMaturity(FDMaster fd)
        {
            decimal P = fd.PrincipalAmount;
            decimal R = fd.InterestRate / 100;
            int months = fd.TenureMonths;

            if (fd.InterestCalculation == InterestCalculationType.Simple)
            {
                decimal interest = P * R * (months / 12m);
                return P + interest;
            }

          
            int n = (int)fd.InterestFrequency;
            double amount = (double)P *
                            Math.Pow(1 + (double)R / n, (months / n));

            return (decimal)Math.Round(amount, 2);
        }








        private void AutoRenewFD(FDMaster fd)
        {
            int newTenure = fd.AutoRenewalTermMonths ?? fd.TenureMonths;

            fd.Status = FDStatus.Active;
            fd.StartDate = DateTime.Today;
            fd.TenureMonths = newTenure;
            fd.MaturityDate = fd.StartDate.AddMonths(newTenure);

            fd.PrincipalAmount = fd.MaturityAmount ?? fd.PrincipalAmount;
            fd.AccruedInterest = 0;
            fd.MaturityAmount = 0;
            fd.LastInterestAppliedDate = fd.StartDate;
        }







        public async Task<IActionResult> PrematureClose(int id)
        {
            var fd = await _context.FDMasters.FindAsync(id);
            if (fd == null) return NotFound();

            if (fd.Status == FDStatus.Closed)
                return BadRequest("FD already closed.");

            decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 1;
            decimal penalty = fd.PrincipalAmount * penaltyPercent / 100;

            decimal finalPayout = fd.PrincipalAmount - penalty;

            fd.Status = FDStatus.Closed;
            fd.UpdatedAt = DateTime.Now;

          

            await _context.SaveChangesAsync();

            TempData["Success"] = "FD Closed Successfully. Payout: ₹" + finalPayout;
            return RedirectToAction("Details", new { id });
        }







        //public async Task<IActionResult> Details(int? id)
        //{
        //    if (id == null)
        //    {
        //        return NotFound();
        //    }

        //    var fDMaster = await _context.FDMasters
        //        .Include(f => f.Member)
        //        .FirstOrDefaultAsync(m => m.Id == id);
        //    if (fDMaster == null)
        //    {
        //        return NotFound();
        //    }

        //    return View(fDMaster);
        //}



        public async Task<IActionResult> Details(int id)
        {
            var fd = await _context.FDMasters
                .Include(x => x.Member)
                .Include(x => x.Ledgers.OrderBy(l => l.EntryDate))
                .FirstOrDefaultAsync(x => x.Id == id);

            if (fd == null)
                return NotFound();

            return View(fd);
        }





        public async Task<IActionResult> Ledger(int id)
        {
            var fd = await _context.FDMasters
                .Include(f => f.Member)
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (fd == null) return NotFound();

            var ledgers = await _context.FDLedgers
                .Where(l => l.FDMasterId == id)
                .OrderByDescending(l => l.EntryDate)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.FD = fd;
            return View(ledgers);
        }




        [HttpGet]
        public async Task<IActionResult> LedgerByNumber(string fdNumber)
        {
            if (string.IsNullOrWhiteSpace(fdNumber))
            {
                TempData["Error"] = "Please provide an FD number.";
                return RedirectToAction(nameof(Index));
            }

           
            fdNumber = fdNumber.Trim().ToUpperInvariant();

            var fd = await _context.FDMasters
                                   .Include(f => f.Member)
                                   .AsNoTracking()
                                   .FirstOrDefaultAsync(f => (f.FDNumber ?? "").ToUpper() == fdNumber);

            if (fd == null)
            {
                TempData["Error"] = $"FD not found: {fdNumber}";
                return RedirectToAction(nameof(Index));
            }

            var ledgers = await _context.FDLedgers
                                        .Where(l => l.FDMasterId == fd.Id)
                                        .OrderByDescending(l => l.EntryDate)
                                        .AsNoTracking()
                                        .ToListAsync();

            ViewBag.FD = fd;
            return View("Ledger", ledgers);
        }






        [HttpGet]
        public async Task<IActionResult> Create(int fdRequestId)
        {
            var fdRequest = await _context.FDRequest
                .Include(x => x.Member)
                .Include(f => f.CreatedByLeader)
                .FirstOrDefaultAsync(x => x.Id == fdRequestId);

            if (fdRequest == null)
                return NotFound();

           
            bool exists = await _context.FDMasters
                .AnyAsync(x => x.FDRequestId == fdRequest.Id);

            if (exists)
            {
                TempData["warning"] = "FD already created for this request";
                return RedirectToAction("Details", "FDRequest", new { id = fdRequestId });
            }

            
            string fdNumber = "FD-" + DateTime.Now.ToString("yyyyMMdd") + "-" +
                              Guid.NewGuid().ToString("N").Substring(0, 6).ToUpper();

            ViewBag.FDNumber = fdNumber;

            var model = new FDMaster
            {
                FDNumber = fdNumber,

                FDRequestId = fdRequest.Id,
                FDRequest = fdRequest,

                MemberId = fdRequest.MemberId,
                Member = fdRequest.Member,

               
                PrincipalAmount = fdRequest.Amount,
                InitialPrincipalAmount = fdRequest.Amount,
                CurrentBalance = fdRequest.Amount,

                TenureMonths = fdRequest.TenureMonths,
                InterestRate = fdRequest.InterestRate,
                InterestCalculation = fdRequest.InterestCalculation == 0 ? null : fdRequest.InterestCalculation,
                InterestFrequency = fdRequest.InterestFrequency == 0 ? null : fdRequest.InterestFrequency,


                StartDate = DateTime.Today,
                MaturityDate = DateTime.Today.AddMonths(fdRequest.TenureMonths),

                Status = FDStatus.Active
            };

            model.Member = fdRequest.Member;

            ViewData["MemberId"] = new SelectList(
                _context.Members,
                "Id",
                "MemberFullName",
                model.MemberId
            );
          
            ViewData["RequestedLeaderId"] = new SelectList(
                _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
                "Id", "LeaderName"
            );

            return View(model);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FDMaster fDMaster)
        {
            ModelState.Remove(nameof(FDMaster.MaturityAmount));
            ModelState.Remove(nameof(FDMaster.InitialPrincipalAmount));

            if (!string.IsNullOrEmpty(Request.Form["MaturityAmount"]))
            {
                var maturityClean = Request.Form["MaturityAmount"]
                    .ToString()
                    .Replace("₹", "")
                    .Replace(",", "")
                    .Trim();

                fDMaster.MaturityAmount = decimal.Parse(maturityClean);
            }

            if (!string.IsNullOrEmpty(Request.Form["InitialPrincipalAmount"]))
            {
                var principalClean = Request.Form["InitialPrincipalAmount"]
                    .ToString()
                    .Replace("₹", "")
                    .Replace(",", "")
                    .Trim();

                fDMaster.InitialPrincipalAmount = decimal.Parse(principalClean);
            }




            if (!ModelState.IsValid)
            {
                if (fDMaster.MemberId > 0)
                {
                    fDMaster.Member = await _context.Members.FindAsync(fDMaster.MemberId);
                }

                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", fDMaster.MemberId);
                
                ViewData["RequestedLeaderId"] = new SelectList(
                    _context.SocietyLeaders.Where(l => l.IsActive && !l.IsDeleted),
                    "Id", "LeaderName"
                );

                return View(fDMaster);
            }

            fDMaster.InitialPrincipalAmount = fDMaster.PrincipalAmount;
            fDMaster.CurrentBalance = fDMaster.PrincipalAmount;

            fDMaster.LastInterestAppliedDate = fDMaster.StartDate;
            fDMaster.MaturityDate = fDMaster.StartDate.AddMonths(fDMaster.TenureMonths);

            decimal P = fDMaster.PrincipalAmount;
            decimal R = fDMaster.InterestRate / 100;
            int months = fDMaster.TenureMonths;
            int freq = (int)fDMaster.InterestFrequency; 
            decimal maturityAmount = 0;
            decimal interestAmount = 0;

            if (fDMaster.InterestCalculation == InterestCalculationType.Simple)
            {
               
                interestAmount = (P * R * months) / 12;
                maturityAmount = P + interestAmount;
            }
            else
            {
               
                int n = freq;
                double t = (double)months / 12.0;

                double pDouble = (double)P;
                double rDouble = (double)R;
                double factor = 1.0 + (rDouble / n);
                double compounded = pDouble * Math.Pow(factor, n * t);

                maturityAmount = (decimal)compounded;
                interestAmount = maturityAmount - P;
            }

            fDMaster.MaturityAmount = Math.Round(maturityAmount, 2);
            fDMaster.AccruedInterest = Math.Round(interestAmount, 2);

            fDMaster.Status = FDStatus.Active;
            fDMaster.CreatedAt = DateTime.Now;

            if (string.IsNullOrEmpty(fDMaster.FDNumber))
            {
                fDMaster.FDNumber = "FD-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
            }

            string memberCode = null;
            if (fDMaster.Member != null)
            {
                memberCode = fDMaster.Member.MemberCode;
            }
            else if (fDMaster.MemberId > 0)
            {
                var member = await _context.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == fDMaster.MemberId);
                memberCode = member?.MemberCode;
            }

           
            fDMaster.Member = null;

            _context.Add(fDMaster);
            await _context.SaveChangesAsync();
           
         
           
            if (fDMaster.FDRequestId.HasValue)
            {
                var fdRequest = await _context.FDRequest
                    .FirstOrDefaultAsync(x => x.Id == fDMaster.FDRequestId.Value);

                if (fdRequest != null)
                {
                   
                    fdRequest.Status = FDRequestStatus.Verified; 
                    fdRequest.VerifiedAt = DateTime.Now;

                    _context.FDRequest.Update(fdRequest);
                    await _context.SaveChangesAsync();
                }
            }


            // Use the saved fDMaster (variable 'fd' didn't exist) — call service with saved entity id/amount
            //   await _fdService.CreateLedgerEntryAsync(fDMaster.Id, credit: fDMaster.PrincipalAmount, debit: null, reference: "Initial deposit", remarks: "FD created");


            var openingLedger = new FDLedger
            {
                FDMasterId = fDMaster.Id,
                EntryDate = fDMaster.StartDate,
                CreditAmount = fDMaster.PrincipalAmount,
                DebitAmount = 0,
                BalanceBefore = 0,
                BalanceAfter = fDMaster.PrincipalAmount,
                TransactionType = Models.FD_Master_Model.TransactionType.Credit,
                Remarks = "FD Opening Amount",
                IsPosted = true,
                PostedDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            _context.FDLedgers.Add(openingLedger);

           
            fDMaster.CurrentBalance = fDMaster.PrincipalAmount;
            _context.FDMasters.Update(fDMaster);

            await _context.SaveChangesAsync();


            var memberInfo = await _context.Members.FindAsync(fDMaster.MemberId);

           
            TempData["FD_SUCCESS"] = "TRUE";
            TempData["FD_POPUP"] = System.Text.Json.JsonSerializer.Serialize(new
            {
                fDMaster.Id,
                fDMaster.FDNumber,
                Status = fDMaster.Status.ToString(),
                fDMaster.PrincipalAmount,
                fDMaster.InterestRate,
                fDMaster.TenureMonths,
                fDMaster.MaturityAmount,
                StartDate = fDMaster.StartDate.ToString("dd-MM-yyyy"),
                MaturityDate = fDMaster.MaturityDate?.ToString("dd-MM-yyyy"),
                MemberName = memberInfo?.MemberFullName ?? "N/A",
                MemberCode = memberInfo?.MemberCode ?? "N/A",
                Mobile = memberInfo?.MobileNumber ?? "",
                Address = memberInfo?.Address ?? ""
            });

            await _notificationHelper.AddNotification(
               "Fixed Deposit Created",
                $"FD {fDMaster.FDNumber} created for member {memberInfo?.MemberFullName}. Amount ₹{fDMaster.PrincipalAmount:N2}, Maturity ₹{fDMaster.MaturityAmount:N2}.",
                   NotificationType.Success
            );



            return RedirectToAction("Details", new { id = fDMaster.Id });
        }



        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(FDMaster fDMaster)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", fDMaster.MemberId);
        //        return View(fDMaster);
        //    }


        //    fDMaster.InitialPrincipalAmount = fDMaster.PrincipalAmount;


        //    fDMaster.CurrentBalance = fDMaster.PrincipalAmount;


        //    fDMaster.AccruedInterest = 0;
        //    fDMaster.LastInterestAppliedDate = fDMaster.StartDate;


        //    fDMaster.MaturityDate = fDMaster.StartDate.AddMonths(fDMaster.TenureMonths);


        //    decimal P = fDMaster.PrincipalAmount;
        //    decimal R = fDMaster.InterestRate / 100;
        //    int months = fDMaster.TenureMonths;
        //    int freq = (int)fDMaster.InterestFrequency; // monthly=1, quarterly=3, half yearly=6

        //    decimal maturityAmount = 0;

        //    if (fDMaster.InterestCalculation == InterestCalculationType.Simple)
        //    {

        //        decimal interest = (P * R * months) / 12;
        //        maturityAmount = P + interest;
        //    }
        //    else
        //    {

        //        // COMPOUND INTEREST
        //        // perform calculation in double and convert back to decimal
        //        int n = freq;   // compounding frequency per year
        //        double t = (double)months / 12.0;

        //        double pDouble = (double)P;
        //        double rDouble = (double)R;
        //        double factor = 1.0 + (rDouble / n);
        //        double compounded = pDouble * Math.Pow(factor, n * t);

        //        maturityAmount = (decimal)compounded;
        //    }

        //    fDMaster.MaturityAmount = Math.Round(maturityAmount, 2);

        //    //  Status
        //    fDMaster.Status = FDStatus.Active;
        //    fDMaster.CreatedAt = DateTime.UtcNow;

        //    if (string.IsNullOrEmpty(fDMaster.FDNumber))
        //    {
        //        fDMaster.FDNumber = "FD-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
        //    }
        //    // Save to DB
        //    _context.Add(fDMaster);
        //    await _context.SaveChangesAsync();

        //    return RedirectToAction("Details", new { id = fDMaster.Id });

        //}









        // Replace the existing Withdraw GET and POST methods with these

        //[HttpGet]
        //public async Task<IActionResult> Withdraw(int id)
        //{
        //    var fd = await _context.FDMasters
        //        .Include(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (fd == null)
        //    {
        //        TempData["Error"] = $"FD not found (Id: {id}).";
        //        return RedirectToAction("Index");
        //    }

        //    if (fd.Status != FDStatus.Active)
        //    {
        //        TempData["Error"] = "Only active FDs can be withdrawn.";
        //        return RedirectToAction("Details", new { id });
        //    }

        //    // prepare bank account list (display text)
        //    var bankList = await _context.BankAccounts
        //        .Select(b => new { b.BankAccountId, Display = b.BankName + " - " + b.AccountNumber + (string.IsNullOrEmpty(b.AccountName) ? "" : " (" + b.AccountName + ")") })
        //        .ToListAsync();

        //    var vm = new ERP_Drift_Society.Models.FD_Master_Model.WithdrawViewModel
        //    {
        //        FDMaster = fd,
        //        BankAccounts = new SelectList(bankList, "BankAccountId", "Display")
        //    };

        //    return View(vm);
        //}

        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Withdraw(int id, ERP_Drift_Society.Models.FD_Master_Model.WithdrawViewModel vm)
        //{
        //    if (!ModelState.IsValid)
        //    {
        //        // reload bank list and FD for redisplay
        //        var bankListReload = await _context.BankAccounts
        //            .Select(b => new { b.BankAccountId, Display = b.BankName + " - " + b.AccountNumber + (string.IsNullOrEmpty(b.AccountName) ? "" : " (" + b.AccountName + ")") })
        //            .ToListAsync();
        //        vm.BankAccounts = new SelectList(bankListReload, "BankAccountId", "Display");
        //        vm.FDMaster = await _context.FDMasters.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == id) ?? new FDMaster();
        //        return View(vm);
        //    }

        //    var fd = await _context.FDMasters
        //        .Include(x => x.Ledgers)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (fd == null) return NotFound();

        //    if (fd.Status != FDStatus.Active)
        //    {
        //        TempData["Error"] = "FD is not active.";
        //        return RedirectToAction("Details", new { id });
        //    }

        //    var amount = vm.Amount;

        //    if (amount <= 0)
        //    {
        //        TempData["Error"] = "Withdrawal amount must be greater than zero.";
        //        return RedirectToAction("Withdraw", new { id });
        //    }

        //    DateTime today = DateTime.UtcNow.Date;
        //    decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);
        //    fd.AccruedInterest = (fd.AccruedInterest ?? 0m) + interestToDate;

        //    decimal principalAvailable = fd.CurrentBalance ?? fd.PrincipalAmount;
        //    decimal totalAvailable = principalAvailable + (fd.AccruedInterest ?? 0m);

        //    if (amount > totalAvailable)
        //    {
        //        TempData["Error"] = $"Requested amount exceeds available balance (₹{totalAvailable:N2}).";
        //        return RedirectToAction("Withdraw", new { id });
        //    }

        //    decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
        //    decimal penalty = Math.Round(amount * penaltyPercent / 100m, 2);

        //    decimal payoutInterest = Math.Min(amount, fd.AccruedInterest ?? 0m);
        //    decimal remainder = amount - payoutInterest;
        //    decimal payoutPrincipal = Math.Min(remainder, principalAvailable);

        //    decimal newAccruedInterest = Math.Max((fd.AccruedInterest ?? 0m) - payoutInterest, 0m);
        //    decimal newPrincipalBalance = Math.Max(principalAvailable - payoutPrincipal, 0m);
        //    decimal newCurrentBalance = newPrincipalBalance;

        //    decimal grossPayout = payoutInterest + payoutPrincipal;
        //    decimal netPayout = Math.Round(grossPayout - penalty, 2);

        //    var ledger = new FDLedger
        //    {
        //        FDMasterId = fd.Id,
        //        EntryDate = DateTime.UtcNow,
        //        CreditAmount = 0m,
        //        DebitAmount = Math.Round(grossPayout, 2),
        //        BalanceBefore = (fd.CurrentBalance ?? fd.PrincipalAmount) + (fd.AccruedInterest ?? 0m),
        //        BalanceAfter = Math.Round(newCurrentBalance + newAccruedInterest, 2),
        //        Remarks = $"Partial withdrawal: Amount ₹{amount:N2}, Interest paid ₹{payoutInterest:N2}, Principal ₹{payoutPrincipal:N2}, Penalty ₹{penalty:N2}",
        //        CreatedAt = DateTime.UtcNow
        //    };

        //    fd.CurrentBalance = newCurrentBalance;
        //    fd.AccruedInterest = newAccruedInterest;
        //    fd.LastInterestAppliedDate = today;
        //    fd.UpdatedAt = DateTime.UtcNow;

        //    if (newCurrentBalance <= 0m && newAccruedInterest <= 0m)
        //    {
        //        fd.Status = FDStatus.Closed;
        //    }

        //    using var dbTransaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        _context.FDLedgers.Add(ledger);
        //        _context.FDMasters.Update(fd);

        //        // Only record a bank transfer entry — do NOT change BankAccount balances.
        //        if (vm.TransactionMode == ERP_Drift_Society.Models.Bank_Account_Model.TransactionMode.BankTransfer && vm.ToBankAccountId.HasValue)
        //        {
        //            // verify destination exists
        //            var toBank = await _context.BankAccounts.FindAsync(vm.ToBankAccountId.Value);
        //            if (toBank == null)
        //            {
        //                await dbTransaction.RollbackAsync();
        //                TempData["Error"] = "Destination bank account not found.";
        //                return RedirectToAction("Withdraw", new { id });
        //            }

        //            // verify optional source exists (no balance modifications)
        //            if (vm.FromBankAccountId.HasValue)
        //            {
        //                var fromBank = await _context.BankAccounts.FindAsync(vm.FromBankAccountId.Value);
        //                if (fromBank == null)
        //                {
        //                    await dbTransaction.RollbackAsync();
        //                    TempData["Error"] = "Source bank account not found.";
        //                    return RedirectToAction("Withdraw", new { id });
        //                }
        //                // intentionally do not adjust fromBank.CurrentBalance
        //            }

        //            // create a bank transaction record for the transfer only
        //            var bankTx = new ERP_Drift_Society.Models.Bank_Account_Model.BankTransaction
        //            {
        //                FromBankAccountId = vm.FromBankAccountId,
        //                ToBankAccountId = vm.ToBankAccountId,
        //                FDId = fd.Id,
        //                MemberId = fd.MemberId,
        //                TransactionType = ERP_Drift_Society.Models.Bank_Account_Model.TransactionType.Debit,
        //                TransactionMode = ERP_Drift_Society.Models.Bank_Account_Model.TransactionMode.BankTransfer,
        //                FDAmount = grossPayout,          
        //                Amount = netPayout,               
        //                Description = $"FD payout for FD {fd.FDNumber}",
        //                TransactionDate = DateTime.UtcNow,
        //                CreatedAt = DateTime.UtcNow,
        //                BankName = vm.BankName,
        //                AccountNumber = vm.AccountNumber,
        //                IFSC = vm.IFSC,
        //                UpiId = vm.UpiId,
        //                UpiReferenceNumber = vm.UpiReferenceNumber,
        //                ChequeNumber = vm.ChequeNumber,
        //                ChequeDate = vm.ChequeDate,
        //                IssuingBank = vm.IssuingBank
        //            };

        //            _context.BankTransactions.Add(bankTx);
        //        }

        //        await _context.SaveChangesAsync();
        //        await dbTransaction.CommitAsync();
        //    }
        //    catch (Exception ex)
        //    {
        //        await dbTransaction.RollbackAsync();           
        //        System.Diagnostics.Debug.WriteLine(ex);              
        //        TempData["Error"] = "Withdrawal failed: " + ex.Message;              
        //        return RedirectToAction("Withdraw", new { id });
        //    }

        //    TempData["Success"] = $"Withdrawal processed. Payout: ₹{netPayout:N2} (penalty ₹{penalty:N2}).";
        //    return RedirectToAction("Details", new { id = fd.Id });
        //}






        //[HttpGet]                                                  //////////////// Now
        //public async Task<IActionResult> Withdraw(int id)
        //{

        //    var fd = await _context.FDMasters
        //        .Include(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (fd == null)
        //    {
        //        TempData["Error"] = $"FD not found (Id: {id}).";
        //        return RedirectToAction("Index");
        //    }

        //    if (fd.Status != FDStatus.Active)
        //    {
        //        TempData["Error"] = "Only active FDs can be withdrawn.";
        //        return RedirectToAction("Details", new { id });
        //    }


        //    decimal withdrawBalance =
        //          (fd.CurrentBalance ?? fd.PrincipalAmount)
        //                       + (fd.AccruedInterest ?? 0m);

        //    ViewBag.CurrentWithdrawBalance = withdrawBalance;




        //    ViewBag.StepFDSelected = true;
        //    ViewBag.StepBankDone = false;
        //    ViewBag.StepConfirmDone = false;
        //    return View(fd);
        //}

        //[HttpGet]
        //public async Task<IActionResult> Withdraw(int id)
        //{
        //    // 1️⃣ Load Approved Withdrawal Request directly
        //    var approvedRequest = await _context.FDWithdrawalRequests
        //        .Include(x => x.FDMaster)
        //        .ThenInclude(x => x.Member)
        //        .FirstOrDefaultAsync(x => x.Id == id
        //                               && x.Status == FDWithdrawalStatus.Approved
        //                               && !x.IsDeleted);

        //    if (approvedRequest == null)
        //    {
        //        TempData["Error"] = "No approved withdrawal request found.";
        //        return RedirectToAction("Index");
        //    }

        //    var fd = approvedRequest.FDMaster!;

        //    // 2️⃣ Check FD Status
        //    if (fd.Status != FDStatus.Active)
        //    {
        //        TempData["Error"] = "Only active FDs can be withdrawn.";
        //        return RedirectToAction("Details", new { id = fd.Id });
        //    }

        //    // 3️⃣ Calculate Withdrawable Balance
        //    decimal withdrawBalance =
        //        (fd.CurrentBalance ?? fd.PrincipalAmount)
        //        + (fd.AccruedInterest ?? 0m);

        //    ViewBag.CurrentWithdrawBalance = withdrawBalance;
        //    ViewBag.WithdrawalRequestId = approvedRequest.Id;
        //    ViewBag.ApprovedRequest = approvedRequest;

        //    ViewBag.StepFDSelected = true;
        //    ViewBag.StepBankDone = false;
        //    ViewBag.StepConfirmDone = false;

        //    TempData["Success"] = "Approved withdrawal request loaded successfully!";

        //    return View(fd);
        //}










        //[HttpPost]                                        /////111111111111111
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Withdraw(
        //                          int id,
        //                          int requestId,
        //                          decimal amount,
        //                          int? toBankAccountId = null,
        //                          int? fromBankAccountId = null,
        //                          TransactionMode mode = TransactionMode.BankTransfer)
        //{
        //    var fd = await _context.FDMasters
        //        .Include(x => x.Ledgers)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (fd == null) return NotFound();
        //    if (fd.Status != FDStatus.Active)
        //    {
        //        TempData["Error"] = "FD is not active.";
        //        return RedirectToAction("Details", new { id });
        //    }
        //    if (amount <= 0)
        //    {
        //        TempData["Error"] = "Withdrawal amount must be greater than zero.";
        //        return RedirectToAction("Withdraw", new { id });
        //    }


        //    DateTime today = DateTime.Now.Date;
        //    decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);
        //    fd.AccruedInterest = (fd.AccruedInterest ?? 0m) + interestToDate;

        //    decimal principalAvailable = fd.CurrentBalance ?? fd.PrincipalAmount;
        //    decimal totalAvailable = principalAvailable + (fd.AccruedInterest ?? 0m);

        //    if (amount > totalAvailable)
        //    {
        //        TempData["Error"] = $"Requested amount exceeds available balance (₹{totalAvailable:N2}).";
        //        return RedirectToAction("Withdraw", new { id });
        //    }


        //    decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
        //    decimal penalty = Math.Round(amount * penaltyPercent / 100m, 2);


        //    decimal payoutInterest = Math.Min(amount, fd.AccruedInterest ?? 0m);
        //    decimal remainder = amount - payoutInterest;
        //    decimal payoutPrincipal = Math.Min(remainder, principalAvailable);

        //    decimal newAccruedInterest = Math.Max((fd.AccruedInterest ?? 0m) - payoutInterest, 0m);
        //    decimal newPrincipalBalance = Math.Max(principalAvailable - payoutPrincipal, 0m);
        //    decimal newCurrentBalance = newPrincipalBalance;

        //    decimal grossPayout = payoutInterest + payoutPrincipal;
        //    decimal netPayout = Math.Round(grossPayout - penalty, 2);


        //    var ledger = new FDLedger
        //    {
        //        FDMasterId = fd.Id,
        //        EntryDate = DateTime.Now,
        //        CreditAmount = 0m,
        //        DebitAmount = Math.Round(grossPayout, 2),
        //        BalanceBefore = totalAvailable,
        //        BalanceAfter = Math.Round(newCurrentBalance + newAccruedInterest, 2),
        //        Remarks = $"Withdrawal: Amount ₹{amount:N2}, Interest ₹{payoutInterest:N2}, Principal ₹{payoutPrincipal:N2}, Penalty ₹{penalty:N2}",
        //        CreatedAt = DateTime.Now
        //    };

        //    fd.CurrentBalance = newCurrentBalance;
        //    fd.AccruedInterest = newAccruedInterest;
        //    fd.LastInterestAppliedDate = today;
        //    fd.UpdatedAt = DateTime.Now;

        //    //if (newCurrentBalance <= 0m && newAccruedInterest <= 0m)
        //    //    fd.Status = FDStatus.Closed;

        //    using var dbTransaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        _context.FDLedgers.Add(ledger);
        //        _context.FDMasters.Update(fd);

        //        //  UPDATE REQUEST STATUS
        //        var withdrawalRequest = await _context.FDMFDWithdrawalRequestasters
        //            .FirstOrDefaultAsync(x => x.Id == requestId);

        //        if (withdrawalRequest == null)
        //        {
        //            TempData["Error"] = "Invalid withdrawal request.";
        //            return RedirectToAction("Details", new { id });
        //        }

        //        if (withdrawalRequest.Status == FDWithdrawalStatus.Paid)
        //        {
        //            TempData["Error"] = "This withdrawal request is already paid.";
        //            return RedirectToAction("Details", new { id });
        //        }

        //        withdrawalRequest.PrincipalPaid = payoutPrincipal;
        //        withdrawalRequest.InterestPaid = payoutInterest;
        //        withdrawalRequest.ApprovedAmount = grossPayout;
        //        withdrawalRequest.PenaltyAmount = penalty;
        //        withdrawalRequest.NetPayout = netPayout;

        //        withdrawalRequest.Status = FDWithdrawalStatus.Paid;
        //        withdrawalRequest.PaidAt = DateTime.Now;
        //        withdrawalRequest.ActionBy = User.Identity?.Name ?? "Thrift Society Management System";
        //        withdrawalRequest.TransactionMode = mode;
        //        withdrawalRequest.ToBankAccountId = toBankAccountId;
        //        withdrawalRequest.UpdatedAt = DateTime.Now;

        //        _context.FDMFDWithdrawalRequestasters.Update(withdrawalRequest);



        //        //if (mode == TransactionMode.BankTransfer && toBankAccountId.HasValue)
        //        //{
        //        //    var toBank = await _context.BankAccounts.FindAsync(toBankAccountId.Value);
        //        //    if (toBank == null)
        //        //    {
        //        //        await dbTransaction.RollbackAsync();
        //        //        TempData["Error"] = "Destination bank account not found.";
        //        //        return RedirectToAction("Withdraw", new { id });
        //        //    }

        //        //    toBank.CurrentBalance += netPayout;
        //        //    _context.BankAccounts.Update(toBank);

        //        //    var bankTx = new BankTransaction
        //        //    {
        //        //        FDId = fd.Id,
        //        //        MemberId = fd.MemberId,
        //        //        ToBankAccountId = toBank.BankAccountId,
        //        //        FromBankAccountId = fromBankAccountId,
        //        //        FDAmount = Math.Round(grossPayout, 2),
        //        //        Amount = netPayout,
        //        //        TransactionType = TransactionType.Debit,
        //        //        TransactionMode = TransactionMode.BankTransfer,
        //        //        Description = $"FD Withdrawal (FD No: {fd.FDNumber})",
        //        //        TransactionDate = DateTime.Now,
        //        //        CreatedAt = DateTime.Now,
        //        //        IsDeleted = false
        //        //    };

        //        //    _context.BankTransactions.Add(bankTx);
        //        //}

        //        //await _context.SaveChangesAsync();
        //        //await dbTransaction.CommitAsync();
        //    }
        //    catch
        //    {
        //        await dbTransaction.RollbackAsync();
        //        throw;
        //    }

        //    TempData["SuccessMessage"] = $"Withdrawal processed. Payout: ₹{netPayout:N2} (penalty ₹{penalty:N2}).";
        //    // return RedirectToAction("Details", new { id = fd.Id });
        //    return RedirectToAction(
        //                        "CreateFDWithdrawToBankTransaction",
        //                         "BankTransactions",
        //                             new { fdId = fd.Id }
        //      );
        //}

    //    [HttpPost]                                             //////////////////  Now
    //    [ValidateAntiForgeryToken]
    //    public async Task<IActionResult> Withdraw(
    //int id,
    //int requestId,
    //decimal amount,
    //int? toBankAccountId = null,
    //int? fromBankAccountId = null,
    //TransactionMode mode = TransactionMode.BankTransfer)
    //    {
    //        var fd = await _context.FDMasters
    //            .Include(x => x.Ledgers)
    //            .FirstOrDefaultAsync(x => x.Id == id);

    //        if (fd == null) return NotFound();
    //        if (fd.Status != FDStatus.Active)
    //        {
    //            TempData["Error"] = "FD is not active.";
    //            return RedirectToAction("Details", new { id });
    //        }
    //        if (amount <= 0)
    //        {
    //            TempData["Error"] = "Withdrawal amount must be greater than zero.";
    //            return RedirectToAction("Withdraw", new { id });
    //        }

    //        // 1️⃣ Calculate interest up to today
    //        DateTime today = DateTime.Now.Date;
    //        decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);
    //        fd.AccruedInterest = (fd.AccruedInterest ?? 0m) + interestToDate;

    //        decimal principalAvailable = fd.CurrentBalance ?? fd.PrincipalAmount;
    //        decimal totalAvailable = principalAvailable + (fd.AccruedInterest ?? 0m);

    //        if (amount > totalAvailable)
    //        {
    //            TempData["Error"] = $"Requested amount exceeds available balance (₹{totalAvailable:N2}).";
    //            return RedirectToAction("Withdraw", new { id });
    //        }

    //        // 2️⃣ Calculate penalty if early withdrawal
    //        decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
    //        decimal penalty = Math.Round(amount * penaltyPercent / 100m, 2);

    //        // 3️⃣ Split withdrawal into interest and principal
    //        decimal payoutInterest = Math.Min(amount, fd.AccruedInterest ?? 0m);
    //        decimal remainder = amount - payoutInterest;
    //        decimal payoutPrincipal = Math.Min(remainder, principalAvailable);

    //        decimal newAccruedInterest = Math.Max((fd.AccruedInterest ?? 0m) - payoutInterest, 0m);
    //        decimal newPrincipalBalance = Math.Max(principalAvailable - payoutPrincipal, 0m);
    //        decimal newCurrentBalance = newPrincipalBalance;

    //        decimal grossPayout = payoutInterest + payoutPrincipal;
    //        decimal netPayout = Math.Round(grossPayout - penalty, 2);

    //        // 4️⃣ Create ledger entry
    //        var ledger = new FDLedger
    //        {
    //            FDMasterId = fd.Id,
    //            EntryDate = DateTime.Now,
    //            DebitAmount = grossPayout,
    //            BalanceBefore = totalAvailable,
    //            BalanceAfter = newCurrentBalance + newAccruedInterest,
    //            TransactionType = Models.FD_Master_Model.TransactionType.Debit,
    //            Remarks = $"Withdrawal: Amount ₹{amount:N2}, Interest ₹{payoutInterest:N2}, Principal ₹{payoutPrincipal:N2}, Penalty ₹{penalty:N2}",
    //            CreatedAt = DateTime.Now
    //        };

    //        // 5️⃣ Update FDMaster
    //        fd.CurrentBalance = newCurrentBalance;
    //        fd.AccruedInterest = newAccruedInterest;
    //        fd.LastInterestAppliedDate = today;
    //        fd.UpdatedAt = DateTime.Now;

    //        // 6️⃣ Update FDWithdrawalRequest
    //        var withdrawalRequest = await _context.FDWithdrawalRequests
    //            .FirstOrDefaultAsync(x => x.Id == requestId);

    //        if (withdrawalRequest == null)
    //        {
    //            TempData["Error"] = "Invalid withdrawal request.";
    //            return RedirectToAction("Details", new { id });
    //        }

    //        if (withdrawalRequest.Status == FDWithdrawalStatus.Paid)
    //        {
    //            TempData["Error"] = "This withdrawal request is already paid.";
    //            return RedirectToAction("Details", new { id });
    //        }

    //        withdrawalRequest.PrincipalPaid = payoutPrincipal;
    //        withdrawalRequest.InterestPaid = payoutInterest;
    //        withdrawalRequest.ApprovedAmount = grossPayout;
    //        withdrawalRequest.PenaltyAmount = penalty;
    //        withdrawalRequest.NetPayout = netPayout;
    //        withdrawalRequest.Status = FDWithdrawalStatus.Paid;
    //        withdrawalRequest.PaidAt = DateTime.Now;
    //        withdrawalRequest.ActionBy = User.Identity?.Name ?? "System";
    //        withdrawalRequest.TransactionMode = mode;
    //        withdrawalRequest.ToBankAccountId = toBankAccountId;
    //        withdrawalRequest.UpdatedAt = DateTime.Now;

    //        // 7️⃣ DB Transaction
    //        using var dbTransaction = await _context.Database.BeginTransactionAsync();
    //        try
    //        {
    //            _context.FDLedgers.Add(ledger);
    //            _context.FDMasters.Update(fd);
    //            _context.FDWithdrawalRequests.Update(withdrawalRequest);

    //            // Optional: Update bank account balance if needed
    //            // await UpdateBankAccountBalance(fd, netPayout, toBankAccountId, fromBankAccountId, mode);

    //            await _context.SaveChangesAsync();
    //            await dbTransaction.CommitAsync();
    //        }
    //        catch
    //        {
    //            await dbTransaction.RollbackAsync();
    //            TempData["Error"] = "Error processing withdrawal.";
    //            return RedirectToAction("Withdraw", new { id });
    //        }

    //        TempData["SuccessMessage"] = $"Withdrawal processed. Payout: ₹{netPayout:N2} (penalty ₹{penalty:N2}).";
    //        return RedirectToAction(
    //                            "CreateFDWithdrawToBankTransaction",
    //                             "BankTransactions",
    //                                 new { fdId = fd.Id });
    //    }









        //   [HttpPost]
        //   [ValidateAntiForgeryToken]
        //   public async Task<IActionResult> Withdraw(
        //int id,
        //int requestId,
        //decimal amount,
        //int? toBankAccountId = null,
        //int? fromBankAccountId = null,
        //TransactionMode mode = TransactionMode.BankTransfer)
        //   {
        //       var fd = await _context.FDMasters
        //           .Include(x => x.Ledgers)
        //           .FirstOrDefaultAsync(x => x.Id == id);

        //       if (fd == null) return NotFound();
        //       if (fd.Status != FDStatus.Active)
        //       {
        //           TempData["Error"] = "FD is not active.";
        //           return RedirectToAction("Details", new { id });
        //       }

        //       // Calculation Logic
        //       DateTime today = DateTime.Now.Date;
        //       decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);
        //       decimal currentAccrued = (fd.AccruedInterest ?? 0m) + interestToDate;

        //       decimal principalAvailable = fd.CurrentBalance ?? fd.PrincipalAmount;
        //       decimal totalAvailable = principalAvailable + currentAccrued;

        //       if (amount > totalAvailable)
        //       {
        //           TempData["Error"] = $"Requested amount exceeds balance (₹{totalAvailable:N2}).";
        //           return RedirectToAction("Withdraw", new { id });
        //       }

        //       // Breakdown Calculations
        //       decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
        //       decimal penalty = Math.Round(amount * penaltyPercent / 100m, 2);

        //       decimal payoutInterest = Math.Min(amount, currentAccrued);
        //       decimal remainder = amount - payoutInterest;
        //       decimal payoutPrincipal = Math.Min(remainder, principalAvailable);

        //       decimal grossPayout = payoutInterest + payoutPrincipal;
        //       decimal netPayout = Math.Round(grossPayout - penalty, 2);

        //       using var dbTransaction = await _context.Database.BeginTransactionAsync();
        //       try
        //       {
        //           // 1. Update FD Master & Ledger
        //           fd.CurrentBalance = Math.Max(principalAvailable - payoutPrincipal, 0m);
        //           fd.AccruedInterest = Math.Max(currentAccrued - payoutInterest, 0m);
        //           fd.LastInterestAppliedDate = today;
        //           fd.UpdatedAt = DateTime.Now;
        //           if (fd.CurrentBalance <= 0) fd.Status = FDStatus.Closed;

        //           var ledger = new FDLedger
        //           {
        //               FDMasterId = fd.Id,
        //               EntryDate = DateTime.Now,
        //               DebitAmount = Math.Round(grossPayout, 2),
        //               BalanceBefore = totalAvailable,
        //               BalanceAfter = (fd.CurrentBalance ?? 0) + (fd.AccruedInterest ?? 0),
        //               Remarks = $"Withdrawal: Amt ₹{amount:N2}, Int ₹{payoutInterest:N2}, Prin ₹{payoutPrincipal:N2}, Pen ₹{penalty:N2}",
        //               CreatedAt = DateTime.Now
        //           };

        //           _context.FDLedgers.Add(ledger);
        //           _context.FDMasters.Update(fd);

        //           // 2. Update Withdrawal Request (Spelling Corrected here)
        //           var withdrawalRequest = await _context.FDMFDWithdrawalRequestasters
        //               .FirstOrDefaultAsync(x => x.Id == requestId);

        //           if (withdrawalRequest != null)
        //           {
        //               withdrawalRequest.PrincipalPaid = payoutPrincipal;
        //               withdrawalRequest.InterestPaid = payoutInterest;
        //               withdrawalRequest.PenaltyAmount = penalty;
        //               withdrawalRequest.NetPayout = netPayout;
        //               withdrawalRequest.Status = FDWithdrawalStatus.Paid;
        //               withdrawalRequest.PaidAt = DateTime.Now;
        //               _context.FDMFDWithdrawalRequestasters.Update(withdrawalRequest);
        //           }

        //           await _context.SaveChangesAsync();
        //           await dbTransaction.CommitAsync();

        //           // 3. Prepare Data for BankTransaction Page
        //           TempData["SuccessMessage"] = "FD Withdrawal Processed Successfully!";
        //           TempData["WithdrawalAmount"] = netPayout.ToString(); 
        //           TempData["WithdrawalDetails"] = $"Principal: ₹{payoutPrincipal} | Interest: ₹{payoutInterest} | Penalty: -₹{penalty}";

        //           return RedirectToAction("CreateFDWithdrawToBankTransaction", "BankTransactions", new
        //           {
        //               fdId = fd.Id,
        //               amount = netPayout,
        //               memberId = fd.MemberId
        //           });
        //       }
        //       catch (Exception)
        //       {
        //           await dbTransaction.RollbackAsync();
        //           throw;
        //       }
        //   }


        //private decimal CalculateAccruedInterestUpToDate(FDMaster fd, DateTime upToDate)
        //{
        //    if (fd == null) return 0m;


        //    decimal r = fd.InterestRate / 100m;


        //    decimal principal = fd.CurrentBalance ?? fd.PrincipalAmount;

        //    DateTime start = fd.LastInterestAppliedDate ?? fd.StartDate;
        //    if (upToDate <= start) return 0m;

        //    double days = (upToDate.Date - start.Date).TotalDays;
        //    double years = days / 365.0;

        //    if (fd.InterestCalculation == InterestCalculationType.Simple)
        //    {

        //        decimal interest = principal * r * (decimal)years;
        //        return Math.Round(interest, 2);
        //    }
        //    else
        //    {

        //        int n = (int)fd.InterestFrequency;
        //        if (n <= 0) n = 1;
        //        double p = (double)principal;
        //        double rd = (double)r;
        //        double amount = p * Math.Pow(1.0 + rd / n, n * years);
        //        decimal interest = (decimal)(amount - p);
        //        return Math.Round(interest, 2);
        //    }
        //}


        [HttpGet]
        public async Task<IActionResult> GetFDLiveBalance(int fdId)
        {
            var fd = await _context.FDMasters
                .Include(x => x.Ledgers)
                .FirstOrDefaultAsync(x => x.Id == fdId);

            if (fd == null) return NotFound();

            DateTime today = DateTime.Today;

            decimal interest = CalculateAccruedInterestUpToDate(fd, today);

            decimal principal = fd.CurrentBalance ?? fd.PrincipalAmount;

            return Json(new
            {
                principal = principal,
                interest = interest,
                total = principal + interest
            });
        }







        [HttpGet]
        public async Task<IActionResult> FDReceiptPdf(int id)
        {
            var fd = await _context.FDMasters.Include(x => x.Member).FirstOrDefaultAsync(x => x.Id == id);
            if (fd == null) return NotFound();

            var htmlContent = await _viewRenderService.RenderViewToStringAsync(this, "FDReceiptPdf", fd);

            var pdf = new HtmlToPdfDocument()
            {
                GlobalSettings = new GlobalSettings
                {
                    ColorMode = ColorMode.Color,
                    Orientation = Orientation.Portrait,
                    PaperSize = PaperKind.A4,
                    Margins = new MarginSettings { Top = 10, Bottom = 10 },
                    DocumentTitle = $"FD Receipt - {fd.FDNumber}"
                },
                Objects = {
            new ObjectSettings
            {
                HtmlContent = htmlContent,
                WebSettings = { DefaultEncoding = "utf-8" },
                HeaderSettings = { FontSize = 9, Right = "Page [page] of [toPage]" },
                FooterSettings = { FontSize = 9, Center = "ERP THRIFT Society" }
            }
        }
            };

            var file = _converter.Convert(pdf);
            return File(file, "application/pdf", $"{fd.FDNumber}_Receipt.pdf");
        }



















        public async Task<IActionResult> FDSummary(int? id)
        {
            var allFdsQuery = _context.FDMasters
                .Include(f => f.Member)
                .AsQueryable();

            if (id.HasValue)
                allFdsQuery = allFdsQuery.Where(f => f.MemberId == id.Value);


           
            var activeFdsQuery = allFdsQuery.Where(f => f.Status != FDStatus.Closed);


           
            var summary = await allFdsQuery
                .GroupBy(f => new
                {
                    f.MemberId,
                    f.Member.MemberFullName,
                    f.Member.PhotoPath,
                    f.Member.MemberCode
                })
                .Select(g => new
                {
                    MemberId = g.Key.MemberId,
                    MemberName = g.Key.MemberFullName,
                    Photo = g.Key.PhotoPath,
                    MemberCode = g.Key.MemberCode,

                 
                    FdCount = g.Count(),

                
                    TotalPrincipal = activeFdsQuery
                        .Where(x => x.MemberId == g.Key.MemberId)
                        .Sum(x => x.PrincipalAmount),

                    TotalCurrentBalance = activeFdsQuery
                        .Where(x => x.MemberId == g.Key.MemberId)
                        .Sum(x => x.CurrentBalance ?? 0),

                    TotalMaturityAmount = activeFdsQuery
                        .Where(x => x.MemberId == g.Key.MemberId)
                        .Sum(x => x.MaturityAmount ?? 0),


                 
                    FDs = g.Select(fd => new
                    {
                        fd.Id,
                        fd.FDNumber,
                        fd.PrincipalAmount,
                        fd.StartDate,
                        fd.InterestRate,
                        fd.TenureMonths,
                        fd.MaturityAmount,
                        fd.Status,
                        fd.CurrentBalance
                    }).ToList()
                })
                .ToListAsync();

           
            ViewBag.TotalFds = summary.Sum(x => x.FdCount);
            ViewBag.TotalFdAmount = summary.Sum(x => x.TotalPrincipal);

            ViewBag.FdSummary = summary;

            return View();
        }










        public async Task<IActionResult> Update(int? id)
        {
            if (id == null)
                return NotFound();

            var fDMaster = await _context.FDMasters
                .Include(x => x.Member)  
                .FirstOrDefaultAsync(x => x.Id == id);

            if (fDMaster == null)
                return NotFound();

            return View(fDMaster);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, FDMaster fDMaster)
        {
            if (id != fDMaster.Id)
                return NotFound();

           
            ModelState.Remove(nameof(FDMaster.MaturityAmount));
            ModelState.Remove(nameof(FDMaster.InitialPrincipalAmount));

            if (!string.IsNullOrEmpty(Request.Form["MaturityAmount"]))
            {
                fDMaster.MaturityAmount = decimal.Parse(
                    Request.Form["MaturityAmount"].ToString().Replace("₹", "").Replace(",", "").Trim()
                );
            }

            if (!string.IsNullOrEmpty(Request.Form["InitialPrincipalAmount"]))
            {
                fDMaster.InitialPrincipalAmount = decimal.Parse(
                    Request.Form["InitialPrincipalAmount"].ToString().Replace("₹", "").Replace(",", "").Trim()
                );
            }

            if (!ModelState.IsValid)
            {
                if (fDMaster.MemberId > 0)
                    fDMaster.Member = await _context.Members.FindAsync(fDMaster.MemberId);

                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", fDMaster.MemberId);
                return View(fDMaster);
            }

            try
            {
                
                var existingFD = await _context.FDMasters
                                        .AsNoTracking()
                                        .FirstOrDefaultAsync(x => x.Id == id);
                if (existingFD == null) return NotFound();

              
                fDMaster.FDNumber = existingFD.FDNumber;
                fDMaster.CreatedAt = existingFD.CreatedAt;
                fDMaster.LastInterestAppliedDate = existingFD.LastInterestAppliedDate;
                fDMaster.MaturityDate = fDMaster.StartDate.AddMonths(fDMaster.TenureMonths);
                fDMaster.InitialPrincipalAmount = fDMaster.PrincipalAmount;
                fDMaster.CurrentBalance = fDMaster.PrincipalAmount;

             
                decimal P = fDMaster.PrincipalAmount;
                decimal R = fDMaster.InterestRate / 100;
                int months = fDMaster.TenureMonths;
                int freq = (int)fDMaster.InterestFrequency;

                decimal maturityAmount = 0;
                decimal interestAmount = 0;

                if (fDMaster.InterestCalculation == InterestCalculationType.Simple)
                {
                    interestAmount = (P * R * months) / 12;
                    maturityAmount = P + interestAmount;
                }
                else
                {
                    double t = (double)months / 12.0;
                    double factor = 1.0 + ((double)R / freq);
                    double compounded = (double)P * Math.Pow(factor, freq * t);

                    maturityAmount = (decimal)compounded;
                    interestAmount = maturityAmount - P;
                }

                fDMaster.MaturityAmount = Math.Round(maturityAmount, 2);
                fDMaster.AccruedInterest = Math.Round(interestAmount, 2);

              
                var latestLedger = await _context.FDLedgers
                                        .Where(l => l.FDMasterId == fDMaster.Id)
                                        .OrderByDescending(l => l.EntryDate)
                                        .FirstOrDefaultAsync();

                decimal balanceBefore = latestLedger?.BalanceAfter ?? 0m;
                decimal balanceAfter = fDMaster.CurrentBalance ?? fDMaster.PrincipalAmount;


                if (fDMaster.FDRequestId.HasValue)
                {
                    var fdRequest = await _context.FDRequest
                        .FirstOrDefaultAsync(x => x.Id == fDMaster.FDRequestId.Value);

                    if (fdRequest != null)
                    {

                        fdRequest.Status = FDRequestStatus.Verified; 
                        fdRequest.VerifiedAt = DateTime.Now;

                        _context.FDRequest.Update(fdRequest);
                        await _context.SaveChangesAsync();
                    }
                }



                var ledgerEntry = new FDLedger
                {
                    FDMasterId = fDMaster.Id,
                    EntryDate = DateTime.UtcNow,
                    CreditAmount = fDMaster.PrincipalAmount,
                    DebitAmount = null,
                    BalanceBefore = balanceBefore,
                    BalanceAfter = balanceAfter,
                    TransactionType = Models.FD_Master_Model.TransactionType.Credit,
                    Remarks = "FDMaster Updated",
                    IsPosted = true,
                    PostedDate = DateTime.Now,
                    CreatedAt = DateTime.Now
                };

               
                _context.FDMasters.Update(fDMaster);
                _context.FDLedgers.Add(ledgerEntry);
                await _context.SaveChangesAsync();

                
                var fdWithMember = await _context.FDMasters
                                        .Include(x => x.Member)
                                        .FirstAsync(x => x.Id == fDMaster.Id);

                TempData["FD_POPUP"] = System.Text.Json.JsonSerializer.Serialize(new
                {
                    fdWithMember.FDNumber,
                    fdWithMember.Status,
                    fdWithMember.PrincipalAmount,
                    fdWithMember.InterestRate,
                    fdWithMember.TenureMonths,
                    fdWithMember.MaturityAmount,
                    StartDate = fdWithMember.StartDate.ToString("dd-MM-yyyy"),
                    MaturityDate = fdWithMember.MaturityDate?.ToString("dd-MM-yyyy"),
                    MemberName = fdWithMember.Member?.MemberFullName,
                    MemberCode = fdWithMember.Member?.MemberCode,
                    Mobile = fdWithMember.Member?.MobileNumber,
                    Address = fdWithMember.Member?.Address
                });

                TempData["FD_SUCCESS"] = "TRUE";

                return RedirectToAction("Details", new { id = fDMaster.Id });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!FDMasterExists(fDMaster.Id)) return NotFound();
                else throw;
            }
        }




        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDMaster = await _context.FDMasters
                .Include(f => f.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDMaster == null)
            {
                return NotFound();
            }

            return View(fDMaster);
        }

      



        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fDMaster = await _context.FDMasters.FindAsync(id);
            if (fDMaster != null)
            {
                _context.FDMasters.Remove(fDMaster);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }



        [HttpGet("FDMasters/FDWithdrawConfirm/{fdId}")]
        public async Task<IActionResult> FDWithdrawConfirm(int fdId)
        {
           
            var fd = await _context.FDMasters
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == fdId);

            if (fd == null)
                return NotFound();

            
            var bankTxn = await _context.BankTransactions
                .Include(x => x.ToBankAccount)
                .Include(x => x.FromBankAccount)
                .FirstOrDefaultAsync(x =>
                    x.FDId == fd.Id &&
                    x.TransactionType == TransactionType.Debit &&
                    !x.IsDeleted
                );
            var societyLeader = await _context.SocietyLeaders
    .FirstOrDefaultAsync();

          
            if (bankTxn == null)
            {
                bankTxn = new BankTransaction
                {
                    FDId = fd.Id,
                    MemberId = fd.MemberId,
                    Amount = fd.CurrentBalance ?? fd.MaturityAmount ?? fd.PrincipalAmount,
                    TransactionType = TransactionType.Debit,
                    TransactionMode = TransactionMode.BankTransfer,
                    Description = $"FD Withdraw (FD No: {fd.FDNumber})",

                };
            }

           
            decimal gross = bankTxn.Amount;
            decimal penalty = (gross * (fd.EarlyWithdrawalPenaltyPercent ?? 0m)) / 100m;
            decimal net = gross - penalty;

         
            var vm = new WithdrawViewModel
            {
                FDMaster = fd,
                Amount = gross,
                BankTransaction = bankTxn,
                SocietyLeader = societyLeader
            };

          
            ViewBag.GrossPayout = gross;
            ViewBag.Penalty = penalty;
            ViewBag.NetPayout = net;

            ViewBag.FDNumber = fd.FDNumber;
            ViewBag.MemberName = fd.Member?.MemberFullName ?? "-";
            ViewBag.Membercode = fd.Member?.MemberCode ;
            ViewBag.StartDate = fd.StartDate.ToString("dd-MMM-yyyy");
            ViewBag.MaturityDate = fd.MaturityDate?.ToString("dd-MMM-yyyy") ?? "-";
            ViewBag.PrincipalAmount = fd.PrincipalAmount;
            ViewBag.AccruedInterest = fd.AccruedInterest ?? 0m;
            ViewBag.MaturityAmount = fd.MaturityAmount ?? 0m;
            ViewBag.EarlyWithdrawalPenaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
            ViewBag.TenureMonths = fd.TenureMonths;
            ViewBag.InterestRate = fd.InterestRate;

            return View(vm);
        }





        //[HttpGet("FDMasters/FDWithdrawConfirm/{fdId}")]
        //public async Task<IActionResult> FDWithdrawConfirm(int fdId)
        //{
        //    // Fetch FD with Member info
        //    var fd = await _context.FDMasters
        //                           .Include(x => x.Member)
        //                           .FirstOrDefaultAsync(x => x.Id == fdId);

        //    if (fd == null)
        //        return NotFound();



        //    // Determine withdrawal amount
        //    decimal withdrawAmount = fd.CurrentBalance ?? fd.MaturityAmount ?? fd.PrincipalAmount;

        //    // Calculate penalty & net payout
        //    decimal penalty = (withdrawAmount * (fd.EarlyWithdrawalPenaltyPercent ?? 0m)) / 100m;
        //    decimal netPayout = withdrawAmount - penalty;

        //    // Safe lists for dropdowns
        //    var bankAccounts = await _context.BankAccounts.ToListAsync() ?? new List<BankAccount>();
        //    var societyLeader = await _context.SocietyLeaders.FirstOrDefaultAsync() ?? new SocietyLeader();

        //    // Prepare a simple display for the select (BankName - AccountNumber)
        //    var bankList = bankAccounts
        //        .Select(b => new
        //        {
        //            b.BankAccountId, // actual key name on BankAccount
        //            Display = string.IsNullOrWhiteSpace(b.AccountNumber)
        //                ? b.BankName
        //                : $"{b.BankName} - {b.AccountNumber}"
        //        })
        //        .ToList();

        //    // Prepare ViewModel
        //    var vm = new WithdrawViewModel
        //    {
        //        FDMaster = fd,
        //        Amount = withdrawAmount,
        //        BankTransaction = new BankTransaction
        //        {
        //            FDId = fd.Id,
        //            MemberId = fd.MemberId,
        //            Amount = withdrawAmount,
        //            TransactionType = TransactionType.Debit,
        //            TransactionMode = TransactionMode.BankTransfer,
        //            Description = $"FD Withdraw (FD No: {fd.FDNumber})"
        //        },
        //        // Use the transformed list and correct value field name
        //        BankAccounts = new SelectList(bankList, "BankAccountId", "Display"),
        //        SocietyLeader = societyLeader
        //    };

        //    // Pass calculated values via ViewBag for display in Razor
        //    ViewBag.GrossPayout = withdrawAmount;
        //    ViewBag.Penalty = penalty;
        //    ViewBag.NetPayout = netPayout;

        //    // Optional FD extra info in ViewBag
        //    ViewBag.FDNumber = fd.FDNumber;
        //    ViewBag.MemberName = fd.Member?.MemberFullName ?? "-";
        //    ViewBag.StartDate = fd.StartDate.ToString("dd-MMM-yyyy");
        //    ViewBag.MaturityDate = fd.MaturityDate?.ToString("dd-MMM-yyyy") ?? "-";
        //    ViewBag.PrincipalAmount = fd.PrincipalAmount;
        //    ViewBag.AccruedInterest = fd.AccruedInterest ?? 0m;
        //    ViewBag.MaturityAmount = fd.MaturityAmount ?? 0m;
        //    ViewBag.EarlyWithdrawalPenaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
        //    ViewBag.TenureMonths = fd.TenureMonths;
        //    ViewBag.InterestRate = fd.InterestRate;

        //    return View(vm);
        //}


      
        public async Task<IActionResult> MaturedFDs()
        {
            var today = DateTime.Now;

            var maturedFDs = await _context.FDMasters
                .Include(f => f.Member)
                .Where(f =>
                    f.Status == FDStatus.Active && f.MaturityDate <= today  
                    || f.Status == FDStatus.Matured                        
                )
                .OrderBy(f => f.MaturityDate)
                .ToListAsync();

            return View(maturedFDs);
        }







        [HttpGet]
        public async Task<IActionResult> RenewFD(int id)
        {
            var fd = await _context.FDMasters
                .Include(x => x.Member)
                .Include(x => x.Ledgers)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (fd == null)
                return NotFound();

            
            if (fd.Status != FDStatus.Matured)
            {
                TempData["Error"] = "Sirf Matured FD ko hi renew kiya ja sakta hai.";
                return RedirectToAction("Details", new { id = fd.Id });
            }

            
            var renewalModel = new FDMaster
            {
                Id = fd.Id,                 
                MemberId = fd.MemberId,
                Member = fd.Member,
                FDNumber = fd.FDNumber,
                PrincipalAmount = fd.PrincipalAmount,
                InitialPrincipalAmount = fd.MaturityAmount ?? fd.PrincipalAmount,
                TenureMonths = fd.TenureMonths,
                InterestRate = fd.InterestRate,
                InterestCalculation = fd.InterestCalculation,
                InterestFrequency = fd.InterestFrequency,
                StartDate = DateTime.Today,
                MaturityDate = DateTime.Today.AddMonths(fd.TenureMonths),
                RenewalType = FDRenewalType.PrincipalOnly,
                Status = fd.Status,             
                MaturityAmount = fd.MaturityAmount      
            };

            ViewBag.OldFD = fd;     
            return View(renewalModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenewFD(int id, FDMaster model)
        {
            
            ModelState.Remove(nameof(FDMaster.MaturityAmount));
            ModelState.Remove(nameof(FDMaster.AccruedInterest));
            ModelState.Remove(nameof(FDMaster.CurrentBalance));
            ModelState.Remove(nameof(FDMaster.FDNumber));
            ModelState.Remove(nameof(FDMaster.Status));
            ModelState.Remove(nameof(FDMaster.Member));

                
            var oldFD = await _context.FDMasters
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (oldFD == null)
                return NotFound();

            if (oldFD.Status != FDStatus.Matured)
            {
                TempData["Error"] = "Sirf Matured FD ko hi renew kiya ja sakta hai.";
                return RedirectToAction("Details", new { id = oldFD.Id });
            }

            if (!ModelState.IsValid)
            {
                model.Member = oldFD.Member;
                ViewBag.OldFD = oldFD;
                return View(model);
            }

            
            decimal newPrincipal = model.RenewalType switch
            {
                FDRenewalType.PrincipalWithInterest => oldFD.MaturityAmount ?? oldFD.PrincipalAmount,
                FDRenewalType.PrincipalOnly => oldFD.PrincipalAmount,
                _ => model.PrincipalAmount      
            };

            
            decimal P = newPrincipal;
            decimal R = model.InterestRate / 100m;
            int months = model.TenureMonths;
            int freq = (int)(model.InterestFrequency ?? InterestFrequency.Monthly);

            decimal maturityAmount;
            decimal interestAmount;

            if (model.InterestCalculation == InterestCalculationType.Simple)
            {
                interestAmount = (P * R * months) / 12m;
                maturityAmount = P + interestAmount;
            }
            else
            {
                double t = (double)months / 12.0;
                double compounded = (double)P * Math.Pow(1.0 + (double)R / freq, freq * t);
                maturityAmount = (decimal)compounded;
                interestAmount = maturityAmount - P;
            }

            maturityAmount = Math.Round(maturityAmount, 2);
            interestAmount = Math.Round(interestAmount, 2);

            
            string newFDNumber = "FD-" + model.StartDate.ToString("yyyyMMdd") + "-" +
                                 Guid.NewGuid().ToString("N")[..6].ToUpper();

            
            var newFD = new FDMaster
            {
                MemberId = oldFD.MemberId,
                FDNumber = newFDNumber,
                PrincipalAmount = newPrincipal,
                InitialPrincipalAmount = newPrincipal,
                CurrentBalance = newPrincipal,

                StartDate = model.StartDate,
                TenureMonths = model.TenureMonths,
                MaturityDate = model.StartDate.AddMonths(model.TenureMonths),

                InterestRate = model.InterestRate,
                InterestCalculation = model.InterestCalculation,
                InterestFrequency = model.InterestFrequency,

                MaturityAmount = maturityAmount,
                AccruedInterest = interestAmount,
                LastInterestAppliedDate = model.StartDate,

                Status = FDStatus.Active,
                ParentFDId = oldFD.Id,
                RenewalType = model.RenewalType,

                IsAutoRenewal = model.IsAutoRenewal,
                AutoRenewalTermMonths = model.AutoRenewalTermMonths,

                Remarks = $"Renewed from FD# {oldFD.FDNumber}",
                CreatedAt = DateTime.Now
            };

            _context.FDMasters.Add(newFD);
            await _context.SaveChangesAsync();      

            
            var closingLedger = new FDLedger
            {
                FDMasterId = oldFD.Id,
                EntryDate = DateTime.Now,
                CreditAmount = 0,
                DebitAmount = oldFD.MaturityAmount ?? oldFD.PrincipalAmount,
                BalanceBefore = oldFD.CurrentBalance ?? oldFD.PrincipalAmount,
                BalanceAfter = 0,
                TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model.TransactionType.Transfer,
                TransactionReference = newFD.FDNumber,
                Remarks = $"FD Closed — Renewed to {newFD.FDNumber}",
                IsPosted = true,
                PostedDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            
            var openingLedger = new FDLedger
            {
                FDMasterId = newFD.Id,
                EntryDate = model.StartDate,
                CreditAmount = newPrincipal,
                DebitAmount = 0,
                BalanceBefore = 0,
                BalanceAfter = newPrincipal,
                TransactionType = Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model.TransactionType.Credit,
                TransactionReference = oldFD.FDNumber,
                Remarks = $"FD Opening — Renewed from {oldFD.FDNumber}",
                IsRenewal = true,
                IsPosted = true,
                PostedDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            _context.FDLedgers.Add(closingLedger);
            _context.FDLedgers.Add(openingLedger);

            
            oldFD.Status = FDStatus.Closed;
            oldFD.CurrentBalance = 0;
            oldFD.UpdatedAt = DateTime.Now;
            oldFD.Remarks = $"Renewed → {newFD.FDNumber}";

            _context.FDMasters.Update(oldFD);
            await _context.SaveChangesAsync();

            // Bank transaction (FD Renewal Transfer)
            var treasurer = await _context.SocietyLeaders
            .FirstOrDefaultAsync(x => x.Designation == "Treasurer" && x.IsActive);

            var bankTransaction = new BankTransaction
            {
                FromBankAccountId = treasurer?.Id,
                MemberId = oldFD.MemberId,
                FDId = newFD.Id,

                TransactionType = TransactionType.Debit,
                TransactionMode = TransactionMode.BankTransfer,

                Amount = newPrincipal,
                FDAmount = newPrincipal,

                Description = $"FD Renewal Transfer {oldFD.FDNumber} → {newFD.FDNumber}",
                TransactionDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            _context.BankTransactions.Add(bankTransaction);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"FD successfully renew ho gaya! Naya FD Number: {newFD.FDNumber}";
            return RedirectToAction("Details", new { id = newFD.Id });
        }



        [HttpGet]
        public async Task<IActionResult> Withdraw(int id)
        {
            var fd = await _context.FDMasters
                 .Include(x => x.Member)
                   .Include(x => x.Ledgers)
                      .FirstOrDefaultAsync(x => x.Id == id &&
            (x.Status == FDStatus.Active || x.Status == FDStatus.Matured));

            if (fd == null)
            {
                TempData["Error"] = "Active/Matured Fixed Deposit not found.";
                return RedirectToAction("Index");
            }

           
            var approvedRequest = await _context.FDWithdrawalRequests
                .Where(x => x.FDMasterId == id
                         && x.Status == FDWithdrawalStatus.Approved
                         && !x.IsDeleted)
                .OrderByDescending(x => x.RequestedAt)
                .FirstOrDefaultAsync();

            if (approvedRequest == null)
            {
                TempData["Error"] = "No approved withdrawal request found for this FD.";
                return RedirectToAction("Details", new { id });
            }

           
            DateTime today = DateTime.Now.Date;
            decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);

            decimal principalBalance = fd.CurrentBalance ?? fd.PrincipalAmount;
            decimal accruedInterest = (fd.AccruedInterest ?? 0m) ;
            decimal totalAvailable = principalBalance + accruedInterest;
            decimal penaltyPercent = fd.EarlyWithdrawalPenaltyPercent ?? 0m;
            decimal estimatedPenalty = Math.Round(approvedRequest.RequestAmount * penaltyPercent / 100m, 2);
            decimal estimatedNet = approvedRequest.RequestAmount - estimatedPenalty;

           
            bool isEarlyWithdrawal = fd.MaturityDate.HasValue && today < fd.MaturityDate.Value.Date;

          
            int daysToMaturity = fd.MaturityDate.HasValue ? Math.Max(0, (fd.MaturityDate.Value.Date - today).Days) : 0;
            int monthsElapsed = ((today.Year - fd.StartDate.Year) * 12) + today.Month - fd.StartDate.Month;
            decimal completionPct = fd.TenureMonths > 0
                ? Math.Min(100, Math.Round((decimal)monthsElapsed / fd.TenureMonths * 100, 1))
                : 0;

            ViewBag.ApprovedRequest = approvedRequest;
            ViewBag.PrincipalBalance = principalBalance;
            ViewBag.AccruedInterest = accruedInterest;
            ViewBag.TotalAvailable = totalAvailable;
            ViewBag.PenaltyPercent = penaltyPercent;
            ViewBag.EstimatedPenalty = estimatedPenalty;
            ViewBag.EstimatedNet = estimatedNet;
            ViewBag.IsEarlyWithdrawal = isEarlyWithdrawal;
            ViewBag.DaysToMaturity = daysToMaturity;
            ViewBag.MonthsElapsed = monthsElapsed;
            ViewBag.CompletionPct = completionPct;
            ViewBag.RequestedAmount = approvedRequest.RequestAmount;

           
            var leaderAccounts = await _context.SocietyLeaders
                .Where(l => l.IsActive && !l.IsDeleted
                            && !string.IsNullOrEmpty(l.AccountNumber))
                .Select(l => new
                {
                    l.Id,
                    DisplayName = l.LeaderName + " - " + l.BankName + " (" + l.AccountNumber + ")"
                })
                .ToListAsync();

            ViewData["LeaderAccounts"] = new SelectList(
                leaderAccounts,
                "Id",
                "DisplayName"
            );


         
            var bankAccounts = await _context.BankAccounts
                .Where(b => b.IsActive && !b.IsSocietyAccount)
                .ToListAsync();

            ViewData["MemberBankAccounts"] = new SelectList(
                bankAccounts,
                nameof(BankAccount.BankAccountId),
                nameof(BankAccount.AccountName)
            );



            return View(fd);
        }


      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(
            int id,
            int requestId,
            decimal amount,
            int? toBankAccountId = null,
            int? fromBankAccountId = null,
            TransactionMode mode = TransactionMode.Cash)
        {
            await using var dbTx = await _context.Database.BeginTransactionAsync();

            try
            {
               
                var fd = await _context.FDMasters
                    .Include(x => x.Member)
                    .Include(x => x.Ledgers)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (fd == null)
                {
                    TempData["Error"] = "Fixed Deposit not found.";
                    return RedirectToAction("Index");
                }

                if (fd.Status == FDStatus.Closed)
                {
                    TempData["Error"] = "Closed FD cannot be withdrawn.";
                    return RedirectToAction("Details", new { id });
                }

              
                var withdrawalRequest = await _context.FDWithdrawalRequests
                    .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);

                if (withdrawalRequest == null)
                {
                    TempData["Error"] = "Withdrawal request not found.";
                    return RedirectToAction("Details", new { id });
                }

                if (withdrawalRequest.Status == FDWithdrawalStatus.Paid)
                {
                    TempData["Error"] = "This withdrawal request has already been paid.";
                    return RedirectToAction("Details", new { id });
                }

                if (withdrawalRequest.Status != FDWithdrawalStatus.Approved)
                {
                    TempData["Error"] = "Only approved withdrawal requests can be processed.";
                    return RedirectToAction("Details", new { id });
                }

              
                if (amount <= 0)
                {
                    TempData["Error"] = "Withdrawal amount must be greater than zero.";
                    return RedirectToAction("Withdraw", new { id });
                }

              
                DateTime today = DateTime.Now.Date;
                decimal interestToDate = CalculateAccruedInterestUpToDate(fd, today);
                decimal accruedInterest = (fd.AccruedInterest ?? 0m) ;

                decimal principalAvailable = fd.CurrentBalance ?? fd.PrincipalAmount;
                decimal totalAvailable = principalAvailable + accruedInterest;

                if (amount > totalAvailable)
                {
                    TempData["Error"] = $"Requested amount ₹{amount:N2} exceeds available balance ₹{totalAvailable:N2}.";
                    return RedirectToAction("Withdraw", new { id });
                }

                


               
                bool isEarly = fd.MaturityDate.HasValue && today < fd.MaturityDate.Value.Date;
                decimal penaltyPercent = isEarly ? (fd.EarlyWithdrawalPenaltyPercent ?? 0m) : 0m;
                decimal penalty = Math.Round(amount * penaltyPercent / 100m, 2);

              
                decimal payoutInterest = Math.Min(amount, accruedInterest);
                decimal payoutPrincipal = Math.Min(amount - payoutInterest, principalAvailable);

                decimal newAccruedInterest = Math.Max(accruedInterest - payoutInterest, 0m);
                decimal newPrincipalBalance = Math.Max(principalAvailable - payoutPrincipal, 0m);

                decimal grossPayout = payoutInterest + payoutPrincipal;
                decimal netPayout = Math.Round(grossPayout - penalty, 2);

                bool isFDFullyClosed = newPrincipalBalance <= 0m && newAccruedInterest <= 0m;

              
                var ledger = new FDLedger
                {
                    FDMasterId = fd.Id,
                    EntryDate = DateTime.Now,
                    DebitAmount = grossPayout,
                    CreditAmount = 0m,
                    BalanceBefore = totalAvailable,
                    BalanceAfter = newPrincipalBalance + newAccruedInterest,
                    TransactionType = Models.FD_Master_Model.TransactionType.Debit,
                    TransactionReference = $"WDR-{requestId:D6}-{DateTime.Now:yyyyMMddHHmm}",
                    IsPosted = true,
                    PostedDate = DateTime.Now,
                    Remarks = $"Withdrawal | Principal: ₹{payoutPrincipal:N2} | " +
                                            $"Interest: ₹{payoutInterest:N2} | " +
                                            $"Penalty: ₹{penalty:N2} | " +
                                            $"Net Payout: ₹{netPayout:N2} | " +
                                            $"Mode: {mode} | " +
                                            $"{(isEarly ? "EARLY WITHDRAWAL" : "WITHDRAWAL")}",
                    CreatedAt = DateTime.Now,
                    CreatedByUserId = null   
                };

               
                fd.CurrentBalance = newPrincipalBalance;
                fd.AccruedInterest = newAccruedInterest;
                fd.LastInterestAppliedDate = today;
                fd.UpdatedAt = DateTime.Now;

                if (isFDFullyClosed)
                {
                    fd.Status = FDStatus.Closed;
                    fd.UpdatedAt = DateTime.Now;
                }

                
                withdrawalRequest.PrincipalPaid = payoutPrincipal;
                withdrawalRequest.InterestPaid = payoutInterest;
                withdrawalRequest.ApprovedAmount = grossPayout;
                withdrawalRequest.PenaltyAmount = penalty;
                withdrawalRequest.NetPayout = netPayout;
                withdrawalRequest.PenaltyPercent = penaltyPercent;
               // withdrawalRequest.Status = FDWithdrawalStatus.Paid;
                withdrawalRequest.PaidAt = DateTime.Now;
                withdrawalRequest.ActionBy = User?.Identity?.Name ?? "System";
                withdrawalRequest.TransactionMode = mode;
                withdrawalRequest.ToBankAccountId = toBankAccountId;
                withdrawalRequest.UpdatedAt = DateTime.Now;
               
                await _notificationHelper.AddNotification(
                       "FD Withdrawal Processed",
                       $"FD withdrawal processed for member {fd.Member?.MemberFullName}. Net Payout: ₹{netPayout:N2}.",
                        NotificationType.Info
                );

                _context.FDLedgers.Add(ledger);
                _context.FDMasters.Update(fd);
                _context.FDWithdrawalRequests.Update(withdrawalRequest);

                await _context.SaveChangesAsync();
                await dbTx.CommitAsync();

              
                string closedMsg = isFDFullyClosed ? " FD has been fully closed." : "";
                TempData["SuccessMessage"] =
                    $"Withdrawal processed successfully! Net Payout: ₹{netPayout:N2}" +
                    (penalty > 0 ? $" (Penalty applied: ₹{penalty:N2})." : ".") +
                    closedMsg;

                return RedirectToAction("CreateFDWithdrawToBankTransaction",
                                        "BankTransactions",
                                        new { fdId = fd.Id, ledgerId = ledger.Id });
            }
            catch (Exception ex)
            {
                await dbTx.RollbackAsync();
                TempData["Error"] = "An error occurred while processing the withdrawal. " + ex.Message;
                return RedirectToAction("Withdraw", new { id });
            }
        }


        private decimal CalculateAccruedInterestUpToDate(FDMaster fd, DateTime upToDate)
        {
           
            if (fd.MaturityDate.HasValue && upToDate > fd.MaturityDate.Value.Date)
            {
                upToDate = fd.MaturityDate.Value.Date;
            }

            DateTime fromDate = fd.LastInterestAppliedDate?.Date ?? fd.StartDate.Date;

            if (upToDate <= fromDate)
                return 0m;

            decimal principal = fd.CurrentBalance ?? fd.PrincipalAmount;
            decimal annualRate = fd.InterestRate / 100m;

            if (fd.InterestCalculation == InterestCalculationType.Simple)
            {
                decimal days = (decimal)(upToDate - fromDate).TotalDays;
                return Math.Round(principal * annualRate * days / 365m, 2);
            }
            else
            {
                int periodsPerYear = (int)(fd.InterestFrequency ?? InterestFrequency.Monthly);
                decimal ratePerPeriod = annualRate / periodsPerYear;

                double totalDays = (upToDate - fromDate).TotalDays;
                double daysPerPeriod = 365.0 / periodsPerYear;
                double periods = totalDays / daysPerPeriod;

                decimal maturity = principal * (decimal)Math.Pow((double)(1 + ratePerPeriod), periods);
                return Math.Round(maturity - principal, 2);
            }
        }

        private async Task LoadBankAccountsAsync(int? selectedId = null)
        {
            var banks = await _context.BankAccounts
                .Where(b => b.IsActive)
                .ToListAsync();

            ViewBag.BankAccounts = new SelectList(
                banks,
                "Id",
                "AccountName",
                selectedId
            );
        }


        private bool FDMasterExists(int id)
        {
            return _context.FDMasters.Any(e => e.Id == id);
        }
    }
}
