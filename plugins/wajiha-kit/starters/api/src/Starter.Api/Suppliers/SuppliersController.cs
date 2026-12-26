using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Starter.Api.Http;
using Starter.Api.OpenApi;
using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Application.Suppliers;
using Starter.Domain;

namespace Starter.Api.Suppliers;

/// <summary>The reference endpoints: bind, call one use case, map the answer.</summary>
[ApiController]
[Route("v1/suppliers")]
[Tags("Suppliers")]
public sealed class SuppliersController(ISupplierQueries queries) : ControllerBase
{
    /// <summary>List suppliers</summary>
    [HttpGet(Name = "listSuppliers")]
    [Authorize(Policy = Permissions.SupplierRead)]
    public async Task<ActionResult<PageResult<SupplierResponse>>> List(
        [FromQuery] SupplierListQuery query, CancellationToken cancellationToken)
    {
        var page = await queries.ListAsync(query.ToFilter(), query.ToPageRequest(), cancellationToken);
        return page.Map(SupplierResponse.From);
    }

    /// <summary>Get one supplier</summary>
    /// <remarks>The <c>ETag</c> header is the record's version. Send it back in <c>If-Match</c> when saving.</remarks>
    [HttpGet("{id:guid}", Name = "getSupplier")]
    [Authorize(Policy = Permissions.SupplierRead)]
    [HasEntityTag]
    [FailsWith(404, ErrorCodes.SupplierNotFound)]
    public Task<SupplierResponse> Get(Guid id, CancellationToken cancellationToken) => ReadAsync(id, cancellationToken);

    /// <summary>Add a supplier</summary>
    [HttpPost(Name = "createSupplier")]
    [Authorize(Policy = Permissions.SupplierCreate)]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status201Created)]
    [HasEntityTag]
    [FailsWith(409, ErrorCodes.SupplierCodeTaken, "code")]
    public async Task<IActionResult> Create(
        SupplierRequest request, [FromServices] CreateSupplier create, CancellationToken cancellationToken)
    {
        var id = await create.HandleAsync(request.ToDetails(), request.IsActive, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, await ReadAsync(id, cancellationToken));
    }

    /// <summary>Replace a supplier</summary>
    /// <remarks>
    /// Every field is replaced: an optional one left out is cleared. With <c>If-Match</c>, a record someone changed in the
    /// meantime is refused with 412 and stays as it is. Without it the last save wins.
    /// </remarks>
    [HttpPut("{id:guid}", Name = "updateSupplier")]
    [Authorize(Policy = Permissions.SupplierUpdate)]
    [AcceptsIfMatch]
    [HasEntityTag]
    [FailsWith(404, ErrorCodes.SupplierNotFound)]
    [FailsWith(409, ErrorCodes.SupplierCodeTaken, "code")]
    [FailsWith(412, ErrorCodes.StaleVersion)]
    public async Task<SupplierResponse> Update(
        Guid id, SupplierRequest request, [FromServices] UpdateSupplier update, CancellationToken cancellationToken)
    {
        await update.HandleAsync(
            id, request.ToDetails(), request.IsActive, Request.ExpectedVersion(), cancellationToken);
        return await ReadAsync(id, cancellationToken);
    }

    /// <summary>Delete a supplier</summary>
    [HttpDelete("{id:guid}", Name = "deleteSupplier")]
    [Authorize(Policy = Permissions.SupplierDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [AcceptsIfMatch]
    [FailsWith(404, ErrorCodes.SupplierNotFound)]
    [FailsWith(412, ErrorCodes.StaleVersion)]
    public async Task<IActionResult> Delete(
        Guid id, [FromServices] DeleteSupplier delete, CancellationToken cancellationToken)
    {
        await delete.HandleAsync(id, Request.ExpectedVersion(), cancellationToken);
        return NoContent();
    }

    private async Task<SupplierResponse> ReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var view = await queries.GetAsync(id, cancellationToken);
        Response.SetEntityTag(view.Version);
        return SupplierResponse.From(view);
    }
}
