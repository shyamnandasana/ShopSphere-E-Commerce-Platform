using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using ProjectMVC.Models;
using ProjectMVC.Services;

namespace ProjectMVC.Controllers
{
    public class AddressController : Controller
    {
        private readonly ApiService _apiService;
        private readonly IConfiguration _configuration;

        public AddressController(ApiService apiService, IConfiguration configuration)
        {
            _apiService = apiService;
            _configuration = configuration;
        }

        private bool IsUserAuthenticated()
        {
            var token = HttpContext.Session.GetString("JWToken");
            return !string.IsNullOrEmpty(token) || (User.Identity?.IsAuthenticated == true);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account", new { returnUrl = "/Address" });

            var response = await _apiService.GetAsync<List<AddressViewModel>>("addresses/my-addresses");
            return View(response.Data ?? new List<AddressViewModel>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account", new { returnUrl = "/Address/Create" });

            ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];
            var model = new AddressCreateViewModel
            {
                FullName = HttpContext.Session.GetString("UserFullName"),
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AddressCreateViewModel model)
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account");

            ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];

            if (model.Latitude == 0 || model.Longitude == 0)
            {
                ModelState.AddModelError("", "Please search or drag the pin to set your exact location coordinates on the map.");
            }

            if (!ModelState.IsValid) return View(model);

            var payload = new
            {
                FullName = model.FullName ?? HttpContext.Session.GetString("UserFullName") ?? "Customer",
                PhoneNumber = model.PhoneNumber ?? "",
                FullAddress = model.FullAddress,
                Landmark = model.Landmark,
                Latitude = model.Latitude,
                Longitude = model.Longitude,
                City = model.City,
                State = model.State,
                PostalCode = model.PostalCode,
                PinCode = model.PostalCode,
                IsDefault = model.IsDefault
            };

            var response = await _apiService.PostAsync<object, AddressViewModel>("addresses", payload);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "New delivery address added successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", response.ErrorMessage ?? "Failed to save address.");
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account");

            ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];
            var response = await _apiService.GetAsync<AddressViewModel>($"addresses/{id}");
            if (!response.IsSuccess || response.Data == null) return NotFound();

            var model = new AddressCreateViewModel
            {
                AddressId = response.Data.AddressId,
                FullName = response.Data.FullName,
                PhoneNumber = response.Data.PhoneNumber,
                FullAddress = response.Data.FullAddress,
                Landmark = response.Data.Landmark,
                Latitude = response.Data.Latitude,
                Longitude = response.Data.Longitude,
                City = response.Data.City,
                State = response.Data.State,
                PostalCode = response.Data.PostalCode,
                IsDefault = response.Data.IsDefault
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AddressCreateViewModel model)
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account");

            ViewBag.GoogleMapsApiKey = _configuration["GoogleMaps:ApiKey"];

            if (model.Latitude == 0 || model.Longitude == 0)
            {
                ModelState.AddModelError("", "Please pin a valid location on the map.");
            }

            if (!ModelState.IsValid) return View(model);

            var payload = new
            {
                AddressId = model.AddressId,
                FullName = model.FullName ?? "",
                PhoneNumber = model.PhoneNumber ?? "",
                FullAddress = model.FullAddress,
                Landmark = model.Landmark,
                Latitude = model.Latitude,
                Longitude = model.Longitude,
                City = model.City,
                State = model.State,
                PostalCode = model.PostalCode,
                PinCode = model.PostalCode,
                IsDefault = model.IsDefault
            };

            var response = await _apiService.PutAsync<object, AddressViewModel>($"addresses/{model.AddressId}", payload);
            if (response.IsSuccess)
            {
                TempData["SuccessMessage"] = "Address updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", response.ErrorMessage ?? "Failed to update address.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account");

            await _apiService.DeleteAsync<string>($"addresses/{id}");
            TempData["SuccessMessage"] = "Address removed.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(int id)
        {
            if (!IsUserAuthenticated()) return RedirectToAction("Login", "Account");

            await _apiService.PostAsync<object, string>($"addresses/{id}/set-default", new { });
            TempData["SuccessMessage"] = "Default delivery address updated.";
            return RedirectToAction(nameof(Index));
        }
    }
}
