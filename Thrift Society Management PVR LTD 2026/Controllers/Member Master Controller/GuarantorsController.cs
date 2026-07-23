using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class GuarantorsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public GuarantorsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }




        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid member ID.";
                return RedirectToAction(nameof(Index));
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == id);

            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

         
            var guarantor = await _context.Guarantors
                .FirstOrDefaultAsync(g => g.MemberId == member.Id);

            ViewBag.Guarantor = guarantor;

            return View(member);
        }


       

        [HttpGet]
        public IActionResult Create(int memberId)
        {
            var member = _context.Members.Find(memberId);
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return RedirectToAction("GetAllMember", "Members");
            }

            ViewBag.Member = member;

        
            ViewBag.MemberList = _context.Members
                .Where(m => m.Id != memberId)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.MemberFullName} ({m.MemberCode})"
                })
                .ToList();

           
            var model = new List<Guarantor>
            {
              new Guarantor { MemberId = memberId },
              new Guarantor { MemberId = memberId },
              new Guarantor { MemberId = memberId },
              new Guarantor { MemberId = memberId }
            };

            ViewBag.GuarantorAdded = false;
            return View(model);
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(List<Guarantor> guarantors)
        {
            if (guarantors == null || !guarantors.Any())
            {
                TempData["ErrorMessage"] = "Please add at least one guarantor.";
                return RedirectToAction("GetAllMember", "Members");
            }

            int memberId = guarantors.First().MemberId;
            var member = await _context.Members.FindAsync(memberId);
            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return RedirectToAction("GetAllMember", "Members");
            }

            try
            {
                var validGuarantors = guarantors
                    .Where(g => g.GuarantorMemberId != null)
                    .ToList();

                if (!validGuarantors.Any())
                {
                    TempData["ErrorMessage"] = "Please select at least one valid guarantor.";
                    return RedirectToAction("Create", new { memberId });
                }

                foreach (var g in validGuarantors)
                {
                   
                    var guarantorMember = await _context.Members.FindAsync(g.GuarantorMemberId);
                    if (guarantorMember == null)
                        continue;

                    g.IsMemberOfSociety = true;
                    g.GuarantorName = guarantorMember.MemberFullName;
                    g.MobileNumber = guarantorMember.MobileNumber;
                    g.Address = guarantorMember.Address;
                    g.AadharNumber = guarantorMember.AadharNumber;
                    g.PhotoPath = guarantorMember.PhotoPath;
                   
                    _context.Guarantors.Add(g);
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"{validGuarantors.Count} guarantor(s) added successfully!";
                ViewBag.GuarantorAdded = true;


                var bankAccountExists = await _context.BankAccounts
                    .AnyAsync(b => b.MemberId == memberId && b.IsActive);


                if (!bankAccountExists)
                {
                    
                    return RedirectToAction("AddBankAccount", "BankAccounts", new { memberId });
                }
                else
                {
                  
                    return RedirectToAction("MemberBankDetails", "Members", new { id = memberId });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error while saving guarantors: " + ex.Message;
                return RedirectToAction("Create", new { memberId });
            }
        }












        [HttpGet]
        public async Task<IActionResult> GetMemberByCode(string memberCode)
        {
            if (string.IsNullOrWhiteSpace(memberCode))
                return Json(new { success = false, message = "Please enter member code." });

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.MemberCode == memberCode);

            if (member == null)
                return Json(new { success = false, message = "No member found with this code." });

            return Json(new
            {
                success = true,
                data = new
                {
                    name = member.MemberFullName,
                    address = member.Address,
                    mobile = member.MobileNumber,
                    aadhar = member.AadharNumber,
                    photoPath = member.PhotoPath,           
                    aadharFilePath = member.UploadAdharFile    
                }
            });
        }




        [HttpGet]
        public async Task<IActionResult> Edit(int memberId)
        {
            if (memberId <= 0)
            {
                TempData["Error"] = "Invalid Member ID.";
                return RedirectToAction("GetAllMember", "Members");
            }

            var guarantors = await _context.Guarantors
                .Where(g => g.MemberId == memberId)
                .Include(g => g.GuarantorMember)
                .ToListAsync();

            if (!guarantors.Any())
            {
                TempData["ErrorMessage"] = "Guarantors not found.";
                return RedirectToAction("MemberBankDetails", "Members", new { id = memberId });
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(x => x.Id == memberId);

            ViewBag.Member = member;
            ViewBag.MemberList = await _context.Members
                .Where(m => m.Id != memberId)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = m.MemberFullName + " (" + m.MemberCode + ")"
                })
                .ToListAsync();

            return View(guarantors);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(List<Guarantor> guarantors)
        {
                
            for (int i = 0; i < guarantors.Count; i++)
            {
                ModelState.Remove($"[{i}].PhotoFile");
                ModelState.Remove($"[{i}].AadharFile");
                ModelState.Remove($"[{i}].Member");
                ModelState.Remove($"[{i}].GuarantorMember");
            }

            if (!ModelState.IsValid)
            {
                await ReloadViewBag(guarantors);
                return View(guarantors);
            }

            try
            {
                string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "guarantors");

                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                foreach (var guarantor in guarantors)
                {
                    var existingGuarantor = await _context.Guarantors
                        .FirstOrDefaultAsync(x => x.Id == guarantor.Id);

                    if (existingGuarantor == null) continue;

                    
                    if (guarantor.PhotoFile != null && guarantor.PhotoFile.Length > 0)
                    {
                        if (!string.IsNullOrEmpty(existingGuarantor.PhotoPath))
                        {
                            var oldPhoto = Path.Combine(_environment.WebRootPath,
                                existingGuarantor.PhotoPath.TrimStart('/'));
                            if (System.IO.File.Exists(oldPhoto))
                                System.IO.File.Delete(oldPhoto);
                        }

                        string uniquePhotoName = Guid.NewGuid() +
                            Path.GetExtension(guarantor.PhotoFile.FileName);
                        string photoPath = Path.Combine(uploadsFolder, uniquePhotoName);

                        using (var stream = new FileStream(photoPath, FileMode.Create))
                            await guarantor.PhotoFile.CopyToAsync(stream);

                        existingGuarantor.PhotoPath = "/uploads/guarantors/" + uniquePhotoName;
                    }

                    
                    if (guarantor.AadharFile != null && guarantor.AadharFile.Length > 0)
                    {
                        if (!string.IsNullOrEmpty(existingGuarantor.AadharFilePath))
                        {
                            var oldAadhar = Path.Combine(_environment.WebRootPath,
                                existingGuarantor.AadharFilePath.TrimStart('/'));
                            if (System.IO.File.Exists(oldAadhar))
                                System.IO.File.Delete(oldAadhar);
                        }

                        string uniqueAadharName = Guid.NewGuid() +
                            Path.GetExtension(guarantor.AadharFile.FileName);
                        string aadharPath = Path.Combine(uploadsFolder, uniqueAadharName);

                        using (var stream = new FileStream(aadharPath, FileMode.Create))
                            await guarantor.AadharFile.CopyToAsync(stream);

                        existingGuarantor.AadharFilePath = "/uploads/guarantors/" + uniqueAadharName;
                    }

                    
                    existingGuarantor.GuarantorMemberId = guarantor.GuarantorMemberId;
                    existingGuarantor.GuarantorName = guarantor.GuarantorName;
                    existingGuarantor.RelationWithMember = guarantor.RelationWithMember;
                    existingGuarantor.MobileNumber = guarantor.MobileNumber;
                    existingGuarantor.Address = guarantor.Address;
                    existingGuarantor.AadharNumber = guarantor.AadharNumber;
                    existingGuarantor.IsMemberOfSociety = guarantor.IsMemberOfSociety;
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "All Guarantors updated successfully!";
                return RedirectToAction("MemberBankDetails", "Members",
                    new { id = guarantors.First().MemberId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating guarantors: {ex.Message}");
                await ReloadViewBag(guarantors);
                return View(guarantors);
            }
        }

      
        private async Task ReloadViewBag(List<Guarantor> guarantors)
        {
            int memberId = guarantors.FirstOrDefault()?.MemberId ?? 0;

            ViewBag.Member = await _context.Members
                .FirstOrDefaultAsync(x => x.Id == memberId);

            ViewBag.MemberList = await _context.Members
                .Where(m => m.Id != memberId)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = m.MemberFullName + " (" + m.MemberCode + ")"
                })
                .ToListAsync();
        }


    }
}
