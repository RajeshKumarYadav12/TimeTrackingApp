using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Imaging;

namespace TimeTrackingApp
{
    class Program
    {
        private const string API_URL = "https://rc-vault-fap-live-1.azurewebsites.net/api/gettimeentries?code=vO17RnE8vuzXzPJo5eaLLjXjmRW07law99QTD90zat9FfOQJKKUcgQ==";

        static async Task Main(string[] args)
        {
            try
            {
                // Fetch data from API
                var timeEntries = await FetchTimeEntriesAsync();
                if (timeEntries == null || !timeEntries.Any())
                {
                    Console.WriteLine("No data received from the API.");
                    return;
                }

                // Process data
                var employeeData = ProcessTimeEntries(timeEntries);

                // Generate HTML Table
                await GenerateHtmlTableAsync(employeeData);

                // Generate Pie Chart
                GeneratePieChart(employeeData);

                Console.WriteLine("Processing completed successfully!");
                Console.WriteLine("Check the generated HTML file and pie chart image in the application directory.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
            }
        }

        private static async Task<List<TimeEntry>> FetchTimeEntriesAsync()
        {
            using (var client = new HttpClient())
            {
                var response = await client.GetStringAsync(API_URL);
                return JsonSerializer.Deserialize<List<TimeEntry>>(response);
            }
        }

        private static List<EmployeeTimeData> ProcessTimeEntries(List<TimeEntry> timeEntries)
        {
            // Filter out deleted entries and entries without a valid employee name
            var filtered = timeEntries
                .Where(entry => !entry.IsDeleted && !string.IsNullOrWhiteSpace(entry.EmployeeName))
                .ToList();

            var employeeData = filtered
                .GroupBy(entry => entry.EmployeeName.Trim())
                .Select(group => new EmployeeTimeData
                {
                    Name = group.Key,
                    TotalTimeWorked = TimeSpan.FromTicks(group.Sum(entry => entry.GetDuration().Ticks))
                })
                .OrderByDescending(emp => emp.TotalTimeWorked)
                .ToList();

            // Calculate percentages (guard against zero total)
            var totalHours = employeeData.Sum(emp => emp.HoursWorked);
            if (totalHours <= 0)
            {
                // Nothing to compute; return list with 0 percentages
                foreach (var employee in employeeData)
                {
                    employee.Percentage = 0;
                }
                return employeeData;
            }

            foreach (var employee in employeeData)
            {
                employee.Percentage = (employee.HoursWorked / totalHours) * 100;
            }

            return employeeData;
        }

        private static async Task GenerateHtmlTableAsync(List<EmployeeTimeData> employeeData)
        {
            var html = @"
<!DOCTYPE html>
<html>
<head>
    <title>Employee Time Report</title>
    <style>
        table { border-collapse: collapse; width: 100%; }
        th, td { border: 1px solid black; padding: 8px; text-align: left; }
        th { background-color: #4CAF50; color: white; }
        .low-hours { background-color: #ffcccb; }
    </style>
</head>
<body>
    <h1>Employee Time Report</h1>
    <table>
        <tr>
            <th>Name</th>
            <th>Total Time Worked (Hours)</th>
        </tr>";

            foreach (var employee in employeeData)
            {
                var rowClass = employee.HoursWorked < 100 ? " class=\"low-hours\"" : "";
                html += $"\n        <tr{rowClass}>";
                html += $"\n            <td>{employee.Name}</td>";
                html += $"\n            <td>{employee.HoursWorked:F2}</td>";
                html += "\n        </tr>";
            }

            html += @"
    </table>
</body>
</html>";

            await File.WriteAllTextAsync("EmployeeTimeReport.html", html);
        }

        private static void GeneratePieChart(List<EmployeeTimeData> employeeData)
        {
            const int width = 800;
            const int height = 800;
            const int centerX = width / 2;
            const int centerY = height / 2;
            const int radius = 300;

            using (var bitmap = new Bitmap(width, height))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                float startAngle = 0;
                var random = new Random();
                var legend = new List<(string Name, Color Color, double Percentage)>();

                foreach (var employee in employeeData)
                {
                    var sweepAngle = (float)(employee.Percentage * 3.6); // Convert percentage to degrees
                    var color = Color.FromArgb(random.Next(256), random.Next(256), random.Next(256));

                    using (var brush = new SolidBrush(color))
                    {
                        graphics.FillPie(brush, centerX - radius, centerY - radius, radius * 2, radius * 2, startAngle, sweepAngle);
                    }

                    legend.Add((employee.Name, color, employee.Percentage));
                    startAngle += sweepAngle;
                }

                // Draw legend
                var legendY = 50;
                foreach (var item in legend)
                {
                    using (var brush = new SolidBrush(item.Color))
                    {
                        graphics.FillRectangle(brush, 50, legendY, 20, 20);
                    }
                    graphics.DrawString($"{item.Name} ({item.Percentage:F1}%)", 
                        new Font("Arial", 10), 
                        Brushes.Black, 
                        80, 
                        legendY);
                    legendY += 30;
                }

                bitmap.Save("EmployeeTimePieChart.png", ImageFormat.Png);
            }
        }
    }
}