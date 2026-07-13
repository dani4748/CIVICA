// ============================================================
//  CIVICA — DATABASE CONTEXT
//  File: Data/CivicaDbContext.cs
// ============================================================

using Microsoft.EntityFrameworkCore;
using CIVICA.Models;

namespace CIVICA.Data
{
    public class CivicaDbContext : DbContext
    {
        public CivicaDbContext(DbContextOptions<CivicaDbContext> options) : base(options) { }

        public DbSet<CivicReport>        Reports       => Set<CivicReport>();
        public DbSet<Department>         Departments   => Set<Department>();
        public DbSet<Worker>             Workers       => Set<Worker>();
        public DbSet<ReportUpdate>       ReportUpdates => Set<ReportUpdate>();
        public DbSet<ReportVote>         ReportVotes   => Set<ReportVote>();
        public DbSet<CivicNotification>  Notifications => Set<CivicNotification>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // Seed Departments
            b.Entity<Department>().HasData(
                new Department { Id = 1, Name = "Roads & Infrastructure", Description = "Potholes, road damage, pavements", HeadName = "Engr. Tariq Mehmood", Email = "roads@civica.gov", Phone = "051-1111111", Category = "Pothole", TransparencyScore = 78 },
                new Department { Id = 2, Name = "Electricity & Lighting",  Description = "Streetlights, power outages",     HeadName = "Engr. Sara Iqbal",    Email = "electric@civica.gov", Phone = "051-2222222", Category = "Streetlight", TransparencyScore = 85 },
                new Department { Id = 3, Name = "Sanitation & Waste",      Description = "Garbage, sewage, cleanliness",   HeadName = "Mr. Bilal Hussain",   Email = "sanit@civica.gov",   Phone = "051-3333333", Category = "Garbage", TransparencyScore = 62 },
                new Department { Id = 4, Name = "Water & Sewerage",        Description = "Water supply, pipe leaks",       HeadName = "Engr. Ayesha Naz",    Email = "water@civica.gov",   Phone = "051-4444444", Category = "Water", TransparencyScore = 71 },
                new Department { Id = 5, Name = "Parks & Environment",     Description = "Parks, trees, green spaces",     HeadName = "Ms. Hina Baig",       Email = "parks@civica.gov",   Phone = "051-5555555", Category = "Other", TransparencyScore = 90 }
            );

            // Seed Workers
            b.Entity<Worker>().HasData(
                new Worker { Id = 1, FullName = "Ahmed Raza",    EmployeeId = "WRK001", Role = "Road Inspector",    Phone = "0311-1001001", DepartmentId = 1, IsAvailable = true,  CompletedJobs = 24 },
                new Worker { Id = 2, FullName = "Kamran Ali",    EmployeeId = "WRK002", Role = "Electrician",       Phone = "0311-1002002", DepartmentId = 2, IsAvailable = false, CompletedJobs = 38 },
                new Worker { Id = 3, FullName = "Nasir Mahmood", EmployeeId = "WRK003", Role = "Sanitation Officer", Phone = "0311-1003003", DepartmentId = 3, IsAvailable = true,  CompletedJobs = 17 },
                new Worker { Id = 4, FullName = "Usman Sheikh",  EmployeeId = "WRK004", Role = "Plumber",           Phone = "0311-1004004", DepartmentId = 4, IsAvailable = true,  CompletedJobs = 29 },
                new Worker { Id = 5, FullName = "Imran Butt",    EmployeeId = "WRK005", Role = "Road Crew Lead",    Phone = "0311-1005005", DepartmentId = 1, IsAvailable = false, CompletedJobs = 52 }
            );

            // Seed Reports
            b.Entity<CivicReport>().HasData(
                new CivicReport { Id = 1, Title = "Large pothole on Main Boulevard", Description = "Dangerous pothole near bus stop causing accidents", Category = "Pothole", Location = "Main Boulevard, F-7/2", Area = "F-7", Status = "InProgress", Priority = 1, CitizenName = "Ali Hassan", CitizenEmail = "ali@gmail.com", CitizenPhone = "0311-1111111", Votes = 47, DepartmentId = 1, WorkerId = 1, SubmittedAt = DateTime.Now.AddDays(-5), AssignedAt = DateTime.Now.AddDays(-3) },
                new CivicReport { Id = 2, Title = "Streetlight broken for 2 weeks",  Description = "Three streetlights not working making area unsafe at night", Category = "Streetlight", Location = "Street 5, G-9/1", Area = "G-9", Status = "Assigned", Priority = 2, CitizenName = "Fatima Khan", CitizenEmail = "fatima@gmail.com", CitizenPhone = "0311-2222222", Votes = 23, DepartmentId = 2, WorkerId = 2, SubmittedAt = DateTime.Now.AddDays(-14), AssignedAt = DateTime.Now.AddDays(-1) },
                new CivicReport { Id = 3, Title = "Garbage not collected for 5 days", Description = "Garbage pile outside market creating health hazard", Category = "Garbage", Location = "Aabpara Market, G-6", Area = "G-6", Status = "Resolved", Priority = 2, CitizenName = "Usman Tariq", CitizenEmail = "usman@gmail.com", CitizenPhone = "0311-3333333", Votes = 61, DepartmentId = 3, WorkerId = 3, SubmittedAt = DateTime.Now.AddDays(-8), AssignedAt = DateTime.Now.AddDays(-6), ResolvedAt = DateTime.Now.AddDays(-2), ResolutionNote = "Garbage collected and area cleaned" },
                new CivicReport { Id = 4, Title = "Water pipe leaking on road",      Description = "Burst water pipe flooding the road for 3 days", Category = "Water", Location = "Blue Area, Jinnah Avenue", Area = "Blue Area", Status = "Submitted", Priority = 1, CitizenName = "Sana Malik", CitizenEmail = "sana@gmail.com", CitizenPhone = "0311-4444444", Votes = 35, DepartmentId = 4, SubmittedAt = DateTime.Now.AddDays(-3) },
                new CivicReport { Id = 5, Title = "Park bench broken and dangerous",  Description = "Broken bench with sharp edges near children playground", Category = "Other", Location = "F-9 Park, Islamabad", Area = "F-9", Status = "UnderReview", Priority = 3, CitizenName = "Bilal Ahmed", CitizenEmail = "bilal@gmail.com", CitizenPhone = "0311-5555555", Votes = 12, DepartmentId = 5, SubmittedAt = DateTime.Now.AddDays(-2) }
            );

            // Seed Updates (Timeline)
            b.Entity<ReportUpdate>().HasData(
                new ReportUpdate { Id = 1, ReportId = 1, Message = "Report received and logged", UpdatedBy = "System", OldStatus = "", NewStatus = "Submitted", CreatedAt = DateTime.Now.AddDays(-5) },
                new ReportUpdate { Id = 2, ReportId = 1, Message = "Forwarded to Roads Department for review", UpdatedBy = "Admin", OldStatus = "Submitted", NewStatus = "UnderReview", CreatedAt = DateTime.Now.AddDays(-4) },
                new ReportUpdate { Id = 3, ReportId = 1, Message = "Worker Ahmed Raza assigned. Will start tomorrow.", UpdatedBy = "Roads Dept", OldStatus = "UnderReview", NewStatus = "Assigned", CreatedAt = DateTime.Now.AddDays(-3) },
                new ReportUpdate { Id = 4, ReportId = 1, Message = "Repair work started. Expected completion in 2 days.", UpdatedBy = "Ahmed Raza", OldStatus = "Assigned", NewStatus = "InProgress", CreatedAt = DateTime.Now.AddDays(-1) },
                new ReportUpdate { Id = 5, ReportId = 3, Message = "Garbage collection team dispatched", UpdatedBy = "Sanitation Dept", OldStatus = "Assigned", NewStatus = "InProgress", CreatedAt = DateTime.Now.AddDays(-4) },
                new ReportUpdate { Id = 6, ReportId = 3, Message = "Area fully cleaned. Issue resolved.", UpdatedBy = "Nasir Mahmood", OldStatus = "InProgress", NewStatus = "Resolved", CreatedAt = DateTime.Now.AddDays(-2) }
            );

            // Seed Notifications
            b.Entity<CivicNotification>().HasData(
                new CivicNotification { Id = 1, Title = "🚨 Critical Report Submitted", Message = "Water pipe burst on Jinnah Avenue needs urgent attention!", Type = "Danger", ReportId = 4 },
                new CivicNotification { Id = 2, Title = "✅ Report Resolved", Message = "Garbage issue at Aabpara Market has been resolved by Sanitation team.", Type = "Success", ReportId = 3 }
            );
        }
    }
}
