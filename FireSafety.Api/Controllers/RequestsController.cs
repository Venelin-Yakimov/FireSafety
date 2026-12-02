using FireSafety.Api.Infrastructure.Auth;
using FireSafety.Api.View.DTOs;
using FireSafety.Model.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FireSafety.Api.Controllers;

/// <summary>Заявки по пожарна безопасност с достъп според клиента, специалиста и администратора.</summary>
[ApiController, Route("api/v1/requests"), Authorize]
public sealed class RequestsController(RequestWorkflowService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RequestListItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll() => Ok(await service.GetListAsync(User.GetUserId(), User.GetRole()));

    [HttpGet("{id:int}")]
    [ProducesResponseType<RequestDetailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(int id) => Ok(await service.GetByIdAsync(id, User.GetUserId(), User.GetRole()));

    [HttpPost]
    [Authorize(Roles = AppRoles.Client)]
    [ProducesResponseType<RequestDetailsDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SafetyRequestCreateDto dto)
    {
        var result = await service.CreateAsync(User.GetUserId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = result.SafetyRequestId }, result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Client)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id, SafetyRequestCreateDto dto)
    {
        await service.UpdateAsync(id, User.GetUserId(), dto);
        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = AppRoles.Client)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(int id)
    {
        await service.CancelAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = AppRoles.FireSpecialist)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Complete(int id)
    {
        await service.CompleteAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPost("{id:int}/reviews")]
    [Authorize(Roles = AppRoles.Client)]
    [ProducesResponseType<ReviewDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AddReview(int id, ReviewCreateDto dto)
    {
        var review = await service.AddReviewAsync(id, User.GetUserId(), dto);
        return StatusCode(StatusCodes.Status201Created, review);
    }
}
