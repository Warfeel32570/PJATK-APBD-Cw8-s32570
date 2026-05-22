namespace APBD_Cw8_s32570.Controllers;
using APBD_Cw8_s32570.DTOs;
using APBD_Cw8_s32570.Repositories;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/patients")]
public class PatientsController : ControllerBase
{
    private readonly IPatientRepository _patientRepository;

    public PatientsController(IPatientRepository patientRepository)
    {
        _patientRepository = patientRepository;
    }

    [HttpGet]
    public async Task<IActionResult> GetPatients([FromQuery] string? search)
    {
        var patients = await _patientRepository.GetPatientsAsync(search);

        return Ok(patients);
    }

    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> CreateBedAssignment(
        string pesel,
        [FromBody] CreateBedAssignmentDto dto)
    {
        var result = await _patientRepository.CreateBedAssignmentAsync(pesel, dto);

        if (!result.Success)
        {
            if (result.ErrorMessage != null &&
                (result.ErrorMessage.Contains("does not exist") ||
                 result.ErrorMessage.Contains("No available bed")))
            {
                return NotFound(new
                {
                    message = result.ErrorMessage
                });
            }

            return BadRequest(new
            {
                message = result.ErrorMessage
            });
        }

        return Created(
            $"/api/patients/{pesel}/bedassignments/{result.Assignment!.Id}",
            result.Assignment);
    }
}