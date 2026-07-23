using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using System;
using System.Threading.Tasks;
using Thrift_Society_Management_PVR_LTD_2026.Data;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Microsoft.EntityFrameworkCore;

namespace Thrift_Society_Management_PVR_LTD_2026.Services
{
    public class FDService
    {
        private readonly ApplicationDbContext _db;
        public FDService(ApplicationDbContext db) => _db = db;

      
        public async Task<FDLedger> CreateLedgerEntryAsync(int fdMasterId, decimal credit, decimal? debit, string? reference = null, string? remarks = null, int? createdByUserId = null)
        {
            if (credit < 0 || (debit ?? 0m) < 0) throw new ArgumentException("Amounts must be non-negative");

            await using var tx = await _db.Database.BeginTransactionAsync();

            var fd = await _db.FDMasters
                .Include(f => f.Ledgers)
                .FirstOrDefaultAsync(f => f.Id == fdMasterId);

            if (fd == null) throw new InvalidOperationException($"FDMaster not found: {fdMasterId}");

         
            var last = await _db.FDLedgers
                .Where(l => l.FDMasterId == fdMasterId)
                .OrderByDescending(l => l.EntryDate)
                .FirstOrDefaultAsync();

            decimal previous = last?.BalanceAfter ?? fd.CurrentBalance ?? fd.PrincipalAmount;

            var ledger = new FDLedger
            {
                FDMasterId = fdMasterId,
                EntryDate = DateTime.Now,
                CreditAmount = credit,
                DebitAmount = debit,
                BalanceBefore = previous,
                BalanceAfter = previous + credit - (debit ?? 0m),
                TransactionReference = reference,
                Remarks = remarks,
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.Now
            };

            _db.FDLedgers.Add(ledger);

            // update FDMaster current balance & status
            fd.CurrentBalance = ledger.BalanceAfter;
            // decide status
            if (fd.CurrentBalance <= 0m)
                fd.Status = FDStatus.Closed;
            else if (fd.Status == FDStatus.Closed && fd.CurrentBalance > 0m)
                fd.Status = FDStatus.Active;

            fd.UpdatedAt = DateTime.Now;
            _db.FDMasters.Update(fd);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return ledger;
        }

        public async Task RecomputeBalancesAsync(int fdMasterId)
        {
            var ledgers = await _db.FDLedgers
                .Where(l => l.FDMasterId == fdMasterId)
                .OrderBy(l => l.EntryDate)
                .ToListAsync();

            decimal running = 0m;
            if (ledgers.Count == 0)
            {
                var fd = await _db.FDMasters.FindAsync(fdMasterId);
                if (fd != null)
                {
                    fd.CurrentBalance = fd.PrincipalAmount;
                    fd.UpdatedAt = DateTime.Now;
                    _db.FDMasters.Update(fd);
                    await _db.SaveChangesAsync();
                }
                return;
            }

         
            running = ledgers[0].BalanceBefore;

            foreach (var l in ledgers)
            {
                l.BalanceAfter = running + l.CreditAmount - (l.DebitAmount ?? 0m);
                l.BalanceBefore = running;
                running = l.BalanceAfter;
                _db.FDLedgers.Update(l);
            }

            var fdMaster = await _db.FDMasters.FindAsync(fdMasterId);
            if (fdMaster != null)
            {
                fdMaster.CurrentBalance = running;
                fdMaster.UpdatedAt = DateTime.Now;
                fdMaster.Status = running <= 0m ? FDStatus.Closed : FDStatus.Active;
                _db.FDMasters.Update(fdMaster);
            }

            await _db.SaveChangesAsync();
        }
    }
}