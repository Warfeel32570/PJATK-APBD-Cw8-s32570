namespace APBD_Cw8_s32570.DTOs;

public class RoomGetDto
{
    public string Id { get; set; } = null!;
    public bool HasTv { get; set; }

    public WardGetDto Ward { get; set; } = null!;
}
