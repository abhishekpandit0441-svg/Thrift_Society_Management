using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;


namespace Thrift_Society_Management_PVR_LTD_2026.Controllers.AccountController
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class SocietyLeadersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public SocietyLeadersController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }
        public async Task<IActionResult> Index()
        {
            var leaders = await _context.SocietyLeaders.ToListAsync();
            return View(leaders);
        }








        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid Leader ID.";
                return RedirectToAction(nameof(Index));
            }

            var leader = await _context.SocietyLeaders
                .FirstOrDefaultAsync(x => x.Id == id);

            if (leader == null)
            {
                TempData["ErrorMessage"] = "Leader not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(leader);
        }





        public IActionResult AddSocietyLeader()
        {
            ViewBag.DesignationList = new SelectList(new List<string>
            {
                "Chairman",
                "Secretary",
                "Treasurer"
            });

            return View();
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSocietyLeader(SocietyLeader model)
        {
            ModelState.Remove("Photo");

            try
            {
                if (!ModelState.IsValid)
                    return View(model);

                // ---- Upload Leader Photo ----
                string baseDir = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(baseDir);

               
                if (model.Photopath != null)
                {
                    string photoDir = Path.Combine(baseDir, "leaders");
                    Directory.CreateDirectory(photoDir);

                    string fileName = $"{Guid.NewGuid()}_{model.Photopath.FileName}";
                    string filePath = Path.Combine(photoDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.Photopath.CopyToAsync(stream);
                    }

                    model.Photo = "/uploads/leaders/" + fileName;
                }

                model.JoinedOn = DateTime.Now;
                model.IsActive = true;
                model.IsDeleted = false;

                // Save to DB
                _context.SocietyLeaders.Add(model);
                await _context.SaveChangesAsync();

                _context.SystemNotifications.Add(new SystemNotification
                {
                    Title = "New Society Leader Added",
                    Message = $"Admin {model.LeaderName} has been registered.",

                });
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Leader Added Successfully!";
                return RedirectToAction("Details", new { id = model.Id });


            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error: " + ex.Message;
                return View(model);
            }
        }



        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var leader = await _context.SocietyLeaders
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

            if (leader == null)
            {
                TempData["ErrorMessage"] = "Leader not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(leader);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SocietyLeader model, IFormFile Photopath)
        {
            if (id != model.Id)
            {
                TempData["ErrorMessage"] = "Invalid leader ID.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Fetch existing leader from DB
            var leader = await _context.SocietyLeaders.FindAsync(id);
            if (leader == null)
            {
                TempData["ErrorMessage"] = "Leader not found.";
                return RedirectToAction(nameof(Index));
            }

            // Update fields
            leader.LeaderName = model.LeaderName;
            leader.Designation = model.Designation;
            leader.MobileNumber = model.MobileNumber;
            leader.Email = model.Email;
            leader.AadharNumber = model.AadharNumber;
            leader.Address = model.Address;

            leader.BankName = model.BankName;
            leader.BranchName = model.BranchName;
            leader.IFSC = model.IFSC;
            leader.AccountNumber = model.AccountNumber;
            leader.AccountHolderName = model.AccountHolderName;

            leader.ChequeNumber = model.ChequeNumber;
            leader.ChequeDate = model.ChequeDate;
            leader.ChequeIssuingBank = model.ChequeIssuingBank;
            leader.ChequeRemarks = model.ChequeRemarks;

            leader.IsActive = model.IsActive;
            leader.IsDeleted = model.IsDeleted;

            // Photo update
           
            if (Photopath != null && Photopath.Length > 0)
            {
                string uploadDir = Path.Combine(_env.WebRootPath, "uploads", "leaders");
                if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

                string filename = Guid.NewGuid() + "_" + Photopath.FileName;
                string filepath = Path.Combine(uploadDir, filename);

                using var stream = new FileStream(filepath, FileMode.Create);
                await Photopath.CopyToAsync(stream);

                leader.Photo = "/uploads/leaders/" + filename;
            }
          

            // Save changes
            _context.Update(leader);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leader details updated!";
            return RedirectToAction(nameof(Details), new { id = leader.Id });
        }





        [HttpGet]
        public IActionResult Delete(int id)
        {
            var leader = _context.SocietyLeaders.FirstOrDefault(x => x.Id == id);

            if (leader == null)
            {
                TempData["ErrorMessage"] = "Leader not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(leader);
        }






        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var leader = _context.SocietyLeaders.FirstOrDefault(x => x.Id == id);

            if (leader == null)
            {
                TempData["ErrorMessage"] = "Leader not found.";
                return RedirectToAction(nameof(Index));
            }

            leader.IsDeleted = true;
            leader.IsActive = false;

            _context.Update(leader);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leader deleted successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
