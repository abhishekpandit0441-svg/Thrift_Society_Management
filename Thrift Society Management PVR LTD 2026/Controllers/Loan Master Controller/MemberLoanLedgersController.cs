using DinkToPdf;
using DinkToPdf.Contracts;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.ViewModels;
using Thrift_Society_Management_PVR_LTD_2026.Services;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NuGet.Packaging;
using ClosedXML.Excel;
using Rotativa;
using System.Text;
using Microsoft.AspNetCore.Authorization;

namespace Thrift_Society_Management_PVR_LTD_2026    .Controllers
{
    [Authorize(AuthenticationSchemes = "MyCookieAuth")]
    [NoCache]
    public class MemberLoanLedgersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConverter _converter;

        public MemberLoanLedgersController(ApplicationDbContext context, IConverter converter)
        {
            _context = context;
            _converter = converter;
        }

        public async Task<IActionResult> Index(
                                     string? searchString,
                                     string? memberCode,
                                     string? loanId,
                                     string? fromDate,
                                     string? toDate,
                                     string? mode,
                                     int pageSize = 10,
                                     int page = 1)
        {
            var ledgerQuery = _context.MemberLoanLedger
                .Include(l => l.LoanMaster)
                .Include(l => l.Member)
                .AsQueryable();

            
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var s = searchString.ToLower();
                ledgerQuery = ledgerQuery.Where(l =>
                    (l.Member != null && (
                        l.Member.MemberFullName.ToLower().Contains(s) ||
                        l.Member.MemberCode.ToLower().Contains(s)
                    )) ||
                    (l.Description != null && l.Description.ToLower().Contains(s)) ||
                    (l.VoucherNo != null && l.VoucherNo.ToLower().Contains(s))
                );
            }

            
            if (!string.IsNullOrWhiteSpace(memberCode))
            {
                var mc = memberCode.ToLower();
                ledgerQuery = ledgerQuery.Where(l =>
                    l.Member != null && l.Member.MemberCode.ToLower().Contains(mc));
            }

            
            if (!string.IsNullOrWhiteSpace(loanId) && int.TryParse(loanId, out int loanIdParsed))
            {
                ledgerQuery = ledgerQuery.Where(l => l.LoanId == loanIdParsed);
            }

            
            if (!string.IsNullOrWhiteSpace(fromDate) && DateTime.TryParse(fromDate, out DateTime fromDt))
            {
                ledgerQuery = ledgerQuery.Where(l => l.PaymentDate >= fromDt);
            }

            
            if (!string.IsNullOrWhiteSpace(toDate) && DateTime.TryParse(toDate, out DateTime toDt))
            {
                ledgerQuery = ledgerQuery.Where(l => l.PaymentDate <= toDt.AddDays(1).AddSeconds(-1));
            }

            
            if (!string.IsNullOrWhiteSpace(mode))
            {
                
                if (Enum.TryParse<TransactionMode>(mode, true, out var parsedMode))
                {
                    ledgerQuery = ledgerQuery.Where(l => l.TransactionMode == parsedMode);
                }
            }

            
            int totalRecords = await ledgerQuery.CountAsync();
            int totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);

                
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var pagedLedgers = await ledgerQuery
                .OrderByDescending(l => l.PaymentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.SearchString = searchString;
            ViewBag.FilterMemberCode = memberCode;
            ViewBag.FilterLoanId = loanId;
            ViewBag.FilterFromDate = fromDate;
            ViewBag.FilterToDate = toDate;
            ViewBag.FilterMode = mode;

            return View(pagedLedgers);
        }



        //[HttpGet]
        //public async Task<IActionResult> ALLEMIPending()
        //{
        //    DateTime today = DateTime.Today;

        //    var activeLoans = await _context.LoanMasters
        //        .Where(l => l.IsActive && !l.IsClosed && !l.IsDeleted)
        //        .Include(l => l.Member)
        //        .Include(l => l.MemberLoanLedgers)
        //        .ToListAsync();

        //    var loanPendingRecords = new List<dynamic>();

        //    foreach (var loan in activeLoans)
        //    {
        //        if (loan.StartDate == DateTime.MinValue) continue;
        //        if (loan.StartDate.Date > today) continue;

        //        int monthsDiff = (today.Year - loan.StartDate.Year) * 12
        //                         + (today.Month - loan.StartDate.Month);

        //        if (today.Day >= loan.StartDate.Day)
        //            monthsDiff += 1;

        //        int dueCount = Math.Max(0, monthsDiff);
        //        dueCount = Math.Min(dueCount, loan.DurationMonths);

        //        if (dueCount <= 0) continue;

        //        int paidCount = loan.MemberLoanLedgers
        //            .Where(x => !x.IsDeleted && x.IsFullEMIPaid)
        //            .Select(x => x.EMINumber)
        //            .Distinct()
        //            .Count();

        //        int pendingCount = Math.Max(0, dueCount - paidCount);
        //        if (pendingCount <= 0) continue;

        //        decimal pendingAmount = pendingCount * loan.MonthlyEMI;


        //        decimal penaltyAmount = 0m;


        //        var paidEmis = loan.MemberLoanLedgers
        //            .Where(x => !x.IsDeleted && x.IsFullEMIPaid)
        //            .Select(x => x.EMINumber)
        //            .Distinct()
        //            .ToHashSet();

        //        for (int emiNo = 1; emiNo <= dueCount; emiNo++)
        //        {
        //            if (paidEmis.Contains(emiNo))
        //                continue;

        //            DateTime emiDueDate = loan.StartDate.AddMonths(emiNo - 1);

        //            if (emiDueDate >= today)
        //                continue;

        //            int daysLate = (today - emiDueDate).Days;

        //            if (daysLate > 0)
        //            {
        //                int monthsLate = (int)Math.Ceiling(daysLate / 30.0);

        //                penaltyAmount += Math.Round(
        //                    loan.MonthlyEMI * 0.03m * monthsLate, 2);
        //            }
        //        }




        //        DateTime nextDue = loan.StartDate.AddMonths(paidCount + 1);

        //        loanPendingRecords.Add(new
        //        {
        //            loan.Id,
        //            loan.MemberId,
        //            MemberName = loan.Member?.MemberFullName ?? "N/A",
        //            MemberCode = loan.Member?.MemberCode ?? "N/A",
        //            LoanId = loan.Id,
        //            MonthlyEMI = loan.MonthlyEMI,
        //            DueCount = dueCount,
        //            PaidCount = paidCount,
        //            PendingCount = pendingCount,
        //            PendingAmount = pendingAmount,
        //            PenaltyAmount = penaltyAmount,
        //            NextDueDate = nextDue.ToString("dd-MMM-yyyy")
        //        });
        //    }

        //    var membersPending = loanPendingRecords
        //        .GroupBy(x => new { x.MemberId, x.MemberName })
        //        .Select(g => new
        //        {
        //            MemberId = g.Key.MemberId,
        //            MemberName = g.Key.MemberName,
        //            TotalPendingCount = g.Sum(x => (int)x.PendingCount),
        //            TotalPendingAmount = g.Sum(x => (decimal)x.PendingAmount),
        //            TotalPenaltyAmount = g.Sum(x => (decimal)x.PenaltyAmount),
        //            Loans = g.Select(x => new
        //            {
        //                x.LoanId,
        //                x.MonthlyEMI,
        //                x.DueCount,
        //                x.PaidCount,
        //                x.PendingCount,
        //                x.PendingAmount,
        //                x.PenaltyAmount,
        //                x.NextDueDate
        //            }).OrderByDescending(l => l.PendingAmount).ToList()
        //        })
        //        .OrderByDescending(m => m.TotalPendingAmount)
        //        .ToList();

        //    ViewBag.MembersPending = membersPending;
        //    ViewBag.TotalPendingEmiCount = membersPending.Sum(m => m.TotalPendingCount);
        //    ViewBag.TotalPendingEmiAmount = membersPending.Sum(m => m.TotalPendingAmount);

        //    //  Grand Total Penalty
        //    ViewBag.TotalPenaltyAmount = membersPending.Sum(m => m.TotalPenaltyAmount);

        //    return View();
        //}





        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ALLEMIPending()
        {

            DateTime today = DateTime.Today;

            var activeLoans = await _context.LoanMasters
                .Where(l => l.IsActive && !l.IsClosed && !l.IsDeleted)
                .Include(l => l.Member)
                .Include(l => l.MemberLoanLedgers)
                .ToListAsync();

            var pendingEMIList = new List<dynamic>();    
            var currentEMIList = new List<dynamic>();   

            foreach (var loan in activeLoans)
            {
                if (loan.StartDate == DateTime.MinValue) continue;
                if (loan.StartDate.Date > today) continue;

                var paidEmis = loan.MemberLoanLedgers
                    .Where(x => !x.IsDeleted && x.IsFullEMIPaid)
                    .Select(x => x.EMINumber)
                    .Distinct()
                    .ToHashSet();

                for (int emiNo = 1; emiNo <= loan.DurationMonths; emiNo++)
                {
                    
                    DateTime emiDueDate = loan.StartDate.AddMonths(emiNo - 1);

                   
                    if (emiDueDate.Date > today) break;

                    
                    if (paidEmis.Contains(emiNo)) continue;

                    bool isCurrentMonth = emiDueDate.Year == today.Year
                                          && emiDueDate.Month == today.Month;

                    bool isOverdue = emiDueDate.Date < today
                                     && !(emiDueDate.Year == today.Year && emiDueDate.Month == today.Month);

                    
                    decimal penalty = 0m;
                    if (isOverdue)
                    {
                        int monthsLate = ((today.Year - emiDueDate.Year) * 12)
                        + (today.Month - emiDueDate.Month);
                        if (today.Day > emiDueDate.Day) monthsLate++;
                        if (monthsLate < 1) monthsLate = 1;
                        penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                    }

                    var record = new
                    {
                        loan.Id,
                        loan.MemberId,
                        MemberName = loan.Member?.MemberFullName ?? "N/A",
                        MemberCode = loan.Member?.MemberCode ?? "N/A",
                        EMINumber = emiNo,
                        EMIDueDate = emiDueDate.ToString("dd-MMM-yyyy"),
                        loan.MonthlyEMI,
                        PenaltyAmount = penalty
                    };

                    if (isCurrentMonth)
                        currentEMIList.Add(record);
                    else if (isOverdue)
                        pendingEMIList.Add(record);
                }
            }

          
            ViewBag.PendingEMIs = pendingEMIList
                .GroupBy(x => new { x.MemberId, x.MemberName, x.MemberCode })
                .Select(g => new
                {
                    g.Key.MemberId,
                    g.Key.MemberName,
                    g.Key.MemberCode,
                    TotalEMIs = g.Count(),
                    TotalAmount = g.Sum(x => (decimal)x.MonthlyEMI),
                    TotalPenalty = g.Sum(x => (decimal)x.PenaltyAmount),
                    EMIs = g.OrderBy(x => x.EMINumber).ToList()
                })
                .OrderByDescending(m => m.TotalAmount)
                .ToList();

           
            ViewBag.CurrentMonthEMIs = currentEMIList
                .GroupBy(x => new { x.MemberId, x.MemberName, x.MemberCode })
                .Select(g => new
                {
                    g.Key.MemberId,
                    g.Key.MemberName,
                    g.Key.MemberCode,
                    TotalEMIs = g.Count(),
                    TotalAmount = g.Sum(x => (decimal)x.MonthlyEMI),
                    EMIs = g.OrderBy(x => x.EMINumber).ToList()
                })
                .OrderByDescending(m => m.TotalAmount)
                .ToList();

           
            ViewBag.TotalPendingCount = pendingEMIList.Count;
            ViewBag.TotalPendingAmount = pendingEMIList.Sum(x => (decimal)x.MonthlyEMI);
            ViewBag.TotalPenaltyAmount = pendingEMIList.Sum(x => (decimal)x.PenaltyAmount);

            ViewBag.TotalCurrentCount = currentEMIList.Count;
            ViewBag.TotalCurrentAmount = currentEMIList.Sum(x => (decimal)x.MonthlyEMI);

            return View();
        }











        public async Task<IActionResult> Pending(int? loanId)
        {
            DateTime today = DateTime.Today;

            var pendingLoans = new List<dynamic>();
            int totalPendingCount = 0;
            decimal totalPendingAmount = 0m;

            if (loanId.HasValue)
            {
                
                var loan = await _context.LoanMasters
                    .Where(l => l.Id == loanId.Value)
                    .Include(l => l.Member)
                    .FirstOrDefaultAsync();

                if (loan == null)
                    return NotFound($"Loan not found (Id: {loanId.Value})");

                if (!(loan.StartDate == DateTime.MinValue) && loan.StartDate.Date <= today && (loan.DurationMonths > 0 || loan.IsActive))
                {
                    int monthsDiff = (today.Year - loan.StartDate.Year) * 12 + (today.Month - loan.StartDate.Month);
                    if (today.Day >= loan.StartDate.Day) monthsDiff += 1;
                    int dueCount = Math.Max(0, monthsDiff);
                    if (loan.DurationMonths > 0) dueCount = Math.Min(dueCount, loan.DurationMonths);

                    var paidCount = await _context.MemberLoanLedger
                        .Where(x => !x.IsDeleted && x.LoanId == loan.Id && x.LoanCr > 0)
                        .CountAsync();

                    int pendingCount = Math.Max(0, dueCount - paidCount);
                    if (pendingCount > 0)
                    {
                        decimal monthlyEmi = loan.MonthlyEMI;
                        decimal pendingAmount = pendingCount * monthlyEmi;

                        totalPendingCount = pendingCount;
                        totalPendingAmount = pendingAmount;

                        var lastPaid = await _context.MemberLoanLedger
                            .Where(x => !x.IsDeleted && x.LoanId == loan.Id && x.LoanCr > 0 && x.EMIDate != null)
                            .OrderByDescending(x => x.EMIDate)
                            .Select(x => x.EMIDate)
                            .FirstOrDefaultAsync();

                        DateTime nextDue;
                        if (lastPaid.HasValue) nextDue = lastPaid.Value.AddMonths(1);
                        else nextDue = loan.StartDate.AddMonths(paidCount);

                        pendingLoans.Add(new
                        {
                            LoanId = loan.Id,
                            MemberId = loan.MemberId,
                            MemberName = loan.Member?.MemberFullName ?? "N/A",                          
                            MonthlyEMI = monthlyEmi,
                            DueCount = dueCount,
                            PaidCount = paidCount,
                            PendingCount = pendingCount,
                            PendingAmount = pendingAmount,
                            NextDueDate = nextDue.ToString("dd-MMM-yyyy"),
                           
                        });

                     
                        var emiCalendar = new List<DateTime>();
                        for (int i = 0; i < (loan.DurationMonths > 0 ? loan.DurationMonths : dueCount); i++)
                            emiCalendar.Add(loan.StartDate.AddMonths(i).Date);

                        var paidMonths = await _context.MemberLoanLedger
                            .Where(x => x.LoanId == loan.Id && x.LoanCr > 0 && x.EMIDate != null)
                            .Select(x => x.EMIDate.Value.Date)
                            .ToListAsync();

                        var unpaidDates = emiCalendar.Where(d => !paidMonths.Contains(d)).Select(d => d.ToString("dd-MMM-yyyy")).ToList();
                        ViewBag.UnpaidEmiDates = unpaidDates;
                    }
                    else
                    {
                        ViewBag.UnpaidEmiDates = new List<string>();
                    }
                }
                else
                {
                    ViewBag.UnpaidEmiDates = new List<string>();
                }
            }
            else
            {
                
                var activeLoans = await _context.LoanMasters
                    .Where(l => l.IsActive && !l.IsClosed)
                    .Include(l => l.Member)
                    .ToListAsync();

                foreach (var loan in activeLoans)
                {
                    if (loan.StartDate == DateTime.MinValue) continue;
                    if (loan.StartDate.Date > today) continue;

                    int monthsDiff = (today.Year - loan.StartDate.Year) * 12 + (today.Month - loan.StartDate.Month);
                    if (today.Day >= loan.StartDate.Day) monthsDiff += 1;
                    int dueCount = Math.Max(0, monthsDiff);
                    if (loan.DurationMonths > 0) dueCount = Math.Min(dueCount, loan.DurationMonths);
                    if (dueCount <= 0) continue;

                    var paidCount = await _context.MemberLoanLedger
                        .Where(x => !x.IsDeleted && x.LoanId == loan.Id && x.LoanCr > 0)
                        .CountAsync();

                    int pendingCount = Math.Max(0, dueCount - paidCount);
                    if (pendingCount <= 0) continue;

                    decimal monthlyEmi = loan.MonthlyEMI;
                    decimal pendingAmount = pendingCount * monthlyEmi;

                    totalPendingCount += pendingCount;
                    totalPendingAmount += pendingAmount;

                    var lastPaid = await _context.MemberLoanLedger
                        .Where(x => !x.IsDeleted && x.LoanId == loan.Id && x.LoanCr > 0 && x.EMIDate != null)
                        .OrderByDescending(x => x.EMIDate)
                        .Select(x => x.EMIDate)
                        .FirstOrDefaultAsync();

                    DateTime nextDue;
                    if (lastPaid.HasValue) nextDue = lastPaid.Value.AddMonths(1);
                    else nextDue = loan.StartDate.AddMonths(paidCount);

                    pendingLoans.Add(new
                    {
                        LoanId = loan.Id,
                        MemberId = loan.MemberId,
                        MemberName = loan.Member?.MemberFullName ?? "N/A",
                        MonthlyEMI = monthlyEmi,
                        DueCount = dueCount,
                        PaidCount = paidCount,
                        PendingCount = pendingCount,
                        PendingAmount = pendingAmount,
                        NextDueDate = nextDue.ToString("dd-MMM-yyyy")
                    });
                }

                ViewBag.UnpaidEmiDates = new List<string>();
            }

         
            ViewBag.PendingLoans = pendingLoans;
            ViewBag.TotalPendingEmiCount = totalPendingCount;
            ViewBag.TotalPendingEmiAmount = totalPendingAmount;

            return View();
        }










        [HttpGet]
        public async Task<IActionResult> LoanLedger(int loanId, string memberCode)
        {
            var loan = await _context.LoanMasters
                .Include(x => x.Member)
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == loanId && x.Member.MemberCode == memberCode);

            if (loan == null)
            {
                TempData["ErrorMessage"] = "This Loan does not belong to the selected Member.";
                return RedirectToAction("MemberDashboard", "Members", new { memberCode });
            }

            var ledgerEntries = loan.MemberLoanLedgers
                .OrderBy(x => x.PaymentDate)
                .ToList();

            decimal runningBalance = loan.LoanAmount;

            foreach (var entry in ledgerEntries)
            {
                if (entry.PrincipalPart.HasValue)
                    runningBalance -= entry.PrincipalPart.Value;

                entry.Balance = runningBalance;
            }

            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);

            decimal emiAmount = loan.DurationMonths > 0
                ? loan.TotalPayable / loan.DurationMonths
                : 0;

            ViewBag.LoanId = loanId;
            ViewBag.MemberName = loan.Member?.MemberFullName;
            ViewBag.MemberCode = loan.Member?.MemberCode;
            ViewBag.LoanAmount = loan.LoanAmount;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.EMIAmount = emiAmount;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.Remaining = loan.RemainingBalance;
            ViewBag.LoanStartDate = loan.StartDate;
            ViewBag.DurationMonths = loan.DurationMonths;

            return View(ledgerEntries);
        }





        public async Task<IActionResult> LoanLedgerPDF(int loanId, int memberId)
        {
            var ledgerList = await _context.MemberLoanLedger
                .Where(x => x.LoanId == loanId && x.MemberId == memberId)
                .OrderBy(x => x.PaymentDate)
                .Include(x => x.Member)
                .Include(x => x.LoanMaster)
                .ToListAsync();

            if (ledgerList == null || ledgerList.Count == 0)
                return NotFound("No ledger records found.");

            var loanMaster = ledgerList.First().LoanMaster;
            var member = ledgerList.First().Member;

            using (MemoryStream ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4, 40, 40, 40, 40);
                PdfWriter writer = PdfWriter.GetInstance(doc, ms);
                doc.Open();

               
                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 18);
                var sectionFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var bold = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
                var normal = FontFactory.GetFont(FontFactory.HELVETICA, 11);

              
                Paragraph header = new Paragraph("LOAN LEDGER REPORT\n\n", titleFont)
                {
                    Alignment = Element.ALIGN_CENTER,
                    SpacingAfter = 10
                };
                doc.Add(header);

                PdfPTable line = new PdfPTable(1) { WidthPercentage = 100 };
                line.DefaultCell.Border = Rectangle.BOTTOM_BORDER;
                line.DefaultCell.BorderWidthBottom = 2;
                doc.Add(line);
                doc.Add(new Paragraph("\n"));

              
                doc.Add(new Paragraph("Member & Loan Summary", sectionFont));
                doc.Add(new Paragraph("\n"));

                PdfPTable info = new PdfPTable(2) { WidthPercentage = 100 };
                info.AddCell(new Phrase("Member Code:", bold));
                info.AddCell(new Phrase(member.MemberCode, normal));
                info.AddCell(new Phrase("Member Name:", bold));
                info.AddCell(new Phrase(member.MemberFullName, normal));
                info.AddCell(new Phrase("Member AdharNo:", bold));
                info.AddCell(new Phrase(member.AadharNumber, normal));
                info.AddCell(new Phrase("Loan Amount:", bold));
                info.AddCell(new Phrase($"{loanMaster.LoanAmount:N2}", normal));
                info.AddCell(new Phrase("Duration (Months):", bold));
                info.AddCell(new Phrase($"{loanMaster.DurationMonths}", normal));
                info.AddCell(new Phrase("EMI Amount:", bold));
                info.AddCell(new Phrase($"{loanMaster.MonthlyEMI:N2}", normal));
                info.AddCell(new Phrase("Total Payable:", bold));
                info.AddCell(new Phrase($"{loanMaster.TotalPayable:N2}", normal));
                info.SpacingAfter = 15;
                doc.Add(info);

               
                doc.Add(new Paragraph("Ledger Transactions", sectionFont));
                doc.Add(new Paragraph("\n"));

                PdfPTable table = new PdfPTable(9) { WidthPercentage = 100 };
                table.SetWidths(new float[] { 12, 12, 12, 12, 12, 12, 12, 12, 12 });

                string[] headers = {
            "Txn Date", "EMI Date", "EMI", "Interest", "Principal",
            "Penalty", "Paid Amount", "Balance", "Status"
            };

                foreach (var h in headers)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(h, bold))
                    {
                        BackgroundColor = new BaseColor(220, 220, 220)
                    };
                    table.AddCell(cell);
                }

                decimal totalEmi = 0, totalInt = 0, totalPri = 0, totalPen = 0, totalPaid = 0;

                foreach (var x in ledgerList)
                {
                    totalEmi += x.PayEMIAmount;
                    totalInt += x.InterestPart ?? 0;
                    totalPri += x.PrincipalPart ?? 0;
                    totalPen += x.Penalty ?? 0;
                    totalPaid += x.LoanCr;

                    table.AddCell(x.PaymentDate.ToString("dd-MM-yyyy"));
                    table.AddCell(x.EMIDate?.ToString("dd-MM-yyyy") ?? "-");
                    table.AddCell($"{x.PayEMIAmount:N2}");
                    table.AddCell($"{x.InterestPart:N2}");
                    table.AddCell($"{x.PrincipalPart:N2}");
                    table.AddCell($"{x.Penalty:N2}");
                    table.AddCell($"{x.LoanCr:N2}");
                    table.AddCell($"{x.Balance:N2}");
                    table.AddCell(x.LoanCr > 0 ? "Paid" : "Unpaid");
                }

             
                PdfPCell totalCell = new PdfPCell(new Phrase("TOTAL", bold))
                {
                    Colspan = 2,
                    BackgroundColor = new BaseColor(230, 230, 230),
                    HorizontalAlignment = Element.ALIGN_CENTER
                };
                table.AddCell(totalCell);

                table.AddCell($"{totalEmi:N2}");
                table.AddCell($"{totalInt:N2}");
                table.AddCell($"{totalPri:N2}");
                table.AddCell($"{totalPen:N2}");
                table.AddCell($"{totalPaid:N2}");
                table.AddCell("-");
                table.AddCell("-");

                doc.Add(table);

              
                doc.Add(new Paragraph("\nGenerated On: " + DateTime.Now.ToString("dd MMM yyyy hh:mm tt"), normal));

                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"LoanLedger_{member.MemberCode}.pdf");
            }
        }








        //public async Task<IActionResult> LoanLedger(int loanId, int? memberId)
        //{
        //    var loan = await _context.LoanMasters
        //        .Include(x => x.Member)
        //        .Include(x => x.MemberLoanLedgers)
        //        .FirstOrDefaultAsync(x => x.Id == loanId);

        //    if (loan == null)
        //        return NotFound();

        //    // Ledger sorted by date
        //    var ledgerEntries = loan.MemberLoanLedgers
        //        .OrderBy(x => x.Date)
        //        .ToList();

        //    //  Running Balance Based on Principal Part
        //    decimal runningBalance = loan.LoanAmount;   // Start from ORIGNAL LOAN AMOUNT

        //    foreach (var entry in ledgerEntries)
        //    {
        //        // PRINCIPAL PART minus hoga (LoanAmount - PrincipalPart)
        //        if (entry.PrincipalPart.HasValue)
        //            runningBalance -= entry.PrincipalPart.Value;

        //        // Set balance
        //        entry.Balance = runningBalance;
        //    }
        //    ViewBag.TotalPaid = loan.MemberLoanLedgers
        //               .Where(x => x.MemberId == memberId)
        //               .Sum(x => x.LoanCr ?? 0);

        //    ViewBag.MemberName = loan.Member?.MemberFullName;
        //    ViewBag.LoanAmount = loan.LoanAmount;
        //    ViewBag.TotalPayable = loan.TotalPayable;
        //    ViewBag.LoanAmount = loan.LoanAmount;
        //    ViewBag.LoanStartDate = loan.StartDate;
        //    ViewBag.DurationMonths = loan.DurationMonths;

        //    return View(ledgerEntries);
        //}






        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid transaction ID.";
                return RedirectToAction(nameof(Index));
            }

            var memberLoanLedger = await _context.MemberLoanLedger
                .AsNoTracking()
                .Include(m => m.Member)
                .Include(m => m.LoanMaster)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (memberLoanLedger == null)
            {
                TempData["ErrorMessage"] = "Member loan transaction not found.";
                return RedirectToAction(nameof(Index));
            }

            if (memberLoanLedger.Member == null)
            {
                ViewBag.MemberName = "Unknown Member";
                ViewBag.MemberCode = "N/A";
                ViewBag.Aadhar = "N/A";
            }
            else
            {
                ViewBag.MemberName = memberLoanLedger.Member.MemberFullName;
                ViewBag.MemberCode = memberLoanLedger.Member.MemberCode;
                ViewBag.Aadhar = memberLoanLedger.Member.AadharNumber;
            }

            if (memberLoanLedger.LoanId > 0)
            {
                    
                var loan = await _context.LoanMasters
                    .Include(l => l.MemberLoanLedgers.Where(x => !x.IsDeleted))
                    .AsNoTracking()
                    .FirstOrDefaultAsync(l => l.Id == memberLoanLedger.LoanId);

                if (loan != null)
                {
                    ViewBag.TotalPayable = loan.TotalPayable;

                    decimal totalLoanCr = loan.MemberLoanLedgers
                       .Where(x => x.LoanCr > 0)
                       .Sum(x => x.LoanCr);

                    ViewBag.TotalLoanCr = totalLoanCr;

                    decimal remainingPrincipal = loan.LoanAmount - totalLoanCr;
                    if (remainingPrincipal < 0) remainingPrincipal = 0;

                    ViewBag.BalanceNet = remainingPrincipal;

                    int totalMonths = loan.DurationMonths;

                    
                    int paidEMI = loan.IsClosed
                        ? totalMonths
                        : loan.MemberLoanLedgers
                            .Where(x => x.LoanCr > 0)
                            .Select(x => x.EMINumber)
                            .Distinct()
                            .Count();

                    
                    int remainingEMI = loan.IsClosed ? 0 : Math.Max(0, totalMonths - paidEMI);

                    ViewBag.TotalMonths = totalMonths;
                    ViewBag.PaidEMI = paidEMI;
                    ViewBag.RemainingEMI = remainingEMI;
                }
            }

            return View(memberLoanLedger);
        }



        //public async Task<IActionResult> Details(int? id)
        //{
        //    if (id == null || id <= 0)
        //    {
        //        TempData["ErrorMessage"] = "Invalid transaction ID.";
        //        return RedirectToAction(nameof(Index));
        //    }

        //    var memberLoanLedger = await _context.MemberLoanLedger
        //        .AsNoTracking()
        //        .Include(m => m.Member)
        //        .Include(m => m.LoanMaster)
        //        .FirstOrDefaultAsync(m => m.Id == id);

        //    if (memberLoanLedger == null)
        //    {
        //        TempData["ErrorMessage"] = "Member loan transaction not found.";
        //        return RedirectToAction(nameof(Index));
        //    }


        //    if (memberLoanLedger.Member == null)
        //    {
        //        ViewBag.MemberName = "Unknown Member";
        //        ViewBag.MemberCode = "N/A";
        //        ViewBag.Aadhar = "N/A";
        //    }
        //    else
        //    {
        //        ViewBag.MemberName = memberLoanLedger.Member.MemberFullName;
        //        ViewBag.MemberCode = memberLoanLedger.Member.MemberCode;
        //        ViewBag.Aadhar = memberLoanLedger.Member.AadharNumber;
        //    }


        //    if (memberLoanLedger.LoanId > 0)
        //    {
        //        var loan = await _context.LoanMasters
        //            .Include(l => l.MemberLoanLedgers)
        //            .AsNoTracking()
        //            .FirstOrDefaultAsync(l => l.Id == memberLoanLedger.LoanId);

        //        if (loan != null)
        //        {

        //            ViewBag.TotalPayable = loan.TotalPayable;


        //            decimal totalLoanCr = loan.MemberLoanLedgers
        //               .Where(x => x.LoanCr > 0)
        //               .Sum(x => x.LoanCr);


        //            ViewBag.TotalLoanCr = totalLoanCr;


        //            decimal remainingPrincipal = loan.LoanAmount - totalLoanCr;
        //            if (remainingPrincipal < 0) remainingPrincipal = 0;

        //            ViewBag.BalanceNet = remainingPrincipal;


        //            int totalMonths = loan.DurationMonths;

        //            int paidEMI = loan.MemberLoanLedgers
        //               .Count(x => x.LoanCr > 0);


        //            int remainingEMI = totalMonths - paidEMI;
        //            if (remainingEMI < 0) remainingEMI = 0;

        //            ViewBag.TotalMonths = totalMonths;
        //            ViewBag.PaidEMI = paidEMI;
        //            ViewBag.RemainingEMI = remainingEMI;
        //        }
        //    }

        //    return View(memberLoanLedger);
        //}










        [HttpGet]
        public async Task<IActionResult> EMIPayMethod(int? loanId)
        {
            if (loanId == null || loanId <= 0)
            {
                var emptyModel = new MemberLoanLedger
                {
                    VoucherNo = GenerateVoucherNumber(),
                    PaymentDate = DateTime.Now,
                    IsDeleted = false,
                    IsClosed = false
                };

                ViewBag.RemainingBalance = 0;
                ViewBag.PrincipalRemaining = 0;
                ViewBag.LoanAmount = 0;
                ViewBag.TotalPayable = 0;

                return View(emptyModel);
            }

            var loan = await _context.LoanMasters
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == loanId.Value);

            if (loan == null) return RedirectToAction("Index");

            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
            decimal remainingBalance = Math.Max(0, loan.TotalPayable - totalPaid);
            decimal totalPrincipalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
            decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - totalPrincipalPaid);

            decimal emi = loan.MonthlyEMI;
            decimal interestPart = Math.Round((remainingPrincipal * loan.InterestRate) / 1200, 2);
            decimal principalPart = emi - interestPart;

            decimal previousPrincipalBalance = loan.MemberLoanLedgers
                .OrderByDescending(x => x.Id)
                .Select(x => (decimal?)x.PrincipalBalance)
                .FirstOrDefault() ?? loan.LoanAmount;

            decimal newPrincipalBalance = Math.Max(0, previousPrincipalBalance - principalPart);

            decimal previousBalance = loan.MemberLoanLedgers
                .OrderByDescending(x => x.Id)
                .Select(x => (decimal?)x.Balance)
                .FirstOrDefault() ?? loan.TotalPayable;

            decimal newBalance = Math.Max(0, previousBalance - emi);

            int totalPaidEMIs = loan.MemberLoanLedgers.Count(x => x.LoanCr > 0);
            DateTime nextEMIDate = loan.StartDate.AddMonths(totalPaidEMIs);

           
            int daysLate = (DateTime.Now - nextEMIDate).Days;
            decimal penalty = 0;
            string description = "";

            if (daysLate > 0)
            {
                int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0));
                penalty = emi * 0.03m * monthsLate;
                description = $"EMI due on {nextEMIDate:dd-MMM-yyyy}. Paid {daysLate} days late. Penalty ₹{penalty:F2} applied.";
            }
            else
            {
                description = $"EMI due on {nextEMIDate:dd-MMM-yyyy} is on time.";
            }

            description += $"Remaining Balance: ₹{remainingBalance:F2}, Principal Remaining: ₹{remainingPrincipal:F2}.";
            var model = new MemberLoanLedger
            {
                LoanId = loan.Id,
                MemberId = loan.MemberId,
                VoucherNo = GenerateVoucherNumber(),
                PaymentDate = DateTime.Now,
                PayEMIAmount = emi,
                LoanCr = emi,
                LoanDr = remainingBalance,
                InterestPart = interestPart,
                PrincipalPart = principalPart,
                InterestRate = loan.InterestRate,
                Balance = newBalance,
                PrincipalBalance = newPrincipalBalance,
                Penalty = penalty,
                Description = description,
                TotalPaidAmount = emi + penalty,
                IsDeleted = false,
                IsClosed = false,
                EMIDate = nextEMIDate,
                CreatedAt= DateTime.Now,
                CreatedBy = User.Identity?.Name ?? "Admin"
            };

            ViewBag.RemainingBalance = remainingBalance;
            ViewBag.PrincipalRemaining = remainingPrincipal;
            ViewBag.LoanAmount = loan.LoanAmount;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.Penalty = penalty;
            ViewBag.Description = description;

            return View(model);
        }





        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> EMIPayMethod(MemberLoanLedger memberLoanLedger, string? MemberCode)
        //{
        //    using var transaction = await _context.Database.BeginTransactionAsync();

        //    try
        //    {
        //        // ---------------- MEMBER RESOLVE ----------------
        //        if (memberLoanLedger.MemberId == 0 && !string.IsNullOrEmpty(MemberCode))
        //        {
        //            var member = await _context.Members
        //                .FirstOrDefaultAsync(m => m.MemberCode == MemberCode);

        //            if (member == null)
        //            {
        //                TempData["ErrorMessage"] = "Invalid Member Code — member not found.";
        //                return View(memberLoanLedger);
        //            }

        //            memberLoanLedger.MemberId = member.Id;
        //        }

        //        // ---------------- ACTIVE LOAN FETCH ----------------
        //        if (memberLoanLedger.LoanId == 0)
        //        {
        //            var activeLoan = await _context.LoanMasters
        //                .Where(l => l.MemberId == memberLoanLedger.MemberId && !l.IsClosed)
        //                .OrderByDescending(l => l.Id)
        //                .FirstOrDefaultAsync();

        //            if (activeLoan == null)
        //            {
        //                TempData["ErrorMessage"] = "No active loan found for this member.";
        //                return View(memberLoanLedger);
        //            }

        //            memberLoanLedger.LoanId = activeLoan.Id;
        //        }

        //        var loan = await _context.LoanMasters
        //            .Include(x => x.MemberLoanLedgers)
        //            .FirstOrDefaultAsync(x => x.Id == memberLoanLedger.LoanId);

        //        if (loan == null)
        //        {
        //            TempData["ErrorMessage"] = "Loan not found.";
        //            return View(memberLoanLedger);
        //        }

        //        // ---------------- EMI DATE ----------------
        //        if (!memberLoanLedger.EMIDate.HasValue)
        //            memberLoanLedger.EMIDate = DateTime.Today;

        //        // ---------------- PENALTY CALC ----------------
        //        DateTime expectedEMIDate = memberLoanLedger.EMIDate.Value;
        //        DateTime actualPayment = DateTime.Today;

        //        int daysLate = (actualPayment - expectedEMIDate).Days;

        //        decimal penalty = 0;
        //        string description = "";

        //        if (daysLate > 0)
        //        {
        //            int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));
        //            penalty = Math.Round((memberLoanLedger.PayEMIAmount * 0.03m) * monthsLate, 2);

        //            description =
        //                $"EMI due on {expectedEMIDate:dd-MMM-yyyy}. Paid {daysLate} days late. Penalty ₹{penalty:F2} applied.";
        //        }
        //        else
        //        {
        //            description = $"EMI paid on time for {expectedEMIDate:dd-MMM-yyyy}.";
        //        }

        //        memberLoanLedger.Penalty = penalty;
        //        memberLoanLedger.Description = description;

        //        // ---------------- PREVIOUS PRINCIPAL ----------------
        //        var lastLedger = await _context.MemberLoanLedger
        //            .Where(x => x.LoanId == memberLoanLedger.LoanId)
        //            .OrderByDescending(x => x.Id)
        //            .FirstOrDefaultAsync();

        //        decimal previousPrincipal =
        //            lastLedger?.PrincipalBalance ?? loan.LoanAmount;

        //        // ---------------- INTEREST CALC ----------------
        //        decimal interestDue =
        //            Math.Round((previousPrincipal * loan.InterestRate) / 1200, 2);

        //        // ---------------- PAYMENT SPLIT ----------------
        //        decimal paidAmount = memberLoanLedger.PayEMIAmount;

        //        decimal interestPaid = Math.Min(paidAmount, interestDue);
        //        decimal principalPaid = Math.Max(0, paidAmount - interestDue);

        //        memberLoanLedger.InterestPart = interestPaid;
        //        memberLoanLedger.PrincipalPart = principalPaid;
        //        memberLoanLedger.LoanCr = paidAmount;

        //        // ---------------- NEW PRINCIPAL BALANCE ----------------
        //        decimal newPrincipal =
        //            Math.Round(previousPrincipal - principalPaid, 2);

        //        memberLoanLedger.PrincipalBalance =
        //            newPrincipal > 0 ? newPrincipal : 0;

        //        // ---------------- EMI FULL FLAG ----------------
        //        memberLoanLedger.IsFullEMIPaid =
        //            paidAmount >= loan.MonthlyEMI;

        //        // ---------------- REMAINING BALANCE ----------------
        //        decimal totalPaid =
        //            loan.MemberLoanLedgers.Sum(x => x.LoanCr) + paidAmount;

        //        decimal remaining =
        //            Math.Round(loan.TotalPayable - totalPaid, 2);

        //        memberLoanLedger.LoanDr =
        //            remaining > 0 ? remaining : 0;

        //        memberLoanLedger.Balance =
        //            memberLoanLedger.LoanDr;

        //        memberLoanLedger.Description +=
        //            $" | Remaining loan balance: ₹{memberLoanLedger.LoanDr}.";

        //        // ---------------- AUTO LOAN CLOSE ----------------
        //        if (memberLoanLedger.LoanDr <= 1 && memberLoanLedger.PrincipalBalance <= 1)
        //        {
        //            loan.IsClosed = true;
        //            loan.IsActive = false;
        //            memberLoanLedger.IsClosed = true;

        //            memberLoanLedger.LoanDr = 0;
        //            memberLoanLedger.PrincipalBalance = 0;
        //        }

        //        // ---------------- TOTAL PAID ----------------
        //        memberLoanLedger.TotalPaidAmount =
        //            paidAmount + penalty;

        //        decimal previousCumulative =
        //            loan.MemberLoanLedgers.Sum(x => x.TotalPaidAmount);

        //        memberLoanLedger.CumulativePaid =
        //            previousCumulative + memberLoanLedger.TotalPaidAmount;

        //        memberLoanLedger.IsDeleted = false;

        //        loan.UpdatedAt = DateTime.Now;
        //        loan.UpdatedBy = "Admin";

        //        _context.MemberLoanLedger.Add(memberLoanLedger);
        //        _context.LoanMasters.Update(loan);

        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["SuccessMessage"] = "Loan payment successfully completed!";
        //        return RedirectToAction("Details", "MemberLoanLedgers", new { id = memberLoanLedger.Id });
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        TempData["ErrorMessage"] = "Error while saving record: " + ex.Message;
        //        return View(memberLoanLedger);
        //    }
        //}










        [HttpPost]                                                ////////////////// 111111 Current
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EMIPayMethod(MemberLoanLedger memberLoanLedger, string? MemberCode)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {

                if (memberLoanLedger.MemberId == 0 && !string.IsNullOrEmpty(MemberCode))
                {
                    var member = await _context.Members
                        .FirstOrDefaultAsync(m => m.MemberCode == MemberCode);

                    if (member == null)
                    {
                        TempData["ErrorMessage"] = "Invalid Member Code — member not found.";
                        return View(memberLoanLedger);
                    }

                    memberLoanLedger.MemberId = member.Id;
                }


                if (memberLoanLedger.LoanId == 0)
                {
                    var activeLoan = await _context.LoanMasters
                        .Where(l => l.MemberId == memberLoanLedger.MemberId && !l.IsClosed)
                        .OrderByDescending(l => l.Id)
                        .FirstOrDefaultAsync();

                    if (activeLoan == null)
                    {
                        TempData["ErrorMessage"] = "No active loan found for this member.";
                        return View(memberLoanLedger);
                    }

                    memberLoanLedger.LoanId = activeLoan.Id;
                }

                var loan = await _context.LoanMasters
                    .Include(x => x.MemberLoanLedgers)
                    .FirstOrDefaultAsync(x => x.Id == memberLoanLedger.LoanId);

                if (loan == null)
                {
                    TempData["ErrorMessage"] = "Loan not found.";
                    return View(memberLoanLedger);
                }


                int emiPaidCount = await _context.MemberLoanLedger
                    .CountAsync(x => x.LoanId == loan.Id && x.LoanCr > 0);

                memberLoanLedger.EMIDate = loan.StartDate.AddMonths(emiPaidCount);

                DateTime expectedEMIDate = memberLoanLedger.EMIDate ?? loan.StartDate;
                DateTime actualPayment = DateTime.Now;

                int daysLate = (actualPayment - expectedEMIDate).Days;

                decimal penalty = 0;
                string description = "";

                if (daysLate >= 1)
                {
                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));
                    penalty = (memberLoanLedger.PayEMIAmount * 0.03m) * monthsLate;

                    description =
                        $"EMI due on {expectedEMIDate:dd-MMM-yyyy}. Paid {daysLate} days late. Penalty ₹{penalty:F2} applied.";
                }
                else
                {
                    description = $"EMI paid on time for {expectedEMIDate:dd-MMM-yyyy}.";
                }

                memberLoanLedger.Penalty = penalty;
                memberLoanLedger.Description = description;


              
                memberLoanLedger.LoanCr = memberLoanLedger.PayEMIAmount;


                memberLoanLedger.IsDeleted = false;
                memberLoanLedger.IsClosed = false;


                decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr) + memberLoanLedger.PayEMIAmount;
                decimal remaining = Math.Round(loan.TotalPayable - totalPaid, 2);

                memberLoanLedger.LoanDr = remaining > 0 ? remaining : 0;
                description += $" | Remaining loan balance after this payment: ₹{memberLoanLedger.LoanDr}.";
                memberLoanLedger.Description = description;


                if (remaining <= 1m)
                {
                   
                    if (remaining > 0)
                    {
                        memberLoanLedger.Description +=
                            $" | Rounding adjustment of ₹{remaining:F2} applied.";
                    }

                    loan.IsClosed = true;
                    loan.IsActive = false;
                    memberLoanLedger.IsClosed = true;

                    remaining = 0;
                }


                loan.UpdatedAt = DateTime.Now;
                loan.CreatedAt = DateTime.Now;
                loan.CreatedBy = User.Identity?.Name ?? "Admin";
                loan.UpdatedBy = User.Identity?.Name ?? "Admin";




                var lastLedger = await _context.MemberLoanLedger
                    .Where(x => x.LoanId == memberLoanLedger.LoanId)
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                decimal previousPrincipalBalance = loan.LoanAmount;


                if (lastLedger != null && lastLedger.PrincipalBalance.HasValue)
                {
                    previousPrincipalBalance = lastLedger.PrincipalBalance.Value;
                }


                memberLoanLedger.PrincipalBalance = previousPrincipalBalance - (memberLoanLedger.PrincipalPart ?? 0);



                memberLoanLedger.TotalPaidAmount =
                    memberLoanLedger.PayEMIAmount + (memberLoanLedger.Penalty ?? 0);

                decimal previousCumulative = loan.MemberLoanLedgers.Sum(x => x.TotalPaidAmount);
                memberLoanLedger.CumulativePaid = previousCumulative + memberLoanLedger.TotalPaidAmount;



                _context.MemberLoanLedger.Add(memberLoanLedger);

                ////        SAVE EMI IN LoanEMIPayment TABLE
                //var emi = new LoanEMIPayment
                //{
                //    MemberId = memberLoanLedger.Id,
                //    LoanId = memberLoanLedger.LoanId,
                //    EMIAmount = memberLoanLedger.PayEMIAmount,
                //    PaymentDate = DateTime.Now,

                //    PaymentMethod = memberLoanLedger.TransactionMode.ToString(),
                //    TransactionNumber = memberLoanLedger.VoucherNo,

                //    OldBalance = loan.TotalPayable - (totalPaid),
                //    NewBalance = remaining,

                //    IsDeleted = false
                //};

                //_context.LoanEMIPayments.Add(emi);
                //await _context.SaveChangesAsync();



                _context.LoanMasters.Update(loan);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Loan payment successfully completed!";
                return RedirectToAction("Details", "MemberLoanLedgers", new { id = memberLoanLedger.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Error while saving record: " + ex.Message;
                return View(memberLoanLedger);
            }
        }











        //public async Task<IActionResult> EMIPayMethod(int? loanId)
        //{
        //    try
        //    {

        //        // CASE B: loanId NOT PROVIDED  open empty page

        //        if (loanId == null || loanId <= 0)
        //        {
        //            var emptyModel = new MemberLoanLedger
        //            {
        //                VoucherNo = GenerateVoucherNumber(),
        //                PaymentDate = DateTime.Now,
        //                IsDeleted = false,   
        //                IsClosed = false    
        //            };

        //            ViewBag.RemainingBalance = 0;
        //            ViewBag.PrincipalRemaining = 0;
        //            ViewBag.LoanAmount = 0;
        //            ViewBag.TotalPayable = 0;

        //            return View(emptyModel);
        //        }


        //        // CASE A: loanId PROVIDED  Load EMI Details

        //        var loan = await _context.LoanMasters
        //            .FirstOrDefaultAsync(x => x.Id == loanId.Value);

        //        if (loan == null)
        //        {
        //            TempData["ErrorMessage"] = "Loan not found.";
        //            return RedirectToAction("Index");
        //        }

        //        var member = await _context.Members
        //            .FirstOrDefaultAsync(x => x.Id == loan.MemberId);

        //        if (member == null)
        //        {
        //            TempData["ErrorMessage"] = "Member not found.";
        //            return RedirectToAction("Index");
        //        }

        //        decimal totalLoanCrPaid = await _context.MemberLoanLedger
        //            .Where(x => x.LoanId == loan.Id)
        //            .SumAsync(x => (decimal?)x.LoanCr) ?? 0;

        //        decimal remainingBalance = loan.TotalPayable - totalLoanCrPaid;

        //        decimal totalPrincipalPaid = await _context.MemberLoanLedger
        //            .Where(x => x.LoanId == loan.Id)
        //            .SumAsync(x => (decimal?)x.PrincipalPart) ?? 0;

        //        decimal remainingPrincipal = loan.LoanAmount - totalPrincipalPaid;

        //        decimal emi = loan.MonthlyEMI;

        //        decimal interestPart = Math.Round((remainingPrincipal * loan.InterestRate) / 1200, 2);
        //        decimal principalPart = emi - interestPart;




        //        var model = new MemberLoanLedger
        //        {
        //            LoanId = loan.Id,
        //            MemberId = loan.MemberId,
        //            Member = member,
        //            VoucherNo = GenerateVoucherNumber(),
        //            PaymentDate = DateTime.Now,
        //            PayEMIAmount = emi,
        //            InterestPart = interestPart,
        //            PrincipalPart = principalPart,
        //            Balance = remainingBalance,
        //            InterestRate = loan.InterestRate,
        //            IsDeleted = false,   
        //            IsClosed = false
        //        };

        //        DateTime expectedEMIDate = loan.StartDate.AddMonths(
        //            await _context.MemberLoanLedger.CountAsync(x => x.LoanId == loan.Id && x.LoanCr > 0)
        //        );
        //        int daysLate = (DateTime.Now - expectedEMIDate).Days;

        //        // Calculate penalty
        //        if (daysLate >= 1)
        //        {
        //            int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));
        //            model.Penalty = (model.PayEMIAmount * 0.03m) * monthsLate;
        //            model.Description = $"EMI due on {expectedEMIDate:dd-MMM-yyyy}. Paid {daysLate} days late. Penalty ₹{model.Penalty:F2} applied.";
        //        }
        //        else
        //        {
        //            model.Penalty = 0;
        //            model.Description = $"EMI paid on time for {expectedEMIDate:dd-MMM-yyyy}.";
        //        }

        //        ViewBag.Penalty = model.Penalty;
        //        ViewBag.Description = model.Description;

        //        ViewBag.MemberId = new SelectList(_context.Members, "Id", "MemberFullName");
        //        ViewBag.LoanId = new SelectList(_context.LoanMasters, "Id", "Id");
        //        ViewBag.RemainingBalance = remainingBalance;
        //        ViewBag.PrincipalRemaining = remainingPrincipal;
        //        ViewBag.LoanAmount = loan.LoanAmount;
        //        ViewBag.TotalPayable = loan.TotalPayable;

        //        return View(model);
        //    }
        //    catch (Exception ex)
        //    {
        //        TempData["ErrorMessage"] = "Error: " + ex.Message;
        //        return RedirectToAction("Index");
        //    }
        //}










        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> EMIPayMethod(MemberLoanLedger memberLoanLedger, string? MemberCode)
        //{
        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        //  Member by Code
        //        if (memberLoanLedger.MemberId == 0 && !string.IsNullOrEmpty(MemberCode))
        //        {
        //            var member = await _context.Members
        //                .FirstOrDefaultAsync(m => m.MemberCode == MemberCode);

        //            if (member == null)
        //            {
        //                TempData["ErrorMessage"] = "Invalid Member Code — member not found.";
        //                return View(memberLoanLedger);
        //            }

        //            memberLoanLedger.MemberId = member.Id;
        //        }

        //        //  Get Active Loan
        //        if (memberLoanLedger.LoanId == 0)
        //        {
        //            var activeLoan = await _context.LoanMasters
        //                .Where(l => l.MemberId == memberLoanLedger.MemberId && !l.IsClosed)
        //                .OrderByDescending(l => l.Id)
        //                .FirstOrDefaultAsync();

        //            if (activeLoan == null)
        //            {
        //                TempData["ErrorMessage"] = "No active loan found for this member.";
        //                return View(memberLoanLedger);
        //            }

        //            memberLoanLedger.LoanId = activeLoan.Id;
        //        }

        //        //  Fetch Loan Info
        //        var loan = await _context.LoanMasters
        //            .Include(x => x.MemberLoanLedgers)
        //            .FirstOrDefaultAsync(x => x.Id == memberLoanLedger.LoanId);

        //        if (loan == null)
        //        {
        //            TempData["ErrorMessage"] = "Loan not found.";
        //            return View(memberLoanLedger);
        //        }

        //        //  Calculate EMI Schedule and EMIDate
        //        int emiPaidCount = await _context.MemberLoanLedger
        //            .CountAsync(x => x.LoanId == loan.Id && x.LoanCr > 0);

        //        memberLoanLedger.EMIDate = loan.StartDate.AddMonths(emiPaidCount);



        //        DateTime actualPayment = DateTime.Now;   // Today date
        //        DateTime expectedEMIDate = memberLoanLedger.EMIDate ?? loan.StartDate;

        //        // Total days late
        //        int daysLate = (actualPayment - expectedEMIDate).Days;

        //        // Default penalty = 0
        //        decimal penalty = 0;
        //        string description = "";

        //        // If >= 1 days late → penalty apply
        //        if (daysLate >= 1)
        //        {
        //            decimal amount = memberLoanLedger.PayEMIAmount; // EMI Amount (fixed)

        //            int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));

        //            penalty = (amount * 0.03m) * monthsLate;   // 3% per month

        //            description =
        //                $"EMI due on {expectedEMIDate:dd-MMM-yyyy}. " +
        //                $"Paid {daysLate} days late. Penalty ₹{penalty:F2} applied.";
        //        }
        //        else
        //        {
        //            penalty = 0;
        //            description = $"EMI paid on time for {expectedEMIDate:dd-MMM-yyyy}.";
        //        }

        //        // Save to DB (IMPORTANT)
        //        memberLoanLedger.Penalty = penalty;
        //        memberLoanLedger.Description = description;


        //        // EMI payment means CR only
        //        memberLoanLedger.LoanDr = null;

        //        // EMI paid amount -> LoanCr
        //        memberLoanLedger.LoanCr = memberLoanLedger.PayEMIAmount;


        //        // Check if loan is fully paid

        //        if (loan != null)
        //        {
        //            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);   // Correct field
        //            decimal remaining = loan.TotalPayable - totalPaid;

        //            if (remaining <= 0)
        //            {
        //                loan.IsClosed = true;  
        //                loan.IsActive = false;  
        //                memberLoanLedger.IsClosed = true; 
        //            }
        //            else
        //            {
        //                loan.IsClosed = false;  
        //                loan.IsActive = true;   
        //                memberLoanLedger.IsClosed = false;
        //            }

        //            loan.UpdatedAt = DateTime.UtcNow;
        //            loan.UpdatedBy = "System";
        //            _context.LoanMasters.Update(loan);
        //        }



        //        // Generate Voucher 
        //        if (string.IsNullOrEmpty(memberLoanLedger.VoucherNo))
        //        {
        //            string prefix = "VCH";
        //            string datePart = DateTime.Now.ToString("yyyyMMdd");
        //            int randomNum = new Random().Next(100, 999);
        //            memberLoanLedger.VoucherNo = $"{prefix}{datePart}-{randomNum}";
        //        }


        //        memberLoanLedger.CreatedAt = DateTime.UtcNow;
        //        memberLoanLedger.CreatedBy = "Admin";
        //        memberLoanLedger.IsDeleted = false;



        //        _context.MemberLoanLedger.Add(memberLoanLedger);
        //        await _context.SaveChangesAsync();

        //        //  Close loan if last EMI paid
        //        if (memberLoanLedger.EMIDate >= loan?.EndDate)
        //        {
        //            loan.IsClosed = true;
        //            _context.LoanMasters.Update(loan);
        //            await _context.SaveChangesAsync();
        //        }

        //        await transaction.CommitAsync();
        //        ViewBag.Description = description;
        //        TempData["SuccessMessage"] =
        //            $"EMI Payment successful! (Scheduled Date: {memberLoanLedger.EMIDate:dd-MMM-yyyy}, Paid On: {memberLoanLedger.PaymentDate:dd-MMM-yyyy})";
        //        ViewBag.MemberId = new SelectList(_context.Members, "Id", "MemberFullName");
        //        ViewBag.LoanId = new SelectList(_context.LoanMasters, "Id", "LoanAmount");

        //        //  return RedirectToAction("index");
        //        return RedirectToAction("Details", "MemberLoanLedgers", new { id = memberLoanLedger.Id });
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        TempData["ErrorMessage"] = "Error while saving record: " + ex.Message;
        //        return View(memberLoanLedger);
        //    }
        //}

        //[HttpGet]                      ///////////////1111111111111111111
        //public async Task<IActionResult> PayFlexibleEMI(int? loanId)
        //{
        //    if (!loanId.HasValue || loanId.Value <= 0)
        //    {
        //        TempData["Error"] = "Invalid loan id.";
        //        return RedirectToAction("Index");
        //    }

        //    var loan = await _context.LoanMasters
        //        .Include(x => x.Member)
        //        .Include(x => x.MemberLoanLedgers)
        //        .FirstOrDefaultAsync(x => x.Id == loanId.Value);

        //    if (loan == null)
        //    {
        //        TempData["Error"] = "Loan not found!";
        //        return RedirectToAction("Index");
        //    }

        //    decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
        //    decimal remaining = loan.TotalPayable - totalPaid;
        //    if (remaining < 0) remaining = 0;

        //    // Principal Balance
        //    decimal principalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
        //    decimal principalBalance = loan.LoanAmount - principalPaid;
        //    if (principalBalance < 0) principalBalance = 0;




        //    var model = new MemberLoanLedger
        //    {
        //        LoanId = loan.Id,
        //        MemberId = loan.MemberId,
        //        PayEMIAmount = 0m,
        //        EMIDate = DateTime.Now,
        //        InterestRate = loan.InterestRate,
        //        VoucherNo = GenerateVoucherNumber(),
        //        InterestPart = 0m,
        //        PrincipalPart = 0m,
        //        PrincipalBalance = principalBalance,
        //        PaymentDate = DateTime.Now,
        //        Penalty = 0

        //    };

        //    ViewBag.Loan = loan;
        //    ViewBag.Remaining = remaining;

        //    return View(model);
        //}







        [HttpGet]
        public async Task<IActionResult> PayFlexibleEMI(int? loanId)
        {
            if (!loanId.HasValue || loanId.Value <= 0)
            {
                TempData["Error"] = "Invalid loan id.";
                return RedirectToAction("Index");
            }

           
            var loan = await _context.LoanMasters
                .Include(x => x.Member)
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == loanId.Value);

            if (loan == null)
            {
                TempData["Error"] = "Loan not found!";
                return RedirectToAction("Index");
            }

         
            if (!loan.IsActive || loan.IsClosed)
            {
                var activeLoan = await _context.LoanMasters
                    .Include(x => x.Member)
                    .Include(x => x.MemberLoanLedgers)
                    .Where(x => x.MemberId == loan.MemberId && x.IsActive && !x.IsClosed)
                    .OrderByDescending(x => x.StartDate)
                    .FirstOrDefaultAsync();

                if (activeLoan != null)
                {
               
                    loan = activeLoan;
                    TempData["Info"] = $"Requested loan is not active. Using active loan #{loan.Id}.";
                }
                else
                {
                    TempData["Error"] = "No active loan found for this member.";
                    return RedirectToAction("Index");
                }
            }

            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
            decimal remaining = loan.TotalPayable - totalPaid;
            if (remaining < 0) remaining = 0;

           
            decimal principalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
            decimal principalBalance = loan.LoanAmount - principalPaid;
            if (principalBalance < 0) principalBalance = 0;


          
            DateTime expectedEMIDate = loan.StartDate.AddMonths(loan.MemberLoanLedgers.Count);
            DateTime today = DateTime.Now;

            int daysLate = (today - expectedEMIDate).Days;
            decimal penalty = 0;

            if (daysLate > 0)
            {
                int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));

              
                penalty = (loan.MonthlyEMI * 0.03m) * monthsLate;
            }

            var model = new MemberLoanLedger
            {
                LoanId = loan.Id,
                MemberId = loan.MemberId,
                PayEMIAmount = 0m,
                EMIDate = DateTime.Now,
                InterestRate = loan.InterestRate,
                VoucherNo = GenerateVoucherNumber(),
                InterestPart = 0m,
                PrincipalPart = 0m,
                PrincipalBalance = principalBalance,
                PaymentDate = DateTime.Now,
                Penalty = penalty
            };

            ViewBag.Loan = loan;
            ViewBag.Remaining = remaining;

            return View(model);
        }








        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> PayFlexibleEMI(int loanId, decimal payAmount)
        //{
        //    if (payAmount <= 0)
        //    {
        //        TempData["Error"] = "Payment amount must be greater than zero.";
        //        return RedirectToAction("PayFlexibleEMI", new { loanId });
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        var loan = await _context.LoanMasters
        //            .Include(x => x.MemberLoanLedgers)
        //            .FirstOrDefaultAsync(x => x.Id == loanId);

        //        if (loan == null)
        //            return NotFound();

        //        decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
        //        decimal oldBalance = loan.TotalPayable - totalPaid;
        //        if (oldBalance < 0) oldBalance = 0;

        //        // If user tries to overpay, clamp to remaining balance
        //        if (payAmount > oldBalance)
        //            payAmount = oldBalance;

        //        // Principal balance before this payment
        //        decimal principalBalanceBefore = loan.LoanAmount - (loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0));
        //        if (principalBalanceBefore < 0) principalBalanceBefore = 0;

        //        // Calculate interest portion: use monthly interest on outstanding principal (approx)
        //        decimal monthlyInterestOnPrincipal = Math.Round((principalBalanceBefore * loan.InterestRate) / 1200m, 2);

        //        // Interest portion cannot exceed payAmount
        //        decimal interestPart = Math.Min(monthlyInterestOnPrincipal, payAmount);
        //        decimal principalPart = payAmount - interestPart;
        //        if (principalPart < 0) principalPart = 0m;

        //        decimal newPrincipalBalance = principalBalanceBefore - principalPart;
        //        if (newPrincipalBalance < 0) newPrincipalBalance = 0m;

        //        decimal newTotalPaid = totalPaid + payAmount;
        //        decimal newRemaining = loan.TotalPayable - newTotalPaid;
        //        if (newRemaining < 0) newRemaining = 0m;


        //        var ledger = new MemberLoanLedger
        //        {
        //            VoucherNo = GenerateVoucherNumber(),
        //            LoanId = loanId,
        //            MemberId = loan.MemberId,
        //            LoanCr = payAmount,
        //            PayEMIAmount = payAmount,
        //            PaymentDate = DateTime.Now,
        //            InterestRate = loan.InterestRate,
        //            InterestPart = interestPart,
        //            PrincipalPart = principalPart,
        //            PrincipalBalance = newPrincipalBalance,
        //            Balance = newRemaining,
        //            TotalPaidAmount = payAmount,
        //            EMIDate = DateTime.Now,
        //            CreatedAt = DateTime.UtcNow,
        //            CreatedBy = "System",
        //            IsDeleted = false,
        //            IsClosed = false
        //        };

        //        _context.MemberLoanLedger.Add(ledger);

        //        // Update loan status if fully paid
        //        if (newRemaining <= 0.01m) // small epsilon to tolerate rounding
        //        {
        //            loan.IsClosed = true;
        //            loan.IsActive = false;
        //        }

        //        loan.UpdatedAt = DateTime.UtcNow;
        //        loan.UpdatedBy = "System";

        //        _context.LoanMasters.Update(loan);
        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["Success"] = "Payment recorded successfully!";
        //        // Redirect to ledger details we just created
        //        return RedirectToAction("Details", new { id = ledger.Id });
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        TempData["Error"] = "Error while recording payment: " + ex.Message;
        //        return RedirectToAction("PayFlexibleEMI", new { loanId });
        //    }
        //}


        //[HttpPost]                         // 11111111111111111111
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> PayFlexibleEMI(int loanId, decimal payAmount)
        //{
        //    if (payAmount <= 0)
        //    {
        //        TempData["Error"] = "Payment amount must be greater than zero.";
        //        return RedirectToAction("PayFlexibleEMI", new { loanId });
        //    }

        //    using var transaction = await _context.Database.BeginTransactionAsync();
        //    try
        //    {
        //        var loan = await _context.LoanMasters
        //            .Include(x => x.MemberLoanLedgers)
        //            .FirstOrDefaultAsync(x => x.Id == loanId);

        //        if (loan == null)
        //            return NotFound();

        //        decimal totalPaid = loan.MemberLoanLedgers?.Sum(x => x.LoanCr) ?? 0;
        //        decimal oldBalance = Math.Max(loan.TotalPayable - totalPaid, 0);
        //        payAmount = Math.Min(payAmount, oldBalance);

        //        decimal principalBalanceBefore = Math.Max(loan.LoanAmount - (loan.MemberLoanLedgers?.Sum(x => x.PrincipalPart ?? 0) ?? 0), 0);

        //        // Interest: simple monthly interest
        //        decimal monthlyInterestOnPrincipal = Math.Round((principalBalanceBefore * loan.InterestRate) / 1200m, 2);
        //        decimal interestPart = Math.Min(monthlyInterestOnPrincipal, payAmount);
        //        decimal principalPart = Math.Max(payAmount - interestPart, 0);

        //        decimal newPrincipalBalance = Math.Max(principalBalanceBefore - principalPart, 0);
        //        decimal newTotalPaid = totalPaid + payAmount;
        //        decimal newRemaining = Math.Max(loan.TotalPayable - newTotalPaid, 0);

        //        // Calculate penalty if EMI late
        //        DateTime expectedEMIDate = loan.StartDate.AddMonths(loan.MemberLoanLedgers.Count);
        //        DateTime actualPayment = DateTime.Now;
        //        int daysLate = (actualPayment - expectedEMIDate).Days;
        //        decimal penalty = 0;
        //        string description = daysLate >= 1
        //            ? $"EMI due on {expectedEMIDate:dd-MMM-yyyy}. Paid {daysLate} days late. Penalty ₹{(payAmount * 0.03m * Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m))):F2} applied."
        //            : $"EMI paid on time for {expectedEMIDate:dd-MMM-yyyy}.";

        //        penalty = daysLate >= 1 ? (payAmount * 0.03m * Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m))) : 0;






        //        var ledger = new MemberLoanLedger
        //        {
        //            VoucherNo = GenerateVoucherNumber(),
        //            LoanId = loanId,
        //            MemberId = loan.MemberId,
        //            LoanCr = payAmount,
        //            PayEMIAmount = payAmount,
        //            PaymentDate = actualPayment,
        //            InterestRate = loan.InterestRate,
        //            InterestPart = interestPart,
        //            PrincipalPart = principalPart,
        //            PrincipalBalance = newPrincipalBalance,
        //            Balance = newRemaining,
        //            TotalPaidAmount = newTotalPaid,
        //            EMIDate = actualPayment,
        //            CreatedAt = DateTime.Now,
        //            CreatedBy = "Admin",
        //            IsDeleted = false,
        //            IsClosed = newRemaining <= 0.01m,
        //            Description = description,
        //            Penalty = penalty
        //        };

        //        _context.MemberLoanLedger.Add(ledger);

        //        if (newRemaining <= 0.01m)
        //        {
        //            loan.IsClosed = true;
        //            loan.IsActive = false;
        //        }

        //        loan.UpdatedAt = DateTime.UtcNow;
        //        loan.UpdatedBy = "System";

        //        _context.LoanMasters.Update(loan);
        //        await _context.SaveChangesAsync();
        //        await transaction.CommitAsync();

        //        TempData["Success"] = "Payment recorded successfully!";
        //        return RedirectToAction("Details", new { id = ledger.Id });
        //    }
        //    catch (Exception ex)
        //    {
        //        await transaction.RollbackAsync();
        //        TempData["Error"] = "Error while recording payment: " + ex.Message;
        //        return RedirectToAction("PayFlexibleEMI", new { loanId });
        //    }
        //}










        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayFlexibleEMI(
                 int loanId,
                  decimal payAmount)              
              

        {
            if (payAmount <= 0)
            {
                TempData["Error"] = "Payment amount must be greater than zero.";
                return RedirectToAction("PayFlexibleEMI", new { loanId });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var loan = await _context.LoanMasters
                    .Include(x => x.MemberLoanLedgers)
                    .FirstOrDefaultAsync(x => x.Id == loanId);

                if (loan == null)
                    return NotFound();

              
                decimal principalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
                decimal principalBalance = Math.Max(loan.LoanAmount - principalPaid, 0);

                if (principalBalance <= 0)
                {
                    TempData["Info"] = "Loan already fully paid.";
                    return RedirectToAction("Details", new { id = loanId });
                }

                DateTime lastPaymentDate =
                       loan.MemberLoanLedgers
                     .OrderByDescending(x => x.PaymentDate)
                     .Select(x => (DateTime?)x.PaymentDate)
                     .FirstOrDefault()
                     ?? loan.StartDate;

                DateTime today = DateTime.Now;

               
                int days = Math.Max((today - lastPaymentDate).Days, 1);

               
                decimal interest = Math.Round(
                    principalBalance * loan.InterestRate * days / 36500m, 2);

                
                decimal interestPart = Math.Min(interest, payAmount);
                decimal principalPart = Math.Max(payAmount - interestPart, 0);

                if (principalPart > principalBalance)
                    principalPart = principalBalance;

                decimal newPrincipalBalance = principalBalance - principalPart;

               
                decimal penalty = days > 30
                    ? Math.Round(principalBalance * 0.02m, 2)
                    : 0;

                var ledger = new MemberLoanLedger
                {
                    VoucherNo = GenerateVoucherNumber(),
                    LoanId = loanId,
                    MemberId = loan.MemberId,
                    LoanCr = payAmount,
                    PayEMIAmount = payAmount,
                   
                    PaymentDate = today,
                    InterestRate = loan.InterestRate,
                    InterestPart = interestPart,
                    PrincipalPart = principalPart,
                    PrincipalBalance = newPrincipalBalance,
                    Penalty = penalty,
                    Balance = newPrincipalBalance,
                    Description = $"Flexible payment | Interest ₹{interestPart} | Principal ₹{principalPart}",
                    CreatedAt = DateTime.Now,
                    CreatedBy = "Admin",
                    IsDeleted = false,
                    IsClosed = newPrincipalBalance <= 0
                };

                _context.MemberLoanLedger.Add(ledger);

              
                if (newPrincipalBalance <= 0)
                {
                    loan.IsClosed = true;
                    loan.IsActive = false;
                    loan.EndDate = today;
                }

                loan.UpdatedAt = today;
                loan.UpdatedBy = "System";

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Flexible payment recorded successfully!";
                return RedirectToAction("Details", new { id = ledger.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = ex.Message;
                return RedirectToAction("PayFlexibleEMI", new { loanId });
            }
        }












        public async Task<IActionResult> EMIHistory()
       {
          var data = await _context.MemberLoanLedger
            .Include(x => x.Member)
            .Include(x => x.LoanMaster)
            .OrderByDescending(x => x.PaymentDate)
            .Select(x => new EmiRecordViewModel
            {
                Id = x.Id,
                LoanId = x.LoanId,
                MemberId = x.MemberId,
                MemberName = x.Member != null ? x.Member.MemberFullName : string.Empty,
                MemberCode = x.Member != null ? x.Member.MemberCode : null,
                EMIDate = x.EMIDate,
                PaymentDate = x.PaymentDate,
                PayEMIAmount = x.PayEMIAmount,
                InterestPart = x.InterestPart,
                PrincipalPart = x.PrincipalPart,
                Penalty = x.Penalty,
                LoanCr = x.LoanCr,
                Balance = x.Balance,
                Description = x.Description,
                MonthlyEMI = x.LoanMaster != null ? x.LoanMaster.MonthlyEMI : (decimal?)null
            })
            .ToListAsync();

        return View(data);
       }






        [HttpGet]
        public async Task<IActionResult> MemberEMIHistory(int memberId)
        {
            var data = await _context.MemberLoanLedger
                .Where(x => x.MemberId == memberId)
                .Include(x => x.Member)
                .Include(x => x.LoanMaster)
                .OrderByDescending(x => x.PaymentDate)
                .Select(x => new EmiRecordViewModel
                {
                    Id = x.Id,
                    LoanId = x.LoanId,
                    MemberId = x.MemberId,
                    MemberName = x.Member != null ? x.Member.MemberFullName : string.Empty,
                    MemberCode = x.Member != null ? x.Member.MemberCode : null,
                    PhotoPath = x.Member.PhotoPath,
                    EMIDate = x.EMIDate,
                    PaymentDate = x.PaymentDate,
                    PayEMIAmount = x.PayEMIAmount,
                    InterestPart = x.InterestPart,
                    PrincipalPart = x.PrincipalPart,
                    Penalty = x.Penalty,
                    LoanCr = x.LoanCr,
                    Balance = x.Balance,
                    Description = x.Description,
                    MonthlyEMI = x.LoanMaster != null ? x.LoanMaster.MonthlyEMI : (decimal?)null
                })
                .ToListAsync();

            var penaltyData = await _context.MemberLoanLedger
                .Where(x => x.MemberId == memberId && x.Penalty.HasValue && x.Penalty > 0)
                .GroupBy(x => 1)
               .Select(g => new
               {
                 PenaltyCount = g.Count(),
                 TotalPenaltyAmount = g.Sum(x => x.Penalty) ?? 0
               })
                .FirstOrDefaultAsync();

            ViewBag.PenaltyCount = penaltyData?.PenaltyCount ?? 0;
            ViewBag.TotalPenaltyAmount = penaltyData?.TotalPenaltyAmount ?? 0;

            ViewBag.MemberName = await _context.Members
                .Where(x => x.Id == memberId)
                .Select(x => x.MemberFullName)
                .FirstOrDefaultAsync();

            ViewBag.MemberCode = await _context.Members
                .Where(x => x.Id == memberId)
                .Select(x => x.MemberCode)
                .FirstOrDefaultAsync();

            var loanInfo = await _context.LoanMasters
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.MemberId == memberId && !x.IsDeleted);

            ViewBag.LoanInfo = loanInfo;

            ViewBag.MemberPhoto = await _context.Members
            .Where(x => x.Id == memberId)
            .Select(x => x.PhotoPath)
             .FirstOrDefaultAsync();



            return View(data);
        }
        









        public async Task<IActionResult> EMISchedule(int? loanId, int? memberId)
        {
            if (loanId == null && memberId == null)
            {
                TempData["ErrorMessage"] = "Invalid request — missing Loan or Member ID.";
                return RedirectToAction("Index");
            }

           
            var query = _context.MemberLoanLedger
                .Include(x => x.Member)
                .Include(x => x.LoanMaster)
                .Where(x => !x.IsDeleted);

            if (loanId.HasValue)
                query = query.Where(x => x.LoanId == loanId.Value);
            else if (memberId.HasValue)
                query = query.Where(x => x.MemberId == memberId.Value);

           
            var emiList = await query
                .OrderBy(x => x.CreatedAt)
                .ToListAsync();

            if (!emiList.Any())
            {
                TempData["ErrorMessage"] = "No EMI records found.";
                return RedirectToAction("Index");
            }

            var loan = emiList.FirstOrDefault()?.LoanMaster;
            if (loan == null)
            {
                TempData["ErrorMessage"] = "Loan not found for this record.";
                return RedirectToAction("Index");
            }

            
            for (int i = 0; i < emiList.Count; i++)
            {
                var item = emiList[i];
                if (item.EMIDate == null)
                {
                    item.EMIDate = loan.StartDate.AddMonths(i); 
                }
            }

          
            bool updated = false;
            foreach (var item in emiList.Where(e => e.EMIDate != null && e.UpdatedAt == null))
            {
                item.UpdatedAt = DateTime.UtcNow;
                _context.MemberLoanLedger.Update(item);
                updated = true;
            }

            if (updated)
                await _context.SaveChangesAsync();

          
            ViewBag.MemberName = emiList.FirstOrDefault()?.Member?.MemberFullName ?? "Unknown Member";
            ViewBag.MemberCode = emiList.FirstOrDefault()?.Member?.MemberCode ?? "Unknown MemberCode";
            ViewBag.LoanNo = emiList.FirstOrDefault()?.LoanMaster?.Id ?? 0;
            ViewBag.StartDate = loan.StartDate.ToString("dd-MMM-yyyy");
            ViewBag.EndDate = loan.EndDate?.ToString("dd-MMM-yyyy") ?? "N/A";

            return View(emiList.OrderBy(x => x.EMIDate).ToList());
        }











       [HttpGet]
       public async Task<IActionResult> GetLoanDatesByMemberCode(string memberCode)
       {
          if (string.IsNullOrEmpty(memberCode))
          return Json(new { success = false, message = "Member code is required." });

         var loan = await _context.LoanMasters
        .Include(l => l.Member)
        .Include(l => l.MemberLoanLedgers)
        .Where(l => l.Member.MemberCode == memberCode && l.IsActive)
        .OrderByDescending(l => l.StartDate)
        .FirstOrDefaultAsync();

        if (loan == null)
        return Json(new { success = false, message = "No active loan found for this member." });

        
        int totalMonths = loan.DurationMonths;
        DateTime start = loan.StartDate;

      
         List<DateTime> emiCalendar = new();
        for (int i = 0; i < totalMonths; i++)
        emiCalendar.Add(start.AddMonths(i).Date);

      
         var paidMonths = loan.MemberLoanLedgers
        .Where(x => x.LoanCr > 0 && x.EMIDate != null)
        .Select(x => x.EMIDate.Value.Date)
        .ToList();

       
         DateTime nextEmi = emiCalendar.FirstOrDefault(d => !paidMonths.Contains(d));

      
          if (nextEmi == default)
          nextEmi = loan.EndDate ?? start;

         int remainingEMIs = emiCalendar.Count(d => !paidMonths.Contains(d));
         int paidCount = paidMonths.Count;

        return Json(new
        {
           success = true,
           loanId = loan.Id,
           startDate = loan.StartDate.ToString("yyyy-MM-dd"),
           endDate = loan.EndDate?.ToString("yyyy-MM-dd"),

          
           totalEMI = totalMonths,
           paidEMICount = paidCount,
           remainingEMICount = remainingEMIs,
           nextEMIDate = nextEmi.ToString("yyyy-MM-dd"),

         
           emiCalendar = emiCalendar.Select(d => d.ToString("yyyy-MM-dd")).ToList(),

        
           paidMonths = paidMonths.Select(d => d.ToString("yyyy-MM-dd")).ToList()
        });
       }







        public async Task<IActionResult> TodayAllMemberEMIPayments()
        {
            DateTime today = DateTime.Today;

            var loans = await _context.LoanMasters
                .Include(l => l.Member)
                .Where(l => l.IsActive && !l.IsClosed)
                .ToListAsync();

            var todayList = new List<object>();

            foreach (var loan in loans)
            {
             
                var lastPaidDate = await _context.MemberLoanLedger
                    .Where(x => x.LoanId == loan.Id && x.LoanCr > 0 && !x.IsDeleted && x.EMIDate != null)
                    .OrderByDescending(x => x.EMIDate)
                    .Select(x => x.EMIDate.Value)
                    .FirstOrDefaultAsync();

              
                DateTime nextDueDate = lastPaidDate != default(DateTime)
                                        ? lastPaidDate.AddMonths(1)
                                        : loan.StartDate.Date;

              
                decimal penalty = 0;

                if (DateTime.Now.Date > nextDueDate.Date)
                {
                    int daysLate = (DateTime.Now.Date - nextDueDate.Date).Days;

                    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0m));

                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }

              
                decimal paidAmount = loan.MonthlyEMI + penalty;

              
                if (nextDueDate.Date == today)
                {
                    todayList.Add(new
                    {
                        LoanId = loan.Id,
                        MemberId = loan.MemberId,
                        MemberName = loan.Member?.MemberFullName,
                        MemberCode =loan.Member?.MemberCode,
                        DueDate = nextDueDate,
                        EMIAmount = loan.MonthlyEMI,
                        Penalty = penalty,
                        PaidAmount = paidAmount
                    });
                }
            }

            ViewBag.TodayEMIs = todayList;
            return View();
        }




      
        private string GenerateVoucherNumber()
        {
            string prefix = "VCH";
            string datePart = DateTime.Now.ToString("yyyyMMdd");
            int randomNum = new Random().Next(100, 999); 
            return $"{prefix}{datePart}-{randomNum}";
        }





        [HttpGet]
        public async Task<IActionResult> GetMemberByCode(string memberCode)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(memberCode))
                    return Json(new { success = false, message = "Please enter a valid Member Code." });

                var member = await _context.Members
                    .Where(m => m.MemberCode.ToLower() == memberCode.ToLower())
                    .Select(m => new
                    {
                        m.Id,
                        m.MemberFullName,
                        m.MobileNumber,
                        m.AadharNumber,
                        m.MemberCode
                    })
                    .FirstOrDefaultAsync();

                if (member == null)
                    return Json(new { success = false, message = "No member found with this code." });

                return Json(new
                {
                    success = true,
                    data = member
                });
                
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "An error occurred while fetching member details.",
                    error = ex.Message
                   
                });
            }
        }





        [HttpGet]
        public async Task<IActionResult> GetLoansByMember(int memberId)
        {
            var loans = await _context.LoanMasters
                .Where(l => l.MemberId == memberId && l.IsActive && !l.IsClosed)
                .Select(l => new
                {
                    value = l.Id,
                    text = l.LoanAmount
                })
                .ToListAsync();

            return Json(loans);
        }







       
        [HttpGet]
        public async Task<IActionResult> GetLoanDetails(int loanId)
        {
            var loan = await _context.LoanMasters
                .FirstOrDefaultAsync(l => l.Id == loanId);

            if (loan == null)
                return Json(new { success = false, message = "Loan not found" });

           
            var totalCredit = await _context.MemberLoanLedger
                .Where(x => x.LoanId == loanId)
                .SumAsync(x => (decimal?)x.LoanCr) ?? 0;

          
            var remainingBalance = (loan.TotalPayable ) - totalCredit;

           
            return Json(new
            {
                success = true,
                data = new
                {
                    loan.LoanAmount,
                    loan.InterestRate,
                    loan.TotalPayable,
                    loan.MonthlyEMI,
                    loan.TotalInterest,
                    TotalCredit = totalCredit,
                    RemainingBalance = remainingBalance
                }
            });
        }


     





        [HttpGet]
        public async Task<IActionResult> DownloadLoanLedgerPdf(int memberId)
        {
            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == memberId);

            if (member == null)
                return NotFound("Member not found.");

            var ledger = await _context.MemberLoanLedger
                .Include(x => x.LoanMaster)
                .Where(x => x.MemberId == memberId)
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync();

            var sb = new StringBuilder();

           sb.Append($@"
              <html>
             <head>
             <style>
                body {{ font-family: Arial, sans-serif; }}
                h2 {{ color: #1e3a8a; text-align:center; }}
                table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
                th, td {{ border: 1px solid #ccc; padding: 6px; text-align: center; }}
                th {{ background-color: #e0e7ff; color: #1e3a8a; }}
                tr:nth-child(even) {{ background-color: #f9fafb; }}
              </style>
              </head>
              <body>
               <h2>Loan Ledger Report — {member.MemberFullName} ({member.MemberCode})</h2>
              <table>
                <thead>
                    <tr>
                        <th>Date</th>
                        <th>Loan Amount (₹)</th>
                        <th>Dr (₹)</th>
                        <th>Cr (₹)</th>
                        <th>Balance (₹)</th>
                    </tr>
                </thead>
                <tbody>");

                decimal runningBalance = 0;

             if (ledger.Any())
               {
                foreach (var item in ledger.OrderBy(l => l.PaymentDate))
                {
                    runningBalance = runningBalance + (item.LoanDr ?? 0) - (item.LoanCr);
                    if (runningBalance < 0) runningBalance = 0; 


                    sb.Append($@"
                     <tr>
                       <td>{item.PaymentDate:dd-MMM-yyyy}</td>
                       <td>{item.LoanMaster?.LoanAmount.ToString("N2") ?? "-"}</td>
                       <td style='color:red;'>{(item.LoanDr.HasValue ? item.LoanDr.Value.ToString("N2") : "-")}</td>
                       <td style='color:green;'>@(item.LoanCr > 0 ? item.LoanCr.ToString(""N2"") : ""-"")</td>
                       <td><b>{runningBalance.ToString("N2")}</b></td>
                     </tr>");
                    }
                }
                else
                {
                  sb.Append("<tr><td colspan='5' style='text-align:center; color:gray;'>No ledger entries</td></tr>");
                }

          
                 sb.Append("</tbody></table></body></html>");

                var pdfDoc = new HtmlToPdfDocument()
                {
                     GlobalSettings = {
                     PaperSize = PaperKind.A4,
                     Orientation = Orientation.Portrait,
                     DocumentTitle = $"LoanLedger_{member.MemberFullName}",
                     Out = null 
            },
                      Objects = {
                     new ObjectSettings() {
                      HtmlContent = sb.ToString(),
                      WebSettings = { DefaultEncoding = "utf-8" }
                }
            }
            };

            var file = _converter.Convert(pdfDoc);
            return File(file, "application/pdf", $"{member.MemberFullName}_LoanLedger.pdf");
        }




















        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var ledger = await _context.MemberLoanLedger.FindAsync(id);
            if (ledger == null)
                return NotFound();

            ViewData["MemberId"] = new SelectList(_context.Members, "Id", "MemberCode", ledger.MemberId);
            ViewData["LoanId"] = new SelectList(_context.LoanMasters, "Id", "Id", ledger.LoanId);

            return View(ledger);
        }







        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MemberLoanLedger ledger)
        {
            if (id != ledger.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    ledger.UpdatedAt = DateTime.Now;
                    ledger.UpdatedBy = "Admin"; 

                    _context.Update(ledger);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "EMI Updated Successfully!";
                    return RedirectToAction("Details", new { id = ledger.Id });
                }
                catch (Exception)
                {
                    throw;
                }
            }

            ViewData["MemberId"] =
                new SelectList(_context.Members, "Id", "MemberCode", ledger.MemberId);

            ViewData["LoanId"] =
                new SelectList(_context.LoanMasters, "Id", "Id", ledger.LoanId);

            return View(ledger);
        }






        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var memberLoanLedger = await _context.MemberLoanLedger
                .Include(m => m.LoanMaster)
                .Include(m => m.Member)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (memberLoanLedger == null)
            {
                return NotFound();
            }

            return View(memberLoanLedger);
        }






        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var memberLoanLedger = await _context.MemberLoanLedger.FindAsync(id);
            if (memberLoanLedger != null)
            {
                _context.MemberLoanLedger.Remove(memberLoanLedger);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MemberLoanLedgerExists(int id)
        {
            return _context.MemberLoanLedger.Any(e => e.Id == id);
        }






        public async Task<IActionResult> GenerateReceipt(int id)
        {
            var ledger = await _context.MemberLoanLedger
                .Include(m => m.Member)
                .Include(l => l.LoanMaster)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (ledger == null) return NotFound();

            using var ms = new MemoryStream();
            Document doc = new Document(PageSize.A4, 40, 40, 30, 30);
            PdfWriter.GetInstance(doc, ms);
            doc.Open();

          
            var primaryDark = new BaseColor(26, 26, 46);      
            var accentRed = new BaseColor(233, 69, 96);   
            var midNavy = new BaseColor(15, 52, 96);       
            var lightBg = new BaseColor(240, 244, 255);   
            var mutedGray = new BaseColor(123, 140, 160);    
            var borderGray = new BaseColor(203, 213, 224);   
            var green = new BaseColor(46, 204, 113);     
            var white = BaseColor.WHITE;
            var warmTint = new BaseColor(255, 248, 240);    

           
            var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 22, white);
            var fontSubTitle = FontFactory.GetFont(FontFactory.HELVETICA, 11, new BaseColor(192, 207, 255));
            var fontSection = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white);
            var fontLabel = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, mutedGray);
            var fontValue = FontFactory.GetFont(FontFactory.HELVETICA, 10, primaryDark);
            var fontBadgeLbl = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, mutedGray);
            var fontBadgeVal = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, primaryDark);
            var fontFooter = FontFactory.GetFont(FontFactory.HELVETICA, 8, mutedGray);
            var fontFooterBold = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9, primaryDark);
            var fontThanks = FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 9, mutedGray);
            var fontGreen = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, green);

           
            PdfPTable header = new PdfPTable(2) { WidthPercentage = 100 };
            header.SetWidths(new float[] { 60f, 40f });

            var cellLeft = new PdfPCell(new Phrase("THRIFT SOCIETY", fontTitle))
            {
                BackgroundColor = primaryDark,
                Border = Rectangle.NO_BORDER,
                PaddingTop = 14,
                PaddingBottom = 14,
                PaddingLeft = 14,
                PaddingRight = 6,
                VerticalAlignment = Element.ALIGN_MIDDLE
            };

            var cellRight = new PdfPCell(new Phrase("LOAN PAYMENT RECEIPT", fontSubTitle))
            {
                BackgroundColor = primaryDark,
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_RIGHT,
                PaddingTop = 14,
                PaddingBottom = 14,
                PaddingLeft = 6,
                PaddingRight = 14,
                VerticalAlignment = Element.ALIGN_MIDDLE
            };

            header.AddCell(cellLeft);
            header.AddCell(cellRight);
            doc.Add(header);

            
            PdfPTable stripe = new PdfPTable(1) { WidthPercentage = 100, SpacingAfter = 6 };
            stripe.AddCell(new PdfPCell(new Phrase("")) { BackgroundColor = accentRed, Border = Rectangle.NO_BORDER, FixedHeight = 3f });
            doc.Add(stripe);

           
            PdfPTable billInfo = new PdfPTable(4) { WidthPercentage = 100, SpacingAfter = 6 };

            void AddBadgeCell(PdfPTable t, string label, string value, Font valFont = null)
            {
                valFont ??= fontBadgeVal;
                var inner = new PdfPTable(1);
                inner.AddCell(new PdfPCell(new Phrase(label, fontBadgeLbl))
                { Border = Rectangle.NO_BORDER, PaddingBottom = 1, PaddingLeft = 8, PaddingTop = 6 });
                inner.AddCell(new PdfPCell(new Phrase(value, valFont))
                { Border = Rectangle.NO_BORDER, PaddingBottom = 6, PaddingLeft = 8, BorderWidthBottom = 0 });

                t.AddCell(new PdfPCell(inner)
                {
                    BackgroundColor = lightBg,
                    Border = Rectangle.BOX,
                    BorderColor = borderGray,
                    BorderWidth = 0.5f,
                    Padding = 0
                });
            }

            AddBadgeCell(billInfo, "BILL NO", ledger.VoucherNo ?? "-");
            AddBadgeCell(billInfo, "PAYMENTDATE", ledger.PaymentDate.ToString("dd MMM yyyy"));
            AddBadgeCell(billInfo, "MEMBER CODE", ledger.Member?.MemberCode ?? "-");
            AddBadgeCell(billInfo, "STATUS", "✓ PAID", fontGreen);
            doc.Add(billInfo);

       
            void AddSectionHeader(string title)
            {
                PdfPTable t = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 5 };
                t.AddCell(new PdfPCell(new Phrase($"▸  {title}", fontSection))
                {
                    BackgroundColor = midNavy,
                    Border = Rectangle.NO_BORDER,
                    PaddingTop = 5,
                    PaddingBottom = 5,
                    PaddingLeft = 10
                });
                doc.Add(t);
            }

         
            void AddInfoRow(params (string label, string value)[] pairs)
            {
                int cols = 4;
                PdfPTable t = new PdfPTable(cols) { WidthPercentage = 100 };

              
                for (int i = 0; i < cols; i++)
                {
                    string lbl = i < pairs.Length ? pairs[i].label : "";
                    t.AddCell(new PdfPCell(new Phrase(lbl, fontLabel))
                    {
                        Border = Rectangle.NO_BORDER,
                        PaddingTop = 5,
                        PaddingLeft = 8,
                        PaddingBottom = 1
                    });
                }
                
                for (int i = 0; i < cols; i++)
                {
                    string val = i < pairs.Length ? pairs[i].value : "";
                    var cell = new PdfPCell(new Phrase(val, fontValue))
                    {
                        Border = Rectangle.BOTTOM_BORDER,
                        BorderColorBottom = borderGray,
                        BorderWidthBottom = 0.3f,
                        PaddingBottom = 5,
                        PaddingLeft = 8
                    };
                    t.AddCell(cell);
                }
                doc.Add(t);
            }

          
            AddSectionHeader("MEMBER & LOAN INFORMATION");
            AddInfoRow(
                ("Member Name", ledger.Member?.MemberFullName ?? "-"),
                ("Member Code", ledger.Member?.MemberCode ?? "-"),
                ("Loan Amount", $"₹ {ledger.LoanMaster?.LoanAmount:N2}"),
                ("Interest Rate", $"{ledger.LoanMaster?.InterestRate:N2} %")
            );
            AddInfoRow(
                ("Duration (Months)", $"{ledger.LoanMaster?.DurationMonths}"),
                ("Monthly EMI", $"₹ {ledger.LoanMaster?.MonthlyEMI:N2}"),
                ("Total Payable", $"₹ {ledger.LoanMaster?.TotalPayable:N2}"),
                ("Voucher No", ledger.VoucherNo ?? "-")
            );

          
            AddSectionHeader("TRANSACTION DETAILS");
            AddInfoRow(
                ("Transaction Mode", ledger.TransactionMode?.ToString() ?? "-"),
                ("Month of Payment", $"{ledger.EMIDate:MMM yyyy}"),
                ("EMI Amount", $"₹ {ledger.PayEMIAmount:N2}"),
                ("EMI Date", ledger.EMIDate?.ToString("dd MMM yyyy"))
            );
            AddInfoRow(
                ("Loan Dr", $"₹ {ledger.LoanDr:N2}"),
                ("Cumul. Paid (Cr)", $"₹ {ledger.CumulativePaid:N2}"),
                ("Current Balance", $"₹ {ledger.Balance:N2}"),
                ("Interest Part", $"₹ {ledger.InterestPart:N2}")
            );
            AddInfoRow(
                ("Principal (Mule)", $"₹ {ledger.PrincipalPart:N2}"),
                ("Penalty (3%)", $"₹ {ledger.Penalty:N2}"),
                ("Total Paid Amount", $"₹ {ledger.TotalPaidAmount:N2}"),
                ("", "")
            );

          
            if (!string.IsNullOrEmpty(ledger.UpiReferenceNumber) ||
                !string.IsNullOrEmpty(ledger.ChequeNumber) ||
                !string.IsNullOrEmpty(ledger.AccountNumber))
            {
                AddSectionHeader("PAYMENT CHANNEL DETAILS");

                if (ledger.TransactionMode == TransactionMode.UPI)
                    AddInfoRow(("UPI ID", ledger.UpiId ?? "-"), ("UPI Reference No", ledger.UpiReferenceNumber ?? "-"));
                else if (ledger.TransactionMode == TransactionMode.BankTransfer)
                    AddInfoRow(("Bank Name", ledger.BankName ?? "-"), ("Account No", ledger.AccountNumber ?? "-"), ("IFSC Code", ledger.IFSC ?? "-"));
                else if (ledger.TransactionMode == TransactionMode.Cheque)
                    AddInfoRow(("Cheque No", ledger.ChequeNumber ?? "-"), ("Cheque Date", ledger.ChequeDate?.ToString("dd MMM yyyy") ?? "-"), ("Issuing Bank", ledger.IssuingBank ?? "-"));
            }

           
            if (!string.IsNullOrEmpty(ledger.Description))
            {
                var descFont = FontFactory.GetFont(FontFactory.HELVETICA, 9, new BaseColor(74, 85, 104));
                PdfPTable descTable = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 6, SpacingAfter = 6 };
                descTable.AddCell(new PdfPCell(new Phrase($"Description:  {ledger.Description}", descFont))
                {
                    BackgroundColor = warmTint,
                    Border = Rectangle.BOX,
                    BorderColor = accentRed,
                    BorderWidth = 1f,
                    Padding = 10
                });
                doc.Add(descTable);
            }

           
            PdfPTable hrTable = new PdfPTable(1) { WidthPercentage = 100, SpacingBefore = 8 };
            hrTable.AddCell(new PdfPCell(new Phrase(""))
            { Border = Rectangle.BOTTOM_BORDER, BorderColorBottom = borderGray, BorderWidthBottom = 0.5f, FixedHeight = 1f });
            doc.Add(hrTable);

            PdfPTable footer = new PdfPTable(2) { WidthPercentage = 100, SpacingBefore = 4 };
            footer.SetWidths(new float[] { 50f, 50f });

            footer.AddCell(new PdfPCell(new Phrase(
                $"Generated On: {DateTime.Now:dd MMM yyyy  hh:mm tt}\nGenerated By: {ledger.CreatedBy ?? "Admin"}", fontFooter))
            {
                Border = Rectangle.NO_BORDER,
                PaddingLeft = 4
            });

            footer.AddCell(new PdfPCell(new Phrase("Signature: ___________________________", fontFooterBold))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_RIGHT,
                PaddingRight = 4,
                PaddingTop = 4
            });

            doc.Add(footer);

            doc.Add(new Paragraph("\nThank you for your payment!  This is a system-generated receipt.", fontThanks)
            { Alignment = Element.ALIGN_CENTER, SpacingBefore = 6 });

            doc.Close();
            return File(ms.ToArray(), "application/pdf", $"Receipt_{ledger.VoucherNo}.pdf");
        }








        //public async Task<IActionResult> GenerateReceipt(int id)
        //{
        //    var ledger = await _context.MemberLoanLedger
        //        .Include(m => m.Member)
        //        .Include(l => l.LoanMaster)
        //        .FirstOrDefaultAsync(x => x.Id == id);

        //    if (ledger == null)
        //        return NotFound();

        //    using (MemoryStream ms = new MemoryStream())
        //    {
        //        Document doc = new Document(PageSize.A4, 40, 40, 40, 40);
        //        PdfWriter writer = PdfWriter.GetInstance(doc, ms);
        //        doc.Open();


        //        var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 20, new BaseColor(44, 62, 80));
        //        var sectionTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, new BaseColor(52, 73, 94));
        //        var bold = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.BLACK);
        //        var normal = FontFactory.GetFont(FontFactory.HELVETICA, 12, BaseColor.BLACK);


        //        Paragraph header = new Paragraph("THRIFT SOCIETY LOAN PAYMENT RECEIPT\n\n", titleFont)
        //        {
        //            Alignment = Element.ALIGN_CENTER,
        //            SpacingAfter = 10
        //        };
        //        doc.Add(header);

        //        PdfPTable headerLine = new PdfPTable(1) { WidthPercentage = 100 };
        //        headerLine.DefaultCell.Border = Rectangle.BOTTOM_BORDER;
        //        headerLine.DefaultCell.BorderColorBottom = new BaseColor(41, 128, 185);
        //        headerLine.DefaultCell.BorderWidthBottom = 2f;
        //        headerLine.AddCell(new Phrase(""));
        //        doc.Add(headerLine);
        //        doc.Add(new Paragraph("\n"));


        //        doc.Add(new Paragraph("Member & Loan Information", sectionTitle));
        //        doc.Add(new Paragraph("\n"));

        //        PdfPTable infoTable = new PdfPTable(2) { WidthPercentage = 100 };
        //        infoTable.AddCell(new Phrase("Bill No:", bold));
        //        infoTable.AddCell(new Phrase(ledger.VoucherNo ?? "-", normal));
        //        infoTable.AddCell(new Phrase("Date of Transtion:", bold));
        //        infoTable.AddCell(new Phrase(ledger.PaymentDate.ToString("dd MMM yyyy"), normal));
        //        infoTable.AddCell(new Phrase("Member Code:", bold));
        //        infoTable.AddCell(new Phrase(ledger.Member?.MemberCode ?? "-", normal));
        //        infoTable.AddCell(new Phrase("Member Name:", bold));
        //        infoTable.AddCell(new Phrase(ledger.Member?.MemberFullName ?? "-", normal));
        //        infoTable.AddCell(new Phrase("Loan Amount:", bold));
        //        infoTable.AddCell(new Phrase($"{ledger.LoanMaster?.LoanAmount:N2}", normal));
        //        infoTable.AddCell(new Phrase("Interest Rate (%):", bold));
        //        infoTable.AddCell(new Phrase($"{ledger.LoanMaster?.InterestRate:N2}", normal));
        //        infoTable.AddCell(new Phrase("Loan Duration (Months):", bold));
        //        infoTable.AddCell(new Phrase($"{ledger.LoanMaster?.DurationMonths}", normal));
        //        infoTable.AddCell(new Phrase("Monthly EMI:", bold));
        //        infoTable.AddCell(new Phrase($"{ledger.LoanMaster?.MonthlyEMI:N2}", normal));
        //        infoTable.AddCell(new Phrase("Total Pay Amount:", bold));
        //        infoTable.AddCell(new Phrase($"{ledger.LoanMaster?.TotalPayable:N2}", normal));
        //        infoTable.SpacingAfter = 15;
        //        doc.Add(infoTable);


        //        doc.Add(new Paragraph("Transaction Details", sectionTitle));
        //        doc.Add(new Paragraph("\n"));

        //        PdfPTable payTable = new PdfPTable(2) { WidthPercentage = 100 };
        //        payTable.AddCell(new Phrase("Transaction Mode:", bold));
        //        payTable.AddCell(new Phrase(ledger.TransactionMode?.ToString() ?? "-", normal));
        //        payTable.AddCell(new Phrase("Month Of Paid:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.EMIDate:MMM yyyy}", normal));
        //        payTable.AddCell(new Phrase("Amount Paid:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.PayEMIAmount:N2}", normal));
        //        payTable.AddCell(new Phrase("Loan Debited (Dr):", bold));
        //        payTable.AddCell(new Phrase($"{ledger.LoanDr:N2}", normal));
        //        payTable.AddCell(new Phrase("Loan Credited (Cr):", bold));
        //        payTable.AddCell(new Phrase($"{ledger.CumulativePaid:N2}", normal));
        //        payTable.AddCell(new Phrase("Current Balance:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.Balance:N2}", normal));
        //        payTable.AddCell(new Phrase("Interest Amount:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.InterestPart:N2}", normal));
        //        payTable.AddCell(new Phrase("Mule Amount:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.PrincipalPart:N2}", normal));
        //        payTable.AddCell(new Phrase("Penalty Amount(3%/EMIAmount):", bold));
        //        payTable.AddCell(new Phrase($"{ledger.Penalty:N2}", normal));
        //        payTable.AddCell(new Phrase("Total Pay Amount:", bold));
        //        payTable.AddCell(new Phrase($"{ledger.TotalPaidAmount:N2}", normal));
        //        payTable.SpacingAfter = 15;
        //        doc.Add(payTable);


        //        if (!string.IsNullOrEmpty(ledger.UpiReferenceNumber) ||
        //            !string.IsNullOrEmpty(ledger.ChequeNumber) ||
        //            !string.IsNullOrEmpty(ledger.AccountNumber))
        //        {
        //            doc.Add(new Paragraph("Payment Channel Details", sectionTitle));
        //            doc.Add(new Paragraph("\n"));

        //            PdfPTable channelTable = new PdfPTable(2) { WidthPercentage = 100 };

        //            if (ledger.TransactionMode == TransactionMode.UPI)
        //            {
        //                channelTable.AddCell(new Phrase("UPI ID:", bold));
        //                channelTable.AddCell(new Phrase(ledger.UpiId ?? "-", normal));
        //                channelTable.AddCell(new Phrase("UPI Reference No:", bold));
        //                channelTable.AddCell(new Phrase(ledger.UpiReferenceNumber ?? "-", normal));
        //            }
        //            else if (ledger.TransactionMode == TransactionMode.BankTransfer)
        //            {
        //                channelTable.AddCell(new Phrase("Bank Name:", bold));
        //                channelTable.AddCell(new Phrase(ledger.BankName ?? "-", normal));
        //                channelTable.AddCell(new Phrase("Account No:", bold));
        //                channelTable.AddCell(new Phrase(ledger.AccountNumber ?? "-", normal));
        //                channelTable.AddCell(new Phrase("IFSC Code:", bold));
        //                channelTable.AddCell(new Phrase(ledger.IFSC ?? "-", normal));
        //            }
        //            else if (ledger.TransactionMode == TransactionMode.Cheque)
        //            {
        //                channelTable.AddCell(new Phrase("Cheque No:", bold));
        //                channelTable.AddCell(new Phrase(ledger.ChequeNumber ?? "-", normal));
        //                channelTable.AddCell(new Phrase("Cheque Date:", bold));
        //                channelTable.AddCell(new Phrase(ledger.ChequeDate?.ToString("dd MMM yyyy") ?? "-", normal));
        //                channelTable.AddCell(new Phrase("Issuing Bank:", bold));
        //                channelTable.AddCell(new Phrase(ledger.IssuingBank ?? "-", normal));
        //            }

        //            channelTable.SpacingAfter = 15;
        //            doc.Add(channelTable);
        //        }


        //        if (!string.IsNullOrEmpty(ledger.Description))
        //        {
        //            doc.Add(new Paragraph("Description", sectionTitle));
        //            doc.Add(new Paragraph("\n"));
        //            PdfPCell desc = new PdfPCell(new Phrase(ledger.Description, normal))
        //            {
        //                Border = Rectangle.BOX,
        //                Padding = 8,
        //                BackgroundColor = new BaseColor(245, 245, 245)
        //            };
        //            PdfPTable descTable = new PdfPTable(1) { WidthPercentage = 100 };
        //            descTable.AddCell(desc);
        //            descTable.SpacingAfter = 15;
        //            doc.Add(descTable);
        //        }


        //        doc.Add(new Paragraph("Generated On: " + DateTime.Now.ToString("dd MMM yyyy hh:mm tt"), normal));
        //        doc.Add(new Paragraph("Generated By: " + (ledger.CreatedBy ?? "Admin"), normal));
        //        doc.Add(new Paragraph("\n\nSignature: _______________________", bold));

        //        Paragraph thanks = new Paragraph("\nThank you for your payment!\nThis is a system-generated receipt.", FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 11, new BaseColor(100, 100, 100)))
        //        {
        //            Alignment = Element.ALIGN_CENTER,
        //            SpacingBefore = 20
        //        };
        //        doc.Add(thanks);

        //        doc.Close();

        //        return File(ms.ToArray(), "application/pdf", $"Receipt_{ledger.VoucherNo}.pdf");


        //    }


        //}





        //public async Task<IActionResult> ExportMemberExcel(int memberId)
        //{

        //    ExcelPackage.License.SetNonCommercialOrganization("ERP Drift Society");



        //    var data = _context.MemberLoanLedger
        //        .Where(x => x.MemberId == memberId && !x.IsDeleted)
        //        .OrderBy(x => x.PaymentDate)
        //        .ToList();

        //    if (!data.Any())
        //        return NotFound("No records found for this member.");

        //    var member = data.FirstOrDefault()?.Member;

        //    using (var package = new ExcelPackage())
        //    {
        //        var ws = package.Workbook.Worksheets.Add($"Member_{member?.MemberCode}_Ledger");


        //        ws.Cells["A1"].Value = $"Loan Ledger Report - {member?.MemberFullName}";
        //        ws.Cells["A1:M1"].Merge = true;
        //        ws.Cells["A1"].Style.Font.Bold = true;
        //        ws.Cells["A1"].Style.Font.Size = 14;
        //        ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;


        //        ws.Cells["A3"].Value = "Date";
        //        ws.Cells["B3"].Value = "Voucher No";
        //        ws.Cells["C3"].Value = "Loan Name";
        //        ws.Cells["D3"].Value = "Loan Dr (Given)";
        //        ws.Cells["E3"].Value = "Loan Cr (Repaid)";
        //        ws.Cells["F3"].Value = "Balance";
        //        ws.Cells["G3"].Value = "Interest";
        //        ws.Cells["H3"].Value = "Penalty";
        //        ws.Cells["I3"].Value = "Mode";
        //        ws.Cells["J3"].Value = "Amount";
        //        ws.Cells["K3"].Value = "Bank Name";
        //        ws.Cells["L3"].Value = "Cheque/UPI Ref";
        //        ws.Cells["M3"].Value = "Description";


        //        using (var range = ws.Cells["A3:M3"])
        //        {
        //            range.Style.Font.Bold = true;
        //            range.Style.Fill.PatternType = ExcelFillStyle.Solid;
        //            range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
        //            range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
        //        }


        //        int row = 4;
        //        foreach (var item in data)
        //        {
        //            ws.Cells[row, 1].Value = item.PaymentDate.ToString("dd-MMM-yyyy");
        //            ws.Cells[row, 2].Value = item.VoucherNo;
        //            ws.Cells[row, 3].Value = item.LoanMaster?.LoanAmount;
        //            ws.Cells[row, 4].Value = item.LoanDr ?? 0;
        //            ws.Cells[row, 5].Value = item.LoanCr;
        //            ws.Cells[row, 6].Value = item.Balance ?? 0;
        //            ws.Cells[row, 7].Value = item.InterestPart ?? 0;
        //            ws.Cells[row, 8].Value = item.Penalty ?? 0;
        //            ws.Cells[row, 9].Value = item.TransactionMode?.ToString();
        //            ws.Cells[row, 10].Value = item.PayEMIAmount;
        //            ws.Cells[row, 11].Value = item.BankName;
        //            ws.Cells[row, 12].Value = item.UpiReferenceNumber ?? item.ChequeNumber;
        //            ws.Cells[row, 13].Value = item.Description;
        //            row++;
        //        }


        //        ws.Cells[ws.Dimension.Address].AutoFitColumns();


        //        var stream = new MemoryStream(package.GetAsByteArray());
        //        var fileName = $"Member_{member?.MemberCode}_LoanLedger_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        //        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        //    }
        //}



        private void UpdateLoanStatus(LoanMaster loan)
        {
           
            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
            decimal remaining = loan.TotalPayable - totalPaid;

          
            if (remaining <= 0)
            {
                loan.IsClosed = true;
                loan.IsActive = false;
            }
            else
            {
                loan.IsClosed = false;
                loan.IsActive = true;
            }

            loan.UpdatedAt = DateTime.UtcNow;
            loan.UpdatedBy = "System";

        }













        //[HttpGet]
        //public async Task<IActionResult> MemberFullReport(int id)
        //{

        //    var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
        //    if (member == null)
        //    {
        //        TempData["Error"] = "Member not found.";
        //        return RedirectToAction("Index");
        //    }


        //    var bankAccount = await _context.BankAccounts
        //        .Include(b => b.Transactions)
        //        .FirstOrDefaultAsync(b => b.MemberId == id);

        //    var transactions = await _context.BankTransactions
        //        .Where(t => t.MemberId == id)
        //        .OrderByDescending(t => t.TransactionDate)
        //        .ToListAsync();


        //    var viewModel = new MemberBankViewModel
        //    {
        //        Member = member,
        //        BankAccount = bankAccount,
        //        BankTransactions = transactions
        //    };


        //  return new ViewAsPdf("MemberFullReport", viewModel)
        //    {
        //        FileName = $"{member.MemberFullName?.Replace(" ", "_")}_FullReport.pdf",
        //        PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
        //        PageSize = Rotativa.AspNetCore.Options.Size.A4,
        //        CustomSwitches = "--enable-local-file-access --footer-center \"Page [page] of [topage]\" --footer-font-size 10"
        //    };
        //}




        public async Task<IActionResult> ExportMemberExcel(int memberId)
        {
            var member = await _context.Members
                .Include(x => x.MemberLoanLedger.Where(l => !l.IsDeleted))
                .FirstOrDefaultAsync(x => x.Id == memberId);

            if (member == null)
                return NotFound();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Loan Ledger");

              
                worksheet.Cell(1, 1).Value = "Date";
                worksheet.Cell(1, 2).Value = "Voucher";
                worksheet.Cell(1, 3).Value = "EMI No";
                worksheet.Cell(1, 4).Value = "Debit";
                worksheet.Cell(1, 5).Value = "Credit";
                worksheet.Cell(1, 6).Value = "Penalty";
                worksheet.Cell(1, 7).Value = "Balance";
                worksheet.Cell(1, 8).Value = "Payment Mode";

                int row = 2;

                foreach (var item in member.MemberLoanLedger.OrderBy(x => x.PaymentDate))
                {
                    worksheet.Cell(row, 1).Value = item.PaymentDate.ToString("dd-MMM-yyyy");
                    worksheet.Cell(row, 2).Value = item.VoucherNo;
                    worksheet.Cell(row, 3).Value = item.EMINumber;
                    worksheet.Cell(row, 4).Value = item.LoanDr;
                    worksheet.Cell(row, 5).Value = item.LoanCr;
                    worksheet.Cell(row, 6).Value = item.Penalty;
                    worksheet.Cell(row, 7).Value = item.Balance;
                    worksheet.Cell(row, 8).Value = item.TransactionMode?.ToString();

                    row++;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();

                    return File(content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Member_Loan_Ledger_{member.MemberCode}.xlsx");
                }
            }
        }










        [HttpGet]
        public async Task<IActionResult> PartialEMIPay(int? loanId)
        {
            if (loanId == null || loanId <= 0)
                return RedirectToAction("Index");

            var loan = await _context.LoanMasters
                .Include(x => x.Member)
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == loanId.Value && !x.IsDeleted);

            if (loan == null) return RedirectToAction("Index");
            if (loan.IsClosed)
            {
                TempData["ErrorMessage"] = "Yeh loan pehle se close ho chuka hai.";
                return RedirectToAction("Index");
            }

           
            int paidFullEMIs = loan.MemberLoanLedgers
                .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                .Select(x => x.EMINumber)
                .Distinct()
                .Count();

            int currentEMINumber = paidFullEMIs + 1;

            if (currentEMINumber > loan.DurationMonths)
            {
                TempData["ErrorMessage"] = "Sabhi EMIs complete ho chuki hain!";
                return RedirectToAction("Index");
            }

           
            decimal alreadyPaidThisEMI = loan.MemberLoanLedgers
                .Where(x => x.EMINumber == currentEMINumber && !x.IsDeleted)
                .Sum(x => x.LoanCr);

            decimal remainingThisEMI = Math.Max(0, loan.MonthlyEMI - alreadyPaidThisEMI);
          
            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
            decimal loanRemaining = Math.Max(0, loan.TotalPayable - totalPaid);
         
            decimal totalPrincipalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
            decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - totalPrincipalPaid);

            decimal interestPart = Math.Round((remainingPrincipal * loan.InterestRate) / 1200m, 2);
            decimal principalPart = Math.Max(0, loan.MonthlyEMI - interestPart);
           
            DateTime expectedEMIDate = loan.StartDate.AddMonths(currentEMINumber - 1);

            //int daysLate = (DateTime.Now - expectedEMIDate).Days;
            //decimal penalty = 0m;
            //string penaltyDesc = "";

            //if (daysLate > 0)
            //{
            //    int monthsLate = Math.Max(1, (int)Math.Ceiling(daysLate / 30.0));
            //    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
            //    penaltyDesc = $"EMI #{currentEMINumber} due on {expectedEMIDate:dd-MMM-yyyy}. " +
            //                  $"{daysLate} din late. Penalty ₹{penalty:F2} applied.";
            //}


            DateTime now = DateTime.Now;
            int daysLate = (now - expectedEMIDate).Days;
            string penaltyDesc = "";
            decimal penalty = 0m;
            if (daysLate > 0)
            {
                int monthsLate = ((now.Year - expectedEMIDate.Year) * 12)
                               + (now.Month - expectedEMIDate.Month);
                if (now.Day > expectedEMIDate.Day) monthsLate++;
                if (monthsLate < 1) monthsLate = 1;
                penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                penaltyDesc = $"EMI #{currentEMINumber} due on {expectedEMIDate:dd-MMM-yyyy}. " +
                              $"{daysLate} din late. Penalty ₹{penalty:F2} applied.";
            }
            else
            {
                penaltyDesc = $"EMI #{currentEMINumber} due on {expectedEMIDate:dd-MMM-yyyy} — on time.";
            }
          
            decimal prevPrincipalBal = loan.MemberLoanLedgers
                .OrderByDescending(x => x.Id)
                .Select(x => (decimal?)x.PrincipalBalance)
                .FirstOrDefault() ?? loan.LoanAmount;

            decimal prevBalance = loan.MemberLoanLedgers
                .OrderByDescending(x => x.Id)
                .Select(x => (decimal?)x.Balance)
                .FirstOrDefault() ?? loan.TotalPayable;

            var model = new MemberLoanLedger
            {
                LoanId = loan.Id,
                MemberId = loan.MemberId,
                VoucherNo = GenerateVoucherNumber(),
                PaymentDate = DateTime.Now,
                EMIDate = expectedEMIDate,
                EMINumber = currentEMINumber,
                PayEMIAmount = loan.MonthlyEMI,     
                LoanCr = remainingThisEMI,      
                LoanDr = loanRemaining,
                InterestPart = interestPart,
                PrincipalPart = principalPart,
                InterestRate = loan.InterestRate,
                Balance = prevBalance,
                PrincipalBalance = prevPrincipalBal,
                Penalty = penalty,
                Description = penaltyDesc,
                TotalPaidAmount = remainingThisEMI + penalty,
                IsDeleted = false,
                IsClosed = false,
                IsFullEMIPaid = false,
                CreatedAt = DateTime.Now,
                CreatedBy= User?.Identity?.Name ?? "Admin"

            };

            
            ViewBag.Loan = loan;
            ViewBag.MemberName = loan.Member?.MemberFullName;
            ViewBag.Photo = loan.Member?.PhotoPath;
            ViewBag.MemberCode = loan.Member?.MemberCode;
            ViewBag.RemainingBalance = loanRemaining;
            ViewBag.PrincipalRemaining = remainingPrincipal;
            ViewBag.LoanAmount = loan.LoanAmount;
            ViewBag.TotalPayable = loan.TotalPayable;
            ViewBag.Penalty = penalty;
            ViewBag.PenaltyDesc = penaltyDesc;
            ViewBag.CurrentEMINumber = currentEMINumber;
            ViewBag.TotalEMIs = loan.DurationMonths;
            ViewBag.AlreadyPaidThisEMI = alreadyPaidThisEMI;
            ViewBag.RemainingThisEMI = remainingThisEMI;
            ViewBag.FullEMIAmount = loan.MonthlyEMI;
            ViewBag.IsPartialAllowed = true;

            return View(model);
        }


     
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PartialEMIPay(MemberLoanLedger model)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                var loan = await _context.LoanMasters
                    .Include(x => x.Member)
                    .Include(x => x.MemberLoanLedgers)
                    .FirstOrDefaultAsync(x => x.Id == model.LoanId && !x.IsDeleted);

                if (loan == null)
                {
                    TempData["ErrorMessage"] = "Loan record not found.";
                    return View(model);
                }

                if (loan.IsClosed)
                {
                    TempData["ErrorMessage"] = "This loan has already been closed.";
                    return View(model);
                }

                
                decimal payAmount = model.LoanCr;
                if (payAmount <= 0)
                {
                    ModelState.AddModelError("LoanCr", "Amount should be greater than 0.");
                    return View(model);
                }

               
                decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
                decimal loanRemaining = Math.Max(0, loan.TotalPayable - totalPaid);

              
                if (payAmount > loanRemaining)
                {
                    payAmount = loanRemaining; 
                    model.LoanCr = payAmount;
                }

                
                int paidFullEMIs = loan.MemberLoanLedgers
                    .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                    .Select(x => x.EMINumber)
                    .Distinct()
                    .Count();

                int currentEMINumber = paidFullEMIs + 1;
                model.EMINumber = currentEMINumber;

                
                decimal alreadyPaidThisEMI = loan.MemberLoanLedgers
                    .Where(x => x.EMINumber == currentEMINumber && !x.IsDeleted)
                    .Sum(x => x.LoanCr);

                decimal totalForThisEMI = alreadyPaidThisEMI + payAmount;

              
                bool isEMIComplete = totalForThisEMI >= loan.MonthlyEMI;
                model.IsFullEMIPaid = isEMIComplete;

                
               
                DateTime expectedEMIDate = loan.StartDate.AddMonths(currentEMINumber - 1);

                model.EMIDate = expectedEMIDate;

               
                int daysLate = (DateTime.Now - expectedEMIDate).Days;
                decimal penalty = model.Penalty ?? 0m;


                if (isEMIComplete && daysLate > 0 && penalty <= 0)
                {
                    DateTime nowPost = DateTime.Now;
                    int monthsLate = ((nowPost.Year - expectedEMIDate.Year) * 12)
                                   + (nowPost.Month - expectedEMIDate.Month);
                    if (nowPost.Day > expectedEMIDate.Day) monthsLate++;
                    if (monthsLate < 1) monthsLate = 1;
                    penalty = Math.Round(loan.MonthlyEMI * 0.03m * monthsLate, 2);
                }
                else if (!isEMIComplete)
                {
                    penalty = 0m; 
                }

                model.Penalty = penalty;

                
                decimal totalPrincipalPaid = loan.MemberLoanLedgers.Sum(x => x.PrincipalPart ?? 0);
                decimal remainingPrincipal = Math.Max(0, loan.LoanAmount - totalPrincipalPaid);

               
                decimal fullInterestPart = Math.Round((remainingPrincipal * loan.InterestRate) / 1200m, 2);
                decimal fullPrincipalPart = Math.Max(0, loan.MonthlyEMI - fullInterestPart);

                if (isEMIComplete)
                {
                    model.InterestPart = fullInterestPart;
                    model.PrincipalPart = fullPrincipalPart;
                }
                else
                {
                   
                    decimal ratio = payAmount / loan.MonthlyEMI;
                    model.InterestPart = Math.Round(fullInterestPart * ratio, 2);
                    model.PrincipalPart = Math.Round(fullPrincipalPart * ratio, 2);
                }

                    
                decimal prevPrincipalBal = loan.MemberLoanLedgers
                    .OrderByDescending(x => x.Id)
                    .Select(x => (decimal?)x.PrincipalBalance)
                    .FirstOrDefault() ?? loan.LoanAmount;

                decimal prevBalance = loan.MemberLoanLedgers
                    .OrderByDescending(x => x.Id)
                    .Select(x => (decimal?)x.Balance)
                    .FirstOrDefault() ?? loan.TotalPayable;

                model.PrincipalBalance = Math.Max(0, prevPrincipalBal - (model.PrincipalPart ?? 0));
                decimal newBalance = Math.Max(0, prevBalance - payAmount);
                model.Balance = newBalance;
                model.LoanDr = newBalance;

                    
                model.TotalPaidAmount = payAmount + penalty;
                decimal previousCumulative = loan.MemberLoanLedgers.Sum(x => x.TotalPaidAmount);
                model.CumulativePaid = previousCumulative + model.TotalPaidAmount;

                    
                string partialTag = isEMIComplete ? "FULL EMI" : $"PARTIAL ({alreadyPaidThisEMI + payAmount:F0}/{loan.MonthlyEMI:F0})";
                model.Description =
                    $"EMI #{currentEMINumber} [{partialTag}] | " +
                    $"Paid: ₹{payAmount:F2} | " +
                    $"Due: {expectedEMIDate:dd-MMM-yyyy}" +
                    (daysLate > 0 && penalty > 0 ? $" | {daysLate}d late | Penalty: ₹{penalty:F2}" : "") +
                    $" | Loan Balance: ₹{newBalance:F2}";

             
                model.PaymentDate = DateTime.Now;
                model.IsDeleted = false;
                model.IsClosed = false;
                model.CreatedAt = DateTime.Now;
                model.CreatedBy = User?.Identity?.Name ?? "Admin";

                _context.MemberLoanLedger.Add(model);

              
                decimal newTotalPaid = totalPaid + payAmount;
                decimal newRemaining = Math.Round(loan.TotalPayable - newTotalPaid, 2);

                if (newRemaining <= 1m)
                {
                    loan.IsClosed = true;
                    loan.IsActive = false;
                    model.IsClosed = true;
                    model.Description += " | LOAN FULLY CLOSED";



                    var request = await _context.LoanMasterRequest
                       .FirstOrDefaultAsync(x => x.MemberId == loan.MemberId && x.Status == "Disbursed");

                    if (request != null)
                    {
                        request.Status = "Closed";
                        request.ActionAt = DateTime.Now;
                        request.ActionBy = User?.Identity?.Name ?? "Admin";

                        _context.LoanMasterRequest.Update(request);
                    }
                }

                loan.UpdatedAt = DateTime.Now;
                loan.UpdatedBy = User?.Identity?.Name ?? "Admin";
                _context.LoanMasters.Update(loan);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                string successMsg = isEMIComplete
                    ? $"EMI #{currentEMINumber} fully paid! ₹{payAmount:N2}. Loan balance: ₹{newRemaining:N2}"
                    : $"Partial payment ₹{payAmount:N2} saved for EMI #{currentEMINumber}. " +
                      $"Still due: ₹{Math.Max(0, loan.MonthlyEMI - alreadyPaidThisEMI - payAmount):N2}";


                // Notification create karo
                var notification = new SystemNotification
                {
                    Title = isEMIComplete
                        ? $"EMI #{currentEMINumber} Successfully Paid"
                        : $"Partial Payment Saved - EMI #{currentEMINumber}",

                    Message = isEMIComplete
                     ? $"{loan.Member?.MemberFullName} has fully paid EMI #{currentEMINumber} — ₹{payAmount:N2}. Remaining: ₹{newRemaining:N2}"
                      : $"{loan.Member?.MemberFullName} paid ₹{payAmount:N2} for EMI #{currentEMINumber}.",
                    Module = "Loan",
                    ReferenceId = loan.Id,
                    IsRead = false,
                    CreatedAt = DateTime.Now
                };

                _context.SystemNotifications.Add(notification);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = successMsg;
                return RedirectToAction("Details", "MemberLoanLedgers", new { id = model.Id });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["ErrorMessage"] = "Error: " + ex.Message;
                return View(model);
            }
        }


        
        [HttpGet]
        public async Task<IActionResult> GetPartialEMIStatus(int loanId)
        {
            var loan = await _context.LoanMasters
                .Include(x => x.MemberLoanLedgers)
                .FirstOrDefaultAsync(x => x.Id == loanId && !x.IsDeleted);

            if (loan == null)
                return Json(new { success = false });

            int paidFullEMIs = loan.MemberLoanLedgers
                .Where(x => x.IsFullEMIPaid && !x.IsDeleted)
                .Select(x => x.EMINumber)
                .Distinct()
                .Count();

            int currentEMINumber = paidFullEMIs + 1;

            decimal alreadyPaidThisEMI = loan.MemberLoanLedgers
                .Where(x => x.EMINumber == currentEMINumber && !x.IsDeleted)
                .Sum(x => x.LoanCr);

            decimal remainingThisEMI = Math.Max(0, loan.MonthlyEMI - alreadyPaidThisEMI);
            decimal totalPaid = loan.MemberLoanLedgers.Sum(x => x.LoanCr);
            decimal loanRemaining = Math.Max(0, loan.TotalPayable - totalPaid);

        
            var partialHistory = loan.MemberLoanLedgers
                .Where(x => x.EMINumber == currentEMINumber && !x.IsDeleted)
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    date = x.PaymentDate.ToString("dd MMM yyyy"),
                    amount = x.LoanCr,
                    voucher = x.VoucherNo
                })
                .ToList();

            return Json(new
            {
                success = true,
                currentEMINumber = currentEMINumber,
                totalEMIs = loan.DurationMonths,
                fullEMIAmount = loan.MonthlyEMI,
                alreadyPaidThisEMI = alreadyPaidThisEMI,
                remainingThisEMI = remainingThisEMI,
                loanRemaining = loanRemaining,
                progressPercent = loan.MonthlyEMI > 0
                                       ? Math.Round(alreadyPaidThisEMI / loan.MonthlyEMI * 100, 1)
                                       : 0,
                partialHistory = partialHistory
            });
        }




    }
}
