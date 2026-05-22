namespace APBD_Cw8_s32570.Repositories;
using APBD_Cw8_s32570.Data;
using APBD_Cw8_s32570.DTOs;
using APBD_Cw8_s32570.Models;
using Microsoft.EntityFrameworkCore;

public class PatientRepository : IPatientRepository
{
    private readonly HospitalContext _context;

    public PatientRepository(HospitalContext context)
    {
        _context = context;
    }

    public async Task<List<PatientGetDto>> GetPatientsAsync(string? search)
    {
        var query = _context.Patients.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, $"%{search}%") ||
                EF.Functions.Like(p.LastName, $"%{search}%"));
        }

        return await query
            .Select(p => new PatientGetDto
            {
                Pesel = p.Pesel,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Age = p.Age,
                Sex = p.Sex ? "Male" : "Female",

                Admissions = p.Admissions
                    .Select(a => new AdmissionGetDto
                    {
                        Id = a.Id,
                        AdmissionDate = a.AdmissionDate,
                        DischargeDate = a.DischargeDate,
                        Ward = new WardGetDto
                        {
                            Id = a.Ward.Id,
                            Name = a.Ward.Name,
                            Description = a.Ward.Description
                        }
                    })
                    .ToList(),

                BedAssignments = p.BedAssignments
                    .Select(ba => new BedAssignmentGetDto
                    {
                        Id = ba.Id,
                        From = ba.From,
                        To = ba.To,
                        Bed = new BedGetDto
                        {
                            Id = ba.Bed.Id,
                            BedType = new BedTypeGetDto
                            {
                                Id = ba.Bed.BedType.Id,
                                Name = ba.Bed.BedType.Name,
                                Description = ba.Bed.BedType.Description
                            },
                            Room = new RoomGetDto
                            {
                                Id = ba.Bed.Room.Id,
                                HasTv = ba.Bed.Room.HasTv,
                                Ward = new WardGetDto
                                {
                                    Id = ba.Bed.Room.Ward.Id,
                                    Name = ba.Bed.Room.Ward.Name,
                                    Description = ba.Bed.Room.Ward.Description
                                }
                            }
                        }
                    })
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<bool> PatientExistsAsync(string pesel)
    {
        return await _context.Patients.AnyAsync(p => p.Pesel == pesel);
    }

    public async Task<(bool Success, string? ErrorMessage, CreatedBedAssignmentDto? Assignment)> CreateBedAssignmentAsync(
        string pesel,
        CreateBedAssignmentDto dto)
    {
        var patientExists = await _context.Patients.AnyAsync(p => p.Pesel == pesel);

        if (!patientExists)
        {
            return (false, $"Patient with PESEL {pesel} does not exist.", null);
        }

        if (string.IsNullOrWhiteSpace(dto.BedType))
        {
            return (false, "Bed type is required.", null);
        }

        if (string.IsNullOrWhiteSpace(dto.Ward))
        {
            return (false, "Ward is required.", null);
        }

        if (dto.To.HasValue && dto.To <= dto.From)
        {
            return (false, "End date must be later than start date.", null);
        }

        var bedTypeExists = await _context.BedTypes
            .AnyAsync(bt => bt.Name == dto.BedType);

        if (!bedTypeExists)
        {
            return (false, $"Bed type '{dto.BedType}' does not exist.", null);
        }

        var wardExists = await _context.Wards
            .AnyAsync(w => w.Name == dto.Ward);

        if (!wardExists)
        {
            return (false, $"Ward '{dto.Ward}' does not exist.", null);
        }

        var requestedFrom = dto.From;
        var requestedTo = dto.To ?? DateTime.MaxValue;

        var availableBed = await _context.Beds
            .Where(b =>
                b.BedType.Name == dto.BedType &&
                b.Room.Ward.Name == dto.Ward)
            .Where(b => !b.BedAssignments.Any(ba =>
                ba.From < requestedTo &&
                (ba.To == null || ba.To > requestedFrom)))
            .FirstOrDefaultAsync();

        if (availableBed == null)
        {
            return (false, "No available bed of the requested type was found in the selected ward for the given time period.", null);
        }

        var assignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = availableBed.Id,
            From = dto.From,
            To = dto.To
        };

        _context.BedAssignments.Add(assignment);
        await _context.SaveChangesAsync();

        var result = new CreatedBedAssignmentDto
        {
            Id = assignment.Id,
            PatientPesel = assignment.PatientPesel,
            BedId = assignment.BedId,
            From = assignment.From,
            To = assignment.To
        };

        return (true, null, result);
    }
}