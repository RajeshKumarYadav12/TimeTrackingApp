using System;

namespace TimeTrackingApp
{
    public class TimeEntry
    {
        public string Id { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;

        // JSON uses property names like "StarTimeUtc", "EndTimeUtc", "DeletedOn"
        // rely on System.Text.Json's default (case-insensitive) mapping instead
        public DateTime StarTimeUtc { get; set; }
        public DateTime EndTimeUtc { get; set; }

        public string EntryNotes { get; set; } = string.Empty;
        public object? DeletedOn { get; set; }

        public bool IsDeleted => DeletedOn != null;

        public TimeSpan GetDuration()
        {
            // If EndTime is earlier than StartTime in data, treat duration as absolute difference
            var duration = EndTimeUtc - StarTimeUtc;
            return duration < TimeSpan.Zero ? duration.Duration() : duration;
        }
    }
}