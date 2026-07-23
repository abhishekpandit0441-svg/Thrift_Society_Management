using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Microsoft.AspNetCore.Authorization;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class FDLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FDLedgersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.FDLedgers.Include(f => f.FDMaster);
            return View(await applicationDbContext.ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var fDLedger = await _context.FDLedgers
                .Include(f => f.FDMaster)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDLedger == null) return NotFound();

            return View(fDLedger);
        }












        [HttpGet]
        public IActionResult Create(int fdMasterId)
        {
            var fd = _context.FDMasters
                .Include(x => x.Member)
                .FirstOrDefault(x => x.Id == fdMasterId);

            if (fd == null)
                return NotFound();


            var lastLedger = _context.FDLedgers
                .Where(x => x.FDMasterId == fdMasterId)
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();

            decimal previousBalance = lastLedger?.BalanceAfter ?? 0;

            var model = new FDLedger
            {
                FDMasterId = fdMasterId,
                Balance = previousBalance,
                BalanceBefore = previousBalance
            };


            ViewBag.MemberName = fd.Member?.MemberFullName;
            ViewBag.MemberCode = fd.Member?.MemberCode;
            ViewBag.Mobile = fd.Member?.MobileNumber;
            ViewBag.FDNumber = fd.Id;
            ViewBag.CurrentBalance = previousBalance;
            ViewBag.Msg = $"FD No: {fd.FDNumber} | " +
                $"Member Name: {fd.Member?.MemberFullName} | " +
                $"Member Code: {fd.Member?.MemberCode} | " +
                $"Current Balance: ₹{fd.CurrentBalance} ";

            return View(model);
        }






        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FDMasterId,EntryDate,CreditAmount,DebitAmount,Remarks")] FDLedger fDLedger)
        {
            if (ModelState.IsValid)
            {
                var lastLedger = await _context.FDLedgers
                    .Where(l => l.FDMasterId == fDLedger.FDMasterId)
                    .OrderByDescending(l => l.Id)
                    .FirstOrDefaultAsync();

                decimal previousBalance = lastLedger?.Balance ?? 0m;
                fDLedger.Balance = previousBalance + fDLedger.CreditAmount - (fDLedger.DebitAmount ?? 0m);

                fDLedger.BalanceBefore = lastLedger?.BalanceAfter ?? 0m;

                decimal debit = fDLedger.DebitAmount ?? 0m;
                fDLedger.BalanceAfter = fDLedger.BalanceBefore + fDLedger.CreditAmount - debit;

                fDLedger.CreatedAt = DateTime.Now;
                fDLedger.IsPosted = true;
                fDLedger.PostedDate = DateTime.Now;

                _context.FDLedgers.Add(fDLedger);

                // Update FD Master balance
                var fdMaster = await _context.FDMasters.FindAsync(fDLedger.FDMasterId);
                if (fdMaster != null)
                {
                    fdMaster.CurrentBalance = fDLedger.Balance;

                    if (fdMaster.CurrentBalance <= 0)
                        fdMaster.Status = FDStatus.Closed;

                    _context.FDMasters.Update(fdMaster);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Ledger for FD No: {fdMaster.FDNumber} created successfully!";

                return RedirectToAction("Details", "FDMasters", new { id = fDLedger.FDMasterId });
                // return RedirectToAction(nameof(Index));
            }

            return View(fDLedger);
        }







        //[HttpGet]
        //public async Task<JsonResult> GetPreviousBalance(int fdMasterId)
        //{
        //    var lastLedger = await _context.FDLedgers
        //        .Where(l => l.FDMasterId == fdMasterId)
        //        .OrderByDescending(l => l.Id)
        //        .FirstOrDefaultAsync();

        //    decimal previousBalance = lastLedger != null ? lastLedger.Balance : 0m;
        //    return Json(previousBalance);
        //}






        [HttpGet]
        public async Task<IActionResult> PaymentByMember(int memberId)
        {
            var fdMaster = await _context.FDMasters
                .Where(f => f.MemberId == memberId && f.Status == FDStatus.Active)
                .FirstOrDefaultAsync();

            if (fdMaster == null)
                return NotFound("No active FD found for this member.");

            return RedirectToAction("Payment", new { fdMasterId = fdMaster.Id });
        }




        //   [HttpGet]
        //   public async Task<IActionResult> Payment(int fdMasterId)
        //   {
        //       var fdMaster = await _context.FDMasters
        //           .Include(f => f.Member)
        //           .FirstOrDefaultAsync(f => f.Id == fdMasterId);

        //       if (fdMaster == null) return NotFound();

        //       var lastLedger = await _context.FDLedgers
        //           .Where(l => l.FDMasterId == fdMasterId)
        //           .OrderByDescending(l => l.EntryDate)
        //           .FirstOrDefaultAsync();

        //       decimal previousBalance = lastLedger?.Balance ?? fdMaster.CurrentBalance ?? 0m;

        //       ViewData["FDMaster"] = fdMaster;
        //       ViewData["PreviousBalance"] = previousBalance;

        //       ViewBag.FDMasterId = new SelectList(
        //    _context.FDMasters.Where(f => f.Id == fdMasterId).ToList(),
        //    "Id",
        //    "FDNumber",
        //    fdMasterId
        //);

        //       var model = new FDLedger
        //       {
        //           FDMasterId = fdMasterId,
        //           EntryDate = DateTime.Now
        //       };


        //       return View(model);
        //   }



        [HttpGet]
        public async Task<IActionResult> Payment(int id)
        {
            var fdMaster = await _context.FDMasters
                .Include(f => f.Member)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (fdMaster == null) return NotFound();

            var lastLedger = await _context.FDLedgers
                .Where(l => l.FDMasterId == id)
                .OrderByDescending(l => l.EntryDate)
                .FirstOrDefaultAsync();

            decimal previousBalance = lastLedger?.Balance ?? fdMaster.CurrentBalance ?? 0m;

            ViewData["FDMaster"] = fdMaster;
            ViewData["PreviousBalance"] = previousBalance;

            ViewBag.FDMasterId = new SelectList(
                _context.FDMasters.Where(f => f.Id == id).ToList(),
                "Id",
                "FDNumber",
                id
            );

            var model = new FDLedger
            {
                FDMasterId = id,
                EntryDate = DateTime.Now
            };

            return View(model);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payment([Bind("FDMasterId,CreditAmount,Remarks")] FDLedger payment)
        {
            if (payment == null) return BadRequest();

            if (payment.CreditAmount <= 0)
            {
                ModelState.AddModelError(nameof(payment.CreditAmount), "Amount must be greater than zero.");
            }

            var fdMaster = await _context.FDMasters.FindAsync(payment.FDMasterId);
            if (fdMaster == null) ModelState.AddModelError("", "FD not found.");

            if (!ModelState.IsValid)
            {
                // repopulate for view
                var fd = await _context.FDMasters.Include(f => f.Member).FirstOrDefaultAsync(f => f.Id == payment.FDMasterId);
                ViewData["FDMaster"] = fd;
                var lastLedger = await _context.FDLedgers.Where(l => l.FDMasterId == payment.FDMasterId)
                                                         .OrderByDescending(l => l.EntryDate)
                                                         .FirstOrDefaultAsync();
                ViewData["PreviousBalance"] = lastLedger?.Balance ?? fd?.CurrentBalance ?? 0m;
                return View(payment);
            }

            var last = await _context.FDLedgers
                .Where(l => l.FDMasterId == payment.FDMasterId)
                .OrderByDescending(l => l.EntryDate)
                .FirstOrDefaultAsync();

            decimal previousBalance = last?.Balance ?? fdMaster?.CurrentBalance ?? 0m;
            decimal newBalance = previousBalance + payment.CreditAmount;

            var ledger = new FDLedger
            {
                FDMasterId = payment.FDMasterId,
                EntryDate = DateTime.Now,
                CreditAmount = payment.CreditAmount,
                // debit not used for this payment
                BalanceBefore = previousBalance,
                BalanceAfter = newBalance,
                Remarks = payment.Remarks,
                CreatedAt = DateTime.Now
            };

            _context.FDLedgers.Add(ledger);

            if (fdMaster != null)
            {
                fdMaster.CurrentBalance = ledger.BalanceAfter;
                if (fdMaster.CurrentBalance > 0 && fdMaster.Status == FDStatus.Closed)
                    fdMaster.Status = FDStatus.Active;

                _context.FDMasters.Update(fdMaster);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "FDMasters", new { id = payment.FDMasterId });
        }




        //[HttpPost]
        // [ValidateAntiForgeryToken]
        //public async Task<IActionResult> Payment([Bind("FDMasterId,CreditAmount,Remarks")] FDLedger payment)
        //{
        //    if (payment == null) return BadRequest();

        //    if (payment.CreditAmount <= 0)
        //    {
        //        ModelState.AddModelError(nameof(payment.CreditAmount), "Amount must be greater than zero.");
        //    }

        //    var fdMaster = await _context.FDMasters.FindAsync(payment.FDMasterId);
        //    if (fdMaster == null) ModelState.AddModelError("", "FD not found.");

        //    if (!ModelState.IsValid)
        //    {
        //        // repopulate for view
        //        var fd = await _context.FDMasters.Include(f => f.Member).FirstOrDefaultAsync(f => f.Id == payment.FDMasterId);
        //        ViewData["FDMaster"] = fd;
        //        var lastLedger = await _context.FDLedgers.Where(l => l.FDMasterId == payment.FDMasterId).OrderByDescending(l => l.EntryDate).FirstOrDefaultAsync();
        //        ViewData["PreviousBalance"] = lastLedger?.Balance ?? fd?.CurrentBalance ?? 0m;
        //        return View(payment);
        //    }

        //    var last = await _context.FDLedgers
        //        .Where(l => l.FDMasterId == payment.FDMasterId)
        //        .OrderByDescending(l => l.EntryDate)
        //        .FirstOrDefaultAsync();

        //    decimal previousBalance = last?.Balance ?? fdMaster?.CurrentBalance ?? 0m;

        //    var ledger = new FDLedger
        //    {
        //        FDMasterId = payment.FDMasterId,
        //        EntryDate = DateTime.Now,
        //        CreditAmount = payment.CreditAmount,
        //        DebitAmount = null,
        //        Balance = previousBalance + payment.CreditAmount,
        //        Remarks = payment.Remarks
        //    };

        //    _context.FDLedgers.Add(ledger);

        //    if (fdMaster != null)
        //    {
        //        fdMaster.CurrentBalance = ledger.Balance;
        //        if (fdMaster.CurrentBalance > 0 && fdMaster.Status == FDStatus.Closed)
        //            fdMaster.Status = FDStatus.Active;

        //        _context.FDMasters.Update(fdMaster);
        //    }

        //    await _context.SaveChangesAsync();
        //    return RedirectToAction("Details", "FDMasters", new { id = payment.FDMasterId });
        //}


        [HttpGet]
        public async Task<decimal> GetPreviousBalance(int fdMasterId)
        {
            var lastLedger = await _context.FDLedgers
                .Where(l => l.FDMasterId == fdMasterId)
                .OrderByDescending(l => l.EntryDate)
                .FirstOrDefaultAsync();

            return lastLedger != null ? lastLedger.Balance : 0;
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var fDLedger = await _context.FDLedgers.FindAsync(id);
            if (fDLedger == null) return NotFound();

            ViewData["FDMasterId"] = new SelectList(_context.FDMasters, "Id", "Id", fDLedger.FDMasterId);
            return View(fDLedger);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FDMasterId,EntryDate,CreditAmount,DebitAmount,Remarks")] FDLedger fDLedger)
        {
            if (id != fDLedger.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var existingLedger = await _context.FDLedgers.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
                    if (existingLedger == null) return NotFound();

                    var previousLedgers = await _context.FDLedgers
                        .Where(l => l.FDMasterId == fDLedger.FDMasterId && l.Id != id)
                        .OrderBy(l => l.EntryDate)
                        .ToListAsync();

                    decimal balance = 0;
                    foreach (var ledger in previousLedgers)
                    {
                        balance += ledger.CreditAmount - (ledger.DebitAmount ?? 0m );
                    }

                    fDLedger.Balance = balance + fDLedger.CreditAmount - (fDLedger.DebitAmount ?? 0);

                    _context.Update(fDLedger);
                    await _context.SaveChangesAsync();

                    var subsequentLedgers = await _context.FDLedgers
                        .Where(l => l.FDMasterId == fDLedger.FDMasterId && l.EntryDate > fDLedger.EntryDate)
                        .OrderBy(l => l.EntryDate)
                        .ToListAsync();

                    foreach (var ledger in subsequentLedgers)
                    {
                        balance += ledger.CreditAmount - (ledger.DebitAmount ?? 0);
                          ledger.Balance = balance;
                        _context.Update(ledger);
                    }

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FDLedgerExists(fDLedger.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["FDMasterId"] = new SelectList(_context.FDMasters, "Id", "Id", fDLedger.FDMasterId);
            return View(fDLedger);
        }




        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var fDLedger = await _context.FDLedgers
                .Include(f => f.FDMaster)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDLedger == null) return NotFound();

            return View(fDLedger);
        }




        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fDLedger = await _context.FDLedgers.FindAsync(id);
            if (fDLedger != null) _context.FDLedgers.Remove(fDLedger);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }



        private bool FDLedgerExists(int id)
        {
            return _context.FDLedgers.Any(e => e.Id == id);
        }
    }
}
