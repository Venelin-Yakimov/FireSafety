using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FireSafety.Api.Controllers;

/// <summary>Оферти към заявки — клиентът ги преглежда/приема, специалистът ги изпраща/оттегля.</summary>
[ApiController, Route("api/v1"), Authorize]
public sealed class OffersWorkflowController(OfferWorkflowService service) : ControllerBase
{
    [HttpGet("requests/{requestId:int}/offers")]
    [Authorize(Roles = AppRoles.Client + "," + AppRoles.Admin)]
    [ProducesResponseType<IReadOnlyList<BusinessOfferDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForRequest(int requestId) =>
        Ok(await service.GetForRequestAsync(requestId, User.GetUserId(), User.GetRole()));

    [HttpPost("requests/{requestId:int}/offers")]
    [Authorize(Roles = AppRoles.FireSpecialist)]
    [ProducesResponseType<BusinessOfferDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(int requestId, OfferCreateDto dto)
    {
        var offer = await service.CreateAsync(requestId, User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, offer);
    }

    [HttpPost("offers/{id:int}/withdraw")]
    [Authorize(Roles = AppRoles.FireSpecialist)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Withdraw(int id)
    {
        await service.WithdrawAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("offers/{id:int}/accept")]
    [Authorize(Roles = AppRoles.Client)]
    [ProducesResponseType<BusinessOfferDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(int id) => Ok(await service.AcceptAsync(id, User.GetUserId()));
}
