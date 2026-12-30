using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectWebAPI.DTOs;
using ProjectWebAPI.Models;
using ProjectWebAPI.Services;

namespace ProjectWebAPI.Controllers
{
    [ApiController]
    [Route("api/addresses")]
    [Authorize]
    public class AddressesController : ControllerBase
    {
        private readonly AddressService _addressService;

        public AddressesController(AddressService addressService)
        {
            _addressService = addressService;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet("my-addresses")]
        public async Task<IActionResult> GetMyAddresses()
        {
            var addresses = await _addressService.GetUserAddressesAsync(CurrentUserId);
            return Ok(addresses);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var address = await _addressService.GetAddressByIdAsync(id, CurrentUserId);
            if (address == null) return NotFound(new { message = "Address not found." });
            return Ok(address);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] AddressCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var model = new Address
            {
                FullName = dto.FullName ?? "",
                PhoneNumber = dto.PhoneNumber ?? "",
                FullAddress = dto.FullAddress,
                Landmark = dto.Landmark,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                City = dto.City,
                State = dto.State,
                PostalCode = dto.PostalCode,
                PinCode = dto.PostalCode,
                IsDefault = dto.IsDefault
            };

            var created = await _addressService.CreateAddressAsync(model, CurrentUserId);
            if (created == null)
            {
                return BadRequest(new { message = "Could not save address. Please ensure all coordinates and details are valid." });
            }

            return Ok(created);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] AddressCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var model = new Address
            {
                FullName = dto.FullName ?? "",
                PhoneNumber = dto.PhoneNumber ?? "",
                FullAddress = dto.FullAddress,
                Landmark = dto.Landmark,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                City = dto.City,
                State = dto.State,
                PostalCode = dto.PostalCode,
                PinCode = dto.PostalCode,
                IsDefault = dto.IsDefault
            };

            var updated = await _addressService.UpdateAddressAsync(id, model, CurrentUserId);
            if (updated == null)
            {
                return NotFound(new { message = "Address not found or unauthorized." });
            }

            return Ok(updated);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _addressService.DeleteAddressAsync(id, CurrentUserId);
            if (!success) return NotFound(new { message = "Address not found or unauthorized." });
            return Ok(new { message = "Address deleted successfully." });
        }

        [HttpPost("{id}/set-default")]
        public async Task<IActionResult> SetDefault(int id)
        {
            var success = await _addressService.SetDefaultAddressAsync(id, CurrentUserId);
            if (!success) return NotFound(new { message = "Address not found." });
            return Ok(new { message = "Default address updated." });
        }
    }
}
