using CRM.Application.DTOs;
using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace CRM.Api.Schema.Types;

public sealed class ProductType : ObjectType<ProductDto>
{
    protected override void Configure(IObjectTypeDescriptor<ProductDto> descriptor)
    {
        descriptor.Field("ownerClient")
            .Type<ObjectType<ClientDto>>()
            .Resolve(async ctx =>
            {
                var clientId = ctx.Parent<ProductDto>().OwnerClientId;
                var repo = ctx.Service<IClientRepository>();
                return await repo.GetAll()
                    .Where(c => c.Id == clientId)
                    .ProjectToClientDtos()
                    .FirstOrDefaultAsync(ctx.RequestAborted);
            });

        descriptor.Field("tickets")
            .Type<ListType<ObjectType<SupportTicketDto>>>()
            .Resolve(async ctx =>
            {
                var productId = ctx.Parent<ProductDto>().Id;
                var repo = ctx.Service<ITicketRepository>();
                return await repo.GetAll()
                    .Where(t => t.ProductId == productId)
                    .ProjectToTicketDtos()
                    .ToListAsync(ctx.RequestAborted);
            });
    }
}
