using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Interfaces;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Linq;
using System.Threading.Tasks;


namespace ERP_Drift_Society.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class CompulsoryDepositLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemberService _memberService;

        public CompulsoryDepositLedgersController(ApplicationDbContext context, IMemberService memberService)
        {
            _context = context;
            _memberService = memberService;
        }


        public async Task<IActionResult> Index(string? search, int? memberId)
        {
            var query = _context.CompulsoryDepositLedgers
                .Include(x => x.Member)
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            if (memberId.HasValue && memberId.Value > 0)
                query = query.Where(x => x.MemberId == memberId.Value);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(x =>
                    (x.Particulars != null && x.Particulars.ToLower().Contains(search)) ||
                    (x.Member != null && (x.Member.MemberFullName.ToLower().Contains(search) || (x.Member.MemberCode ?? "").ToLower().Contains(search)))
                );
            }

            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName");
            var list = await query.OrderByDescending(x => x.Date).ToListAsync();
            return View(list);
        }


      


        public async Task<IActionResult> Details(int id, string type)
        {
            if (string.IsNullOrEmpty(type))
                return NotFound();

            MemberLedgerVM? model = null;

            switch (type.ToUpper())
            {
                case "CD":
                    var cd = await _context.CompulsoryDepositLedgers
                        .Include(x => x.Member)
                        .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                    if (cd == null) return NotFound();

                    model = new MemberLedgerVM
                    {
                        LedgerType = "CD",
                        Id = cd.Id,
                        Date = cd.Date,
                        Deposit = cd.Deposit,
                        Withdraw = cd.Withdraw,
                        Balance = cd.Balance,
                        Particulars = cd.Particulars,
                        MemberId = cd.MemberId ?? 0,
                        MemberFullName = cd.Member?.MemberFullName ?? "N/A",
                        MemberCode = cd.Member?.MemberCode ?? "N/A",
                        AadhaarNumber = cd.Member?.AadharNumber ?? "-",
                        PanCardNumber = cd.Member?.PanCardNumber ?? "-",
                        CreatedBy = cd.CreatedBy ?? "System",
                        CreatedAt = cd.CreatedAt
                    };
                    break;

                case "OD":
                    var od = await _context.OtherDepositLedgers
                        .Include(x => x.Member)
                        .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                    if (od == null) return NotFound();

                    model = new MemberLedgerVM
                    {
                        LedgerType = "OD",
                        Id = od.Id,
                        Date = od.Date,
                        Deposit = od.Deposit,
                        Withdraw = od.Withdraw,
                        Balance = od.Balance,
                        Particulars = od.Particulars,
                        MemberId = od.MemberId ?? 0,
                        MemberFullName = od.Member?.MemberFullName ?? "N/A",
                        MemberCode = od.Member?.MemberCode ?? "N/A",
                        AadhaarNumber = od.Member?.AadharNumber ?? "-",
                        PanCardNumber = od.Member?.PanCardNumber ?? "-",
                        CreatedBy = od.CreatedBy ?? "System",
                        CreatedAt = od.CreatedAt
                    };
                    break;

                default:
                    return NotFound();
            }

           
            if (model == null) return NotFound();

            return View("Details", model); 
        }







        public async Task<IActionResult> Create(int? memberId)
        {
            ViewBag.MemberId = memberId;
            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName", memberId);
            var model = new CompulsoryDepositLedger
            {
               
                Date = DateTime.Today,
                CreatedAt = DateTime.UtcNow,    
                CreatedBy = User.Identity != null && User.Identity.IsAuthenticated ? User.Identity.Name : "Thrift Society Pvr Ltd New Delhi"

            };
            return View(model);
        }






        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(CompulsoryDepositLedger model)
        //{

        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName", model.MemberId);
        //        return View(model);
        //    }


        //    var last = await _context.CompulsoryDepositLedgers
        //        .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
        //        .OrderByDescending(x => x.Date)
        //        .ThenByDescending(x => x.Id)
        //        .FirstOrDefaultAsync();

        //    decimal lastBalance = last?.Balance ?? 0m;
        //    decimal newBalance = lastBalance + model.Deposit - model.Withdraw;
        //    model.Balance = Math.Round(newBalance, 2);

        //    model.CreatedAt = DateTime.UtcNow;
        //    if (string.IsNullOrEmpty(model.CreatedBy)) model.CreatedBy = "Admin";

        //    _context.CompulsoryDepositLedgers.Add(model);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Compulsory deposit entry saved.";


        //    return RedirectToAction(
        //                      nameof(Details),
        //                     new { id = model.Id, type = "CD" }
        //    );

        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CompulsoryDepositLedger model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Members = new SelectList(
                    await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(),
                    "Id",
                    "MemberFullName",
                    model.MemberId
                );
                return View(model);
            }

            
            decimal lastBalance = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
                .SumAsync(x => x.Deposit - x.Withdraw);

           
            decimal newBalance = lastBalance + model.Deposit - model.Withdraw;

            if (newBalance < 0)
            {
                ModelState.AddModelError("", "Final balance cannot be negative.");
                return View(model);
            }

            model.Balance = Math.Round(newBalance, 2);



            model.Source = "Manual";             
            model.SourceReferenceId = null;       

           
            model.CreatedAt = DateTime.UtcNow;

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                model.CreatedBy = User.Identity.Name;   
            }
            else
            {
                model.CreatedBy = "Thrift Society Pvr Ltd New Delhi";
            }

          
            _context.CompulsoryDepositLedgers.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Compulsory deposit entry saved successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = model.Id, type = "CD" }
            );
        }





        [HttpGet]
        public async Task<IActionResult> GetLastCompulsoryBalance(int memberId)
        {
            if (memberId <= 0)
                return Json(new { success = false, message = "Invalid memberId", lastBalance = 0m });

            var today = DateTime.Today;

            var last = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == memberId
                         && !x.IsDeleted
                         && x.Date <= today)   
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





        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var entry = await _context.CompulsoryDepositLedgers
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (entry == null) return NotFound();

            ViewBag.Members = new SelectList(
                await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(),
                "Id",
                "MemberFullName",
                entry.MemberId
            );

            return View(entry);
        }






        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(int id, CompulsoryDepositLedger model)
        //{
        //    if (id != model.Id) return NotFound();

        //    var existing = await _context.CompulsoryDepositLedgers
        //        .AsNoTracking()
        //        .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        //    if (existing == null) return NotFound();


        //    model.MemberId = existing.MemberId;

        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.Members = new SelectList(
        //            await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(),
        //            "Id",
        //            "MemberFullName",
        //            model.MemberId
        //        );
        //        return View(model);
        //    }

        //    var previous = await _context.CompulsoryDepositLedgers
        //        .Where(x => x.MemberId == model.MemberId
        //                 && x.Id != model.Id
        //                 && !x.IsDeleted
        //                 && x.Date <= model.Date)
        //        .OrderByDescending(x => x.Date)
        //        .ThenByDescending(x => x.Id)
        //        .FirstOrDefaultAsync();

        //    decimal prevBal = previous?.Balance ?? 0m;
        //    model.Balance = Math.Round(prevBal + model.Deposit - model.Withdraw, 2);

        //    model.CreatedBy ??= "System";

        //    _context.Update(model);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Entry updated successfully.";
        //    return RedirectToAction(nameof(Index));
        //}


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CompulsoryDepositLedger model)
        {
            if (id != model.Id) return NotFound();

            // ?? Existing entry (original)
            var existing = await _context.CompulsoryDepositLedgers
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (existing == null) return NotFound();

            // ?? MemberId immutable
            model.MemberId = existing.MemberId;

            if (!ModelState.IsValid)
            {
                ViewBag.Members = new SelectList(
                    await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(),
                    "Id",
                    "MemberFullName",
                    model.MemberId
                );
                return View(model);
            }

            // ?? 1?? PREVIOUS BALANCE (before this entry)
            decimal previousBalance = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == model.MemberId
                         && x.Id != model.Id
                         && !x.IsDeleted
                         && (x.Date < model.Date ||
                            (x.Date == model.Date && x.Id < model.Id)))
                .SumAsync(x => x.Deposit - x.Withdraw);

            // ?? 2?? UPDATE CURRENT BALANCE
            decimal newBalance = previousBalance + model.Deposit - model.Withdraw;

            if (newBalance < 0)
            {
                ModelState.AddModelError("", "Final balance cannot be negative.");
                return View(model);
            }

            existing.Date = model.Date;
            existing.Deposit = model.Deposit;
            existing.Withdraw = model.Withdraw;
            existing.Balance = Math.Round(newBalance, 2);
            existing.Particulars = model.Particulars;


            // ?? Source preserve (DO NOT CHANGE)
            existing.Source = existing.Source;
            existing.SourceReferenceId = existing.SourceReferenceId;
            existing.FinancialYear = model.FinancialYear;

            // ?? Audit
            existing.CreatedAt = existing.CreatedAt;
            existing.CreatedBy = existing.CreatedBy;

           

            _context.Update(existing);

            // ?? 3?? RECALCULATE NEXT ENTRIES (VERY IMPORTANT)
            var nextEntries = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == model.MemberId
                         && !x.IsDeleted
                         && (x.Date > existing.Date ||
                            (x.Date == existing.Date && x.Id > existing.Id)))
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Id)
                .ToListAsync();

            decimal runningBalance = existing.Balance;

            foreach (var entry in nextEntries)
            {
                runningBalance = runningBalance + entry.Deposit - entry.Withdraw;
                entry.Balance = Math.Round(runningBalance, 2);
                _context.Update(entry);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Compulsory deposit entry updated successfully.";

            return RedirectToAction(nameof(Index));
        }



        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var entry = await _context.CompulsoryDepositLedgers
                .Include(x => x.Member)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (entry == null) return NotFound();
            return View(entry);
        }

    


        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var entry = await _context.CompulsoryDepositLedgers.FindAsync(id);
            if (entry != null)
            {
               
                entry.IsDeleted = true;
                _context.Update(entry);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Entry deleted (soft).";
            }
            return RedirectToAction(nameof(Index));
        }

   



        public async Task<IActionResult> MemberLedger(int memberId)
        {
            var member = await _context.Members.FindAsync(memberId);
            if (member == null) return NotFound();

            var entries = await _context.CompulsoryDepositLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .ToListAsync();

            ViewBag.Member = member;
            return View("MemberCompulsoryLedger", entries);
        }

        private bool CompulsoryDepositLedgerExists(int id)
        {
            return _context.CompulsoryDepositLedgers.Any(e => e.Id == id);
        }
    }
}