using HospitalIS.Application.DTOs.Dispensary;
using HospitalIS.Application.DTOs.Reports;
using HospitalIS.Application.Services.Dispensary;
using HospitalIS.Application.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace HospitalIS.WebApi.Controllers;
[Authorize(Roles = "Administrator")]
public class ReportsController(IDispensaryService dispensary) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, long? doctorId, long? diagnosisId, string? status, bool export = false)
    {
        Response.Headers["Cache-Control"] = "no-store";
        var report = new DispensaryReport { From = from, To = to, DoctorId = doctorId, DiagnosisId = diagnosisId, Status = status };
        if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)
            ModelState.AddModelError("", "Начало периода не может быть позже окончания.");
        if (!string.IsNullOrEmpty(status) && !DispensaryStatuses.All.Contains(status))
            ModelState.AddModelError("", "Недопустимый статус.");
        var service = new ReportService(dispensary);
        await service.LoadAsync(report, ModelState.IsValid);
        if (export && ModelState.IsValid)
            return File(service.ExportCsv(report), "text/csv; charset=utf-8", $"dispensary-{DateTime.Now:yyyy-MM-dd}.csv");
        return View(report);
    }
}
