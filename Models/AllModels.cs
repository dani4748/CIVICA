// ============================================================
//  CIVICA — ALL MODELS
//  File: Models/AllModels.cs
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CIVICA.Models
{
    // ── Citizen Report ────────────────────────────────────────
    public class CivicReport
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = "";

        [Required]
        public string Description { get; set; } = "";

        [Required]
        public string Category { get; set; } = ""; // Pothole | Streetlight | Garbage | Water | Noise | Other

        [Required]
        public string Location { get; set; } = "";

        public string Area { get; set; } = "";
        public string? Latitude  { get; set; }
        public string? Longitude { get; set; }

        public string Status { get; set; } = "Submitted"; // Submitted | UnderReview | Assigned | InProgress | Resolved | Rejected

        public int Priority { get; set; } = 2; // 1=Critical 2=High 3=Medium 4=Low

        public string? PhotoPath { get; set; }

        // Citizen info
        [Required]
        public string CitizenName  { get; set; } = "";
        [Required, EmailAddress]
        public string CitizenEmail { get; set; } = "";
        public string CitizenPhone { get; set; } = "";

        // Votes (citizens upvote important issues)
        public int Votes { get; set; } = 0;

        // FK
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? WorkerId { get; set; }
        public Worker? Worker { get; set; }

        public DateTime SubmittedAt  { get; set; } = DateTime.Now;
        public DateTime? AssignedAt  { get; set; }
        public DateTime? ResolvedAt  { get; set; }
        public string? ResolutionNote { get; set; }
        public string? RejectionReason { get; set; }

        // Navigation
        public ICollection<ReportUpdate> Updates { get; set; } = new List<ReportUpdate>();
        public ICollection<ReportVote>   VoteList { get; set; } = new List<ReportVote>();

        // Computed
        public int DaysOpen => ResolvedAt.HasValue
            ? (int)(ResolvedAt.Value - SubmittedAt).TotalDays
            : (int)(DateTime.Now - SubmittedAt).TotalDays;

        public string PriorityLabel => Priority switch { 1 => "Critical", 2 => "High", 3 => "Medium", _ => "Low" };
        public string PriorityColor => Priority switch { 1 => "#f85149", 2 => "#d29922", 3 => "#58a6ff", _ => "#8b949e" };
    }

    // ── Department ───────────────────────────────────────────
    public class Department
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = "";

        public string Description { get; set; } = "";
        public string HeadName    { get; set; } = "";
        public string Email        { get; set; } = "";
        public string Phone        { get; set; } = "";
        public string Category     { get; set; } = ""; // matches report categories

        public int TransparencyScore { get; set; } = 100; // 0-100 auto-calculated

        // Navigation
        public ICollection<CivicReport> Reports { get; set; } = new List<CivicReport>();
        public ICollection<Worker>      Workers { get; set; } = new List<Worker>();
    }

    // ── Worker (Government Field Staff) ──────────────────────
    public class Worker
    {
        public int Id { get; set; }

        [Required]
        public string FullName   { get; set; } = "";
        public string EmployeeId { get; set; } = "";
        public string Role       { get; set; } = "Field Worker";
        public string Phone      { get; set; } = "";
        public string Email      { get; set; } = "";
        public string Skills     { get; set; } = "";
        public bool   IsAvailable { get; set; } = true;
        public int    CompletedJobs { get; set; } = 0;

        // FK
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        // Navigation
        public ICollection<CivicReport> AssignedReports { get; set; } = new List<CivicReport>();
    }

    // ── Report Status Update (Timeline) ──────────────────────
    public class ReportUpdate
    {
        public int Id { get; set; }
        public string Message    { get; set; } = "";
        public string UpdatedBy  { get; set; } = "";
        public string OldStatus  { get; set; } = "";
        public string NewStatus  { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int ReportId { get; set; }
        public CivicReport? Report { get; set; }
    }

    // ── Report Vote ───────────────────────────────────────────
    public class ReportVote
    {
        public int Id { get; set; }
        public string VoterIp  { get; set; } = "";
        public DateTime VotedAt { get; set; } = DateTime.Now;

        public int ReportId { get; set; }
        public CivicReport? Report { get; set; }
    }

    // ── Notification ─────────────────────────────────────────
    public class CivicNotification
    {
        public int Id { get; set; }
        public string Title   { get; set; } = "";
        public string Message { get; set; } = "";
        public string Type    { get; set; } = "Info";
        public bool IsRead    { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int? ReportId   { get; set; }
    }
}
