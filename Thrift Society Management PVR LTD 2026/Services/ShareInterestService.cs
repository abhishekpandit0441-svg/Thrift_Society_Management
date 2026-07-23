using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;

namespace Thrift_Society_Management_PVR_LTD_2026.Services
{
    public class ShareInterestService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<ShareInterestService> _logger;

        public ShareInterestService(
            ApplicationDbContext db,
            ILogger<ShareInterestService> logger)
        {
            _db = db;
            _logger = logger;
        }


        public decimal ComputeInterestAmount(
      decimal balance,
      decimal ratePercent,
      DateTime fromDate,
      DateTime toDate)
        {
            if (balance <= 0 || ratePercent <= 0) return 0m;
            if (fromDate.Date >= toDate.Date) return 0m;

            int days = (toDate.Date - fromDate.Date).Days;

            decimal interest =
                balance * ratePercent * days / 36500m;

            return Math.Round(interest, 2, MidpointRounding.AwayFromZero);
        }


        private async Task<DateTime> GetInterestFromDateAsync(
    int memberId,
    CancellationToken ct)
        {
            var last = await _db.ShareLedgers
                .Where(s => s.MemberId == memberId &&
                            !s.IsDeleted &&
                            s.Status == ShareStatus.Active &&
                            s.LastInterestAppliedDate != null)
                .OrderByDescending(s => s.LastInterestAppliedDate)
                .Select(s => s.LastInterestAppliedDate)
                .FirstOrDefaultAsync(ct);

            if (last.HasValue)
                return last.Value.Date;

            // fallback → first share date
            return await _db.ShareLedgers
                .Where(s => s.MemberId == memberId &&
                            !s.IsDeleted &&
                            s.Status == ShareStatus.Active)
                .OrderBy(s => s.Date)
                .Select(s => s.Date)
                .FirstAsync(ct);
        }



        public async Task<ShareInterestBatch> ApplyAnnualInterestAsync(
    int financialYear,
    string? runBy = null,
    bool onlyForMember = false,
    int? memberId = null,
    CancellationToken ct = default)
        {
            DateTime fyEndDate = new DateTime(financialYear, 3, 31);

            var batch = new ShareInterestBatch
            {
                FinancialYear = financialYear,
                RunAt = DateTime.UtcNow,
                RunBy = runBy
            };

            var membersQuery = _db.Members.AsNoTracking();

            if (onlyForMember && memberId.HasValue)
                membersQuery = membersQuery.Where(m => m.Id == memberId.Value);

            var members = await membersQuery
                .Select(m => m.Id)
                .ToListAsync(ct);

            int processed = 0;

            foreach (var mid in members)
            {
                var balance = await GetMemberShareBalanceAsync(mid, ct);
                if (balance <= 0) continue;

                var rate = await GetInterestRateForMemberAsync(mid, financialYear, 0m, ct);
                if (rate <= 0) continue;

                var fromDate = await GetInterestFromDateAsync(mid, ct);
                if (fromDate >= fyEndDate) continue;

                var interest = ComputeInterestAmount(
                    balance,
                    rate,
                    fromDate,
                    fyEndDate);

                if (interest <= 0) continue;

                var posted = await CreatePostingAndCdAsync(
                    mid,
                    financialYear,
                    interest,
                    rate,
                    runBy,
                    ct);

                if (posted > 0)
                {
                    processed++;
                    _logger.LogInformation(
                        "Interest applied | Member {MemberId} | FY {FY} | Amount {Amount}",
                        mid, financialYear, interest);
                }
            }

            batch.TotalMembersProcessed = processed;
            _db.ShareInterestBatches.Add(batch);
            await _db.SaveChangesAsync(ct);

            return batch;
        }




        public async Task<decimal> GetMemberShareBalanceAsync(
            int memberId,
            CancellationToken ct = default)
        {
            return await _db.ShareLedgers
                .Where(s => s.MemberId == memberId &&
                            !s.IsDeleted &&
                            s.Status == ShareStatus.Active)
                .OrderByDescending(s => s.Date)
                .ThenByDescending(s => s.Id)
                .Select(s => (decimal?)s.Balance)
                .FirstOrDefaultAsync(ct) ?? 0m;
        }

        
        public async Task<decimal> GetInterestRateForMemberAsync(
            int memberId,
            int financialYear,
            decimal defaultRate = 0m,
            CancellationToken ct = default)
        {
            var policy = await _db.MemberShareInterestPolicies
                .AsNoTracking()
                .Where(p => p.MemberId == memberId &&
                            p.FinancialYear == financialYear &&
                            p.IsActive)
                .OrderByDescending(p => p.CreatedAt)
                .FirstOrDefaultAsync(ct);

            return policy?.InterestRate ?? defaultRate;
        }

     
        public async Task<decimal> CreatePostingAndCdAsync(
            int memberId,
            int financialYear,
            decimal interestAmount,
            decimal interestRate,
            string? runBy = null,
            CancellationToken ct = default)
        {
            if (interestAmount <= 0) return 0m;

            using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                // Idempotency check
                var alreadyPosted = await _db.ShareInterestPostings
                    .AnyAsync(x => x.MemberId == memberId &&
                                   x.FinancialYear == financialYear, ct);

                if (alreadyPosted)
                {
                    _logger.LogInformation(
                        "Interest already posted | Member {MemberId} | FY {FY}",
                        memberId, financialYear);
                    return 0m;
                }

                // Create posting record
                var posting = new ShareInterestPosting
                {
                    MemberId = memberId,
                    FinancialYear = financialYear,
                    InterestRate = interestRate,
                    InterestAmount = interestAmount,
                    PostedTo = "CompulsoryDeposit",
                    PostedAt = DateTime.UtcNow,
                    CreatedBy = runBy
                };

                _db.ShareInterestPostings.Add(posting);
                await _db.SaveChangesAsync(ct);

                // Get last CD balance
                var lastCdBalance = await _db.CompulsoryDepositLedgers
                    .Where(c => c.MemberId == memberId && !c.IsDeleted)
                    .OrderByDescending(c => c.Date)
                    .ThenByDescending(c => c.Id)
                    .Select(c => (decimal?)c.Balance)
                    .FirstOrDefaultAsync(ct) ?? 0m;

                // CD Ledger Entry
                _db.CompulsoryDepositLedgers.Add(new CompulsoryDepositLedger
                {
                    MemberId = memberId,
                    Date = DateTime.UtcNow,
                    Deposit = interestAmount,
                    Withdraw = 0m,
                    Balance = Math.Round(lastCdBalance + interestAmount, 2),
                    Particulars = $"Share Interest FY {financialYear}",
                    Source = "ShareInterest",
                    SourceReferenceId = posting.Id,
                    FinancialYear = financialYear,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = runBy
                });

                // Update Share Ledgers (interest applied flags)
                var now = DateTime.UtcNow;
                var shareLedgers = await _db.ShareLedgers
                    .Where(s => s.MemberId == memberId &&
                                !s.IsDeleted &&
                                s.Status == ShareStatus.Active)
                    .ToListAsync(ct);

                foreach (var s in shareLedgers)
                {
                    s.LastInterestAppliedFinancialYear = financialYear;
                    s.LastInterestAppliedDate = now;
                }

                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return interestAmount;
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(ct);
                _logger.LogError(ex, "Interest posting failed for Member {MemberId}", memberId);
                throw;
            }
        }

        //public async Task<ShareInterestBatch> ApplyAnnualInterestAsync(
        //    int financialYear,
        //    string? runBy = null,
        //    bool onlyForMember = false,
        //    int? memberId = null,
        //    CancellationToken ct = default)
        //{
        //    var batch = new ShareInterestBatch
        //    {
        //        FinancialYear = financialYear,
        //        RunAt = DateTime.UtcNow,
        //        RunBy = runBy
        //    };

        //    var membersQuery = _db.Members.AsNoTracking();

        //    if (onlyForMember && memberId.HasValue)
        //        membersQuery = membersQuery.Where(m => m.Id == memberId.Value);

        //    var members = await membersQuery
        //        .Select(m => m.Id)
        //        .ToListAsync(ct);

        //    int processed = 0;

        //    foreach (var mid in members)
        //    {
        //        var balance = await GetMemberShareBalanceAsync(mid, ct);
        //        if (balance <= 0) continue;

        //        var rate = await GetInterestRateForMemberAsync(mid, financialYear, 0m, ct);
        //        if (rate <= 0)
        //        {
        //            _logger.LogWarning(
        //                "Interest rate missing | Member {MemberId} | FY {FY}",
        //                mid, financialYear);
        //            continue;
        //        }

        //        var interest = ComputeInterestAmount(balance, rate);
        //        if (interest <= 0) continue;

        //        var posted = await CreatePostingAndCdAsync(
        //            mid, financialYear, interest, rate, runBy, ct);

        //        if (posted > 0)
        //        {
        //            processed++;
        //            _logger.LogInformation(
        //                "Interest applied | Member {MemberId} | Amount {Amount}",
        //                mid, interest);
        //        }
        //    }

        //    batch.TotalMembersProcessed = processed;
        //    _db.ShareInterestBatches.Add(batch);
        //    await _db.SaveChangesAsync(ct);

        //    return batch;
        //}
    }
}
