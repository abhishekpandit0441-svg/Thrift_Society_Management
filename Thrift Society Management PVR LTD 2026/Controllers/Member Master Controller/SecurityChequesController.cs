using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_Model;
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
    public class SecurityChequesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SecurityChequesController(ApplicationDbContext context)
        {
            _context = context;
        }


        public async Task<IActionResult> Index()
        {
            var groupedData = await _context.SecurityCheques
                .Include(c => c.Member)
                .GroupBy(c => new
                {
                    c.MemberId,
                    c.Member.MemberCode,
                    c.Member.AadharNumber,
                    c.Member.MemberFullName
                })
                .Select(g => new
                {
                    MemberId = g.Key.MemberId,
                    MemberCode = g.Key.MemberCode,
                    AadharNumber = g.Key.AadharNumber,
                    FullName = g.Key.MemberFullName,
                    TotalCheques = g.Count(),
                    TotalAmount = g.Sum(x => x.ChequeAmount)
                })
                .ToListAsync();

            return View(groupedData);
        }



        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var securityCheque = await _context.SecurityCheques
                .Include(s => s.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (securityCheque == null)
            {
                return NotFound();
            }

            return View(new List<SecurityCheque> { securityCheque });
        }




        public IActionResult Create(int? memberId)
        {
            var member = _context.Members.FirstOrDefault(m => m.Id == memberId);
            var bank = _context.BankAccounts.FirstOrDefault(b => b.MemberId == memberId);

            if (member == null)
                return NotFound();

            ViewBag.Member = member;
            ViewBag.BankAccount = bank;
          


            var cheques = new List<SecurityCheque>();

            for (int i = 0; i < 3; i++)
            {
                cheques.Add(new SecurityCheque
                {
                    MemberId = member.Id,
                    BankName = bank?.BankName,     
                    BranchName = bank?.Branch  
                });
            }
            ViewBag.GuarantorAdded = true;
            return View(cheques);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int MemberId, List<SecurityCheque> securityCheques)
        {
            try
            {
                if (MemberId == 0)
                {
                    ModelState.AddModelError("", "Please select a member.");
                    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode");
                    return View(securityCheques);
                }

                if (!ModelState.IsValid)
                {
                    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode");
                    return View(securityCheques);
                }

                var bank = await _context.BankAccounts.FirstOrDefaultAsync(b => b.MemberId == MemberId);

                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "cheques");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                foreach (var cheque in securityCheques)
                {
                    if (string.IsNullOrWhiteSpace(cheque.ChequeNumber))
                        continue;

                    cheque.MemberId = MemberId;
                    cheque.CreatedAt = DateTime.UtcNow;

                  
                    cheque.BankName ??= bank?.BankName ?? "N/A";
                    cheque.BranchName ??= bank?.Branch ?? "N/A";

                    
                    if (cheque.ChequeImageFile != null && cheque.ChequeImageFile.Length > 0)
                    {
                        string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(cheque.ChequeImageFile.FileName);
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await cheque.ChequeImageFile.CopyToAsync(stream);
                        }

                        cheque.ChequeImagePath = "/uploads/cheques/" + uniqueFileName;
                    }

                    _context.SecurityCheques.Add(cheque);
                }

                await _context.SaveChangesAsync();

              
                var member = await _context.Members.FindAsync(MemberId);
                if (member != null)
                {
                    member.HasSecurityCheques = true;

                    if (member.IsMemberCreated && member.HasBankAccount && member.HasSecurityCheques)
                        member.CompletedAt = DateTime.UtcNow;

                    _context.Members.Update(member);
                    await _context.SaveChangesAsync();
                }

                ViewBag.MemberCreated = true;
                ViewBag.BankAdded = true;
                ViewBag.GuarantorAdded = true;
                ViewBag.ChequeAdded = true;

               
                TempData["SuccessMessage"] = "Security Cheques saved successfully for member!";

                return RedirectToAction("MemberBankDetails", "Members", new { id = MemberId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred while saving the cheques. Details: {ex.Message}";
                Console.WriteLine("Error in Create(SecurityCheque): " + ex);

                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode");
                ViewBag.MemberCreated = true;
                ViewBag.BankAdded = true;
                ViewBag.ChequeAdded = false;

                return View(securityCheques);
            }
        }





        public async Task<IActionResult> Edit(int? Id)
        {
            if (Id == null)
                return NotFound();

        
            var cheque = await _context.SecurityCheques
                .Include(c => c.Member)
                .FirstOrDefaultAsync(c => c.Id == Id);

            if (cheque == null)
                return NotFound();

          
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", cheque.MemberId);

            return View(cheque);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SecurityCheque cheque)
        {
            if (!ModelState.IsValid)
            {
                ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", cheque.MemberId);
                return View(cheque);
            }

            var existingCheque = await _context.SecurityCheques
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == cheque.Id);

            string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "cheques");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

         
            if (cheque.ChequeImageFile != null)
            {
             
                if (existingCheque != null && !string.IsNullOrEmpty(existingCheque.ChequeImagePath))
                {
                    string oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingCheque.ChequeImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(cheque.ChequeImageFile.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await cheque.ChequeImageFile.CopyToAsync(stream);
                }
                cheque.ChequeImagePath = "/uploads/cheques/" + uniqueFileName;
            }
            else if (existingCheque != null)
            {
                cheque.ChequeImagePath = existingCheque.ChequeImagePath;
            }

         
            if (existingCheque == null)
            {
                cheque.CreatedAt = DateTime.UtcNow;
                _context.SecurityCheques.Add(cheque);
            }
            else
            {
                cheque.CreatedAt = existingCheque.CreatedAt;
                cheque.UpdatedAt = DateTime.UtcNow;
                _context.SecurityCheques.Update(cheque);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Security cheque saved successfully!";
            return RedirectToAction("Details", new { id = cheque.Id });
        }




        //public async Task<IActionResult> Edit(int? id)
        //{
        //    if (id == null)
        //        return NotFound();

        //    var cheques = await _context.SecurityCheques
        //        .Where(c => c.MemberId == id)
        //        .OrderBy(c => c.Id)
        //        .ToListAsync();

        //    if (cheques == null || cheques.Count == 0)
        //    {
        //        cheques = new List<SecurityCheque>
        //{
        //    new SecurityCheque { MemberId = id.Value },
        //    new SecurityCheque { MemberId = id.Value },
        //    new SecurityCheque { MemberId = id.Value }
        //};
        //    }

        //    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", id);
        //    return View(cheques);
        //}





        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> Edit(List<SecurityCheque> securityCheques)
        //{
        //    if (securityCheques == null || securityCheques.Count == 0)
        //    {
        //        ModelState.AddModelError("", "Please enter cheque details.");
        //        return View(securityCheques);
        //    }

        //    if (ModelState.IsValid)
        //    {
        //        foreach (var cheque in securityCheques)
        //        {
        //            var existingCheque = await _context.SecurityCheques
        //                .AsNoTracking()
        //                .FirstOrDefaultAsync(c => c.Id == cheque.Id);


        //            if (existingCheque == null)
        //            {
        //                if (cheque.ChequeImageFile != null)
        //                {
        //                    string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "cheques");
        //                    if (!Directory.Exists(uploadsFolder))
        //                        Directory.CreateDirectory(uploadsFolder);

        //                    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(cheque.ChequeImageFile.FileName);
        //                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);
        //                    using (var fileStream = new FileStream(filePath, FileMode.Create))
        //                    {
        //                        await cheque.ChequeImageFile.CopyToAsync(fileStream);
        //                    }

        //                    cheque.ChequeImagePath = "/uploads/cheques/" + uniqueFileName;
        //                }

        //                cheque.CreatedAt = DateTime.UtcNow;
        //                _context.Add(cheque);
        //            }
        //            else
        //            {

        //                if (cheque.ChequeImageFile != null)
        //                {
        //                    string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "cheques");
        //                    if (!Directory.Exists(uploadsFolder))
        //                        Directory.CreateDirectory(uploadsFolder);


        //                    if (!string.IsNullOrEmpty(existingCheque.ChequeImagePath))
        //                    {
        //                        string oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingCheque.ChequeImagePath.TrimStart('/'));
        //                        if (System.IO.File.Exists(oldPath))
        //                            System.IO.File.Delete(oldPath);
        //                    }

        //                    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(cheque.ChequeImageFile.FileName);
        //                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);
        //                    using (var fileStream = new FileStream(filePath, FileMode.Create))
        //                    {
        //                        await cheque.ChequeImageFile.CopyToAsync(fileStream);
        //                    }

        //                    cheque.ChequeImagePath = "/uploads/cheques/" + uniqueFileName;
        //                }
        //                else
        //                {
        //                    cheque.ChequeImagePath = existingCheque.ChequeImagePath;
        //                }

        //                cheque.CreatedAt = existingCheque.CreatedAt;
        //                cheque.UpdatedAt = DateTime.UtcNow;

        //                _context.Update(cheque);
        //            }
        //        }

        //        await _context.SaveChangesAsync();
        //        TempData["SuccessMessage"] = "Security cheques updated successfully!";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", securityCheques.FirstOrDefault()?.MemberId);
        //    return View(securityCheques);
        //}





        public async Task<IActionResult> MemberCheques(int memberId)
        {
            var cheques = await _context.SecurityCheques
                .Include(c => c.Member)
                .Where(c => c.MemberId == memberId)
                .ToListAsync();

            return View(cheques);
        }





        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var securityCheque = await _context.SecurityCheques
                .Include(s => s.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (securityCheque == null)
            {
                return NotFound();
            }

            return View(securityCheque);
        }

        // POST: SecurityCheques/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var securityCheque = await _context.SecurityCheques.FindAsync(id);
            if (securityCheque != null)
            {
                _context.SecurityCheques.Remove(securityCheque);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool SecurityChequeExists(int id)
        {
            return _context.SecurityCheques.Any(e => e.Id == id);
        }
    }
}
