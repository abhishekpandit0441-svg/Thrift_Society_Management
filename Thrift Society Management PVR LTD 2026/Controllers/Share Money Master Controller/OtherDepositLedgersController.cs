using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Microsoft.AspNetCore.Authorization;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class OtherDepositLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OtherDepositLedgersController(ApplicationDbContext context)
        {
            _context = context;
        }

    


        public async Task<IActionResult> Index(string? search, int? memberId)
        {
            var query = _context.OtherDepositLedgers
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





        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var entry = await _context.OtherDepositLedgers
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (entry == null) return NotFound();

            
            ViewBag.Member = entry.Member;

            
            ViewBag.Ledgers = await _context.OtherDepositLedgers
                .Where(x => x.MemberId == entry.MemberId && !x.IsDeleted)
                .ToListAsync();

            return View(entry);
        }





        //[HttpGet]
        //public async Task<IActionResult> Create(int memberId)
        //{
        //    ViewBag.MemberId = memberId;
        //    var member = await _context.Members
        //        .AsNoTracking()
        //        .FirstOrDefaultAsync(m => m.Id == memberId);

        //    if (member == null)
        //    {
        //        TempData["ErrorMessage"] = "Member not found.";
        //        return RedirectToAction("Index");
        //    }

        //    ViewBag.Member = member;


        //    var last = await _context.OtherDepositLedgers
        //        .Where(x => x.MemberId == memberId && !x.IsDeleted)
        //        .OrderByDescending(x => x.Date)
        //        .ThenByDescending(x => x.Id)
        //        .FirstOrDefaultAsync();

        //    ViewBag.LastBalance = last?.Balance ?? 0m;

        //    var model = new OtherDepositLedger
        //    {
        //        MemberId = memberId,
        //        Date = DateTime.Today
        //    };

        //    return View(model);
        //}








        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Create(OtherDepositLedger model)
        //{

        //    var memberExists = await _context.Members.AnyAsync(m => m.Id == model.MemberId);
        //    if (!memberExists)
        //    {
        //        ModelState.AddModelError("", "Invalid Member.");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        ViewBag.Member = await _context.Members
        //            .AsNoTracking()
        //            .FirstOrDefaultAsync(m => m.Id == model.MemberId);

        //        ViewBag.LastBalance = await _context.OtherDepositLedgers
        //            .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
        //            .OrderByDescending(x => x.Date)
        //            .Select(x => x.Balance)
        //            .FirstOrDefaultAsync();

        //        return View(model);
        //    }

        //    var last = await _context.OtherDepositLedgers
        //        .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
        //        .OrderByDescending(x => x.Date)
        //        .ThenByDescending(x => x.Id)
        //        .FirstOrDefaultAsync();

        //    decimal lastBalance = last?.Balance ?? 0m;
        //    model.Balance = Math.Round(lastBalance + model.Deposit - model.Withdraw, 2);

        //    model.CreatedAt = DateTime.UtcNow;
        //    model.CreatedBy ??= User?.Identity?.Name ?? "System";

        //    _context.OtherDepositLedgers.Add(model);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Other Deposit entry saved successfully.";

        //    return RedirectToAction("Ledger", "Members",
        //        new { memberId = model.MemberId });

        //        //return RedirectToAction(
        //        //              nameof(Details),
        //        //              new { id = model.Id, type = "OD" }
        //        // );

        //}

        [HttpGet]
        public async Task<IActionResult> Create(int memberId)
        {
            try
            {
                ViewBag.MemberId = memberId;
                var member = await _context.Members
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.Id == memberId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("Index");
                }

                ViewBag.Member = member;

               
                var lastCD = await _context.CompulsoryDepositLedgers
                    .Where(x => x.MemberId == memberId && !x.IsDeleted)
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Select(x => x.Balance)
                    .FirstOrDefaultAsync();

               
                var lastOD = await _context.OtherDepositLedgers
                    .Where(x => x.MemberId == memberId && !x.IsDeleted)
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.Id)
                    .Select(x => x.Balance)
                    .FirstOrDefaultAsync();

              
                ViewBag.LastBalance = lastCD + lastOD;

                var model = new OtherDepositLedger
                {
                    MemberId = memberId,
                    Date = DateTime.Today,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = User?.Identity?.Name ?? "Admin"
                };

                return View(model);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Something went wrong. Please try again later.";
               
                return RedirectToAction("Index");
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OtherDepositLedger model)
        {
            try
            {
                var memberExists = await _context.Members.AnyAsync(m => m.Id == model.MemberId);
                if (!memberExists)
                {
                    ModelState.AddModelError("", "Invalid Member.");
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Member = await _context.Members
                        .AsNoTracking()
                        .FirstOrDefaultAsync(m => m.Id == model.MemberId);

                    var lastCD = await _context.CompulsoryDepositLedgers
                        .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
                        .OrderByDescending(x => x.Date)
                        .ThenByDescending(x => x.Id)
                        .Select(x => x.Balance)
                        .FirstOrDefaultAsync();

                    var lastOD = await _context.OtherDepositLedgers
                        .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
                        .OrderByDescending(x => x.Date)
                        .ThenByDescending(x => x.Id)
                        .Select(x => x.Balance)
                        .FirstOrDefaultAsync();

                    ViewBag.LastBalance = lastCD + lastOD;

                    return View(model);
                }

               
                var lastCDBalance = await _context.CompulsoryDepositLedgers
                    .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.Id)
                    .Select(x => x.Balance)
                    .FirstOrDefaultAsync();

               
                var lastODBalance = await _context.OtherDepositLedgers
                    .Where(x => x.MemberId == model.MemberId && !x.IsDeleted)
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.Id)
                    .Select(x => x.Balance)
                    .FirstOrDefaultAsync();

                decimal lastBalance = lastCDBalance + lastODBalance;

                model.Balance = Math.Round(lastBalance + model.Deposit - model.Withdraw, 2);

                model.CreatedAt = DateTime.UtcNow;
                model.CreatedBy ??= User?.Identity?.Name ?? "Admin";

                _context.OtherDepositLedgers.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Other Deposit entry saved successfully.";

                return RedirectToAction("Ledger", "Members",
                    new { memberId = model.MemberId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Something went wrong. Please try again later.";
                // Optional: log ex.Message
                return RedirectToAction("Index");
            }
        }






        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var entry = await _context.OtherDepositLedgers.FindAsync(id);
            if (entry == null || entry.IsDeleted) return NotFound();

            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName", entry.MemberId);
            return View(entry);
        }

       




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, OtherDepositLedger model)
        {
            if (id != model.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.MemberFullName).ToListAsync(), "Id", "MemberFullName", model.MemberId);
                return View(model);
            }

            try
            {
               
                var previous = await _context.OtherDepositLedgers
                    .Where(x => x.MemberId == model.MemberId && x.Id != model.Id && !x.IsDeleted && x.Date <= model.Date)
                    .OrderByDescending(x => x.Date)
                    .ThenByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                decimal prevBal = previous?.Balance ?? 0m;
                model.Balance = Math.Round(prevBal + model.Deposit - model.Withdraw, 2);

                model.CreatedBy ??= "System";

                _context.Update(model);
                await _context.SaveChangesAsync();

             

                TempData["SuccessMessage"] = "Entry updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!OtherDepositLedgerExists(model.Id)) return NotFound();
                throw;
            }
        }

    




        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var entry = await _context.OtherDepositLedgers
                .Include(x => x.Member)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (entry == null) return NotFound();
            return View(entry);
        }

       
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var entry = await _context.OtherDepositLedgers.FindAsync(id);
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

            var entries = await _context.OtherDepositLedgers
                .Where(x => x.MemberId == memberId && !x.IsDeleted)
                .OrderBy(x => x.Date)
                .ToListAsync();

            ViewBag.Member = member;
            return View("MemberOtherDepositLedger", entries);
        }

        private bool OtherDepositLedgerExists(int id)
        {
            return _context.OtherDepositLedgers.Any(e => e.Id == id);
        }
    }
}