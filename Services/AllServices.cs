// ============================================================
//  CIVICA — ALL SERVICES
//  File: Services/AllServices.cs
// ============================================================

using CIVICA.Data;
using CIVICA.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CIVICA.Services
{
    // ── Auto-Dispatch Service (Week 11 - Threading + Delegates) ─────
    public class DispatchService
    {
        private readonly CivicaDbContext _db;
        private readonly ILogger<DispatchService> _log;

        // DELEGATE for dispatch events (Week 11)
        public delegate void DispatchHandler(CivicReport report, Worker worker);
        public event DispatchHandler? OnDispatched;

        public DispatchService(CivicaDbContext db, ILogger<DispatchService> log)
        { _db = db; _log = log; }

        // Auto-assign nearest available worker using LINQ (Week 13)
        public async Task<Worker?> AutoAssignAsync(int reportId)
        {
            var report = await _db.Reports
                .Include(r => r.Department)
                .FirstOrDefaultAsync(r => r.Id == reportId);
            if (report == null) return null;

            // LINQ lambda to find best available worker (Week 13)
            var worker = await _db.Workers
                .Where(w => w.DepartmentId == report.DepartmentId && w.IsAvailable)
                .OrderByDescending(w => w.CompletedJobs)
                .FirstOrDefaultAsync();

            if (worker != null)
            {
                report.WorkerId   = worker.Id;
                report.AssignedAt = DateTime.Now;
                report.Status     = "Assigned";
                worker.IsAvailable = false;

                _db.ReportUpdates.Add(new ReportUpdate
                {
                    ReportId  = reportId,
                    Message   = $"Auto-dispatched to {worker.FullName} ({worker.Role})",
                    UpdatedBy = "AI Dispatch System",
                    OldStatus = "Submitted",
                    NewStatus = "Assigned"
                });

                await _db.SaveChangesAsync();

                // Fire delegate (Week 11)
                OnDispatched?.Invoke(report, worker);
                _log.LogInformation($"Dispatched report {reportId} to worker {worker.FullName}");
            }
            return worker;
        }

        // Background THREAD scan for unassigned critical reports (Week 11)
        public async Task ScanUnassignedAsync()
        {
            var unassigned = await _db.Reports
                .Where(r => r.Status == "Submitted" && r.Priority <= 2)
                .Include(r => r.Department)
                .ToListAsync();

            // Parallel tasks (Week 11)
            var tasks = unassigned.Select(r => Task.Run(async () =>
            {
                await AutoAssignAsync(r.Id);
            }));
            await Task.WhenAll(tasks);
        }

        // Calculate department transparency score using LINQ
        public async Task RecalcTransparencyAsync(int deptId)
        {
            var reports = await _db.Reports
                .Where(r => r.DepartmentId == deptId)
                .ToListAsync();

            if (!reports.Any()) return;

            // LINQ aggregate (Week 13)
            int total     = reports.Count;
            int resolved  = reports.Count(r => r.Status == "Resolved");
            int avgDays   = reports.Where(r => r.ResolvedAt.HasValue)
                                   .Select(r => r.DaysOpen)
                                   .DefaultIfEmpty(0).Sum();

            float resolutionRate = (float)resolved / total * 100;
            float speedBonus     = avgDays < 5 ? 10 : avgDays < 10 ? 5 : 0;
            int score            = (int)Math.Min(resolutionRate + speedBonus, 100);

            var dept = await _db.Departments.FindAsync(deptId);
            if (dept != null) { dept.TransparencyScore = score; await _db.SaveChangesAsync(); }
        }
    }

    // ── Government Open Data API Service (Week 14) ──────────────────
    public class GovDataService
    {
        private readonly HttpClient _http;
        private readonly ILogger<GovDataService> _log;

        public GovDataService(HttpClient http, ILogger<GovDataService> log)
        { _http = http; _log = log; }

        public async Task<List<GovAlert>> GetPublicAlertsAsync()
        {
            try
            {
                // Load from public API + LINQ transform (Week 14)
                var url  = "https://jsonplaceholder.typicode.com/todos?_limit=5";
                var json = await _http.GetStringAsync(url);
                var raw  = JsonSerializer.Deserialize<List<JsonTodo>>(json,
                               new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                return raw?.Select(t => new GovAlert
                {
                    Title     = t.Title ?? "Government Notice",
                    IsActive  = !t.Completed,
                    Source    = "City Administration",
                    IssuedAt  = DateTime.Now.AddHours(-t.Id)
                }).ToList() ?? new();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Failed to fetch gov alerts");
                return new();
            }
        }

        private class JsonTodo
        {
            public int    Id        { get; set; }
            public string? Title    { get; set; }
            public bool   Completed { get; set; }
        }
    }

    public class GovAlert
    {
        public string   Title    { get; set; } = "";
        public bool     IsActive { get; set; }
        public string   Source   { get; set; } = "";
        public DateTime IssuedAt { get; set; }
    }

    // ── Notification Service ─────────────────────────────────────────
    public class CivicNotificationService
    {
        private readonly CivicaDbContext _db;
        public CivicNotificationService(CivicaDbContext db) => _db = db;

        public async Task AddAsync(string title, string message, string type, int? reportId = null)
        {
            _db.Notifications.Add(new CivicNotification
            { Title = title, Message = message, Type = type, ReportId = reportId });
            await _db.SaveChangesAsync();
        }

        public async Task<List<CivicNotification>> GetUnreadAsync()
            => await _db.Notifications.Where(n => !n.IsRead)
                        .OrderByDescending(n => n.CreatedAt).Take(10).ToListAsync();

        public async Task MarkAllReadAsync()
        {
            var unread = await _db.Notifications.Where(n => !n.IsRead).ToListAsync();
            unread.ForEach(n => n.IsRead = true);
            await _db.SaveChangesAsync();
        }
    }
}
