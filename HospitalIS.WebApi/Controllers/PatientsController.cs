using HospitalIS.Application.DTOs.Patients;
using HospitalIS.Application.Services.Patients;
using HospitalIS.WebApi.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalIS.WebApi.Controllers;

[Authorize(Roles = "Patient,Doctor,Administrator")]
public class PatientsController : Controller
{
    private readonly IPatientService _service;
    public PatientsController(IPatientService service) => _service = service;

    [Authorize(Roles = "Doctor,Administrator")]
    public async Task<IActionResult> Index() => View(await _service.GetAllAsync());

    [Authorize(Roles = "Patient")]
    public IActionResult Profile() => RedirectToAction(nameof(Details), new { id = User.UserId() });

    public async Task<IActionResult> Details(long id)
    {
        if (User.IsPatient() && id != User.UserId()) return Forbid();
        var p = await _service.GetByIdAsync(id);
        return p == null ? NotFound() : View(p);
    }

    [Authorize(Roles = "Administrator")]
    public IActionResult Create() => View();

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(CreatePatientDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        await _service.CreateAsync(dto);
        TempData["Success"] = "Пациент добавлен";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Edit(long id)
    {
        var p = await _service.GetByIdAsync(id);
        if (p == null) return NotFound();
        return View(new CreatePatientDto
        {
            LastName = p.LastName,
            FirstName = p.FirstName,
            MiddleName = p.MiddleName,
            BirthDate = p.BirthDate,
            PolicyNumber = p.PolicyNumber,
            Phone = p.Phone,
            Email = p.Email
        });
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Edit(long id, CreatePatientDto dto)
    {
        if (!ModelState.IsValid) return View(dto);
        try
        {
            await _service.UpdateAsync(id, dto);
            TempData["Success"] = "Данные пациента обновлены";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(dto);
        }
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteConfirm(long id)
    {
        var p = await _service.GetByIdAsync(id);
        return p == null ? NotFound() : View(p);
    }

    [HttpPost, ActionName("DeleteConfirm")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        await _service.DeleteAsync(id);
        TempData["Success"] = "Пациент удалён";
        return RedirectToAction(nameof(Index));
    }
}
