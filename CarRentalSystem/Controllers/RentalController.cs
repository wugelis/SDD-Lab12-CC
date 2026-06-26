using System.Security.Claims;
using CarRentalSystem.Application.Rentals;
using CarRentalSystem.Application.Rentals.Commands;
using CarRentalSystem.Application.Rentals.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRentalSystem.Controllers;

public class RentalController(RentalService rentalService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vehicles = await rentalService.GetAvailableVehiclesAsync(new GetAvailableVehiclesQuery());
        return View(vehicles);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Book(int vehicleId)
    {
        var vehicle = await rentalService.GetVehicleByIdAsync(vehicleId);
        if (vehicle is null)
            return NotFound();

        ViewBag.Vehicle = vehicle;
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(CreateReservationCommand command)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        command.CustomerId = customerId;

        var vehicle = await rentalService.GetVehicleByIdAsync(command.VehicleId);
        if (vehicle is null)
            return NotFound();

        ViewBag.Vehicle = vehicle;

        if (command.EndDate <= command.StartDate)
        {
            ModelState.AddModelError(string.Empty, "結束日期必須晚於開始日期。");
            return View(command);
        }

        try
        {
            await rentalService.CreateReservationAsync(command);
            TempData["Success"] = "租車預約成功！";
            return RedirectToAction(nameof(History));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return View(command);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> History()
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var reservations = await rentalService.GetHistoryAsync(
            new GetReservationHistoryQuery { CustomerId = customerId });

        var vehicles = await rentalService.GetAvailableVehiclesAsync(new GetAvailableVehiclesQuery());
        ViewBag.Vehicles = vehicles.ToDictionary(v => v.Id);

        return View(reservations);
    }
}
