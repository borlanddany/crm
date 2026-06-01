using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using CRM.Domain.Enums;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;

namespace CRM.Api.Schema;

// ── Input types ────────────────────────────────────────────────────────────────

public record CreateTicketInput(
    int ClientId,
    int ProductId,
    string Subject,
    string Description,
    int? AssignedToEmployeeId = null);

public record UpdateTicketStatusInput(int Id, TicketStatus Status);

// ── Mutation type ──────────────────────────────────────────────────────────────

// Lambda resolvers bypass HotChocolate's reflection-based parameter inspection
// (ExtendedType.Members.FromMethod / ParameterInfoComparer), which uses
// MemberInfo.MetadataToken — unavailable in NativeAOT.
public sealed class MutationType : ObjectType
{
    protected override void Configure(IObjectTypeDescriptor descriptor)
    {
        descriptor.Name(OperationTypeNames.Mutation);

        descriptor.Field("createTicket")
            .Argument("input", a => a.Type<NonNullType<InputObjectType<CreateTicketInput>>>())
            .Type<ObjectType<SupportTicketDto>>()
            .Resolve(async ctx =>
            {
                var input = ctx.ArgumentValue<CreateTicketInput>("input");
                var repo  = ctx.Service<ITicketRepository>();
                var model = new SupportTicketModel
                {
                    ClientId             = input.ClientId,
                    ProductId            = input.ProductId,
                    Subject              = input.Subject,
                    Description          = input.Description,
                    Status               = TicketStatus.Open,
                    AssignedToEmployeeId = input.AssignedToEmployeeId,
                };
                var created = await repo.AddAsync(model, ctx.RequestAborted);
                return created.ToDto();
            })
            .Authorize();

        descriptor.Field("updateTicketStatus")
            .Argument("input", a => a.Type<NonNullType<InputObjectType<UpdateTicketStatusInput>>>())
            .Type<ObjectType<SupportTicketDto>>()
            .Resolve(async ctx =>
            {
                var input = ctx.ArgumentValue<UpdateTicketStatusInput>("input");
                var repo  = ctx.Service<ITicketRepository>();
                var ct    = ctx.RequestAborted;

                await repo.UpdateStatusAsync(input.Id, input.Status, ct);

                var model = await repo.GetByIdAsync(input.Id, ct)
                    ?? throw new GraphQLException(
                        ErrorBuilder.New()
                            .SetMessage($"Ticket with id {input.Id} was not found.")
                            .SetCode("TICKET_NOT_FOUND")
                            .Build());

                return model.ToDto();
            })
            .Authorize();
    }
}
