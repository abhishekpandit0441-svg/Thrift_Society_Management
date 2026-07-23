using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using iTextSharp.text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Text.Json;
using System;
using System.Collections.Generic;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.DocumentObjectModel.Shapes;

using JsonException = System.Text.Json.JsonException;
using JsonSerializer = System.Text.Json.JsonSerializer;
using PdfSharpCore.Fonts;
using PdfSharpCore.Utils;

using Document = MigraDocCore.DocumentObjectModel;
using Section = MigraDocCore.DocumentObjectModel;
using Microsoft.AspNetCore.Authorization;



namespace Thrift_Society_Management_PVR_LTD_2026.Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class BankAccountsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BankAccountsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? searchString, string? bankName, string? status, int page = 1)
        {
            int pageSize = 10;

            var query = _context.BankAccounts
                .Include(b => b.Member)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var search = searchString.Trim().ToLower(); 

                query = query.Where(b =>
                    (b.AccountName != null && b.AccountName.ToLower().Contains(search)) ||
                    (b.BankName != null && b.BankName.ToLower().Contains(search)) ||
                    (b.AccountNumber != null && b.AccountNumber.ToLower().Contains(search)) ||
                    (b.IFSC != null && b.IFSC.ToLower().Contains(search)) ||
                    (b.Branch != null && b.Branch.ToLower().Contains(search)) ||
                    (b.Member != null && b.Member.MemberCode.ToLower().Contains(search))
                );
            }

            if (!string.IsNullOrWhiteSpace(bankName))
            {
                var bank = bankName.Trim().ToLower();
                query = query.Where(b => b.BankName != null && b.BankName.ToLower().Contains(bank));
            }

            if (!string.IsNullOrEmpty(status))
            {
                if (status == "active")
                    query = query.Where(b => b.IsActive);

                if (status == "inactive")
                    query = query.Where(b => !b.IsActive);
            }

            int totalRecords = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

            var pagedData = await query
                .OrderBy(b => b.BankName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            
            ViewBag.SearchString = searchString;
            ViewBag.BankName = bankName;
            ViewBag.Status = status;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(pagedData);
        }


        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bankAccount = await _context.BankAccounts
                  .Include(l => l.Member)
                .FirstOrDefaultAsync(m => m.BankAccountId == id);
            if (bankAccount == null)
            {
                return NotFound();
            }

            return View(bankAccount);
        }


        [HttpGet]
        public async Task<IActionResult> AddBankAccount(int memberId)
        {
            var member = await _context.Members

                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
            {
                TempData["Error"] = "Member not found.";
                return RedirectToAction("GetAllMember", "Members");
            }

            var model = new BankAccount
            {
                MemberId = memberId
            };


            decimal opening = model.OpeningBalance ?? 0;
            decimal processing = 0m;
            // decimal processing = opening * 0.10m;           // 10%

            model.CurrentBalance = processing;              // 10%
                                                            // model.PayLoanAmount = opening - processing;     // LoanAmount - Charges
            model.PayLoanAmount = opening;

            ViewBag.Member = member;
            ViewBag.MemberId = memberId;
            ViewBag.MemberCreated = true;
            ViewBag.GuarantorAdded = true;
            ViewBag.BankAdded = false;
            return View();
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBankAccount(BankAccount model, int memberId)
        {
            try
            {
                var existingAccount = await _context.BankAccounts
                  .FirstOrDefaultAsync(x => x.MemberId == memberId && x.IsActive);

                if (existingAccount != null)
                {
                    TempData["AlreadyExists"] = "Bank account already exists. You can only update it.";
                    return RedirectToAction("Edit", "BankAccounts", new { id = existingAccount.BankAccountId });
                }


                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields correctly.";
                    ViewBag.MemberId = memberId;
                    return View(model);
                }


                var activeLoan = await _context.LoanMasters
                    .FirstOrDefaultAsync(l => l.MemberId == memberId && l.IsActive && !l.IsClosed);

                if (activeLoan != null)
                {
                    TempData["Error"] = "Member already has an active loan. Cannot add a new loan now.";
                    return RedirectToAction("GetAllMember", "Members");
                }

                if (model.BankPassbookFile != null)
                {
                    string folder = Path.Combine("wwwroot", "uploads", "Bankpassbook");
                    Directory.CreateDirectory(folder);

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.BankPassbookFile.FileName);
                    string filePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.BankPassbookFile.CopyToAsync(stream);
                    }

                    model.BankPassbookImage = "/uploads/Bankpassbook/" + fileName;
                }


                model.CurrentBalance = 0;
                model.PayLoanAmount = model.OpeningBalance ?? 0;

            


                model.UpdateCount = 1;

                var historyList = new List<object>
                {
                 new {
                  Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                  OpeningBalance = model.OpeningBalance
                 }
                };

                model.OpeningBalanceHistoryJson = JsonConvert.SerializeObject(historyList);


                model.CreatedAt = DateTime.Now;
                model.IFSC = model.IFSC?.ToUpperInvariant().Trim();
                model.IsSocietyAccount = false;
                
                model.MemberId = memberId;
                if (!ModelState.IsValid)
                {
                    var errors = string.Join(" | ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage + (e.Exception != null ? " - " + e.Exception.Message : "")));
                    Console.WriteLine("ModelState invalid: " + errors);
                    TempData["Error"] = "Please fill all required fields correctly.";
                    ViewBag.MemberId = memberId;
                    return View(model);
                }
                _context.BankAccounts.Add(model);
                await _context.SaveChangesAsync();


                var member = await _context.Members.FindAsync(memberId);
                if (member != null)
                {
                    member.HasBankAccount = true;
                    member.UpdatedAt = DateTime.Now;
                    _context.Update(member);
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Member BankAccount Add Successfully! Now add SecurityCheques Details.";

                var chequeExists = await _context.SecurityCheques
                   .AnyAsync(c => c.MemberId == memberId);

                if (!chequeExists)
                {
                    
                    TempData["SuccessMessage"] = "Bank Account added successfully! Now add Security Cheque.";
                    return RedirectToAction("Create", "SecurityCheques", new { memberId = memberId });
                }
                else
                {
                  
                    TempData["SuccessMessage"] = "Bank Account added successfully!";
                    return RedirectToAction("MemberBankDetails", "Members", new { id = memberId });
                }
            }
            catch (DbUpdateException dbEx)
            {
                TempData["Error"] = "Database error occurred while saving the bank account.";
                Console.WriteLine($"DB Error: {dbEx.Message}");
                return View(model);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An unexpected error occurred while adding the bank account.";
                Console.WriteLine($"Error: {ex.Message}");
                return View(model);
            }
        }


        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> AddBankAccount(BankAccount model, int memberId)
        //{
        //    try
        //    {
        //        if (!ModelState.IsValid)
        //        {
        //            TempData["Error"] = "Please fill all required fields correctly.";
        //            ViewBag.MemberId = memberId;
        //            return View(model);
        //        }

        //        //  Step 1: Check if member has active loan
        //        var activeLoan = await _context.LoanMasters
        //            .FirstOrDefaultAsync(l => l.MemberId == memberId && l.IsActive && !l.IsClosed);

        //        if (activeLoan != null)
        //        {
        //            TempData["Error"] = "Member already has an active loan. Cannot add a new loan now.";
        //            return RedirectToAction("GetAllMember", "Members");
        //        }

        //        //  Step 2: Upload Bank Passbook
        //        if (model.BankPassbookFile != null)
        //        {
        //            string folder = Path.Combine("wwwroot", "uploads", "Bankpassbook");
        //            Directory.CreateDirectory(folder);

        //            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(model.BankPassbookFile.FileName);
        //            string filePath = Path.Combine(folder, fileName);

        //            using (var stream = new FileStream(filePath, FileMode.Create))
        //            {
        //                await model.BankPassbookFile.CopyToAsync(stream);
        //            }

        //            model.BankPassbookImage = "/uploads/Bankpassbook/" + fileName;
        //        }
        //        //model.CurrentBalance = (model.OpeningBalance ?? 0) * 0.10m;
        //        //model.PayLoanAmount = (model.OpeningBalance ?? 0) - model.CurrentBalance;
        //        model.CurrentBalance = 0;
        //        model.PayLoanAmount = model.OpeningBalance ?? 0;

        //        model.CreatedAt = DateTime.Now;
        //        model.IFSC = model.IFSC?.ToUpperInvariant().Trim();
        //        model.IsSocietyAccount = false;

        //        _context.BankAccounts.Add(model);
        //        await _context.SaveChangesAsync();

        //        //  Step 3: Update member
        //        var member = await _context.Members.FindAsync(memberId);
        //        if (member != null)
        //        {
        //            member.HasBankAccount = true;
        //            member.UpdatedAt = DateTime.Now;
        //            _context.Update(member);
        //            await _context.SaveChangesAsync();
        //        }

        //        ViewBag.MemberCreated = true;
        //        ViewBag.GuarantorAdded = true;
        //        ViewBag.BankAdded = true;

        //        TempData["SuccessMessage"] = "Member BankAccount Add Successfully! Now add SecurityCheques Details.";

        //       return RedirectToAction("Create", "SecurityCheques", new { memberId = memberId });

        //    }
        //    catch (DbUpdateException dbEx)
        //    {
        //        TempData["Error"] = "Database error occurred while saving the bank account.";
        //        Console.WriteLine($"DB Error: {dbEx.Message}");
        //        return View(model);
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["Error"] = "An unexpected error occurred while adding the bank account.";
        //        Console.WriteLine($"Error: {ex.Message}");
        //        return View(model);
        //    }
        //}










        [HttpGet]
        public async Task<IActionResult> Edit(int? id, int? memberId)
        {
            BankAccount? bankAccount = null;
            string? memberCode = null;

            if (id != null)
            {
                bankAccount = await _context.BankAccounts
                    .Include(b => b.Member)
                    .FirstOrDefaultAsync(b => b.BankAccountId == id);

                memberCode = bankAccount?.Member?.MemberCode;
            }
            else if (memberId != null)
            {
                bankAccount = await _context.BankAccounts
                    .Include(b => b.Member)
                    .FirstOrDefaultAsync(b => b.MemberId == memberId);

                memberCode = bankAccount?.Member?.MemberCode;
            }

            //  Bank Account nahi mila → Member Dashboard par redirect
            if (bankAccount == null)
            {
                var member = await _context.Members
                    .Where(m => m.Id == memberId)
                    .Select(m => m.MemberCode)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrEmpty(member))
                {
                    TempData["Error"] =
                              "⚠ Bank account not found. Please create a bank account before proceeding.";


                    return RedirectToAction("MemberDashboard", "Members",
                        new { memberCode = member });
                }

                return RedirectToAction("GetAllMember", "Members");
            }

            ViewBag.MemberCode = bankAccount.Member?.MemberCode ?? "";
            ViewBag.MemberName = bankAccount.Member?.MemberFullName ?? "";

            return View(bankAccount);
        }






        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BankAccount bankAccount)
        {
            if (id != bankAccount.BankAccountId)
                return NotFound();

            if (!ModelState.IsValid)
                return View(bankAccount);

            try
            {
                var existingAccount = await _context.BankAccounts.FindAsync(id);
                if (existingAccount == null)
                    return NotFound();


                if (bankAccount.BankPassbookFile != null)
                {
                    string folder = Path.Combine("wwwroot", "uploads", "Bankpassbook");
                    Directory.CreateDirectory(folder);

                    if (!string.IsNullOrEmpty(existingAccount.BankPassbookImage))
                    {
                        string oldFilePath = Path.Combine("wwwroot", existingAccount.BankPassbookImage.TrimStart('/'));
                        if (System.IO.File.Exists(oldFilePath))
                            System.IO.File.Delete(oldFilePath);
                    }

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(bankAccount.BankPassbookFile.FileName);
                    string filePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await bankAccount.BankPassbookFile.CopyToAsync(stream);
                    }

                    existingAccount.BankPassbookImage = "/uploads/Bankpassbook/" + fileName;
                }
                else
                {

                    existingAccount.BankPassbookImage = existingAccount.BankPassbookImage;
                }



                existingAccount.AccountName = bankAccount.AccountName;
                existingAccount.BankName = bankAccount.BankName;
                existingAccount.IFSC = bankAccount.IFSC;
                existingAccount.Branch = bankAccount.Branch;
                existingAccount.OpeningBalance = bankAccount.OpeningBalance;
                //  10% calculate
                //existingAccount.CurrentBalance = (bankAccount.OpeningBalance ?? 0) * 0.10m;
                //// Auto Cut amount
                //existingAccount.PayLoanAmount = (bankAccount.OpeningBalance ?? 0) - existingAccount.CurrentBalance;
                existingAccount.CurrentBalance = 0;
                existingAccount.PayLoanAmount = bankAccount.OpeningBalance ?? 0;
                existingAccount.IsActive = true;
                // existingAccount.IsActive = bankAccount.IsActive;
                existingAccount.UpdatedAt = DateTime.Now;
             
                existingAccount.IsSocietyAccount = false;
                existingAccount.Remarks = bankAccount.Remarks;


                // UPDATE COUNT
                //existingAccount.UpdateCount += 1;


                //var history = new List<decimal>();


                //if (!string.IsNullOrEmpty(existingAccount.OpeningBalanceHistoryJson))
                //{
                //    history = System.Text.Json.JsonSerializer.Deserialize<List<decimal>>(existingAccount.OpeningBalanceHistoryJson);
                //}


                //history.Add(existingAccount.OpeningBalance ?? 0);


                //existingAccount.OpeningBalanceHistoryJson =
                //    System.Text.Json.JsonSerializer.Serialize(history);


                var historyEntries = new List<OpeningBalanceHistoryEntry>();

                if (!string.IsNullOrEmpty(existingAccount.OpeningBalanceHistoryJson))
                {
                    try
                    {

                        historyEntries = JsonSerializer.Deserialize<List<OpeningBalanceHistoryEntry>>(existingAccount.OpeningBalanceHistoryJson)
                                         ?? new List<OpeningBalanceHistoryEntry>();
                    }
                    catch (JsonException)
                    {

                        try
                        {
                            var legacy = JsonSerializer.Deserialize<List<decimal>>(existingAccount.OpeningBalanceHistoryJson);
                            if (legacy != null)
                            {
                                historyEntries = legacy.Select(v => new OpeningBalanceHistoryEntry
                                {
                                    Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    OpeningBalance = v
                                }).ToList();
                            }
                        }
                        catch (JsonException)
                        {

                            historyEntries = new List<OpeningBalanceHistoryEntry>();
                        }
                    }
                }
                historyEntries.Add(new OpeningBalanceHistoryEntry
                {
                    Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    OpeningBalance = existingAccount.OpeningBalance ?? 0m
                });
                existingAccount.OpeningBalanceHistoryJson = JsonSerializer.Serialize(historyEntries);



                existingAccount.OpeningBalance = bankAccount.OpeningBalance;
                existingAccount.CurrentBalance = 0;
                existingAccount.PayLoanAmount = bankAccount.OpeningBalance ?? 0;

                existingAccount.UpdatedAt = DateTime.Now;

                _context.Update(existingAccount);
                await _context.SaveChangesAsync();


                var member = await _context.Members.FindAsync(existingAccount.MemberId);
                if (member != null)
                {
                    member.UpdatedAt = DateTime.Now;
                    _context.Update(member);
                    await _context.SaveChangesAsync();
                }


                if (member != null)
                {
                    var notification = new SystemNotification
                    {
                        Title = "Bank Account Updated",
                        Message = $"{member.MemberFullName}'s bank account ({existingAccount.BankName}) was updated.",
                        CreatedAt = DateTime.Now,
                        IsRead = false
                    };

                    _context.SystemNotifications.Add(notification);
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = "Bank account updated successfully!";
                return RedirectToAction("Details", new { id = bankAccount.BankAccountId });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BankAccountExists(bankAccount.BankAccountId))
                    return NotFound();
                else
                    throw;
            }
        }



        private class OpeningBalanceHistoryEntry
        {
            public string? Date { get; set; }
            public decimal? OpeningBalance { get; set; }
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bankAccount = await _context.BankAccounts
                .FirstOrDefaultAsync(m => m.MemberId == id);
            if (bankAccount == null)
            {
                return NotFound();
            }

            return View(bankAccount);
        }


        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bankAccount = await _context.BankAccounts
                .Include(x => x.Member)
                .FirstOrDefaultAsync(x => x.BankAccountId == id);

            if (bankAccount != null)
            {
                var memberName = bankAccount.Member?.MemberFullName;
                var bankName = bankAccount.BankName;

                _context.BankAccounts.Remove(bankAccount);
                await _context.SaveChangesAsync();

                var notification = new SystemNotification
                {
                    Title = "Bank Account Deleted",
                    Message = $"{memberName}'s bank account ({bankName}) was deleted.",
                    CreatedAt = DateTime.Now,
                    IsRead = false
                };

                _context.SystemNotifications.Add(notification);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }




        private bool BankAccountExists(int id)
        {
            return _context.BankAccounts.Any(e => e.BankAccountId == id);
        }







        public async Task<IActionResult> BankAccountPDF(int id)
        {
            var bank = await _context.BankAccounts
                        .Include(x => x.Member)
                        .Include(x => x.Transactions)
                        .FirstOrDefaultAsync(x => x.BankAccountId == id);

            if (bank == null)
                return NotFound();

            // Fix fonts issue in Linux / ASP.NET Core
            GlobalFontSettings.FontResolver = new FontResolver();

            // Create PDF Document
            MigraDoc.DocumentObjectModel.Document doc =
     new MigraDoc.DocumentObjectModel.Document();

            MigraDoc.DocumentObjectModel.Section sec =
      doc.AddSection();



            sec.AddParagraph("Bank Account Details Report", "Heading1");

            sec.AddParagraph($"Generated On: {DateTime.Now:dd-MMM-yyyy hh:mm tt}")
                .Format.Font.Size = 9;

            sec.AddParagraph("");


            var table = sec.AddTable();
            table.Borders.Width = 0.75;

            table.AddColumn("4cm");
            table.AddColumn("10cm");

            Row row = table.AddRow();
            row.Cells[0].AddParagraph("Member Name:");
            row.Cells[1].AddParagraph(bank.Member?.MemberFullName ?? "-");

            row = table.AddRow();
            row.Cells[0].AddParagraph("Account Number:");
            row.Cells[1].AddParagraph(bank.AccountNumber);

            row = table.AddRow();
            row.Cells[0].AddParagraph("Bank Name:");
            row.Cells[1].AddParagraph(bank.BankName);

            row = table.AddRow();
            row.Cells[0].AddParagraph("Branch:");
            row.Cells[1].AddParagraph(bank.Branch);

            row = table.AddRow();
            row.Cells[0].AddParagraph("IFSC:");
            row.Cells[1].AddParagraph(bank.IFSC);

            row = table.AddRow();
            row.Cells[0].AddParagraph("Opening Balance:");
            row.Cells[1].AddParagraph($"₹ {bank.OpeningBalance?.ToString("N2")}");

            row = table.AddRow();
            row.Cells[0].AddParagraph("Current Balance:");
            row.Cells[1].AddParagraph($"₹ {bank.CurrentBalance.ToString("N2")}");


            sec.AddParagraph("\nTransaction Details", "Heading2");
            sec.AddParagraph("");


            var t2 = sec.AddTable();
            t2.Borders.Width = 0.5;

            t2.AddColumn("3cm");  // Date
            t2.AddColumn("4cm");  // Description
            t2.AddColumn("3cm");  // Mode
            t2.AddColumn("3cm");  // Amount
            t2.AddColumn("3cm");  // Type

            var header = t2.AddRow();
            header.Shading.Color = Colors.LightGray;
            header.Cells[0].AddParagraph("Date");
            header.Cells[1].AddParagraph("Description");
            header.Cells[2].AddParagraph("Mode");
            header.Cells[3].AddParagraph("Amount");
            header.Cells[4].AddParagraph("Type");

            foreach (var tx in bank.Transactions.OrderByDescending(x => x.TransactionDate))
            {
                var r = t2.AddRow();
                r.Cells[0].AddParagraph(tx.TransactionDate.ToString("dd-MMM-yyyy"));
                r.Cells[1].AddParagraph(tx.Description ?? "-");
                r.Cells[2].AddParagraph(tx.TransactionMode.ToString());
                r.Cells[3].AddParagraph("₹ " + tx.Amount.ToString("N2"));
                r.Cells[4].AddParagraph(tx.TransactionType.ToString());
            }

            // Render PDF
            var renderer = new PdfDocumentRenderer(true) { Document = doc };
            renderer.RenderDocument();

            using var stream = new MemoryStream();
            renderer.PdfDocument.Save(stream, false);

            return File(stream.ToArray(), "application/pdf", "BankAccountReport.pdf");
        }





    }
}
