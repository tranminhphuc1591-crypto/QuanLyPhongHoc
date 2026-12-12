using System.ComponentModel.DataAnnotations;

namespace QuanLyPhongHoc.Models;

/// <summary>
/// Thiết bị gắn với từng phòng học (máy chiếu, PC, điều hòa...).
/// </summary>
public class Equipment
{
    public int Id { get; set; }

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập tên thiết bị"), MaxLength(120)]
    public string EquipmentName { get; set; } = string.Empty;

    [Range(1, 500, ErrorMessage = "Số lượng phải >= 1")]
    public int Quantity { get; set; } = 1;

    public EquipmentCondition Condition { get; set; } = EquipmentCondition.Tot;

    public DateTime LastCheckedAt { get; set; } = DateTime.Now;
}
