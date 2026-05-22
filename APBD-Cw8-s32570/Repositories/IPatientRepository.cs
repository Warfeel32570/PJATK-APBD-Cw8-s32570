namespace APBD_Cw8_s32570.Repositories;
using APBD_Cw8_s32570.DTOs;

public interface IPatientRepository
{
    Task<List<PatientGetDto>> GetPatientsAsync(string? search);

    Task<bool> PatientExistsAsync(string pesel);

    Task<(bool Success, string? ErrorMessage, CreatedBedAssignmentDto? Assignment)> CreateBedAssignmentAsync(
        string pesel,
        CreateBedAssignmentDto dto);
}