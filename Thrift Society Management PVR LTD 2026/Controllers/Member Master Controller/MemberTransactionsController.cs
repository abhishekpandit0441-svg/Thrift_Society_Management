using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class MemberTransactionsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MemberTransactionsController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, TransactionType? transactionType, PaymentMode? paymentMode)
        {
            try
            {
                var query = _context.MemberTransactions
                    .Include(m => m.Member)
                    .AsQueryable();

             
                if (startDate.HasValue)
                    query = query.Where(x => x.CreatedAt >= startDate.Value);

                if (endDate.HasValue)
                    query = query.Where(x => x.CreatedAt <= endDate.Value.AddDays(1));

            
                if (transactionType.HasValue)
                    query = query.Where(x => x.TransactionType == transactionType.Value);

                if (paymentMode.HasValue)
                    query = query.Where(x => x.PaymentMode == paymentMode.Value);

                ViewBag.TransactionTypes = new SelectList(
                    Enum.GetValues(typeof(TransactionType))
                        .Cast<TransactionType>()
                        .Select(t => new { Value = t, Text = t.ToString() }),
                    "Value",
                    "Text"
                );

                ViewBag.PaymentModes = new SelectList(
                    Enum.GetValues(typeof(PaymentMode))
                        .Cast<PaymentMode>()
                        .Select(p => new { Value = p, Text = p.ToString() }),
                    "Value",
                    "Text"
                );

               
                ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
                ViewBag.SelectedTransactionType = transactionType;
                ViewBag.SelectedPaymentMode = paymentMode;

               
                var data = await query
                    .OrderByDescending(x => x.CreatedAt)
                    .ToListAsync();

                return View(data);
            }
            catch (Exception ex)
            {
                TempData["error"] = "An error occurred while loading transactions: " + ex.Message;
                return RedirectToAction("Error");
            }
        }



        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberTransaction = await _context.MemberTransactions
                .Include(m => m.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (memberTransaction == null)
            {
                return NotFound();
            }

            return View(memberTransaction);
        }

        public IActionResult Create()
        {
            try
            {
                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName");

                ViewBag.TransactionTypes = new SelectList(
                    Enum.GetValues(typeof(TransactionType))
                        .Cast<TransactionType>()
                        .Select(t => new { Value = t, Text = t.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Type --" });

                ViewBag.PaymentModes = new SelectList(
                    Enum.GetValues(typeof(PaymentMode))
                        .Cast<PaymentMode>()
                        .Select(p => new { Value = p, Text = p.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Mode --" });

                return View();
            }
            catch (Exception ex)
            {
               
                TempData["error"] = "An error occurred while loading the form: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MemberTransaction memberTransaction)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    memberTransaction.CreatedAt = DateTime.UtcNow;
                    _context.Add(memberTransaction);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Details), new { id = memberTransaction.Id });
                }

               
                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", memberTransaction.MemberId);

                ViewBag.TransactionTypes = new SelectList(
                    Enum.GetValues(typeof(TransactionType))
                        .Cast<TransactionType>()
                        .Select(t => new { Value = t, Text = t.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Type --" });

                ViewBag.PaymentModes = new SelectList(
                    Enum.GetValues(typeof(PaymentMode))
                        .Cast<PaymentMode>()
                        .Select(p => new { Value = p, Text = p.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Mode --" });

                return View(memberTransaction);
            }
            catch (Exception ex)
            {
              
                TempData["error"] = "An error occurred while saving the transaction: " + ex.Message;

                
                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName", memberTransaction?.MemberId);

                ViewBag.TransactionTypes = new SelectList(
                    Enum.GetValues(typeof(TransactionType))
                        .Cast<TransactionType>()
                        .Select(t => new { Value = t, Text = t.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Type --" });

                ViewBag.PaymentModes = new SelectList(
                    Enum.GetValues(typeof(PaymentMode))
                        .Cast<PaymentMode>()
                        .Select(p => new { Value = p, Text = p.ToString() }),
                    "Value",
                    "Text",
                    null
                ).Prepend(new SelectListItem { Value = "", Text = "-- Select Mode --" });

                return View(memberTransaction);
            }
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberTransaction = await _context.MemberTransactions.FindAsync(id);
            if (memberTransaction == null)
            {
                return NotFound();
            }
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Email", memberTransaction.MemberId);
         
            ViewBag.TransactionTypes = new SelectList(
                Enum.GetValues(typeof(TransactionType))
                    .Cast<TransactionType>()
                    .Select(t => new { Value = t, Text = t.ToString() }),
                "Value",
                "Text",
                null 
            ).Prepend(new SelectListItem { Value = "", Text = "-- Select Type --" });

          
            ViewBag.PaymentModes = new SelectList(
                Enum.GetValues(typeof(PaymentMode))
                    .Cast<PaymentMode>()
                    .Select(p => new { Value = p, Text = p.ToString() }),
                "Value",
                "Text",
                null
            ).Prepend(new SelectListItem { Value = "", Text = "-- Select Mode --" });

            return View(memberTransaction);
        }

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,MemberId,TransactionDate,Amount,TransactionType,Description,PaymentMode,ReferenceNumber,BalanceAfterTransaction,CreatedAt,UpdatedAt,IsDeleted,LedgerAccount,ApprovedBy")] MemberTransaction memberTransaction)
        {
            if (id != memberTransaction.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(memberTransaction);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MemberTransactionExists(memberTransaction.Id))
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
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "Email", memberTransaction.MemberId);
           
            ViewBag.TransactionTypes = new SelectList(
                Enum.GetValues(typeof(TransactionType))
                    .Cast<TransactionType>()
                    .Select(t => new { Value = t, Text = t.ToString() }),
                "Value",
                "Text",
                null 
            ).Prepend(new SelectListItem { Value = "", Text = "-- Select Type --" });

            
            ViewBag.PaymentModes = new SelectList(
                Enum.GetValues(typeof(PaymentMode))
                    .Cast<PaymentMode>()
                    .Select(p => new { Value = p, Text = p.ToString() }),
                "Value",
                "Text",
                null
            ).Prepend(new SelectListItem { Value = "", Text = "-- Select Mode --" });

            return View(memberTransaction);
        }

     
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberTransaction = await _context.MemberTransactions
                .Include(m => m.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (memberTransaction == null)
            {
                return NotFound();
            }

            return View(memberTransaction);
        }

      
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var memberTransaction = await _context.MemberTransactions.FindAsync(id);
            if (memberTransaction != null)
            {
                _context.MemberTransactions.Remove(memberTransaction);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MemberTransactionExists(int id)
        {
            return _context.MemberTransactions.Any(e => e.Id == id);
        }
    }
}
