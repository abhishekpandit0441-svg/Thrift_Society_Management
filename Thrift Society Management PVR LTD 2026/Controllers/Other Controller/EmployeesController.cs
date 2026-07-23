using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class EmployeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public EmployeesController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }



       
        [HttpGet]
        public IActionResult AddEmployee()
        {
            ReloadViewBag();
            return View();
        }






        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddEmployee(
                                                 Employee employee,
                                                 string? ProfileImageBase64)
        {
            
            ModelState.Remove("NetSalary");
            ModelState.Remove("ProfileImagePath");
            ModelState.Remove("ProfileImageFile");
            ModelState.Remove("CreatedBy");
            ModelState.Remove("UpdatedBy");

            bool hasBase64 = !string.IsNullOrEmpty(ProfileImageBase64);
            bool hasFile = Request.Form.Files["ProfileImageFile"] != null
                             && Request.Form.Files["ProfileImageFile"]!.Length > 0;

            string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "employees");
            Directory.CreateDirectory(uploadFolder); 

            
            if (hasBase64)
            {
                try
                {
                    string raw = ProfileImageBase64!;

                   
                    if (raw.Contains(","))
                        raw = raw.Split(',')[1];

                   
                    raw = raw.Trim().Replace(" ", "+");

                    byte[] imageBytes = Convert.FromBase64String(raw);
                    string fileName = $"emp_{Guid.NewGuid():N}.png";
                    string filePath = Path.Combine(uploadFolder, fileName);

                    await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);
                    employee.ProfileImagePath = "/uploads/employees/" + fileName;
                }
                catch (Exception ex)
                {
                    
                    employee.ProfileImagePath = null;
                    ModelState.AddModelError("", $"Camera image failed: {ex.Message}");
                }
            }
           
            else if (hasFile)
            {
                var file = Request.Form.Files["ProfileImageFile"]!;

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                string ext = Path.GetExtension(file.FileName).ToLower();

                if (!allowed.Contains(ext))
                {
                    ModelState.AddModelError("", "Only JPG, PNG, WEBP images allowed.");
                }
                else if (file.Length > 3 * 1024 * 1024) 
                {
                    ModelState.AddModelError("", "Image must be under 3MB.");
                }
                else
                {
                    try
                    {
                        string fileName = $"emp_{Guid.NewGuid():N}{ext}";
                        string filePath = Path.Combine(uploadFolder, fileName);

                        using var stream = new FileStream(filePath, FileMode.Create);
                        await file.CopyToAsync(stream);

                        employee.ProfileImagePath = "/uploads/employees/" + fileName;
                    }
                    catch (Exception ex)
                    {
                        employee.ProfileImagePath = null;
                        ModelState.AddModelError("", $"File upload failed: {ex.Message}");
                    }
                }
            }
            else
            {
             
                employee.ProfileImagePath = null;
            }

           
            if (!ModelState.IsValid)
            {

                ReloadViewBag();
                
                return View(employee);
            }

          
            employee.CreatedAt = DateTime.Now;
            employee.CreatedBy = User.Identity?.Name ?? "Admin";

         
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();
            _context.SystemNotifications.Add(new SystemNotification
            {
                Title = "New Employee Added",
                Message = $"Employee {employee.FullName} has been registered.",
                Module = "Employee",          
                ReferenceId = employee.EmployeeId,    
                IsRead = false,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Employee added successfully!";
          
            return RedirectToAction(nameof(ShowAllEmployee));
        }

        private void ReloadViewBag()
        {
            ViewBag.StateId = new SelectList(_context.States, "StateId", "StateName");
            ViewBag.CityId = new SelectList(_context.Cities, "CityId", "CityName");
            ViewBag.Departments = new SelectList(Enum.GetValues(typeof(DepartmentType)));
            ViewBag.Genders = new SelectList(Enum.GetValues(typeof(GenderType)));
            ViewBag.EmploymentTypes = new SelectList(Enum.GetValues(typeof(EmploymentType)));
        }



        [HttpGet]
        public JsonResult GetCitiesByState(int stateId)
        {
            var cities = _context.Cities
                .Where(c => c.StateId == stateId)
                .Select(c => new
                {
                    id = c.CityId,
                    name = c.CityName
                })
                .ToList();

            return Json(cities);
        }


        [HttpGet]
        public async Task<IActionResult> UpdateEmployee(int id)
        {
            var employee = await _context.Employees
         .Include(e => e.State)
         .Include(e => e.City)
         .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
            {
                return NotFound();
            }
            ReloadViewBag();
           

            return View(employee);
        }







        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEmployee(int id, Employee updatedEmployee, string? ProfileImageBase64)
        {
            if (id != updatedEmployee.EmployeeId)
                return BadRequest();

            var existingEmployee = await _context.Employees.FindAsync(id);
            if (existingEmployee == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {

                    bool hasBase64 = !string.IsNullOrEmpty(ProfileImageBase64);
                    bool hasFile = Request.Form.Files["ProfileImageFile"] != null
                                     && Request.Form.Files["ProfileImageFile"]!.Length > 0;

                    string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "employees");
                    Directory.CreateDirectory(uploadFolder);


                    if (hasBase64)
                    {
                        try
                        {
                            string raw = ProfileImageBase64!;


                            if (raw.Contains(","))
                                raw = raw.Split(',')[1];


                            raw = raw.Trim().Replace(" ", "+");

                            byte[] imageBytes = Convert.FromBase64String(raw);
                            string fileName = $"emp_{Guid.NewGuid():N}.png";
                            string filePath = Path.Combine(uploadFolder, fileName);

                            await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);
                            existingEmployee.ProfileImagePath = "/uploads/employees/" + fileName;
                        }
                        catch (Exception ex)
                        {

                            updatedEmployee.ProfileImagePath = null;
                            ModelState.AddModelError("", $"Camera image failed: {ex.Message}");
                        }
                    }

                    else if (hasFile)
                    {
                        var file = Request.Form.Files["ProfileImageFile"]!;

                        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                        string ext = Path.GetExtension(file.FileName).ToLower();

                        if (!allowed.Contains(ext))
                        {
                            ModelState.AddModelError("", "Only JPG, PNG, WEBP images allowed.");
                        }
                        else if (file.Length > 3 * 1024 * 1024)
                        {
                            ModelState.AddModelError("", "Image must be under 3MB.");
                        }
                        else
                        {
                            try
                            {
                                string fileName = $"emp_{Guid.NewGuid():N}{ext}";
                                string filePath = Path.Combine(uploadFolder, fileName);

                                using var stream = new FileStream(filePath, FileMode.Create);
                                await file.CopyToAsync(stream);

                                existingEmployee.ProfileImagePath = "/uploads/employees/" + fileName;
                            }
                            catch (Exception ex)
                            {
                                updatedEmployee.ProfileImagePath = null;
                                ModelState.AddModelError("", $"File upload failed: {ex.Message}");
                            }
                        }
                    }
                   

                    existingEmployee.FullName = updatedEmployee.FullName;
                    existingEmployee.Email = updatedEmployee.Email;
                    existingEmployee.PhoneNumber = updatedEmployee.PhoneNumber;
                    existingEmployee.Address = updatedEmployee.Address;
                    existingEmployee.DateOfBirth = updatedEmployee.DateOfBirth;
                    existingEmployee.Gender = updatedEmployee.Gender;
                    existingEmployee.Department = updatedEmployee.Department;
                    existingEmployee.Designation = updatedEmployee.Designation;
                    existingEmployee.EmploymentType = updatedEmployee.EmploymentType;
                    existingEmployee.DateOfJoining = updatedEmployee.DateOfJoining;
                    existingEmployee.DateOfResignation = updatedEmployee.DateOfResignation;
                    existingEmployee.IsActive = updatedEmployee.IsActive;
                    existingEmployee.BaseSalary = updatedEmployee.BaseSalary;
                    existingEmployee.Allowances = updatedEmployee.Allowances;
                    existingEmployee.Deductions = updatedEmployee.Deductions;
                    existingEmployee.BankName = updatedEmployee.BankName;
                    existingEmployee.AccountNumber = updatedEmployee.AccountNumber;
                    existingEmployee.IFSCCode = updatedEmployee.IFSCCode;
                    existingEmployee.StateId = updatedEmployee.StateId;
                    existingEmployee.CityId = updatedEmployee.CityId;
                    existingEmployee.UpdatedAt = DateTime.Now;
                    existingEmployee.UpdatedBy = "Admin";

                    _context.Update(existingEmployee);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Employee updated successfully!";
                    return RedirectToAction(nameof(ShowAllEmployee));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error updating employee: " + ex.Message);
                }
            }

            ReloadViewBag();
            

            return View(updatedEmployee);
        }



        [HttpGet]
        public async Task<IActionResult> ShowAllEmployee(string? search, string? status = "active")
        {

            var employees = _context.Employees
                      .Include(e => e.State)
                        .Include(e => e.City)
                        .AsQueryable();


            if (!string.IsNullOrWhiteSpace(search))
            {
                employees = employees.Where(e => e.FullName.ToLower().Contains(search.ToLower()));
            }

           
            switch (status?.ToLower())
            {
                case "active":
                    employees = employees.Where(e => e.IsActive);
                    break;

                case "inactive":
                    employees = employees.Where(e => !e.IsActive);
                    break;

                case "all":
                default:
                 
                    break;
            }


            var employeeList = await employees
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

          
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentStatus = status ?? "all";

           if (!employeeList.Any())
            {
                TempData["Info"] = "No employees found for the selected filters.";
            }

            return View(employeeList);
        }






        [HttpGet]
        public async Task<IActionResult> EmployeeDetailsById(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                .Include(e => e.State)
                .Include(e => e.City)
                .FirstOrDefaultAsync(e => e.EmployeeId == id);

            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }


        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

          
            if (!employee.IsActive)
            {
                TempData["Warning"] = $"Employee '{employee.FullName}' is already deleted.";
                return RedirectToAction(nameof(ShowAllEmployee));
            }

         
            return View(employee);
        }



    
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var employee = await _context.Employees.FindAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

           
            employee.IsActive = false;
            employee.UpdatedAt = DateTime.Now;
            employee.UpdatedBy = "Admin"; 

            _context.Employees.Update(employee);
            await _context.SaveChangesAsync();

            TempData["Warning"] = $"Employee '{employee.FullName}' marked as deleted (inactive).";

            return RedirectToAction(nameof(ShowAllEmployee));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
                return NotFound();

           
            if (employee.IsActive)
            {
                TempData["Warning"] = $"Employee '{employee.FullName}' is already active.";
                return RedirectToAction(nameof(ShowAllEmployee));
            }

          
            if (employee.UpdatedAt.HasValue && (DateTime.Now - employee.UpdatedAt.Value).TotalDays > 45)
            {
               
                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();

                TempData["Error"] = $"Employee '{employee.FullName}' could not be restored because it has been deleted for more than 45 days and is now permanently removed.";
                return RedirectToAction(nameof(ShowAllEmployee));
            }

         
            employee.IsActive = true;
            employee.UpdatedAt = DateTime.Now;
            employee.UpdatedBy = "Admin";

            _context.Employees.Update(employee);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Employee '{employee.FullName}' has been restored successfully!";
            return RedirectToAction(nameof(ShowAllEmployee));
        }




    }
}

