using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Data;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Services;

public interface IIncidentService
{
    Task<List<IncidentReport>> GetAllIncidentsAsync(IncidentStatus? status = null);
    Task<List<IncidentReport>> GetOpenIncidentsByRoomAsync(int roomId);
    Task<ServiceResult> CreatePublicReportAsync(PublicIncidentCreateVm vm);
    Task<ServiceResult> UpdateStatusAsync(int id, IncidentStatus status);
}

/// <summary>
/// Dịch vụ tiếp nhận báo hỏng thiết bị và tự động đồng bộ trạng thái Phòng/Thiết bị khi xử lý xong.
/// </summary>
public class IncidentService : IIncidentService
{
    private readonly AppDbContext _context;

    public IncidentService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<IncidentReport>> GetAllIncidentsAsync(IncidentStatus? status = null)
    {
        var query = _context.IncidentReports.Include(i => i.Room).AsQueryable();
        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        return await query.OrderByDescending(i => i.ReportedAt).ToListAsync();
    }

    public async Task<List<IncidentReport>> GetOpenIncidentsByRoomAsync(int roomId)
        => await _context.IncidentReports
            .Where(i => i.RoomId == roomId && i.Status != IncidentStatus.DaSua)
            .OrderByDescending(i => i.ReportedAt)
            .ToListAsync();

    public async Task<ServiceResult> CreatePublicReportAsync(PublicIncidentCreateVm vm)
    {
        var room = await _context.Rooms.FindAsync(vm.RoomId);
        if (room == null) return ServiceResult.Fail("Không tìm thấy phòng học.");

        var report = new IncidentReport
        {
            RoomId = vm.RoomId,
            ReporterName = vm.ReporterName.Trim(),
            Description = vm.Description.Trim(),
            Severity = vm.Severity,
            Status = IncidentStatus.Moi,
            ReportedAt = DateTime.Now
        };

        _context.IncidentReports.Add(report);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok($"Đã gửi báo hỏng thiết bị phòng {room.RoomCode}. Quản trị viên sẽ tiếp nhận xử lý.");
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, IncidentStatus status)
    {
        var report = await _context.IncidentReports
            .Include(i => i.Room)
                .ThenInclude(r => r.Equipments)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (report == null) return ServiceResult.Fail("Không tìm thấy phiếu sự cố.");

        report.Status = status;
        report.ResolvedAt = status == IncidentStatus.DaSua ? DateTime.Now : null;

        var extraNote = string.Empty;

        // Khi sự cố mức Cao đang xử lý -> tự động đưa phòng vào trạng thái Bảo trì
        if (status == IncidentStatus.DangXuLy && report.Severity == IncidentSeverity.Cao && report.Room.Status != RoomStatus.BaoTri)
        {
            report.Room.Status = RoomStatus.BaoTri;
            extraNote = $" Đã tự động chuyển phòng {report.Room.RoomCode} sang trạng thái Đang bảo trì.";
        }
        else if (status == IncidentStatus.DaSua)
        {
            var hasOtherOpenIncidents = await _context.IncidentReports.AnyAsync(i =>
                i.Id != id &&
                i.RoomId == report.RoomId &&
                i.Status != IncidentStatus.DaSua);

            if (!hasOtherOpenIncidents)
            {
                if (report.Room.Status == RoomStatus.BaoTri)
                {
                    report.Room.Status = RoomStatus.SanSang;
                    extraNote += $" Phòng {report.Room.RoomCode} đã chuyển lại trạng thái Sẵn sàng.";
                }

                var fixedEqCount = 0;
                foreach (var eq in report.Room.Equipments.Where(e => e.Condition != EquipmentCondition.Tot))
                {
                    eq.Condition = EquipmentCondition.Tot;
                    eq.LastCheckedAt = DateTime.Now;
                    fixedEqCount++;
                }

                if (fixedEqCount > 0)
                    extraNote += $" Đã cập nhật {fixedEqCount} thiết bị về tình trạng Tốt.";
            }
        }

        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đã cập nhật trạng thái xử lý sự cố." + extraNote);
    }
}
