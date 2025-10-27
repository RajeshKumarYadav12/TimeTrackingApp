using System;

namespace TimeTrackingApp
{
    public class EmployeeTimeData
    {
        public string Name { get; set; }
        public TimeSpan TotalTimeWorked { get; set; }
        public double HoursWorked => TotalTimeWorked.TotalHours;
        public double Percentage { get; set; }
    }
}