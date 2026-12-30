using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Services;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/returns")]
    [Authorize]
    public class ReturnsController : ControllerBase
    {
        private readonly ReturnService _returnService;

        public ReturnsController(ReturnService returnService)
        {
            _returnService = returnService;
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> RequestReturn([FromBody] ReturnCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            try
            {
                var result = await _returnService.SubmitReturnRequestAsync(userId, dto);
                if (result == null)
                {
                    return BadRequest(new { message = "Could not submit return request." });
                }
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("my")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> GetMyReturns()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var returns = await _returnService.GetMyReturnsAsync(userId);
            return Ok(returns);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllReturns()
        {
            var returns = await _returnService.GetAllReturnsAsync();
            return Ok(returns);
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateReturnStatus(int id, [FromBody] ReturnStatusUpdateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _returnService.UpdateReturnStatusAsync(id, dto.Status, dto.AdminNote);
            if (!result)
            {
                return NotFound(new { message = "Return request not found." });
            }

            return Ok(new { message = "Return status updated successfully." });
        }
    }
}
