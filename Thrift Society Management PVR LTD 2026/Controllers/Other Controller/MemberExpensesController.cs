using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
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
    public class MemberExpensesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MemberExpensesController(ApplicationDbContext context)
        {
            _context = context;
        }

      
        public async Task<IActionResult> Index()
        {
            return View(await _context.MemberExpenses.ToListAsync());
        }

      
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberExpense = await _context.MemberExpenses
                .FirstOrDefaultAsync(m => m.ExpenseId == id);
            if (memberExpense == null)
            {
                return NotFound();
            }

            return View(memberExpense);
        }

       
        public IActionResult Create()
        {
           
            return View();
        }

     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MemberExpense memberExpense)
        {
            if (ModelState.IsValid)
            {
                _context.Add(memberExpense);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.PaymentMethods = new SelectList(Enum.GetValues(typeof(PaymentMethodType)));



            return View(memberExpense);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberExpense = await _context.MemberExpenses.FindAsync(id);
            if (memberExpense == null)
            {
                return NotFound();
            }
            return View(memberExpense);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,  MemberExpense memberExpense)
        {
            if (id != memberExpense.ExpenseId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(memberExpense);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!MemberExpenseExists(memberExpense.ExpenseId))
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
            return View(memberExpense);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberExpense = await _context.MemberExpenses
                .FirstOrDefaultAsync(m => m.ExpenseId == id);
            if (memberExpense == null)
            {
                return NotFound();
            }

            return View(memberExpense);
        }

      
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var memberExpense = await _context.MemberExpenses.FindAsync(id);
            if (memberExpense != null)
            {
                _context.MemberExpenses.Remove(memberExpense);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MemberExpenseExists(int id)
        {
            return _context.MemberExpenses.Any(e => e.ExpenseId == id);
        }
    }
}
