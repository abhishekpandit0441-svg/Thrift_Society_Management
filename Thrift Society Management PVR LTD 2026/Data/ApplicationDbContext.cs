using Thrift_Society_Management_PVR_LTD_2026.Models;
using Thrift_Society_Management_PVR_LTD_2026.Models.Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Bank_Account_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Emergency_Loan;
using Thrift_Society_Management_PVR_LTD_2026.Models.FD_Master_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Loan_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Member_ShareMoney_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Members_Model;
using Thrift_Society_Management_PVR_LTD_2026.Models.Office_Model;
using Microsoft.EntityFrameworkCore;




namespace Thrift_Society_Management_PVR_LTD_2026.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }
         
        // Admin 
        public DbSet<AdminAccount> AdminAccounts { get; set; }
        public DbSet<SocietyLeader> SocietyLeaders { get; set; }
        public DbSet<LoanEMIPayment> LoanEMIPayments { get; set; }

        // FD
        public DbSet<FDMaster> FDMasters { get; set; }
        public DbSet<FDLedger> FDLedgers { get; set; }
        public DbSet<FDRequest> FDRequest { get; set; }

        // Share / Share Ledger
        public DbSet<CompulsoryDepositLedger> CompulsoryDepositLedgers { get; set; }
        public DbSet<ShareLedger> ShareLedgers { get; set; }
        public DbSet<OtherDepositLedger> OtherDepositLedgers { get; set; }      
        public DbSet<MemberShareInterestPolicy> MemberShareInterestPolicies { get; set; }
        public DbSet<ShareInterestPosting> ShareInterestPostings { get; set; }
        public DbSet<ShareInterestAccrual> ShareInterestAccruals { get; set; } 
        public DbSet<ShareInterestBatch> ShareInterestBatches { get; set; }

        // Members
        public DbSet<Member> Members { get; set; }
        public DbSet<MemberTransaction> MemberTransactions { get; set; }
        public DbSet<MemberExpense> MemberExpenses { get; set; }
        public DbSet<Guarantor> Guarantors { get; set; }

       // Office Models
        public DbSet<OfficeExpense> OfficeExpenses { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<State> States { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<SystemNotification> SystemNotifications { get; set; }

        // Loan Model
        public DbSet<MemberLoanLedger> MemberLoanLedger { get; set; }
        public DbSet<LoanMaster> LoanMasters { get; set; }
      
        public DbSet<LoanMasterRequest> LoanMasterRequest { get; set; } 

        //  Bank Account 
        public DbSet<BankAccount> BankAccounts { get; set; }
        public DbSet<BankTransaction> BankTransactions { get; set; }   
        public  DbSet<SecurityCheque> SecurityCheques { get; set; }

        // Emargency Loan

        public DbSet<EmergencyLoan> EmergencyLoans { get; set; }
        public DbSet<EmergencyLoanLedger> EmergencyLoanLedgers { get; set; }

      
        public DbSet<EmergencyLoanRequest> EmergencyLoanRequests { get; set; }
        public DbSet<FDWithdrawalRequest> FDWithdrawalRequests { get; set; }
        public DbSet<LoanRequestViewModel> LoanRequestView { get; set; }
       

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //  FromBankAccount  many transactions sent
            modelBuilder.Entity<BankTransaction>()
                .HasOne(t => t.FromBankAccount)
                .WithMany(a => a.FromTransactions)
                .HasForeignKey(t => t.FromBankAccountId)
                .OnDelete(DeleteBehavior.Restrict); 

            //  ToBankAccount many transactions received
            modelBuilder.Entity<BankTransaction>()
                .HasOne(t => t.ToBankAccount)
                .WithMany(a => a.ToTransactions)
                .HasForeignKey(t => t.ToBankAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // Member → Guarantors (Cascade delete)
            modelBuilder.Entity<Member>()
                .HasMany(m => m.Guarantors)
                .WithOne(g => g.Member)
                .HasForeignKey(g => g.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            // Guarantor → GuarantorMember (self reference)
            modelBuilder.Entity<Guarantor>()
                .HasOne(g => g.GuarantorMember)
                .WithMany()
                .HasForeignKey(g => g.GuarantorMemberId)
                .OnDelete(DeleteBehavior.Restrict);


            // City → State
            modelBuilder.Entity<City>()
                .HasOne(c => c.State)
                .WithMany(s => s.Cities)
                .HasForeignKey(c => c.StateId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BankTransaction>()
                .HasOne(bt => bt.LoanMaster)
                .WithMany()
                .HasForeignKey(bt => bt.LoanId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<MemberLoanLedger>()
           .ToTable(tb => tb.UseSqlOutputClause(false));


            modelBuilder.Entity<ShareLedger>()
         .HasOne(x => x.Member)
         .WithMany(m => m.ShareLedgers)
         .HasForeignKey(x => x.MemberId)
         .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CompulsoryDepositLedger>()
                .HasOne(x => x.Member)
                .WithMany(m => m.CompulsoryDepositLedgers)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OtherDepositLedger>()
                .HasOne(x => x.Member)
                .WithMany(m => m.OtherDepositLedgers)
                .HasForeignKey(x => x.MemberId)
                .OnDelete(DeleteBehavior.Restrict);



            modelBuilder.Entity<EmergencyLoan>()
       .HasOne(e => e.Member)
       .WithMany(m => m.EmergencyLoans)
       .HasForeignKey(e => e.MemberId)
       .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<EmergencyLoan>()
                .HasOne(e => e.Guarantor)
                .WithMany()
                .HasForeignKey(e => e.GuarantorMemberId)
                .OnDelete(DeleteBehavior.Restrict);


            foreach (var relationship in modelBuilder.Model.GetEntityTypes()
                .SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.Restrict;
            }


            modelBuilder.Entity<AdminAccount>().HasData(
              new AdminAccount
              {
                Id = 1,
                AccountId = "ABCabc123@#",
                Password = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Name = "ABHISHEK",
                Role = "Admin",
                IsActive = true,
                CreatedAt = new DateTime(2026, 02, 06)
              }
            );

            modelBuilder.Entity<LoanRequestViewModel>().HasNoKey().ToView("vw_LoanMasterRequestDetails");

            // ===================== State =====================
            modelBuilder.Entity<State>().HasData(

                new State { StateId = 1, StateName = "Andhra Pradesh" },
                new State { StateId = 2, StateName = "Arunachal Pradesh" },
                new State { StateId = 3, StateName = "Assam" },
                new State { StateId = 4, StateName = "Bihar" },
                new State { StateId = 5, StateName = "Chhattisgarh" },
                new State { StateId = 6, StateName = "Goa" },
                new State { StateId = 7, StateName = "Gujarat" },
                new State { StateId = 8, StateName = "Haryana" },
                new State { StateId = 9, StateName = "Himachal Pradesh" },
                new State { StateId = 10, StateName = "Jharkhand" },
                new State { StateId = 11, StateName = "Karnataka" },
                new State { StateId = 12, StateName = "Kerala" },
                new State { StateId = 13, StateName = "Madhya Pradesh" },
                new State { StateId = 14, StateName = "Maharashtra" },
                new State { StateId = 15, StateName = "Manipur" },
                new State { StateId = 16, StateName = "Meghalaya" },
                new State { StateId = 17, StateName = "Mizoram" },
                new State { StateId = 18, StateName = "Nagaland" },
                new State { StateId = 19, StateName = "Odisha" },
                new State { StateId = 20, StateName = "Punjab" },
                new State { StateId = 21, StateName = "Rajasthan" },
                new State { StateId = 22, StateName = "Sikkim" },
                new State { StateId = 23, StateName = "Tamil Nadu" },
                new State { StateId = 24, StateName = "Telangana" },
                new State { StateId = 25, StateName = "Tripura" },
                new State { StateId = 26, StateName = "Uttar Pradesh" },
                new State { StateId = 27, StateName = "Uttarakhand" },
                new State { StateId = 28, StateName = "West Bengal" },
                new State { StateId = 29, StateName = "Andaman and Nicobar Islands" },
                new State { StateId = 30, StateName = "Chandigarh" },
                new State { StateId = 31, StateName = "Dadra and Nagar Haveli and Daman and Diu" },
                new State { StateId = 32, StateName = "Delhi" },
                new State { StateId = 33, StateName = "Jammu and Kashmir" },
                new State { StateId = 34, StateName = "Ladakh" },
                new State { StateId = 35, StateName = "Lakshadweep" },
                new State { StateId = 36, StateName = "Puducherry" }
            );

            // ===================== CITIES =====================
            modelBuilder.Entity<City>().HasData(

                // ----- Andhra Pradesh (StateId = 1) -----
                new City { CityId = 1, CityName = "Visakhapatnam", StateId = 1 },
                new City { CityId = 2, CityName = "Vijayawada", StateId = 1 },
                new City { CityId = 3, CityName = "Guntur", StateId = 1 },
                new City { CityId = 4, CityName = "Tirupati", StateId = 1 },
                new City { CityId = 5, CityName = "Nellore", StateId = 1 },
                new City { CityId = 6, CityName = "Kurnool", StateId = 1 },
                new City { CityId = 7, CityName = "Rajahmundry", StateId = 1 },
                new City { CityId = 8, CityName = "Kakinada", StateId = 1 },
                new City { CityId = 9, CityName = "Kadapa", StateId = 1 },
                new City { CityId = 10, CityName = "Anantapur", StateId = 1 },
                new City { CityId = 11, CityName = "Eluru", StateId = 1 },
                new City { CityId = 12, CityName = "Ongole", StateId = 1 },
                new City { CityId = 13, CityName = "Machilipatnam", StateId = 1 },
                new City { CityId = 14, CityName = "Nandyal", StateId = 1 },
                new City { CityId = 15, CityName = "Vizianagaram", StateId = 1 },
                // ----- Arunachal Pradesh (StateId = 2) -----
                new City { CityId = 16, CityName = "Itanagar", StateId = 2 },
                new City { CityId = 17, CityName = "Naharlagun", StateId = 2 },
                new City { CityId = 18, CityName = "Tawang", StateId = 2 },
                new City { CityId = 19, CityName = "Ziro", StateId = 2 },
                new City { CityId = 20, CityName = "Pasighat", StateId = 2 },
                new City { CityId = 21, CityName = "Bomdila", StateId = 2 },
                new City { CityId = 22, CityName = "Tezu", StateId = 2 },
                new City { CityId = 23, CityName = "Along", StateId = 2 },
                new City { CityId = 24, CityName = "Roing", StateId = 2 },
                new City { CityId = 25, CityName = "Changlang", StateId = 2 },

                // ----- Assam (StateId = 3) -----
                new City { CityId = 26, CityName = "Guwahati", StateId = 3 },
                new City { CityId = 27, CityName = "Silchar", StateId = 3 },
                new City { CityId = 28, CityName = "Dibrugarh", StateId = 3 },
                new City { CityId = 29, CityName = "Jorhat", StateId = 3 },
                new City { CityId = 30, CityName = "Nagaon", StateId = 3 },
                new City { CityId = 31, CityName = "Tinsukia", StateId = 3 },
                new City { CityId = 32, CityName = "Tezpur", StateId = 3 },
                new City { CityId = 33, CityName = "Bongaigaon", StateId = 3 },
                new City { CityId = 34, CityName = "Dhubri", StateId = 3 },
                new City { CityId = 35, CityName = "Karimganj", StateId = 3 },
                new City { CityId = 36, CityName = "Hailakandi", StateId = 3 },
                new City { CityId = 37, CityName = "North Lakhimpur", StateId = 3 },
                new City { CityId = 38, CityName = "Goalpara", StateId = 3 },
                new City { CityId = 39, CityName = "Sivasagar", StateId = 3 },

                // ----- Bihar (StateId = 4) -----
                new City { CityId = 40, CityName = "Patna", StateId = 4 },
                new City { CityId = 41, CityName = "Gaya", StateId = 4 },
                new City { CityId = 42, CityName = "Muzaffarpur", StateId = 4 },
                new City { CityId = 43, CityName = "Bhagalpur", StateId = 4 },
                new City { CityId = 44, CityName = "Darbhanga", StateId = 4 },
                new City { CityId = 45, CityName = "Purnia", StateId = 4 },
                new City { CityId = 46, CityName = "Arrah", StateId = 4 },
                new City { CityId = 47, CityName = "Begusarai", StateId = 4 },
                new City { CityId = 48, CityName = "Katihar", StateId = 4 },
                new City { CityId = 49, CityName = "Munger", StateId = 4 },
                new City { CityId = 50, CityName = "Chapra", StateId = 4 },
                new City { CityId = 51, CityName = "Hajipur", StateId = 4 },
                new City { CityId = 52, CityName = "Bihar Sharif", StateId = 4 },
                new City { CityId = 53, CityName = "Sasaram", StateId = 4 },
                new City { CityId = 54, CityName = "Motihari", StateId = 4 },
                new City { CityId = 55, CityName = "Samastipur", StateId = 4 },
                new City { CityId = 56, CityName = "Siwan", StateId = 4 },
                new City { CityId = 57, CityName = "Sitamarhi", StateId = 4 },
                new City { CityId = 58, CityName = "Buxar", StateId = 4 },
                new City { CityId = 59, CityName = "Aurangabad", StateId = 4 },

                // ----- Chhattisgarh (StateId = 5) -----
                new City { CityId = 60, CityName = "Raipur", StateId = 5 },
                new City { CityId = 61, CityName = "Bhilai", StateId = 5 },
                new City { CityId = 62, CityName = "Bilaspur", StateId = 5 },
                new City { CityId = 63, CityName = "Durg", StateId = 5 },
                new City { CityId = 64, CityName = "Korba", StateId = 5 },
                new City { CityId = 65, CityName = "Rajnandgaon", StateId = 5 },
                new City { CityId = 66, CityName = "Raigarh", StateId = 5 },
                new City { CityId = 67, CityName = "Ambikapur", StateId = 5 },
                new City { CityId = 68, CityName = "Jagdalpur", StateId = 5 },
                new City { CityId = 69, CityName = "Dhamtari", StateId = 5 },
                new City { CityId = 70, CityName = "Mahasamund", StateId = 5 },
                new City { CityId = 71, CityName = "Chirmiri", StateId = 5 },
                // ----- Goa (StateId = 6) -----
                new City { CityId = 72, CityName = "Panaji", StateId = 6 },
                new City { CityId = 73, CityName = "Margao", StateId = 6 },
                new City { CityId = 74, CityName = "Vasco da Gama", StateId = 6 },
                new City { CityId = 75, CityName = "Mapusa", StateId = 6 },
                new City { CityId = 76, CityName = "Ponda", StateId = 6 },
                new City { CityId = 77, CityName = "Bicholim", StateId = 6 },
                new City { CityId = 78, CityName = "Curchorem", StateId = 6 },
                new City { CityId = 79, CityName = "Sanquelim", StateId = 6 },
                new City { CityId = 80, CityName = "Canacona", StateId = 6 },

                // ----- Gujarat (StateId = 7) -----
                new City { CityId = 81, CityName = "Ahmedabad", StateId = 7 },
                new City { CityId = 82, CityName = "Surat", StateId = 7 },
                new City { CityId = 83, CityName = "Vadodara", StateId = 7 },
                new City { CityId = 84, CityName = "Rajkot", StateId = 7 },
                new City { CityId = 85, CityName = "Gandhinagar", StateId = 7 },
                new City { CityId = 86, CityName = "Bhavnagar", StateId = 7 },
                new City { CityId = 87, CityName = "Jamnagar", StateId = 7 },
                new City { CityId = 88, CityName = "Junagadh", StateId = 7 },
                new City { CityId = 89, CityName = "Anand", StateId = 7 },
                new City { CityId = 90, CityName = "Mehsana", StateId = 7 },
                new City { CityId = 91, CityName = "Navsari", StateId = 7 },
                new City { CityId = 92, CityName = "Morbi", StateId = 7 },
                new City { CityId = 93, CityName = "Nadiad", StateId = 7 },
                new City { CityId = 94, CityName = "Surendranagar", StateId = 7 },
                new City { CityId = 95, CityName = "Bharuch", StateId = 7 },
                new City { CityId = 96, CityName = "Amreli", StateId = 7 },
                new City { CityId = 97, CityName = "Vapi", StateId = 7 },
                new City { CityId = 98, CityName = "Porbandar", StateId = 7 },
                new City { CityId = 99, CityName = "Gondal", StateId = 7 },
                new City { CityId = 100, CityName = "Botad", StateId = 7 },

                // ----- Haryana (StateId = 8) -----
                new City { CityId = 101, CityName = "Gurgaon", StateId = 8 },
                new City { CityId = 102, CityName = "Faridabad", StateId = 8 },
                new City { CityId = 103, CityName = "Panipat", StateId = 8 },
                new City { CityId = 104, CityName = "Ambala", StateId = 8 },
                new City { CityId = 105, CityName = "Hisar", StateId = 8 },
                new City { CityId = 106, CityName = "Rohtak", StateId = 8 },
                new City { CityId = 107, CityName = "Karnal", StateId = 8 },
                new City { CityId = 108, CityName = "Yamunanagar", StateId = 8 },
                new City { CityId = 109, CityName = "Sirsa", StateId = 8 },
                new City { CityId = 110, CityName = "Sonipat", StateId = 8 },
                new City { CityId = 111, CityName = "Panchkula", StateId = 8 },
                new City { CityId = 112, CityName = "Bahadurgarh", StateId = 8 },
                new City { CityId = 113, CityName = "Bhiwani", StateId = 8 },
                new City { CityId = 114, CityName = "Rewari", StateId = 8 },
                new City { CityId = 115, CityName = "Kaithal", StateId = 8 },
                new City { CityId = 116, CityName = "Kurukshetra", StateId = 8 },
                new City { CityId = 117, CityName = "Jhajjar", StateId = 8 },
                new City { CityId = 118, CityName = "Narnaul", StateId = 8 },
                new City { CityId = 119, CityName = "Palwal", StateId = 8 },

                // ----- Himachal Pradesh (StateId = 9) -----
                new City { CityId = 120, CityName = "Shimla", StateId = 9 },
                new City { CityId = 121, CityName = "Dharamsala", StateId = 9 },
                new City { CityId = 122, CityName = "Manali", StateId = 9 },
                new City { CityId = 123, CityName = "Solan", StateId = 9 },
                new City { CityId = 124, CityName = "Mandi", StateId = 9 },
                new City { CityId = 125, CityName = "Kullu", StateId = 9 },
                new City { CityId = 126, CityName = "Nahan", StateId = 9 },
                new City { CityId = 127, CityName = "Hamirpur", StateId = 9 },
                new City { CityId = 128, CityName = "Una", StateId = 9 },
                new City { CityId = 129, CityName = "Bilaspur", StateId = 9 },
                new City { CityId = 130, CityName = "Chamba", StateId = 9 },
                new City { CityId = 131, CityName = "Kangra", StateId = 9 },
                new City { CityId = 132, CityName = "Palampur", StateId = 9 },
                new City { CityId = 133, CityName = "Baddi", StateId = 9 },
                new City { CityId = 134, CityName = "Sundernagar", StateId = 9 },

                // ----- Jharkhand (StateId = 10) -----
                new City { CityId = 135, CityName = "Ranchi", StateId = 10 },
                new City { CityId = 136, CityName = "Jamshedpur", StateId = 10 },
                new City { CityId = 137, CityName = "Dhanbad", StateId = 10 },
                new City { CityId = 138, CityName = "Bokaro", StateId = 10 },
                new City { CityId = 139, CityName = "Deoghar", StateId = 10 },
                new City { CityId = 140, CityName = "Hazaribagh", StateId = 10 },
                new City { CityId = 141, CityName = "Giridih", StateId = 10 },
                new City { CityId = 142, CityName = "Ramgarh", StateId = 10 },
                new City { CityId = 143, CityName = "Phusro", StateId = 10 },
                new City { CityId = 144, CityName = "Medininagar", StateId = 10 },
                new City { CityId = 145, CityName = "Dumka", StateId = 10 },
                new City { CityId = 146, CityName = "Chaibasa", StateId = 10 },
                new City { CityId = 147, CityName = "Chakradharpur", StateId = 10 },

                // ----- Karnataka (StateId = 11) -----
                new City { CityId = 148, CityName = "Bengaluru", StateId = 11 },
                new City { CityId = 149, CityName = "Mysuru", StateId = 11 },
                new City { CityId = 150, CityName = "Hubli", StateId = 11 },
                new City { CityId = 151, CityName = "Mangaluru", StateId = 11 },
                new City { CityId = 152, CityName = "Belagavi", StateId = 11 },
                new City { CityId = 153, CityName = "Davanagere", StateId = 11 },
                new City { CityId = 154, CityName = "Ballari", StateId = 11 },
                new City { CityId = 155, CityName = "Vijayapura", StateId = 11 },
                new City { CityId = 156, CityName = "Shivamogga", StateId = 11 },
                new City { CityId = 157, CityName = "Tumkur", StateId = 11 },
                new City { CityId = 158, CityName = "Raichur", StateId = 11 },
                new City { CityId = 159, CityName = "Bidar", StateId = 11 },
                new City { CityId = 160, CityName = "Udupi", StateId = 11 },
                new City { CityId = 161, CityName = "Hassan", StateId = 11 },
                new City { CityId = 162, CityName = "Dharwad", StateId = 11 },
                new City { CityId = 163, CityName = "Gadag", StateId = 11 },
                new City { CityId = 164, CityName = "Bagalkot", StateId = 11 },
                new City { CityId = 165, CityName = "Chitradurga", StateId = 11 },
                new City { CityId = 166, CityName = "Kolar", StateId = 11 },
                new City { CityId = 167, CityName = "Mandya", StateId = 11 },

                // ----- Kerala (StateId = 12) -----
                new City { CityId = 168, CityName = "Thiruvananthapuram", StateId = 12 },
                new City { CityId = 169, CityName = "Kochi", StateId = 12 },
                new City { CityId = 170, CityName = "Kozhikode", StateId = 12 },
                new City { CityId = 171, CityName = "Thrissur", StateId = 12 },
                new City { CityId = 172, CityName = "Kollam", StateId = 12 },
                new City { CityId = 173, CityName = "Kannur", StateId = 12 },
                new City { CityId = 174, CityName = "Alappuzha", StateId = 12 },
                new City { CityId = 175, CityName = "Palakkad", StateId = 12 },
                new City { CityId = 176, CityName = "Malappuram", StateId = 12 },
                new City { CityId = 177, CityName = "Kottayam", StateId = 12 },
                new City { CityId = 178, CityName = "Kasaragod", StateId = 12 },
                new City { CityId = 179, CityName = "Pathanamthitta", StateId = 12 },
                new City { CityId = 180, CityName = "Idukki", StateId = 12 },
                new City { CityId = 181, CityName = "Wayanad", StateId = 12 },

                // ----- Madhya Pradesh (StateId = 13) -----
                new City { CityId = 182, CityName = "Bhopal", StateId = 13 },
                new City { CityId = 183, CityName = "Indore", StateId = 13 },
                new City { CityId = 184, CityName = "Gwalior", StateId = 13 },
                new City { CityId = 185, CityName = "Jabalpur", StateId = 13 },
                new City { CityId = 186, CityName = "Ujjain", StateId = 13 },
                new City { CityId = 187, CityName = "Sagar", StateId = 13 },
                new City { CityId = 188, CityName = "Ratlam", StateId = 13 },
                new City { CityId = 189, CityName = "Satna", StateId = 13 },
                new City { CityId = 190, CityName = "Murwara", StateId = 13 },
                new City { CityId = 191, CityName = "Chhindwara", StateId = 13 },
                new City { CityId = 192, CityName = "Rewa", StateId = 13 },
                new City { CityId = 193, CityName = "Burhanpur", StateId = 13 },
                new City { CityId = 194, CityName = "Khandwa", StateId = 13 },
                new City { CityId = 195, CityName = "Bhind", StateId = 13 },
                new City { CityId = 196, CityName = "Shivpuri", StateId = 13 },
                new City { CityId = 197, CityName = "Vidisha", StateId = 13 },
                new City { CityId = 198, CityName = "Sehore", StateId = 13 },
                new City { CityId = 199, CityName = "Hoshangabad", StateId = 13 },
                new City { CityId = 200, CityName = "Mandsour", StateId = 13 },
                new City { CityId = 201, CityName = "Neemuch", StateId = 13 },
                new City { CityId = 202, CityName = "Dewas", StateId = 13 },
                // ----- Maharashtra (StateId = 14) -----
                new City { CityId = 203, CityName = "Mumbai", StateId = 14 },
                new City { CityId = 204, CityName = "Pune", StateId = 14 },
                new City { CityId = 205, CityName = "Nagpur", StateId = 14 },
                new City { CityId = 206, CityName = "Nashik", StateId = 14 },
                new City { CityId = 207, CityName = "Aurangabad", StateId = 14 },
                new City { CityId = 208, CityName = "Solapur", StateId = 14 },
                new City { CityId = 209, CityName = "Thane", StateId = 14 },
                new City { CityId = 210, CityName = "Kolhapur", StateId = 14 },
                new City { CityId = 211, CityName = "Amravati", StateId = 14 },
                new City { CityId = 212, CityName = "Nanded", StateId = 14 },
                new City { CityId = 213, CityName = "Sangli", StateId = 14 },
                new City { CityId = 214, CityName = "Jalgaon", StateId = 14 },
                new City { CityId = 215, CityName = "Akola", StateId = 14 },
                new City { CityId = 216, CityName = "Latur", StateId = 14 },
                new City { CityId = 217, CityName = "Dhule", StateId = 14 },
                new City { CityId = 218, CityName = "Ahmednagar", StateId = 14 },
                new City { CityId = 219, CityName = "Chandrapur", StateId = 14 },
                new City { CityId = 220, CityName = "Parbhani", StateId = 14 },
                new City { CityId = 221, CityName = "Ichalkaranji", StateId = 14 },
                new City { CityId = 222, CityName = "Jalna", StateId = 14 },
                new City { CityId = 223, CityName = "Bhiwandi", StateId = 14 },
                new City { CityId = 224, CityName = "Panvel", StateId = 14 },
                new City { CityId = 225, CityName = "Kalyan", StateId = 14 },
                new City { CityId = 226, CityName = "Vasai-Virar", StateId = 14 },
                new City { CityId = 227, CityName = "Malegaon", StateId = 14 },
                new City { CityId = 228, CityName = "Wardha", StateId = 14 },
                new City { CityId = 229, CityName = "Yavatmal", StateId = 14 },
                new City { CityId = 230, CityName = "Osmanabad", StateId = 14 },

                // ----- Manipur (StateId = 15) -----
                new City { CityId = 231, CityName = "Imphal", StateId = 15 },
                new City { CityId = 232, CityName = "Thoubal", StateId = 15 },
                new City { CityId = 233, CityName = "Bishnupur", StateId = 15 },
                new City { CityId = 234, CityName = "Churachandpur", StateId = 15 },
                new City { CityId = 235, CityName = "Senapati", StateId = 15 },
                new City { CityId = 236, CityName = "Ukhrul", StateId = 15 },
                new City { CityId = 237, CityName = "Chandel", StateId = 15 },
                new City { CityId = 238, CityName = "Jiribam", StateId = 15 },
                new City { CityId = 239, CityName = "Kakching", StateId = 15 },
                new City { CityId = 240, CityName = "Kangpokpi", StateId = 15 },

                // ----- Meghalaya (StateId = 16) -----
                new City { CityId = 241, CityName = "Shillong", StateId = 16 },
                new City { CityId = 242, CityName = "Tura", StateId = 16 },
                new City { CityId = 243, CityName = "Jowai", StateId = 16 },
                new City { CityId = 244, CityName = "Nongstoin", StateId = 16 },
                new City { CityId = 245, CityName = "Williamnagar", StateId = 16 },
                new City { CityId = 246, CityName = "Nongpoh", StateId = 16 },
                new City { CityId = 247, CityName = "Baghmara", StateId = 16 },
                new City { CityId = 248, CityName = "Cherrapunji", StateId = 16 },

                // ----- Mizoram (StateId = 17) -----
                new City { CityId = 249, CityName = "Aizawl", StateId = 17 },
                new City { CityId = 250, CityName = "Lunglei", StateId = 17 },
                new City { CityId = 251, CityName = "Champhai", StateId = 17 },
                new City { CityId = 252, CityName = "Serchhip", StateId = 17 },
                new City { CityId = 253, CityName = "Kolasib", StateId = 17 },
                new City { CityId = 254, CityName = "Saiha", StateId = 17 },
                new City { CityId = 255, CityName = "Lawngtlai", StateId = 17 },
                new City { CityId = 256, CityName = "Mamit", StateId = 17 },

                // ----- Nagaland (StateId = 18) -----
                new City { CityId = 257, CityName = "Kohima", StateId = 18 },
                new City { CityId = 258, CityName = "Dimapur", StateId = 18 },
                new City { CityId = 259, CityName = "Mokokchung", StateId = 18 },
                new City { CityId = 260, CityName = "Tuensang", StateId = 18 },
                new City { CityId = 261, CityName = "Wokha", StateId = 18 },
                new City { CityId = 262, CityName = "Zunheboto", StateId = 18 },
                new City { CityId = 263, CityName = "Mon", StateId = 18 },
                new City { CityId = 264, CityName = "Phek", StateId = 18 },
                new City { CityId = 265, CityName = "Peren", StateId = 18 },

                // ----- Odisha (StateId = 19) -----
                new City { CityId = 266, CityName = "Bhubaneswar", StateId = 19 },
                new City { CityId = 267, CityName = "Cuttack", StateId = 19 },
                new City { CityId = 268, CityName = "Rourkela", StateId = 19 },
                new City { CityId = 269, CityName = "Berhampur", StateId = 19 },
                new City { CityId = 270, CityName = "Sambalpur", StateId = 19 },
                new City { CityId = 271, CityName = "Puri", StateId = 19 },
                new City { CityId = 272, CityName = "Balasore", StateId = 19 },
                new City { CityId = 273, CityName = "Bhadrak", StateId = 19 },
                new City { CityId = 274, CityName = "Baripada", StateId = 19 },
                new City { CityId = 275, CityName = "Jharsuguda", StateId = 19 },
                new City { CityId = 276, CityName = "Jeypore", StateId = 19 },
                new City { CityId = 277, CityName = "Kendujhar", StateId = 19 },
                new City { CityId = 278, CityName = "Angul", StateId = 19 },
                new City { CityId = 279, CityName = "Dhenkanal", StateId = 19 },
                new City { CityId = 280, CityName = "Balangir", StateId = 19 },
                new City { CityId = 281, CityName = "Koraput", StateId = 19 },

                // ----- Punjab (StateId = 20) -----
                new City { CityId = 282, CityName = "Ludhiana", StateId = 20 },
                new City { CityId = 283, CityName = "Amritsar", StateId = 20 },
                new City { CityId = 284, CityName = "Jalandhar", StateId = 20 },
                new City { CityId = 285, CityName = "Patiala", StateId = 20 },
                new City { CityId = 286, CityName = "Bathinda", StateId = 20 },
                new City { CityId = 287, CityName = "Mohali", StateId = 20 },
                new City { CityId = 288, CityName = "Hoshiarpur", StateId = 20 },
                new City { CityId = 289, CityName = "Pathankot", StateId = 20 },
                new City { CityId = 290, CityName = "Moga", StateId = 20 },
                new City { CityId = 291, CityName = "Firozpur", StateId = 20 },
                new City { CityId = 292, CityName = "Sangrur", StateId = 20 },
                new City { CityId = 293, CityName = "Fazilka", StateId = 20 },
                new City { CityId = 294, CityName = "Muktsar", StateId = 20 },
                new City { CityId = 295, CityName = "Barnala", StateId = 20 },
                new City { CityId = 296, CityName = "Gurdaspur", StateId = 20 },
                new City { CityId = 297, CityName = "Rupnagar", StateId = 20 },
                new City { CityId = 298, CityName = "Nawanshahr", StateId = 20 },
                // ----- Rajasthan (StateId = 21) -----
                new City { CityId = 299, CityName = "Jaipur", StateId = 21 },
                new City { CityId = 300, CityName = "Udaipur", StateId = 21 },
                new City { CityId = 301, CityName = "Jodhpur", StateId = 21 },
                new City { CityId = 302, CityName = "Kota", StateId = 21 },
                new City { CityId = 303, CityName = "Bikaner", StateId = 21 },
                new City { CityId = 304, CityName = "Ajmer", StateId = 21 },
                new City { CityId = 305, CityName = "Alwar", StateId = 21 },
                new City { CityId = 306, CityName = "Bhilwara", StateId = 21 },
                new City { CityId = 307, CityName = "Bharatpur", StateId = 21 },
                new City { CityId = 308, CityName = "Sikar", StateId = 21 },
                new City { CityId = 309, CityName = "Pali", StateId = 21 },
                new City { CityId = 310, CityName = "Sri Ganganagar", StateId = 21 },
                new City { CityId = 311, CityName = "Jaisalmer", StateId = 21 },
                new City { CityId = 312, CityName = "Churu", StateId = 21 },
                new City { CityId = 313, CityName = "Jhunjhunu", StateId = 21 },
                new City { CityId = 314, CityName = "Nagaur", StateId = 21 },
                new City { CityId = 315, CityName = "Tonk", StateId = 21 },
                new City { CityId = 316, CityName = "Sawai Madhopur", StateId = 21 },
                new City { CityId = 317, CityName = "Barmer", StateId = 21 },
                new City { CityId = 318, CityName = "Hanumangarh", StateId = 21 },
                new City { CityId = 319, CityName = "Bundi", StateId = 21 },
                new City { CityId = 320, CityName = "Jhalawar", StateId = 21 },
                new City { CityId = 321, CityName = "Dungarpur", StateId = 21 },
                new City { CityId = 322, CityName = "Banswara", StateId = 21 },
                new City { CityId = 323, CityName = "Sirohi", StateId = 21 },

                // ----- Sikkim (StateId = 22) -----
                new City { CityId = 324, CityName = "Gangtok", StateId = 22 },
                new City { CityId = 325, CityName = "Namchi", StateId = 22 },
                new City { CityId = 326, CityName = "Mangan", StateId = 22 },
                new City { CityId = 327, CityName = "Gyalshing", StateId = 22 },
                new City { CityId = 328, CityName = "Rangpo", StateId = 22 },
                new City { CityId = 329, CityName = "Jorethang", StateId = 22 },
                new City { CityId = 330, CityName = "Ravangla", StateId = 22 },
                new City { CityId = 331, CityName = "Singtam", StateId = 22 },

                // ----- Tamil Nadu (StateId = 23) -----
                new City { CityId = 332, CityName = "Chennai", StateId = 23 },
                new City { CityId = 333, CityName = "Coimbatore", StateId = 23 },
                new City { CityId = 334, CityName = "Madurai", StateId = 23 },
                new City { CityId = 335, CityName = "Tiruchirappalli", StateId = 23 },
                new City { CityId = 336, CityName = "Salem", StateId = 23 },
                new City { CityId = 337, CityName = "Tirunelveli", StateId = 23 },
                new City { CityId = 338, CityName = "Vellore", StateId = 23 },
                new City { CityId = 339, CityName = "Erode", StateId = 23 },
                new City { CityId = 340, CityName = "Thoothukudi", StateId = 23 },
                new City { CityId = 341, CityName = "Dindigul", StateId = 23 },
                new City { CityId = 342, CityName = "Tiruppur", StateId = 23 },
                new City { CityId = 343, CityName = "Cuddalore", StateId = 23 },
                new City { CityId = 344, CityName = "Kanchipuram", StateId = 23 },
                new City { CityId = 345, CityName = "Thanjavur", StateId = 23 },
                new City { CityId = 346, CityName = "Nagercoil", StateId = 23 },
                new City { CityId = 347, CityName = "Kumbakonam", StateId = 23 },
                new City { CityId = 348, CityName = "Hosur", StateId = 23 },
                new City { CityId = 349, CityName = "Karaikudi", StateId = 23 },
                new City { CityId = 350, CityName = "Sivakasi", StateId = 23 },
                new City { CityId = 351, CityName = "Pollachi", StateId = 23 },
                new City { CityId = 352, CityName = "Udhagamandalam", StateId = 23 },
                new City { CityId = 353, CityName = "Krishnagiri", StateId = 23 },
                new City { CityId = 354, CityName = "Nagapattinam", StateId = 23 },
                new City { CityId = 355, CityName = "Viluppuram", StateId = 23 },

                // ----- Telangana (StateId = 24) -----
                new City { CityId = 356, CityName = "Hyderabad", StateId = 24 },
                new City { CityId = 357, CityName = "Warangal", StateId = 24 },
                new City { CityId = 358, CityName = "Nizamabad", StateId = 24 },
                new City { CityId = 359, CityName = "Karimnagar", StateId = 24 },
                new City { CityId = 360, CityName = "Khammam", StateId = 24 },
                new City { CityId = 361, CityName = "Mahbubnagar", StateId = 24 },
                new City { CityId = 362, CityName = "Nalgonda", StateId = 24 },
                new City { CityId = 363, CityName = "Adilabad", StateId = 24 },
                new City { CityId = 364, CityName = "Suryapet", StateId = 24 },
                new City { CityId = 365, CityName = "Miryalaguda", StateId = 24 },
                new City { CityId = 366, CityName = "Siddipet", StateId = 24 },
                new City { CityId = 367, CityName = "Jagtial", StateId = 24 },
                new City { CityId = 368, CityName = "Mancherial", StateId = 24 },
                new City { CityId = 369, CityName = "Kothagudem", StateId = 24 },
                new City { CityId = 370, CityName = "Ramagundam", StateId = 24 },
                new City { CityId = 371, CityName = "Sangareddy", StateId = 24 },
                new City { CityId = 372, CityName = "Medak", StateId = 24 },
                // ----- Tripura (StateId = 25) -----
                new City { CityId = 373, CityName = "Agartala", StateId = 25 },
                new City { CityId = 374, CityName = "Udaipur", StateId = 25 },
                new City { CityId = 375, CityName = "Dharmanagar", StateId = 25 },
                new City { CityId = 376, CityName = "Kailashahar", StateId = 25 },
                new City { CityId = 377, CityName = "Belonia", StateId = 25 },
                new City { CityId = 378, CityName = "Ambassa", StateId = 25 },
                new City { CityId = 379, CityName = "Sabroom", StateId = 25 },
                new City { CityId = 380, CityName = "Sonamura", StateId = 25 },
                new City { CityId = 381, CityName = "Kamalpur", StateId = 25 },
                new City { CityId = 382, CityName = "Khowai", StateId = 25 },

                // ----- Uttar Pradesh (StateId = 26) -----
                new City { CityId = 383, CityName = "Lucknow", StateId = 26 },
                new City { CityId = 384, CityName = "Kanpur", StateId = 26 },
                new City { CityId = 385, CityName = "Noida", StateId = 26 },
                new City { CityId = 386, CityName = "Ghaziabad", StateId = 26 },
                new City { CityId = 387, CityName = "Agra", StateId = 26 },
                new City { CityId = 388, CityName = "Varanasi", StateId = 26 },
                new City { CityId = 389, CityName = "Meerut", StateId = 26 },
                new City { CityId = 390, CityName = "Allahabad", StateId = 26 },
                new City { CityId = 391, CityName = "Bareilly", StateId = 26 },
                new City { CityId = 392, CityName = "Aligarh", StateId = 26 },
                new City { CityId = 393, CityName = "Moradabad", StateId = 26 },
                new City { CityId = 394, CityName = "Gorakhpur", StateId = 26 },
                new City { CityId = 395, CityName = "Mathura", StateId = 26 },
                new City { CityId = 396, CityName = "Saharanpur", StateId = 26 },
                new City { CityId = 397, CityName = "Firozabad", StateId = 26 },
                new City { CityId = 398, CityName = "Rampur", StateId = 26 },
                new City { CityId = 399, CityName = "Shahjahanpur", StateId = 26 },
                new City { CityId = 400, CityName = "Muzaffarnagar", StateId = 26 },
                new City { CityId = 401, CityName = "Jhansi", StateId = 26 },
                new City { CityId = 402, CityName = "Hapur", StateId = 26 },
                new City { CityId = 403, CityName = "Bulandshahr", StateId = 26 },
                new City { CityId = 404, CityName = "Etah", StateId = 26 },
                new City { CityId = 405, CityName = "Badaun", StateId = 26 },
                new City { CityId = 406, CityName = "Sitapur", StateId = 26 },
                new City { CityId = 407, CityName = "Hardoi", StateId = 26 },
                new City { CityId = 408, CityName = "Fatehpur", StateId = 26 },
                new City { CityId = 409, CityName = "Raebareli", StateId = 26 },
                new City { CityId = 410, CityName = "Unnao", StateId = 26 },
                new City { CityId = 411, CityName = "Barabanki", StateId = 26 },
                new City { CityId = 412, CityName = "Sultanpur", StateId = 26 },
                new City { CityId = 413, CityName = "Azamgarh", StateId = 26 },
                new City { CityId = 414, CityName = "Mau", StateId = 26 },
                new City { CityId = 415, CityName = "Ballia", StateId = 26 },
                new City { CityId = 416, CityName = "Jaunpur", StateId = 26 },
                new City { CityId = 417, CityName = "Ghazipur", StateId = 26 },
                new City { CityId = 418, CityName = "Mirzapur", StateId = 26 },
                new City { CityId = 419, CityName = "Sonbhadra", StateId = 26 },
                new City { CityId = 420, CityName = "Banda", StateId = 26 },

                // ----- Uttarakhand (StateId = 27) -----
                new City { CityId = 421, CityName = "Dehradun", StateId = 27 },
                new City { CityId = 422, CityName = "Haridwar", StateId = 27 },
                new City { CityId = 423, CityName = "Roorkee", StateId = 27 },
                new City { CityId = 424, CityName = "Nainital", StateId = 27 },
                new City { CityId = 425, CityName = "Rishikesh", StateId = 27 },
                new City { CityId = 426, CityName = "Haldwani", StateId = 27 },
                new City { CityId = 427, CityName = "Rudrapur", StateId = 27 },
                new City { CityId = 428, CityName = "Kashipur", StateId = 27 },
                new City { CityId = 429, CityName = "Kotdwar", StateId = 27 },
                new City { CityId = 430, CityName = "Ramnagar", StateId = 27 },
                new City { CityId = 431, CityName = "Pithoragarh", StateId = 27 },
                new City { CityId = 432, CityName = "Tehri", StateId = 27 },
                new City { CityId = 433, CityName = "Mussoorie", StateId = 27 },
                new City { CityId = 434, CityName = "Ranikhet", StateId = 27 },

                // ----- West Bengal (StateId = 28) -----
                new City { CityId = 435, CityName = "Kolkata", StateId = 28 },
                new City { CityId = 436, CityName = "Howrah", StateId = 28 },
                new City { CityId = 437, CityName = "Durgapur", StateId = 28 },
                new City { CityId = 438, CityName = "Asansol", StateId = 28 },
                new City { CityId = 439, CityName = "Siliguri", StateId = 28 },
                new City { CityId = 440, CityName = "Bardhaman", StateId = 28 },
                new City { CityId = 441, CityName = "Malda", StateId = 28 },
                new City { CityId = 442, CityName = "Barasat", StateId = 28 },
                new City { CityId = 443, CityName = "Krishnanagar", StateId = 28 },
                new City { CityId = 444, CityName = "Jalpaiguri", StateId = 28 },
                new City { CityId = 445, CityName = "Kharagpur", StateId = 28 },
                new City { CityId = 446, CityName = "Haldia", StateId = 28 },
                new City { CityId = 447, CityName = "Raiganj", StateId = 28 },
                new City { CityId = 448, CityName = "Bankura", StateId = 28 },
                new City { CityId = 449, CityName = "Purulia", StateId = 28 },
                new City { CityId = 450, CityName = "Cooch Behar", StateId = 28 },
                new City { CityId = 451, CityName = "Balurghat", StateId = 28 },
                new City { CityId = 452, CityName = "Medinipur", StateId = 28 },
                new City { CityId = 453, CityName = "Nabadwip", StateId = 28 },
                new City { CityId = 454, CityName = "Ranaghat", StateId = 28 },
                new City { CityId = 455, CityName = "Serampore", StateId = 28 },
                new City { CityId = 456, CityName = "Chandannagar", StateId = 28 },
                new City { CityId = 457, CityName = "Kalyani", StateId = 28 },
                new City { CityId = 458, CityName = "Barrackpore", StateId = 28 },
                new City { CityId = 459, CityName = "Santiniketan", StateId = 28 },

                // ----- Andaman and Nicobar Islands (StateId = 29) -----
                new City { CityId = 460, CityName = "Port Blair", StateId = 29 },
                new City { CityId = 461, CityName = "Diglipur", StateId = 29 },
                new City { CityId = 462, CityName = "Rangat", StateId = 29 },
                new City { CityId = 463, CityName = "Mayabunder", StateId = 29 },
                new City { CityId = 464, CityName = "Hut Bay", StateId = 29 },
                new City { CityId = 465, CityName = "Car Nicobar", StateId = 29 },

                // ----- Chandigarh (StateId = 30) -----
                new City { CityId = 466, CityName = "Chandigarh", StateId = 30 },

                // ----- Dadra and Nagar Haveli and Daman and Diu (StateId = 31) -----
                new City { CityId = 467, CityName = "Daman", StateId = 31 },
                new City { CityId = 468, CityName = "Silvassa", StateId = 31 },
                new City { CityId = 469, CityName = "Diu", StateId = 31 },
                new City { CityId = 470, CityName = "Naroli", StateId = 31 },

                // ----- Delhi (StateId = 32) -----
                new City { CityId = 471, CityName = "New Delhi", StateId = 32 },
                new City { CityId = 472, CityName = "Dwarka", StateId = 32 },
                new City { CityId = 473, CityName = "Rohini", StateId = 32 },
                new City { CityId = 474, CityName = "Shahdara", StateId = 32 },
                new City { CityId = 475, CityName = "Pitampura", StateId = 32 },
                new City { CityId = 476, CityName = "Janakpuri", StateId = 32 },
                new City { CityId = 477, CityName = "Laxmi Nagar", StateId = 32 },
                new City { CityId = 478, CityName = "Saket", StateId = 32 },
                new City { CityId = 479, CityName = "Karol Bagh", StateId = 32 },
                new City { CityId = 480, CityName = "Punjabi Bagh", StateId = 32 },
                new City { CityId = 481, CityName = "Vasant Kunj", StateId = 32 },
                new City { CityId = 482, CityName = "Mayur Vihar", StateId = 32 },
                new City { CityId = 483, CityName = "Preet Vihar", StateId = 32 },

                // ----- Jammu and Kashmir (StateId = 33) -----
                new City { CityId = 484, CityName = "Srinagar", StateId = 33 },
                new City { CityId = 485, CityName = "Jammu", StateId = 33 },
                new City { CityId = 486, CityName = "Anantnag", StateId = 33 },
                new City { CityId = 487, CityName = "Baramulla", StateId = 33 },
                new City { CityId = 488, CityName = "Sopore", StateId = 33 },
                new City { CityId = 489, CityName = "Kathua", StateId = 33 },
                new City { CityId = 490, CityName = "Udhampur", StateId = 33 },
                new City { CityId = 491, CityName = "Rajouri", StateId = 33 },
                new City { CityId = 492, CityName = "Punch", StateId = 33 },
                new City { CityId = 493, CityName = "Pulwama", StateId = 33 },
                new City { CityId = 494, CityName = "Shopian", StateId = 33 },
                new City { CityId = 495, CityName = "Budgam", StateId = 33 },
                new City { CityId = 496, CityName = "Bandipora", StateId = 33 },
                new City { CityId = 497, CityName = "Ganderbal", StateId = 33 },

                // ----- Ladakh (StateId = 34) -----
                new City { CityId = 498, CityName = "Leh", StateId = 34 },
                new City { CityId = 499, CityName = "Kargil", StateId = 34 },
                new City { CityId = 500, CityName = "Diskit", StateId = 34 },
                new City { CityId = 501, CityName = "Padum", StateId = 34 },
                new City { CityId = 502, CityName = "Khalsi", StateId = 34 },

                // ----- Lakshadweep (StateId = 35) -----
                new City { CityId = 503, CityName = "Kavaratti", StateId = 35 },
                new City { CityId = 504, CityName = "Agatti", StateId = 35 },
                new City { CityId = 505, CityName = "Amini", StateId = 35 },
                new City { CityId = 506, CityName = "Andrott", StateId = 35 },
                new City { CityId = 507, CityName = "Kalpeni", StateId = 35 },
                new City { CityId = 508, CityName = "Kadmat", StateId = 35 },
                new City { CityId = 509, CityName = "Minicoy", StateId = 35 },
                // ----- Puducherry (StateId = 36) -----
                new City { CityId = 510, CityName = "Puducherry", StateId = 36 },
                new City { CityId = 511, CityName = "Karaikal", StateId = 36 },
                new City { CityId = 512, CityName = "Mahe", StateId = 36 },
                new City { CityId = 513, CityName = "Yanam", StateId = 36 },
                new City { CityId = 514, CityName = "Oulgaret", StateId = 36 },
                new City { CityId = 515, CityName = "Ariyankuppam", StateId = 36 },
                new City { CityId = 516, CityName = "Villianur", StateId = 36 }

            );
        }




        




        protected ApplicationDbContext()
        {
        }
       
       
    }
}
