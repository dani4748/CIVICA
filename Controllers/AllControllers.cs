// ============================================================
//  CIVICA — ALL CONTROLLERS
//  File: Controllers/AllControllers.cs
// ============================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CIVICA.Data;
using CIVICA.Models;
using CIVICA.Services;

namespace CIVICA.Controllers
{
    // ══════════════════════════════════════════════════════════
    //  HOME / DASHBOARD
    // ══════════════════════════════════════════════════════════
    public class HomeController : Controller
    {
        private readonly CivicaDbContext _db;
        private readonly GovDataService _gov;

        public HomeController(CivicaDbContext db, GovDataService gov)
        { _db = db; _gov = gov; }

        public async Task<IActionResult> Index()
        {
            // LINQ aggregates for dashboard (Week 13)
            ViewBag.TotalReports    = await _db.Reports.CountAsync();
            ViewBag.Resolved        = await _db.Reports.CountAsync(r => r.Status == "Resolved");
            ViewBag.InProgress      = await _db.Reports.CountAsync(r => r.Status == "InProgress");
            ViewBag.Pending         = await _db.Reports.CountAsync(r => r.Status == "Submitted" || r.Status == "UnderReview");
            ViewBag.Critical        = await _db.Reports.CountAsync(r => r.Priority == 1 && r.Status != "Resolved");
            ViewBag.TotalVotes      = await _db.Reports.SumAsync(r => (int?)r.Votes) ?? 0;
            ViewBag.GovAlerts       = await _gov.GetPublicAlertsAsync();

            // Top voted unresolved reports
            ViewBag.TopReports = await _db.Reports
                .Include(r => r.Department)
                .Where(r => r.Status != "Resolved")
                .OrderByDescending(r => r.Votes)
                .Take(5)
                .ToListAsync();

            // Category breakdown using LINQ grouping (Week 13)
            ViewBag.CategoryStats = await _db.Reports
                .GroupBy(r => r.Category)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .ToListAsync();

            // Department transparency
            ViewBag.Departments = await _db.Departments
                .OrderByDescending(d => d.TransparencyScore)
                .ToListAsync();

            return View();
        }
    }

    // ══════════════════════════════════════════════════════════
    //  REPORT CONTROLLER — Full CRUD + Citizen Portal
    // ══════════════════════════════════════════════════════════
    public class ReportController : Controller
    {
        private readonly CivicaDbContext _db;
        private readonly DispatchService _dispatch;
        private readonly CivicNotificationService _notif;

        public ReportController(CivicaDbContext db, DispatchService dispatch, CivicNotificationService notif)
        { _db = db; _dispatch = dispatch; _notif = notif; }

        // INDEX — Grid with filters (Week 12 + 13)
        public async Task<IActionResult> Index(string? status, string? category, string? area, string? priority)
        {
            var q = _db.Reports.Include(r => r.Department).Include(r => r.Worker).AsQueryable();

            // LINQ lambda filters (Week 13)
            if (!string.IsNullOrEmpty(status))   q = q.Where(r => r.Status == status);
            if (!string.IsNullOrEmpty(category)) q = q.Where(r => r.Category == category);
            if (!string.IsNullOrEmpty(area))     q = q.Where(r => r.Area.Contains(area));
            if (!string.IsNullOrEmpty(priority)) q = q.Where(r => r.Priority == int.Parse(priority));

            ViewBag.Status   = status;
            ViewBag.Category = category;
            ViewBag.Area     = area;
            ViewBag.Priority = priority;
            ViewBag.Statuses = new[] { "Submitted", "UnderReview", "Assigned", "InProgress", "Resolved", "Rejected" };
            ViewBag.Categories = new[] { "Pothole", "Streetlight", "Garbage", "Water", "Noise", "Other" };

            return View(await q.OrderByDescending(r => r.SubmittedAt).ToListAsync());
        }

        // DETAILS
        public async Task<IActionResult> Details(int id)
        {
            var r = await _db.Reports
                .Include(r => r.Department)
                .Include(r => r.Worker)
                .Include(r => r.Updates)
                .FirstOrDefaultAsync(r => r.Id == id);
            return r == null ? NotFound() : View(r);
        }

        // CITIZEN SUBMIT REPORT
        public async Task<IActionResult> Submit()
        {
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit([Bind("Title,Description,Category,Location,Area,CitizenName,CitizenEmail,CitizenPhone,Priority")] CivicReport report)
        {
            if (ModelState.IsValid)
            {
                // Auto-assign department by category
                var dept = await _db.Departments.FirstOrDefaultAsync(d => d.Category == report.Category);
                report.DepartmentId = dept?.Id;
                report.Status = "Submitted";

                _db.Reports.Add(report);
                await _db.SaveChangesAsync();

                // Add timeline update
                _db.ReportUpdates.Add(new ReportUpdate
                {
                    ReportId  = report.Id,
                    Message   = "Report submitted by citizen. Awaiting review.",
                    UpdatedBy = report.CitizenName,
                    OldStatus = "",
                    NewStatus = "Submitted"
                });

                // Notification for critical
                if (report.Priority == 1)
                    await _notif.AddAsync($"🚨 Critical: {report.Title}", report.Description, "Danger", report.Id);

                await _db.SaveChangesAsync();

                // Try auto-dispatch
                await _dispatch.AutoAssignAsync(report.Id);

                TempData["Success"] = $"✅ Report #{report.Id} submitted! Track it using your email.";
                TempData["ReportId"] = report.Id;
                return RedirectToAction(nameof(Track), new { id = report.Id });
            }
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View(report);
        }

        // TRACK (public tracking page)
        public async Task<IActionResult> Track(int id)
        {
            var r = await _db.Reports
                .Include(r => r.Department)
                .Include(r => r.Worker)
                .Include(r => r.Updates)
                .FirstOrDefaultAsync(r => r.Id == id);
            return r == null ? NotFound() : View(r);
        }

        // ADMIN: EDIT STATUS
        public async Task<IActionResult> Edit(int id)
        {
            var r = await _db.Reports.FindAsync(id);
            if (r == null) return NotFound();
            ViewBag.Departments = await _db.Departments.ToListAsync();
            ViewBag.Workers     = await _db.Workers.Include(w => w.Department).ToListAsync();
            return View(r);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,Category,Location,Area,CitizenName,CitizenEmail,CitizenPhone,Priority,Status,DepartmentId,WorkerId,ResolutionNote,RejectionReason")] CivicReport report)
        {
            if (id != report.Id) return NotFound();
            if (ModelState.IsValid)
            {
                var existing = await _db.Reports.FindAsync(id);
                if (existing == null) return NotFound();

                string oldStatus = existing.Status;
                existing.Status         = report.Status;
                existing.Priority       = report.Priority;
                existing.DepartmentId   = report.DepartmentId;
                existing.WorkerId       = report.WorkerId;
                existing.ResolutionNote = report.ResolutionNote;
                existing.RejectionReason = report.RejectionReason;

                if (report.Status == "Resolved" && !existing.ResolvedAt.HasValue)
                    existing.ResolvedAt = DateTime.Now;
                if (report.Status == "Assigned" && !existing.AssignedAt.HasValue)
                    existing.AssignedAt = DateTime.Now;

                // Add timeline entry
                if (oldStatus != report.Status)
                {
                    _db.ReportUpdates.Add(new ReportUpdate
                    {
                        ReportId  = id,
                        Message   = $"Status updated to {report.Status}",
                        UpdatedBy = "Admin",
                        OldStatus = oldStatus,
                        NewStatus = report.Status
                    });
                }

                await _db.SaveChangesAsync();
                if (report.DepartmentId.HasValue)
                    await _dispatch.RecalcTransparencyAsync(report.DepartmentId.Value);

                TempData["Success"] = "Report updated!";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = await _db.Departments.ToListAsync();
            ViewBag.Workers     = await _db.Workers.ToListAsync();
            return View(report);
        }

        // DELETE
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.Reports.Include(r => r.Department).FirstOrDefaultAsync(r => r.Id == id);
            return r == null ? NotFound() : View(r);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var r = await _db.Reports.FindAsync(id);
            if (r != null) { _db.Reports.Remove(r); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Report deleted.";
            return RedirectToAction(nameof(Index));
        }

        // VOTE
        [HttpPost]
        public async Task<IActionResult> Vote(int id)
        {
            var r = await _db.Reports.FindAsync(id);
            if (r != null) { r.Votes++; await _db.SaveChangesAsync(); }
            return RedirectToAction(nameof(Details), new { id });
        }

        // AUTO DISPATCH all unassigned
        [HttpPost]
        public async Task<IActionResult> AutoDispatch()
        {
            await _dispatch.ScanUnassignedAsync();
            TempData["Success"] = "⚡ Auto-dispatch complete! Critical reports assigned to nearest workers.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ══════════════════════════════════════════════════════════
    //  DEPARTMENT CONTROLLER — Full CRUD
    // ══════════════════════════════════════════════════════════
    public class DepartmentController : Controller
    {
        private readonly CivicaDbContext _db;
        public DepartmentController(CivicaDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var depts = await _db.Departments
                .Include(d => d.Workers)
                .Include(d => d.Reports)
                .ToListAsync();
            return View(depts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var d = await _db.Departments
                .Include(d => d.Workers)
                .Include(d => d.Reports.OrderByDescending(r => r.SubmittedAt).Take(10))
                .FirstOrDefaultAsync(d => d.Id == id);
            return d == null ? NotFound() : View(d);
        }

        public IActionResult Create() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,HeadName,Email,Phone,Category")] Department dept)
        {
            if (ModelState.IsValid)
            {
                dept.TransparencyScore = 100;
                _db.Departments.Add(dept);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Department created!";
                return RedirectToAction(nameof(Index));
            }
            return View(dept);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var d = await _db.Departments.FindAsync(id);
            return d == null ? NotFound() : View(d);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,HeadName,Email,Phone,Category,TransparencyScore")] Department dept)
        {
            if (id != dept.Id) return NotFound();
            if (ModelState.IsValid)
            {
                _db.Update(dept);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Department updated!";
                return RedirectToAction(nameof(Index));
            }
            return View(dept);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var d = await _db.Departments.FindAsync(id);
            return d == null ? NotFound() : View(d);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var d = await _db.Departments.FindAsync(id);
            if (d != null) { _db.Departments.Remove(d); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Department deleted.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ══════════════════════════════════════════════════════════
    //  WORKER CONTROLLER — Full CRUD
    // ══════════════════════════════════════════════════════════
    public class WorkerController : Controller
    {
        private readonly CivicaDbContext _db;
        public WorkerController(CivicaDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var workers = await _db.Workers.Include(w => w.Department).ToListAsync();
            return View(workers);
        }

        public async Task<IActionResult> Details(int id)
        {
            var w = await _db.Workers
                .Include(w => w.Department)
                .Include(w => w.AssignedReports)
                .FirstOrDefaultAsync(w => w.Id == id);
            return w == null ? NotFound() : View(w);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FullName,EmployeeId,Role,Phone,Email,Skills,DepartmentId")] Worker worker)
        {
            if (ModelState.IsValid)
            {
                worker.IsAvailable = true;
                _db.Workers.Add(worker);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Worker {worker.FullName} added!";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View(worker);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var w = await _db.Workers.FindAsync(id);
            if (w == null) return NotFound();
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View(w);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,EmployeeId,Role,Phone,Email,Skills,IsAvailable,DepartmentId")] Worker worker)
        {
            if (id != worker.Id) return NotFound();
            if (ModelState.IsValid)
            {
                _db.Update(worker);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Worker updated!";
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Departments = await _db.Departments.ToListAsync();
            return View(worker);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var w = await _db.Workers.Include(w => w.Department).FirstOrDefaultAsync(w => w.Id == id);
            return w == null ? NotFound() : View(w);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var w = await _db.Workers.FindAsync(id);
            if (w != null) { _db.Workers.Remove(w); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Worker deleted.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ══════════════════════════════════════════════════════════
    //  REST API CONTROLLER (Week 16)
    // ══════════════════════════════════════════════════════════
    [Route("api/[controller]")]
    [ApiController]
    public class CivicaApiController : ControllerBase
    {
        private readonly CivicaDbContext _db;
        private readonly DispatchService _dispatch;

        public CivicaApiController(CivicaDbContext db, DispatchService dispatch)
        { _db = db; _dispatch = dispatch; }

        [HttpGet("reports")]
        public async Task<IActionResult> GetReports([FromQuery] string? status, [FromQuery] string? category)
        {
            var q = _db.Reports.Include(r => r.Department).AsQueryable();
            if (!string.IsNullOrEmpty(status))   q = q.Where(r => r.Status == status);
            if (!string.IsNullOrEmpty(category)) q = q.Where(r => r.Category == category);
            return Ok(await q.Select(r => new { r.Id, r.Title, r.Category, r.Status, r.Priority, r.Votes, r.Location, r.SubmittedAt, Dept = r.Department!.Name }).ToListAsync());
        }

        [HttpGet("reports/{id}")]
        public async Task<IActionResult> GetReport(int id)
        {
            var r = await _db.Reports.Include(r => r.Updates).Include(r => r.Department).FirstOrDefaultAsync(r => r.Id == id);
            return r == null ? NotFound() : Ok(r);
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            return Ok(new
            {
                Total      = await _db.Reports.CountAsync(),
                Resolved   = await _db.Reports.CountAsync(r => r.Status == "Resolved"),
                InProgress = await _db.Reports.CountAsync(r => r.Status == "InProgress"),
                Critical   = await _db.Reports.CountAsync(r => r.Priority == 1),
                TotalVotes = await _db.Reports.SumAsync(r => (int?)r.Votes) ?? 0
            });
        }

        [HttpPost("dispatch/{id}")]
        public async Task<IActionResult> Dispatch(int id)
        {
            var worker = await _dispatch.AutoAssignAsync(id);
            if (worker == null) return BadRequest(new { Message = "No available workers found" });
            return Ok(new { Message = "Dispatched", Worker = worker.FullName });
        }

        [HttpGet("departments")]
        public async Task<IActionResult> GetDepartments()
        {
            var depts = await _db.Departments
                .Select(d => new { d.Id, d.Name, d.HeadName, d.TransparencyScore, ReportCount = d.Reports.Count })
                .ToListAsync();
            return Ok(depts);
        }
    }
}
