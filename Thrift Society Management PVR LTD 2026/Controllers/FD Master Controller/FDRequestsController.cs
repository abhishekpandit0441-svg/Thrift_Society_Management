using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    public class FDRequestsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FDRequestsController(ApplicationDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        public async Task<IActionResult> Index(
            string search,
            FDRequestStatus? status,
            DateTime? fromDate,
            DateTime? toDate,
            int page = 1,
            int pageSize = 10)
        {
            var query = _context.FDRequest
                .Include(f => f.Member)
                 .Include(f => f.CreatedByLeader)
                .Include(f => f.CreatedFDs)
                .AsQueryable();

           
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                query = query.Where(x =>
                    x.Member.MemberCode.Contains(search));
            }

           
            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

           
            if (fromDate.HasValue)
            {
                query = query.Where(x => x.CreatedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(x => x.CreatedAt <= endDate);
            }

          
            ViewBag.TotalFDRequests = await _context.FDRequest.CountAsync();
            ViewBag.PendingFDRequests = await _context.FDRequest
                .Where(x => x.Status == FDRequestStatus.Pending)
                .CountAsync();

           
            int totalRecords = await query.CountAsync();

            var data = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

          
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            return View(data);
        }


        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDRequest = await _context.FDRequest
                .Include(f => f.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDRequest == null)
            {
                return NotFound();
            }

            return View(fDRequest);
        }





        [HttpGet]
        public IActionResult Create(int memberId)
        {
            var member = _context.Members
                .Where(m => m.Id == memberId)
                .Select(m => new
                {
                    m.Id,
                    m.MemberFullName,
                    m.PhotoPath,
                    m.MemberCode,
                    m.MobileNumber,
                    m.Email,
                    m.JoinDate,
                    m.IsActive
                })
                .FirstOrDefault();

            if (member == null)
                return NotFound("Invalid Member");

            bool hasPendingRequest = _context.FDRequest
              .Any(x => x.MemberId == memberId && x.Status == FDRequestStatus.Pending);

            if (hasPendingRequest)
            {
                TempData["Error"] = "Application Pending: Your previous FD request is under review. | Aapki pichli FD request abhi process mein hai.";
                return RedirectToAction("RequestAlreadyExists", new { memberCode = member.MemberCode });
            }

            var model = new FDRequest
            {
                MemberId = memberId
              
               
            };

            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                    .Where(x => x.IsActive && !x.IsDeleted),
                "Id",
                "LeaderName"
            );
            ViewData["MemberName"] = _context.Members
                    .Where(m => m.Id == memberId)
                    .Select(m => m.MemberFullName)
                    .FirstOrDefault();

            ViewBag.MemberInfo = member;

            return View(model);
        }



        //    [HttpGet]
        //    public IActionResult Create(int memberId)
        //    {

        //        var memberExists = _context.Members.Any(m => m.Id == memberId);
        //        if (!memberExists)
        //        {
        //            return NotFound("Invalid Member");
        //        }

        //        var model = new FDRequest
        //        {
        //            MemberId = memberId
        //        };

        //        ViewData["LeaderId"] = new SelectList(
        //    _context.SocietyLeaders
        //        .Where(x => x.IsActive && !x.IsDeleted),
        //    "Id",
        //    "LeaderName"
        //);


        //        ViewData["MemberName"] = _context.Members
        //            .Where(m => m.Id == memberId)
        //            .Select(m => m.MemberFullName)
        //            .FirstOrDefault();

        //        return View(model);
        //    }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FDRequest fDRequest)
        {
           
            var memberExists = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == fDRequest.MemberId);

            if (memberExists == null)
            {
                ModelState.AddModelError("", "Invalid Member selected");
            }

            bool hasPendingRequest = await _context.FDRequest
            .AnyAsync(x => x.MemberId == fDRequest.MemberId
                  && x.Status == FDRequestStatus.Pending);

            if (hasPendingRequest)
            {
                TempData["Error"] = "Application Pending: Previous FD request is under review.";
                return RedirectToAction("RequestAlreadyExists",
                        new { memberCode = memberExists?.MemberCode });
            }


           
            if (ModelState.IsValid)
            {
                _context.FDRequest.Add(fDRequest);
                await _context.SaveChangesAsync();

                var notification = new SystemNotification
                {
                    Title = "New FD Request",
                    Message = $"{memberExists.MemberFullName} submitted a new Fixed Deposit request.",
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.SystemNotifications.Add(notification);
                await _context.SaveChangesAsync();
                TempData["MemberCode"] = memberExists.MemberCode;
                return RedirectToAction("RequestSubmitted");
               
            }

            ViewData["LeaderId"] = new SelectList(
               _context.SocietyLeaders
              .Where(x => x.IsActive && !x.IsDeleted),
               "Id",
               "LeaderName"
             );

            ViewData["MemberName"] = await _context.Members
                .Where(m => m.Id == fDRequest.MemberId)
                .Select(m => m.MemberFullName)
                .FirstOrDefaultAsync();

            return View(fDRequest);
        }





        public IActionResult RequestSubmitted()
        {
            TempData.Keep("MemberCode"); 
            ViewBag.MemberCode = TempData["MemberCode"];
            TempData["Success"] = "FD request submitted successfully. Please wait for approval from the society leader.";
            return View();
        }

        public IActionResult RequestAlreadyExists(string memberCode)
        {
            if (string.IsNullOrEmpty(memberCode))
            {
                ViewBag.ErrorMessage = "Member code missing";
                return View(); 
            }

            ViewBag.MemberCode = memberCode;
            return View();
        }


        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDRequest = await _context.FDRequest.FindAsync(id);
            if (fDRequest == null)
            {
                return NotFound();
            }
            ViewBag.StatusList = new SelectList(
                        Enum.GetValues(typeof(FDRequestStatus))
                       .Cast<FDRequestStatus>()
                         .Select(e => new {
                          Id = (int)e,
                           Name = e.ToString()
                          }),
                               "Id",
                                "Name",
                           fDRequest.Status
            );

            ViewData["LeaderId"] = new SelectList(
                _context.SocietyLeaders
                 .Where(x => x.IsActive && !x.IsDeleted),
                  "Id",
                "LeaderName"
            );
            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberFullName",  fDRequest.MemberId);
            return View(fDRequest);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
                 int id,
                 FDRequest fDRequest)
        {
            if (id != fDRequest.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(fDRequest);
                    await _context.SaveChangesAsync();

                    var memberCode = await _context.Members
                        .Where(m => m.Id == fDRequest.MemberId)
                        .Select(m => m.MemberCode)
                        .FirstOrDefaultAsync();

                    var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.Id == fDRequest.MemberId);

                    var notification = new SystemNotification
                    {
                        Title = "FD Request Updated",
                        Message = $"{member?.MemberFullName} FD request status updated to {fDRequest.Status}.",
                        CreatedAt = DateTime.Now,
                        IsRead = false
                    };

                    _context.SystemNotifications.Add(notification);
                    await _context.SaveChangesAsync();
                    TempData["MemberCode"] = memberCode;
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FDRequestExists(fDRequest.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                return RedirectToAction("Index");
            }
            ViewBag.StatusList = new SelectList(
                      Enum.GetValues(typeof(FDRequestStatus))
                     .Cast<FDRequestStatus>()
                       .Select(e => new {
                           Id = (int)e,
                           Name = e.ToString()
                       }),
                             "Id",
                              "Name",
                         fDRequest.Status
          );
            ViewData["MemberId"] = new SelectList(
                _context.Members,
                "Id",
                "MemberFullName",
                fDRequest.MemberId
            );
            ViewData["LeaderId"] = new SelectList(
                   _context.SocietyLeaders
             .Where(x => x.IsActive && !x.IsDeleted),
                  "Id",
                  "LeaderName",
                   fDRequest.CreatedByLeaderId
            );
            return View(fDRequest);
        }


        
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var fDRequest = await _context.FDRequest
                .Include(f => f.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (fDRequest == null)
            {
                return NotFound();
            }

            return View(fDRequest);
        }

        
      
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fDRequest = await _context.FDRequest
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (fDRequest != null)
            {
                var memberName = fDRequest.Member?.MemberFullName;
                var memberCode = fDRequest.Member?.MemberCode;

                _context.FDRequest.Remove(fDRequest);
                await _context.SaveChangesAsync();

             
                var notification = new SystemNotification
                {
                    Title = "FD Request Deleted",
                    Message = $"{memberName} (Code: {memberCode}) FD request was deleted.",
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.SystemNotifications.Add(notification);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
        private bool FDRequestExists(int id)
        {
            return _context.FDRequest.Any(e => e.Id == id);
        }
    }
}
