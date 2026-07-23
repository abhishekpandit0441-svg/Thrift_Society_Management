using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model;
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
    public class OfficeExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OfficeExpensesController(ApplicationDbContext context)
        {
            _context = context;
        }

       
        public async Task<IActionResult> Index()
        {
            return View(await _context.OfficeExpenses.ToListAsync());
        }

     
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officeExpense = await _context.OfficeExpenses
                .FirstOrDefaultAsync(m => m.ExpenseId == id);
            if (officeExpense == null)
            {
                return NotFound();
            }

            return View(officeExpense);
        }

     
        public IActionResult Create()
        {
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.PaymentMethods = new SelectList(Enum.GetValues(typeof(PaymentMethodType)));


            return View();
        }

     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ExpenseId,ExpenseTitle,Description,Amount,ExpenseDate,Category,Department,PaymentMethod,PaymentDate,TaxAmount,Notes")] OfficeExpense officeExpense)
        {
            if (ModelState.IsValid)
            {
                _context.Add(officeExpense);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.PaymentMethods = new SelectList(Enum.GetValues(typeof(PaymentMethodType)));


            return View(officeExpense);
        }

    
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.PaymentMethods = new SelectList(Enum.GetValues(typeof(PaymentMethodType)));

            var officeExpense = await _context.OfficeExpenses.FindAsync(id);
            if (officeExpense == null)
            {
                return NotFound();
            }
            return View(officeExpense);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ExpenseId,ExpenseTitle,Description,Amount,ExpenseDate,Category,Department,PaymentMethod,PaymentDate,TaxAmount,Notes")] OfficeExpense officeExpense)
        {
            if (id != officeExpense.ExpenseId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(officeExpense);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OfficeExpenseExists(officeExpense.ExpenseId))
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
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.PaymentMethods = new SelectList(Enum.GetValues(typeof(PaymentMethodType)));

            return View(officeExpense);
        }

   
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var officeExpense = await _context.OfficeExpenses
                .FirstOrDefaultAsync(m => m.ExpenseId == id);
            if (officeExpense == null)
            {
                return NotFound();
            }

            return View(officeExpense);
        }

    
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var officeExpense = await _context.OfficeExpenses.FindAsync(id);
            if (officeExpense != null)
            {
                _context.OfficeExpenses.Remove(officeExpense);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool OfficeExpenseExists(int id)
        {
            return _context.OfficeExpenses.Any(e => e.ExpenseId == id);
        }
    }
}
