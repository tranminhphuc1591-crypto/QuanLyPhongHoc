using System.Data;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Data;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Services;

public interface IBookingService
{
    Task<List<Booking>> GetBookingsAsync(BookingStatus? status = null, int? roomId = null, DateOnly? fromDate = null, DateOnly? toDate = null);
    Task<List<Booking>> GetCalendarBookingsAsync(DateOnly start, DateOnly end, int? roomId);
    Task<(bool IsAvailable, string Message)> CheckAvailabilityAsync(int roomId, DateOnly date, TimeSpan startTime, TimeSpan endTime);
    Task<ServiceResult> CreatePublicBookingAsync(PublicBookingCreateVm vm);
    Task<BookingLookupVm> LookupBookingAsync(string? bookingCode, string? email);
    Task<ServiceResult> CancelByUserAsync(string bookingCode, string email);
    Task<ServiceResult> ApproveBookingAsync(int bookingId, string? adminNote);
    Task<ServiceResult> RejectBookingAsync(int bookingId, string? adminNote);
    Task<ServiceResult> CreateRecurringBookingsAsync(RecurringBookingVm vm);
    Task<byte[]> ExportBookingsCsvAsync(DateOnly? fromDate, DateOnly? toDate, int? roomId);
    Task<DashboardVm> GetDashboardStatsAsync();
}

/// <summary>
/// Dịch vụ xử lý nghiệp vụ Đặt phòng, Chống trùng lịch, Duyệt Transaction, Lịch lặp và Thống kê.
/// </summary>
public class BookingService : IBookingService
{
    private readonly AppDbContext _context;

    public BookingService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Kiểm tra hai khoảng thời gian có giao nhau (trùng giờ) hay không.</summary>
    public static bool HasOverlap(TimeSpan startA, TimeSpan endA, TimeSpan startB, TimeSpan endB)
        => startA < endB && endA > startB;

    public async Task<List<Booking>> GetBookingsAsync(BookingStatus? status = null, int? roomId = null, DateOnly? fromDate = null, DateOnly? toDate = null)
    {
        var query = _context.Bookings.Include(b => b.Room).AsQueryable();

        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);
        if (roomId.HasValue)
            query = query.Where(b => b.RoomId == roomId.Value);
        if (fromDate.HasValue)
            query = query.Where(b => b.BookingDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(b => b.BookingDate <= toDate.Value);

        return await query
            .OrderByDescending(b => b.Id)
            .ToListAsync();
    }

    public async Task<List<Booking>> GetCalendarBookingsAsync(DateOnly start, DateOnly end, int? roomId)
    {
        var query = _context.Bookings
            .Include(b => b.Room)
            .Where(b => b.BookingDate >= start && b.BookingDate <= end &&
                        (b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending));

        if (roomId.HasValue)
            query = query.Where(b => b.RoomId == roomId.Value);

        return await query.ToListAsync();
    }

    public async Task<(bool IsAvailable, string Message)> CheckAvailabilityAsync(int roomId, DateOnly date, TimeSpan startTime, TimeSpan endTime)
    {
        if (endTime <= startTime)
            return (false, "Giờ kết thúc phải lớn hơn giờ bắt đầu.");

        if (date < DateOnly.FromDateTime(DateTime.Today))
            return (false, "Không thể đặt lịch cho ngày trong quá khứ.");

        var room = await _context.Rooms.FindAsync(roomId);
        if (room == null)
            return (false, "Không tìm thấy phòng học.");

        if (room.Status == RoomStatus.BaoTri)
            return (false, $"Phòng {room.RoomCode} đang bảo trì, tạm ngưng tiếp nhận đặt lịch.");

        var approvedConflicts = await _context.Bookings
            .Where(b => b.RoomId == roomId && b.BookingDate == date && b.Status == BookingStatus.Approved)
            .ToListAsync();

        var conflict = approvedConflicts.FirstOrDefault(b => HasOverlap(startTime, endTime, b.StartTime, b.EndTime));
        if (conflict != null)
            return (false, $"Trùng lịch đã duyệt: {conflict.BookingCode} ({conflict.StartTime:hh\\:mm} - {conflict.EndTime:hh\\:mm}).");

        return (true, "Phòng trống trong khung giờ này.");
    }

    public async Task<ServiceResult> CreatePublicBookingAsync(PublicBookingCreateVm vm)
    {
        var bookingStartDateTime = vm.BookingDate.ToDateTime(TimeOnly.FromTimeSpan(vm.StartTime));
        if (bookingStartDateTime < DateTime.Now)
            return ServiceResult.Fail("Không thể đặt phòng cho thời điểm trong quá khứ.");

        var (isAvailable, message) = await CheckAvailabilityAsync(vm.RoomId, vm.BookingDate, vm.StartTime, vm.EndTime);
        if (!isAvailable)
            return ServiceResult.Fail(message);

        var code = await GenerateUniqueBookingCodeAsync();
        var booking = new Booking
        {
            BookingCode = code,
            RoomId = vm.RoomId,
            RequesterName = vm.RequesterName.Trim(),
            RequesterEmail = vm.RequesterEmail.Trim(),
            DepartmentOrClass = vm.DepartmentOrClass.Trim(),
            Purpose = vm.Purpose.Trim(),
            BookingDate = vm.BookingDate,
            StartTime = vm.StartTime,
            EndTime = vm.EndTime,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.Now
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok($"Gửi yêu cầu đặt phòng thành công! Mã phiếu của bạn là {code}.", new { bookingCode = code });
    }

    public async Task<BookingLookupVm> LookupBookingAsync(string? bookingCode, string? email)
    {
        var code = bookingCode?.Trim().ToUpper();
        var mail = email?.Trim().ToLower();

        if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(mail))
        {
            return new BookingLookupVm
            {
                Message = "Vui lòng nhập Mã phiếu hoặc Email đã đăng ký để tra cứu."
            };
        }

        var query = _context.Bookings.Include(b => b.Room).AsQueryable();

        if (!string.IsNullOrWhiteSpace(code))
            query = query.Where(b => b.BookingCode == code);
        if (!string.IsNullOrWhiteSpace(mail))
            query = query.Where(b => b.RequesterEmail.ToLower() == mail);

        var list = await query
            .OrderByDescending(b => b.BookingDate)
            .ThenByDescending(b => b.StartTime)
            .ToListAsync();

        if (list.Count == 0)
        {
            return new BookingLookupVm
            {
                BookingCode = bookingCode,
                RequesterEmail = email,
                Message = "Không tìm thấy phiếu đặt phòng nào phù hợp."
            };
        }

        if (list.Count == 1)
        {
            var booking = list[0];
            var startDateTime = booking.BookingDate.ToDateTime(TimeOnly.FromTimeSpan(booking.StartTime));
            var canCancel = (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Approved) &&
                            startDateTime >= DateTime.Now.AddHours(2);

            return new BookingLookupVm
            {
                BookingCode = booking.BookingCode,
                RequesterEmail = booking.RequesterEmail,
                Booking = booking,
                CanCancel = canCancel
            };
        }

        return new BookingLookupVm
        {
            BookingCode = bookingCode,
            RequesterEmail = email,
            Results = list
        };
    }

    public async Task<ServiceResult> CancelByUserAsync(string bookingCode, string email)
    {
        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b =>
                b.BookingCode == bookingCode.Trim().ToUpper() &&
                b.RequesterEmail.ToLower() == email.Trim().ToLower());

        if (booking == null)
            return ServiceResult.Fail("Không tìm thấy phiếu đặt phòng.");

        if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Approved)
            return ServiceResult.Fail("Phiếu này đã ở trạng thái không thể hủy.");

        var startDateTime = booking.BookingDate.ToDateTime(TimeOnly.FromTimeSpan(booking.StartTime));
        if (startDateTime < DateTime.Now.AddHours(2))
            return ServiceResult.Fail("Chỉ được phép tự hủy lịch trước giờ bắt đầu tối thiểu 2 tiếng.");

        booking.Status = BookingStatus.Cancelled;
        booking.AdminNote = "Người đăng ký tự hủy qua cổng tra cứu.";
        await _context.SaveChangesAsync();

        return ServiceResult.Ok($"Đã hủy phiếu {booking.BookingCode} thành công.");
    }

    /// <summary>Duyệt phiếu đặt phòng trong Transaction (chống race condition và tự động từ chối phiếu chờ trùng giờ).</summary>
    public async Task<ServiceResult> ApproveBookingAsync(int bookingId, string? adminNote)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var booking = await _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
                return ServiceResult.Fail("Không tìm thấy phiếu đặt phòng.");

            if (booking.Status != BookingStatus.Pending)
                return ServiceResult.Fail("Chỉ có thể duyệt phiếu đang ở trạng thái Chờ duyệt.");

            if (booking.Room.Status == RoomStatus.BaoTri)
                return ServiceResult.Fail($"Phòng {booking.Room.RoomCode} đang bảo trì, không thể duyệt.");

            var approvedSameDay = await _context.Bookings
                .Where(b => b.Id != bookingId &&
                            b.RoomId == booking.RoomId &&
                            b.BookingDate == booking.BookingDate &&
                            b.Status == BookingStatus.Approved)
                .ToListAsync();

            var conflict = approvedSameDay.FirstOrDefault(b =>
                HasOverlap(booking.StartTime, booking.EndTime, b.StartTime, b.EndTime));

            if (conflict != null)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(
                    $"Không thể duyệt! Đã trùng giờ với phiếu {conflict.BookingCode} ({conflict.StartTime:hh\\:mm}-{conflict.EndTime:hh\\:mm}).");
            }

            booking.Status = BookingStatus.Approved;
            if (!string.IsNullOrWhiteSpace(adminNote))
                booking.AdminNote = adminNote.Trim();

            var pendingSameDay = await _context.Bookings
                .Where(b => b.Id != bookingId &&
                            b.RoomId == booking.RoomId &&
                            b.BookingDate == booking.BookingDate &&
                            b.Status == BookingStatus.Pending)
                .ToListAsync();

            var autoRejectedCount = 0;
            foreach (var p in pendingSameDay.Where(p => HasOverlap(booking.StartTime, booking.EndTime, p.StartTime, p.EndTime)))
            {
                p.Status = BookingStatus.Rejected;
                p.AdminNote = $"Tự động từ chối do trùng khung giờ với phiếu đã duyệt {booking.BookingCode}.";
                autoRejectedCount++;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var msg = autoRejectedCount > 0
                ? $"Đã duyệt phiếu {booking.BookingCode}. Đã tự động từ chối {autoRejectedCount} phiếu chờ khác bị trùng giờ."
                : $"Đã duyệt phiếu {booking.BookingCode} thành công.";

            return ServiceResult.Ok(msg);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail("Xung đột dữ liệu đồng thời (Concurrency). Vui lòng tải lại trang và thử lại.");
        }
    }

    public async Task<ServiceResult> RejectBookingAsync(int bookingId, string? adminNote)
    {
        var booking = await _context.Bookings.FindAsync(bookingId);
        if (booking == null) return ServiceResult.Fail("Không tìm thấy phiếu đặt phòng.");

        if (booking.Status != BookingStatus.Pending)
            return ServiceResult.Fail("Chỉ có thể từ chối phiếu đang ở trạng thái Chờ duyệt.");

        booking.Status = BookingStatus.Rejected;
        booking.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
        await _context.SaveChangesAsync();

        return ServiceResult.Ok($"Đã từ chối phiếu {booking.BookingCode}.");
    }

    /// <summary>Tạo lịch cố định lặp lại từ 1-15 tuần, kiểm tra xung đột toàn bộ các tuần trước khi lưu.</summary>
    public async Task<ServiceResult> CreateRecurringBookingsAsync(RecurringBookingVm vm)
    {
        if (vm.EndTime <= vm.StartTime)
            return ServiceResult.Fail("Giờ kết thúc phải lớn hơn giờ bắt đầu.");

        var room = await _context.Rooms.FindAsync(vm.RoomId);
        if (room == null)
            return ServiceResult.Fail("Không tìm thấy phòng học.");

        if (room.Status == RoomStatus.BaoTri)
            return ServiceResult.Fail($"Phòng {room.RoomCode} đang bảo trì.");

        var dates = Enumerable.Range(0, vm.RepeatWeeks)
            .Select(w => vm.StartDate.AddDays(w * 7))
            .ToList();

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var existingApproved = await _context.Bookings
            .Where(b => b.RoomId == vm.RoomId &&
                        dates.Contains(b.BookingDate) &&
                        b.Status == BookingStatus.Approved)
            .ToListAsync();

        var conflictDates = new List<string>();
        foreach (var date in dates)
        {
            var dayBookings = existingApproved.Where(b => b.BookingDate == date);
            if (dayBookings.Any(b => HasOverlap(vm.StartTime, vm.EndTime, b.StartTime, b.EndTime)))
            {
                conflictDates.Add(date.ToString("dd/MM/yyyy"));
            }
        }

        if (conflictDates.Count > 0)
        {
            await transaction.RollbackAsync();
            return ServiceResult.Fail(
                $"Không thể tạo lịch lặp! Bị trùng lịch vào các ngày: {string.Join(", ", conflictDates)}.");
        }

        var nextSeq = await GetNextBookingSequenceAsync();
        foreach (var date in dates)
        {
            var code = $"BK-{nextSeq:000}";
            nextSeq++;

            _context.Bookings.Add(new Booking
            {
                BookingCode = code,
                RoomId = vm.RoomId,
                RequesterName = vm.RequesterName.Trim(),
                RequesterEmail = vm.RequesterEmail.Trim(),
                DepartmentOrClass = vm.DepartmentOrClass.Trim(),
                Purpose = $"{vm.Purpose.Trim()} (Lịch định kỳ)",
                BookingDate = date,
                StartTime = vm.StartTime,
                EndTime = vm.EndTime,
                Status = BookingStatus.Approved,
                AdminNote = $"Tạo lịch cố định lặp {vm.RepeatWeeks} tuần",
                CreatedAt = DateTime.Now
            });
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Ok($"Đã tạo thành công {dates.Count} buổi lịch cố định cho phòng {room.RoomCode}.");
    }

    /// <summary>Xuất danh sách đặt phòng ra file CSV chuẩn UTF-8 BOM (mở Excel không lỗi font).</summary>
    public async Task<byte[]> ExportBookingsCsvAsync(DateOnly? fromDate, DateOnly? toDate, int? roomId)
    {
        var bookings = await GetBookingsAsync(null, roomId, fromDate, toDate);

        var sb = new StringBuilder();
        sb.AppendLine("Mã phiếu,Mã phòng,Tên phòng,Người đăng ký,Email,Đơn vị/Lớp,Mục đích,Ngày sử dụng,Giờ bắt đầu,Giờ kết thúc,Trạng thái,Ghi chú Admin");

        string CsvEscape(string? val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            return $"\"{val.Replace("\"", "\"\"")}\"";
        }

        foreach (var b in bookings)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(b.BookingCode),
                CsvEscape(b.Room.RoomCode),
                CsvEscape(b.Room.RoomName),
                CsvEscape(b.RequesterName),
                CsvEscape(b.RequesterEmail),
                CsvEscape(b.DepartmentOrClass),
                CsvEscape(b.Purpose),
                b.BookingDate.ToString("dd/MM/yyyy"),
                b.StartTime.ToString(@"hh\:mm"),
                b.EndTime.ToString(@"hh\:mm"),
                CsvEscape(b.Status.GetDisplayName()),
                CsvEscape(b.AdminNote)
            ));
        }

        var bom = Encoding.UTF8.GetPreamble();
        var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
        return bom.Concat(csvBytes).ToArray();
    }

    public async Task<DashboardVm> GetDashboardStatsAsync()
    {
        var vm = new DashboardVm
        {
            PendingBookingsCount = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Pending),
            ReadyRoomsCount = await _context.Rooms.CountAsync(r => r.Status == RoomStatus.SanSang),
            MaintenanceRoomsCount = await _context.Rooms.CountAsync(r => r.Status == RoomStatus.BaoTri),
            OpenIncidentsCount = await _context.IncidentReports.CountAsync(i => i.Status != IncidentStatus.DaSua),
            RecentPendingBookings = await _context.Bookings
                .Include(b => b.Room)
                .Where(b => b.Status == BookingStatus.Pending)
                .OrderByDescending(b => b.Id)
                .Take(5)
                .ToListAsync()
        };

        var roomStats = await _context.Rooms
            .Select(r => new
            {
                r.RoomCode,
                Count = r.Bookings.Count(b => b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending)
            })
            .OrderBy(x => x.RoomCode)
            .ToListAsync();

        vm.RoomLabels = roomStats.Select(x => x.RoomCode).ToList();
        vm.RoomBookingCounts = roomStats.Select(x => x.Count).ToList();

        var allActiveBookings = await _context.Bookings
            .Where(b => b.Status == BookingStatus.Approved || b.Status == BookingStatus.Pending)
            .Select(b => b.StartTime)
            .ToListAsync();

        var morning = allActiveBookings.Count(t => t.Hours < 12);
        var afternoon = allActiveBookings.Count(t => t.Hours >= 12 && t.Hours < 17);
        var evening = allActiveBookings.Count(t => t.Hours >= 17);

        vm.TimeSlotLabels = new List<string> { "Ca Sáng (<12h)", "Ca Chiều (12h-17h)", "Ca Tối (>=17h)" };
        vm.TimeSlotCounts = new List<int> { morning, afternoon, evening };

        return vm;
    }

    private async Task<int> GetNextBookingSequenceAsync()
    {
        var codes = await _context.Bookings.Select(b => b.BookingCode).ToListAsync();
        var maxSeq = 0;
        foreach (var c in codes)
        {
            if (c.StartsWith("BK-") && int.TryParse(c.AsSpan(3), out var n) && n > maxSeq)
                maxSeq = n;
        }
        return maxSeq + 1;
    }

    private async Task<string> GenerateUniqueBookingCodeAsync()
    {
        var seq = await GetNextBookingSequenceAsync();
        string code;
        do
        {
            code = $"BK-{seq:000}";
            seq++;
        } while (await _context.Bookings.AnyAsync(b => b.BookingCode == code));

        return code;
    }
}
