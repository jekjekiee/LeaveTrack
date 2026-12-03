using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Data;

/// <summary>
/// Creates the schema on first run and inserts sample data (departments,
/// employees, leave types, requests and balances) so the application can be
/// demonstrated immediately after cloning.
/// </summary>
public static class DbInitializer
{
    // Every sample account uses this password. Change it in production.
    public const string DemoPassword = "Password123!";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(DbInitializer));

        // EnsureCreated creates the MySQL database and all tables when missing.
        await db.Database.EnsureCreatedAsync();

        if (await db.Departments.AnyAsync())
        {
            return;
        }

        logger.LogInformation("Seeding sample data...");
        var today = DateTime.Today;

        var hr = new Department { Name = "Human Resources", Code = "HR", Description = "Recruitment, employee relations and benefits." };
        var it = new Department { Name = "Information Technology", Code = "IT", Description = "Software development, infrastructure and support." };
        var finance = new Department { Name = "Finance", Code = "FIN", Description = "Accounting, payroll and financial reporting." };
        var operations = new Department { Name = "Operations", Code = "OPS", Description = "Warehouse, logistics and facilities." };
        var sales = new Department { Name = "Sales", Code = "SAL", Description = "Account management and business development." };
        db.Departments.AddRange(hr, it, finance, operations, sales);

        var vacation = new LeaveType { Name = "Vacation Leave", DefaultDays = 15, IsPaid = true, Description = "Planned personal time off." };
        var sick = new LeaveType { Name = "Sick Leave", DefaultDays = 10, IsPaid = true, Description = "Medical absences.", RequiresDocument = true };
        var emergency = new LeaveType { Name = "Emergency Leave", DefaultDays = 5, IsPaid = true, Description = "Unforeseen personal emergencies." };
        var unpaid = new LeaveType { Name = "Unpaid Leave", DefaultDays = 0, IsPaid = false, Description = "Leave without pay, subject to approval." };
        var parental = new LeaveType { Name = "Parental Leave", DefaultDays = 60, IsPaid = true, Description = "Maternity or paternity leave.", RequiresDocument = true };
        var bereavement = new LeaveType { Name = "Bereavement Leave", DefaultDays = 3, IsPaid = true, Description = "Death of an immediate family member.", RequiresDocument = true };
        db.LeaveTypes.AddRange(vacation, sick, emergency, unpaid, parental, bereavement);
        await db.SaveChangesAsync();

        var hash = hasher.Hash(DemoPassword);

        Employee E(string code, string first, string last, string email, string position, Department dept,
                   UserRole role, string username, int hiredYear, int hiredMonth, int hiredDay, string? phone = null)
            => new()
            {
                EmployeeCode = code,
                FirstName = first,
                LastName = last,
                Email = email,
                Phone = phone,
                Position = position,
                Department = dept,
                Role = role,
                Username = username,
                PasswordHash = hash,
                HireDate = new DateTime(hiredYear, hiredMonth, hiredDay),
                IsActive = true
            };

        var admin = E("EMP-0001", "System", "Administrator", "admin@leavetrack.test", "HR Administrator", hr, UserRole.Admin, "admin", 2019, 1, 15, "0917-100-0001");
        var maria = E("EMP-0002", "Maria", "Santos", "maria.santos@leavetrack.test", "IT Manager", it, UserRole.Manager, "maria.santos", 2018, 3, 5, "0917-100-0002");
        var juan = E("EMP-0003", "Juan", "Dela Cruz", "juan.delacruz@leavetrack.test", "Software Developer", it, UserRole.Employee, "juan.delacruz", 2021, 6, 14, "0917-100-0003");
        var rico = E("EMP-0004", "Rico", "Navarro", "rico.navarro@leavetrack.test", "QA Engineer", it, UserRole.Employee, "rico.navarro", 2022, 2, 7);
        var ana = E("EMP-0005", "Ana", "Reyes", "ana.reyes@leavetrack.test", "HR Officer", hr, UserRole.Employee, "ana.reyes", 2020, 8, 3, "0917-100-0005");
        var elena = E("EMP-0006", "Elena", "Bautista", "elena.bautista@leavetrack.test", "Recruitment Associate", hr, UserRole.Employee, "elena.bautista", 2023, 1, 30);
        var carlo = E("EMP-0007", "Carlo", "Mendoza", "carlo.mendoza@leavetrack.test", "Finance Manager", finance, UserRole.Manager, "carlo.mendoza", 2017, 9, 11, "0917-100-0007");
        var liza = E("EMP-0008", "Liza", "Fernandez", "liza.fernandez@leavetrack.test", "Accounting Staff", finance, UserRole.Employee, "liza.fernandez", 2021, 11, 22);
        var mark = E("EMP-0009", "Mark", "Villanueva", "mark.villanueva@leavetrack.test", "Operations Manager", operations, UserRole.Manager, "mark.villanueva", 2016, 5, 9, "0917-100-0009");
        var grace = E("EMP-0010", "Grace", "Lim", "grace.lim@leavetrack.test", "Warehouse Associate", operations, UserRole.Employee, "grace.lim", 2022, 7, 18);
        var bianca = E("EMP-0011", "Bianca", "Cruz", "bianca.cruz@leavetrack.test", "Sales Manager", sales, UserRole.Manager, "bianca.cruz", 2015, 4, 2, "0917-100-0011");
        var paolo = E("EMP-0012", "Paolo", "Garcia", "paolo.garcia@leavetrack.test", "Account Executive", sales, UserRole.Employee, "paolo.garcia", 2023, 10, 16);

        var employees = new[] { admin, maria, juan, rico, ana, elena, carlo, liza, mark, grace, bianca, paolo };
        db.Employees.AddRange(employees);
        await db.SaveChangesAsync();

        // Yearly credits for every leave type that grants days.
        var balanceTypes = new[] { vacation, sick, emergency, parental, bereavement };
        foreach (var employee in employees)
        {
            foreach (var type in balanceTypes)
            {
                db.LeaveBalances.Add(new LeaveBalance
                {
                    EmployeeId = employee.Id,
                    LeaveTypeId = type.Id,
                    Year = today.Year,
                    Entitlement = type.DefaultDays,
                    Used = 0
                });
            }
        }
        await db.SaveChangesAsync();

        LeaveRequest Leave(Employee employee, LeaveType type, int startOffset, int endOffset, string reason,
                           RequestStatus status, Employee? reviewer = null)
        {
            var start = today.AddDays(startOffset);
            var end = today.AddDays(endOffset);
            return new LeaveRequest
            {
                EmployeeId = employee.Id,
                LeaveTypeId = type.Id,
                StartDate = start,
                EndDate = end,
                Days = LeaveCalculator.BusinessDays(start, end),
                Reason = reason,
                Status = status,
                FiledAt = start.AddDays(-9).AddHours(9),
                ReviewedById = reviewer?.Id,
                ReviewedAt = status == RequestStatus.Pending ? null : start.AddDays(-7).AddHours(10),
                ReviewRemarks = status switch
                {
                    RequestStatus.Approved => "Approved. Enjoy your leave.",
                    RequestStatus.Rejected => "Rejected due to overlapping team coverage.",
                    _ => null
                }
            };
        }

        db.LeaveRequests.AddRange(
            Leave(juan, vacation, 13, 15, "Family out-of-town trip booked months ago.", RequestStatus.Pending),
            Leave(ana, vacation, 6, 8, "Attending my sister's wedding in Cebu.", RequestStatus.Pending),
            Leave(paolo, vacation, 20, 24, "Year-end holiday with family.", RequestStatus.Pending),
            Leave(rico, sick, -8, -7, "Fever and flu symptoms; medical certificate attached.", RequestStatus.Approved, maria),
            Leave(liza, sick, -22, -20, "Dental surgery and recovery period.", RequestStatus.Approved, carlo),
            Leave(grace, emergency, -43, -43, "Flooded home; needed to relocate family.", RequestStatus.Approved, mark),
            Leave(elena, vacation, -29, -25, "Pre-booked vacation with relatives.", RequestStatus.Approved, admin),
            Leave(mark, unpaid, -15, -15, "Personal matters that need attention.", RequestStatus.Approved, admin),
            Leave(bianca, parental, -92, -63, "Maternity leave as certified by my physician.", RequestStatus.Approved, admin),
            Leave(carlo, sick, -1, -1, "Migraine", RequestStatus.Rejected, admin)
        );

        db.OvertimeRequests.AddRange(
            new OvertimeRequest { EmployeeId = juan.Id, Date = today.AddDays(-4), Hours = 4, Reason = "Release the client portal before the weekend cut-off.", Status = RequestStatus.Approved, FiledAt = today.AddDays(-5), ReviewedById = maria.Id, ReviewedAt = today.AddDays(-5), ReviewRemarks = "Approved for the release." },
            new OvertimeRequest { EmployeeId = rico.Id, Date = today, Hours = 2, Reason = "Regression testing for the payroll hotfix.", Status = RequestStatus.Pending, FiledAt = today.AddHours(8) },
            new OvertimeRequest { EmployeeId = carlo.Id, Date = today.AddDays(-17), Hours = 3, Reason = "Month-end financial closing and reconciliation.", Status = RequestStatus.Approved, FiledAt = today.AddDays(-18), ReviewedById = admin.Id, ReviewedAt = today.AddDays(-18), ReviewRemarks = "Approved, month-end closing." },
            new OvertimeRequest { EmployeeId = mark.Id, Date = today.AddDays(3), Hours = 6, Reason = "Warehouse inventory count for the holiday season.", Status = RequestStatus.Pending, FiledAt = today.AddDays(-1) },
            new OvertimeRequest { EmployeeId = ana.Id, Date = today.AddDays(-24), Hours = 8, Reason = "Processing backlog of employee 201 files.", Status = RequestStatus.Rejected, FiledAt = today.AddDays(-25), ReviewedById = admin.Id, ReviewedAt = today.AddDays(-25), ReviewRemarks = "Rejected; overtime was not pre-approved." }
        );

        db.UndertimeRequests.AddRange(
            new UndertimeRequest { EmployeeId = grace.Id, Date = today, FromTime = new TimeSpan(16, 0, 0), ToTime = new TimeSpan(17, 0, 0), Hours = 1, Reason = "Parent-teacher meeting at my child's school.", Status = RequestStatus.Pending, FiledAt = today.AddHours(7) },
            new UndertimeRequest { EmployeeId = liza.Id, Date = today.AddDays(-11), FromTime = new TimeSpan(15, 30, 0), ToTime = new TimeSpan(17, 0, 0), Hours = 1.5m, Reason = "Bank errand for a time-sensitive transaction.", Status = RequestStatus.Approved, FiledAt = today.AddDays(-12), ReviewedById = carlo.Id, ReviewedAt = today.AddDays(-12), ReviewRemarks = "Approved; offset against overtime." },
            new UndertimeRequest { EmployeeId = juan.Id, Date = today.AddDays(-6), FromTime = new TimeSpan(14, 0, 0), ToTime = new TimeSpan(17, 0, 0), Hours = 3, Reason = "Feeling unwell and needed to rest.", Status = RequestStatus.Rejected, FiledAt = today.AddDays(-6), ReviewedById = maria.Id, ReviewedAt = today.AddDays(-6), ReviewRemarks = "Please file a sick leave instead." }
        );

        await db.SaveChangesAsync();

        // Used credits are derived from approved leave so the dashboard stays
        // consistent with the seeded history.
        var approvedThisYear = await db.LeaveRequests
            .Where(r => r.Status == RequestStatus.Approved && r.StartDate.Year == today.Year)
            .ToListAsync();

        var balances = await db.LeaveBalances.ToListAsync();
        foreach (var group in approvedThisYear.GroupBy(r => new { r.EmployeeId, r.LeaveTypeId }))
        {
            var balance = balances.FirstOrDefault(b =>
                b.EmployeeId == group.Key.EmployeeId &&
                b.LeaveTypeId == group.Key.LeaveTypeId &&
                b.Year == today.Year);

            if (balance is not null)
            {
                balance.Used += group.Sum(r => r.Days);
            }
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Sample data seeded: {Employees} employees, {Requests} requests.",
            employees.Length, approvedThisYear.Count);
    }
}
