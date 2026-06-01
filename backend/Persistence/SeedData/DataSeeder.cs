using CRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

namespace CRM.Persistence.SeedData;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        // LINQ .Any() uses the query compiler which requires dynamic code — not supported in NativeAOT.
        // All writes use raw ADO.NET: EF change tracking (Add/Update/Remove + SaveChanges) triggers
        // EmptyShadowValuesFactory which is guarded by NativeAotHelpers.ThrowIfDynamicCode in EF 10.
        var conn = context.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await context.Database.OpenConnectionAsync();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM departments)";
            if ((bool)(await cmd.ExecuteScalarAsync())!)
                return;
        }

        // ── Departments ────────────────────────────────────────────────────────
        var deptNames = new[] { "Sales", "Support", "Engineering", "Finance", "Marketing" };
        var deptIds = new int[deptNames.Length];
        for (int i = 0; i < deptNames.Length; i++)
            deptIds[i] = await InsertOneAsync(conn,
                """INSERT INTO departments ("Name") VALUES (@name) RETURNING "Id" """,
                cmd => AddParam(cmd, "name", deptNames[i]));

        // ── Employees ──────────────────────────────────────────────────────────
        var empData = new (string Name, string Email, int DeptIdx, string Role)[]
        {
            ("Alice Johnson",   "alice@crm.local",    0, "Manager"),
            ("Bob Williams",    "bob@crm.local",      1, "Agent"),
            ("Carol Davis",     "carol@crm.local",    2, "Engineer"),
            ("David Martinez",  "david@crm.local",    3, "Analyst"),
            ("Eve Thompson",    "eve@crm.local",      4, "Coordinator"),
            ("Frank Anderson",  "frank@crm.local",    0, "Executive"),
            ("Grace Wilson",    "grace@crm.local",    1, "Agent"),
            ("Henry Moore",     "henry@crm.local",    2, "Lead"),
            ("Isabelle Taylor", "isabelle@crm.local", 3, "Accountant"),
            ("Jack Lee",        "jack@crm.local",     4, "Designer"),
        };
        var empIds = new int[empData.Length];
        for (int i = 0; i < empData.Length; i++)
        {
            var (name, email, deptIdx, role) = empData[i];
            empIds[i] = await InsertOneAsync(conn,
                """INSERT INTO employees ("Name", "Email", "DepartmentId", "Role") VALUES (@name, @email, @deptId, @role) RETURNING "Id" """,
                cmd =>
                {
                    AddParam(cmd, "name", name);
                    AddParam(cmd, "email", email);
                    AddParam(cmd, "deptId", deptIds[deptIdx]);
                    AddParam(cmd, "role", role);
                });
        }

        // ── Clients ────────────────────────────────────────────────────────────
        var clientData = new (string Name, string Email, string? Phone, string Company, int DeptIdx)[]
        {
            ("Acme Corp",           "contact@acme.example",      "+1-555-0101", "Acme Corporation",       0),
            ("Globex Industries",   "info@globex.example",       "+1-555-0202", "Globex Industries Ltd.", 1),
            ("Initech Solutions",   "sales@initech.example",     "+1-555-0303", "Initech Solutions Inc.", 2),
            ("Umbrella Corp",       "umbrella@example.com",      "+1-555-0404", "Umbrella Corporation",   0),
            ("Stark Industries",    "contact@stark.example",     "+1-555-0505", "Stark Industries",       3),
            ("Wayne Enterprises",   "bruce@wayne.example",       "+1-555-0606", "Wayne Enterprises",      4),
            ("Oscorp",              "info@oscorp.example",       null,          "Oscorp Technologies",    1),
            ("Pied Piper",          "richard@piedpiper.example", "+1-555-0808", "Pied Piper",             2),
            ("Hooli",               "contact@hooli.example",     "+1-555-0909", "Hooli Inc.",             3),
            ("Massive Dynamic",     "massive@dynamic.example",   null,          "Massive Dynamic LLC",    0),
            ("Vehement Capital",    "vc@vehement.example",       "+1-555-1010", "Vehement Capital",       4),
            ("Dunder Mifflin",      "office@dundermifflin.ex",   "+1-555-1111", "Dunder Mifflin Paper",   1),
            ("Sterling Cooper",     "don@sterlingcooper.ex",     "+1-555-1212", "Sterling Cooper",        4),
            ("Bluth Company",       "george@bluth.example",      null,          "The Bluth Company",      2),
            ("Los Pollos Hermanos", "gustavo@lph.example",       "+1-555-1414", "Los Pollos Hermanos",    0),
            ("Nakatomi Corp",       "nakatomi@example.com",      "+1-555-1515", "Nakatomi Corporation",   3),
            ("Cyberdyne Systems",   "miles@cyberdyne.example",   "+1-555-1616", "Cyberdyne Systems",      2),
            ("Tyrell Corp",         "eldon@tyrell.example",      "+1-555-1717", "Tyrell Corporation",     1),
            ("Weyland-Yutani",      "carter@wy.example",         null,          "Weyland-Yutani Corp",    4),
            ("Initech Plus",        "peter@initechplus.ex",      "+1-555-1919", "Initech Plus LLC",       3),
        };
        var clientIds = new int[clientData.Length];
        for (int i = 0; i < clientData.Length; i++)
        {
            var (name, email, phone, company, deptIdx) = clientData[i];
            clientIds[i] = await InsertOneAsync(conn,
                """INSERT INTO clients ("Name", "Email", "Phone", "Company", "DepartmentId") VALUES (@name, @email, @phone, @company, @deptId) RETURNING "Id" """,
                cmd =>
                {
                    AddParam(cmd, "name", name);
                    AddParam(cmd, "email", email);
                    AddParam(cmd, "phone", phone);
                    AddParam(cmd, "company", company);
                    AddParam(cmd, "deptId", deptIds[deptIdx]);
                });
        }

        // ── Products ───────────────────────────────────────────────────────────
        var productData = new (string Name, string Sku, int ClientIdx)[]
        {
            ("CRM Starter",      "CRM-001",  0),
            ("CRM Professional", "CRM-002",  1),
            ("CRM Enterprise",   "CRM-003",  2),
            ("Analytics Pro",    "ANL-001",  3),
            ("Analytics Basic",  "ANL-002",  0),
            ("Support Suite",    "SUP-001",  4),
            ("Support Lite",     "SUP-002",  5),
            ("Email Campaign",   "MKT-001",  6),
            ("Social Manager",   "MKT-002",  7),
            ("Invoice Manager",  "FIN-001",  8),
            ("Budget Planner",   "FIN-002",  9),
            ("HR Portal",        "HR-001",   10),
            ("Payroll Suite",    "HR-002",   11),
            ("Project Tracker",  "PM-001",   12),
            ("Agile Board",      "PM-002",   13),
            ("Data Warehouse",   "DW-001",   14),
            ("ETL Pipeline",     "DW-002",   15),
            ("API Gateway",      "API-001",  16),
            ("Auth Service",     "AUTH-001", 17),
            ("Notification Hub", "NTF-001",  18),
        };
        var productIds = new int[productData.Length];
        for (int i = 0; i < productData.Length; i++)
        {
            var (name, sku, clientIdx) = productData[i];
            productIds[i] = await InsertOneAsync(conn,
                """INSERT INTO products ("Name", "Sku", "OwnerClientId") VALUES (@name, @sku, @clientId) RETURNING "Id" """,
                cmd =>
                {
                    AddParam(cmd, "name", name);
                    AddParam(cmd, "sku", sku);
                    AddParam(cmd, "clientId", clientIds[clientIdx]);
                });
        }

        // ── Tickets ────────────────────────────────────────────────────────────
        var statuses = new[] { TicketStatus.Open, TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Closed };
        var rand = new Random(42);
        for (int i = 1; i <= 50; i++)
        {
            var clientIdx = rand.Next(0, clientIds.Length);
            var productIdx = rand.Next(0, productIds.Length);
            var empIdx = rand.Next(0, empIds.Length);
            int? productId = rand.Next(0, 5) < 4 ? productIds[productIdx] : null;
            int? empId = rand.Next(0, 3) < 2 ? empIds[empIdx] : null;
            var subject = $"Issue #{i}: {SampleSubjects[i % SampleSubjects.Length]}";
            var description = $"Detailed description for ticket {i}. The client reported an issue with {SampleSubjects[i % SampleSubjects.Length].ToLower()}.";

            await ExecuteAsync(conn,
                """INSERT INTO support_tickets ("ClientId", "ProductId", "Subject", "Description", "Status", "AssignedToEmployeeId") VALUES (@clientId, @productId, @subject, @description, @status, @empId) """,
                cmd =>
                {
                    AddParam(cmd, "clientId", clientIds[clientIdx]);
                    AddParam(cmd, "productId", productId);
                    AddParam(cmd, "subject", subject);
                    AddParam(cmd, "description", description);
                    AddParam(cmd, "status", (int)statuses[i % statuses.Length]);
                    AddParam(cmd, "empId", empId);
                });
        }
    }

    private static async Task<int> InsertOneAsync(DbConnection conn, string sql, Action<DbCommand> addParams)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        addParams(cmd);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(DbConnection conn, string sql, Action<DbCommand> addParams)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        addParams(cmd);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }

    private static readonly string[] SampleSubjects =
    [
        "Login failure after password reset",
        "Cannot export data to CSV",
        "Dashboard loading slowly",
        "Email notifications not sent",
        "API rate limit exceeded",
        "Integration with Slack broken",
        "Two-factor authentication bypass",
        "Report generation times out",
        "Missing data in analytics view",
        "Billing discrepancy on invoice",
    ];
}
