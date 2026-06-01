using CRM.Application.DTOs;
using CRM.Application.Mapping;
using CRM.Application.Models;
using CRM.Domain.Entities;
using CRM.Domain.Enums;

namespace CRM.Tests.Unit.Mapping;

/// <summary>
/// Verifies that Mapperly-generated mapping methods produce correct results.
/// Tests cover the Entity→Model and Model→DTO paths used in repositories and mutations.
/// </summary>
public class CrmMapperTests
{
    // ── Department ─────────────────────────────────────────────────────────────

    [Test]
    public void Department_ToModel_MapsScalarFields()
    {
        var entity = new Department { Id = 1, Name = "Sales" };
        var model  = entity.ToModel();

        model.Id.ShouldBe(1);
        model.Name.ShouldBe("Sales");
    }

    // ── Client ─────────────────────────────────────────────────────────────────

    [Test]
    public void Client_ToModel_MapsAllFields()
    {
        var entity = new Client
        {
            Id           = 10,
            Name         = "Acme Corp",
            Email        = "acme@example.com",
            Phone        = "+1-555-0001",
            Company      = "Acme Corporation",
            DepartmentId = 2,
        };

        var model = entity.ToModel();

        model.Id.ShouldBe(10);
        model.Name.ShouldBe("Acme Corp");
        model.Email.ShouldBe("acme@example.com");
        model.Phone.ShouldBe("+1-555-0001");
        model.Company.ShouldBe("Acme Corporation");
        model.DepartmentId.ShouldBe(2);
    }

    [Test]
    public void Client_ToModel_PreservesNullableFields()
    {
        var entity = new Client { Id = 11, Name = "X", Email = "x@x.com", DepartmentId = 1 };
        var model  = entity.ToModel();

        model.Phone.ShouldBeNull();
        model.Company.ShouldBeNull();
    }

    [Test]
    public void ClientModel_ToEntity_RoundTrip()
    {
        var model  = new ClientModel { Id = 5, Name = "Y", Email = "y@y.com", DepartmentId = 3 };
        var entity = model.ToEntity();

        entity.Id.ShouldBe(model.Id);
        entity.Name.ShouldBe(model.Name);
        entity.Email.ShouldBe(model.Email);
        entity.DepartmentId.ShouldBe(model.DepartmentId);
    }

    // ── Product ────────────────────────────────────────────────────────────────

    [Test]
    public void Product_ToModel_MapsAllFields()
    {
        var entity = new Product { Id = 5, Name = "CRM Pro", Sku = "CRM-001", OwnerClientId = 3 };
        var model  = entity.ToModel();

        model.Id.ShouldBe(5);
        model.Name.ShouldBe("CRM Pro");
        model.Sku.ShouldBe("CRM-001");
        model.OwnerClientId.ShouldBe(3);
    }

    // ── Employee ───────────────────────────────────────────────────────────────

    [Test]
    public void Employee_ToModel_MapsAllFields()
    {
        var entity = new Employee
        {
            Id           = 7,
            Name         = "Alice",
            Email        = "alice@crm.local",
            DepartmentId = 1,
            Role         = "Manager",
        };

        var model = entity.ToModel();

        model.Id.ShouldBe(7);
        model.Name.ShouldBe("Alice");
        model.Email.ShouldBe("alice@crm.local");
        model.DepartmentId.ShouldBe(1);
        model.Role.ShouldBe("Manager");
    }

    // ── SupportTicket ──────────────────────────────────────────────────────────

    [Test]
    public void SupportTicket_ToModel_MapsAllFields()
    {
        var entity = new SupportTicket
        {
            Id                   = 99,
            ClientId             = 2,
            ProductId            = 5,
            Subject              = "Login issue",
            Description          = "Cannot login",
            Status               = TicketStatus.InProgress,
            AssignedToEmployeeId = 3,
        };

        var model = entity.ToModel();

        model.Id.ShouldBe(99);
        model.ClientId.ShouldBe(2);
        model.ProductId.ShouldBe(5);
        model.Subject.ShouldBe("Login issue");
        model.Description.ShouldBe("Cannot login");
        model.Status.ShouldBe(TicketStatus.InProgress);
        model.AssignedToEmployeeId.ShouldBe(3);
    }

    [Test]
    public void SupportTicket_ToModel_PreservesNullables()
    {
        var entity = new SupportTicket
        {
            Id = 100, ClientId = 1, Subject = "Bug", Description = "A bug", Status = TicketStatus.Open,
        };

        var model = entity.ToModel();

        model.ProductId.ShouldBeNull();
        model.AssignedToEmployeeId.ShouldBeNull();
    }

    [Test]
    public void SupportTicketModel_ToDto_MapsAllFields()
    {
        var model = new SupportTicketModel
        {
            Id                   = 42,
            ClientId             = 3,
            ProductId            = 7,
            Subject              = "Crash",
            Description          = "App crashes",
            Status               = TicketStatus.Resolved,
            AssignedToEmployeeId = 5,
        };

        var dto = model.ToDto();

        dto.Id.ShouldBe(42);
        dto.ClientId.ShouldBe(3);
        dto.ProductId.ShouldBe(7);
        dto.Subject.ShouldBe("Crash");
        dto.Description.ShouldBe("App crashes");
        dto.Status.ShouldBe(TicketStatus.Resolved);
        dto.AssignedToEmployeeId.ShouldBe(5);
    }

    [Test]
    public void SupportTicketModel_ToEntity_RoundTrip()
    {
        var model = new SupportTicketModel
        {
            Id = 1, ClientId = 2, ProductId = 3,
            Subject = "S", Description = "D", Status = TicketStatus.Open,
        };

        var entity = model.ToEntity();

        entity.Id.ShouldBe(model.Id);
        entity.ClientId.ShouldBe(model.ClientId);
        entity.ProductId.ShouldBe(model.ProductId);
        entity.Subject.ShouldBe(model.Subject);
        entity.Description.ShouldBe(model.Description);
        entity.Status.ShouldBe(model.Status);
    }
}
