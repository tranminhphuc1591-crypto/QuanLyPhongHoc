using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Data;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Services;

public interface IRoomService
{
    Task<List<Room>> GetFilteredRoomsAsync(RoomType? roomType, int? minCapacity, string? keyword);
    Task<List<Room>> GetAllRoomsWithEquipmentsAsync();
    Task<Room?> GetRoomByIdAsync(int id);
    Task<ServiceResult> CreateRoomAsync(Room room);
    Task<(ServiceResult Result, List<Booking> AffectedBookings)> UpdateRoomAsync(Room room);
    Task<ServiceResult> DeleteRoomAsync(int id);
    Task<ServiceResult> AddEquipmentAsync(Equipment equipment);
    Task<ServiceResult> UpdateEquipmentConditionAsync(int equipmentId, string? equipmentName, EquipmentCondition condition, int quantity);
    Task<ServiceResult> DeleteEquipmentAsync(int equipmentId);
}

/// <summary>
/// Dịch vụ quản lý Phòng học, Thiết bị và kiểm tra ảnh hưởng khi bảo trì.
/// </summary>
public class RoomService : IRoomService
{
    private readonly AppDbContext _context;

    public RoomService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Room>> GetFilteredRoomsAsync(RoomType? roomType, int? minCapacity, string? keyword)
    {
        var query = _context.Rooms
            .Include(r => r.Equipments)
            .Include(r => r.IncidentReports)
            .AsQueryable();

        if (roomType.HasValue)
            query = query.Where(r => r.RoomType == roomType.Value);

        if (minCapacity.HasValue && minCapacity.Value > 0)
            query = query.Where(r => r.Capacity >= minCapacity.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(r =>
                r.RoomCode.ToLower().Contains(kw) ||
                r.RoomName.ToLower().Contains(kw) ||
                r.Location.ToLower().Contains(kw) ||
                (r.InstalledSoftware != null && r.InstalledSoftware.ToLower().Contains(kw)));
        }

        return await query.OrderBy(r => r.RoomCode).ToListAsync();
    }

    public async Task<List<Room>> GetAllRoomsWithEquipmentsAsync()
        => await _context.Rooms
            .Include(r => r.Equipments)
            .Include(r => r.IncidentReports)
            .OrderBy(r => r.RoomCode)
            .ToListAsync();

    public async Task<Room?> GetRoomByIdAsync(int id)
        => await _context.Rooms.Include(r => r.Equipments).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<ServiceResult> CreateRoomAsync(Room room)
    {
        var normalizedCode = room.RoomCode.Trim().ToUpper();
        if (await _context.Rooms.AnyAsync(r => r.RoomCode == normalizedCode))
            return ServiceResult.Fail($"Mã phòng {normalizedCode} đã tồn tại.");

        room.RoomCode = normalizedCode;
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Thêm phòng học thành công.");
    }

    public async Task<(ServiceResult Result, List<Booking> AffectedBookings)> UpdateRoomAsync(Room room)
    {
        var existing = await _context.Rooms.FindAsync(room.Id);
        if (existing == null)
            return (ServiceResult.Fail("Không tìm thấy phòng học."), new List<Booking>());

        var normalizedCode = room.RoomCode.Trim().ToUpper();
        if (await _context.Rooms.AnyAsync(r => r.RoomCode == normalizedCode && r.Id != room.Id))
            return (ServiceResult.Fail($"Mã phòng {normalizedCode} đã được phòng khác sử dụng."), new List<Booking>());

        // Nếu chuyển phòng sang Bảo trì, tìm các lịch đã duyệt sắp tới bị ảnh hưởng để cảnh báo Admin
        var affected = new List<Booking>();
        if (room.Status == RoomStatus.BaoTri)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var nowTime = DateTime.Now.TimeOfDay;
            affected = await _context.Bookings
                .Where(b => b.RoomId == room.Id &&
                            b.Status == BookingStatus.Approved &&
                            (b.BookingDate > today || (b.BookingDate == today && b.EndTime > nowTime)))
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .ToListAsync();
        }

        existing.RoomCode = normalizedCode;
        existing.RoomName = room.RoomName.Trim();
        existing.RoomType = room.RoomType;
        existing.Capacity = room.Capacity;
        existing.Location = room.Location.Trim();
        existing.InstalledSoftware = room.InstalledSoftware?.Trim();
        existing.Status = room.Status;

        await _context.SaveChangesAsync();

        var msg = affected.Count > 0
            ? $"Đã cập nhật phòng sang trạng thái Bảo trì. Cảnh báo: có {affected.Count} lịch đã duyệt sắp tới bị ảnh hưởng!"
            : "Cập nhật thông tin phòng thành công.";

        return (ServiceResult.Ok(msg), affected);
    }

    public async Task<ServiceResult> DeleteRoomAsync(int id)
    {
        var room = await _context.Rooms
            .Include(r => r.Bookings)
            .Include(r => r.Equipments)
            .Include(r => r.IncidentReports)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (room == null)
            return ServiceResult.Fail("Không tìm thấy phòng học.");

        if (room.Bookings.Any() || room.Equipments.Any() || room.IncidentReports.Any())
            return ServiceResult.Fail("Không thể xóa phòng đã có dữ liệu đặt phòng, thiết bị hoặc sự cố. Hãy chuyển trạng thái sang Bảo trì.");

        _context.Rooms.Remove(room);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đã xóa phòng học.");
    }

    public async Task<ServiceResult> AddEquipmentAsync(Equipment equipment)
    {
        equipment.LastCheckedAt = DateTime.Now;
        _context.Equipments.Add(equipment);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đã thêm thiết bị mới.");
    }

    public async Task<ServiceResult> UpdateEquipmentConditionAsync(int equipmentId, string? equipmentName, EquipmentCondition condition, int quantity)
    {
        var eq = await _context.Equipments.FindAsync(equipmentId);
        if (eq == null) return ServiceResult.Fail("Không tìm thấy thiết bị.");

        if (!string.IsNullOrWhiteSpace(equipmentName))
            eq.EquipmentName = equipmentName.Trim();
        eq.Condition = condition;
        eq.Quantity = Math.Max(1, quantity);
        eq.LastCheckedAt = DateTime.Now;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đã cập nhật thông tin thiết bị.");
    }

    public async Task<ServiceResult> DeleteEquipmentAsync(int equipmentId)
    {
        var eq = await _context.Equipments.FindAsync(equipmentId);
        if (eq == null) return ServiceResult.Fail("Không tìm thấy thiết bị.");

        _context.Equipments.Remove(eq);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đã xóa thiết bị.");
    }
}
