using OtelYonetim.Entities.Enums;

namespace OtelYonetim.Entities.DTOs;

public class ServiceResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;

    public static ServiceResult Ok(string message = "İşlem başarıyla tamamlandı.") =>
        new() { Success = true, Message = message };

    public static ServiceResult Fail(string message) =>
        new() { Success = false, Message = message };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, string message = "İşlem başarıyla tamamlandı.") =>
        new() { Success = true, Message = message, Data = data };

    public new static ServiceResult<T> Fail(string message) =>
        new() { Success = false, Message = message };
}

public class DashboardSummaryDto
{
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int DirtyRooms { get; set; }
    public int MaintenanceRooms { get; set; }
    public double OccupancyRate { get; set; }
    public int TodayCheckIns { get; set; }
    public int TodayCheckOuts { get; set; }
    public int ActiveReservations { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal PendingBalance { get; set; }
    public List<TrendPointDto> OccupancyTrend { get; set; } = new();
    public List<RevenuePointDto> RevenueTrend { get; set; } = new();
    public List<RoomTypeBreakdownDto> RoomTypeBreakdown { get; set; } = new();
    public List<ReservationListDto> TodayArrivals { get; set; } = new();
    public List<ReservationListDto> TodayDepartures { get; set; } = new();
}

public class TrendPointDto
{
    public DateTime Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public double OccupancyRate { get; set; }
    public int OccupiedCount { get; set; }
}

public class RevenuePointDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Category { get; set; } = "Toplam Gelir";
}

public class RoomTypeBreakdownDto
{
    public string RoomTypeName { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public decimal Revenue { get; set; }
}

public class RoomListDto
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public decimal NightlyPrice { get; set; }
    public string Features { get; set; } = string.Empty;
    public RoomStatus Status { get; set; }
    public string StatusDisplay => Status.ToTurkish();
    public bool IsActive { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string CurrentGuestName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#2563EB";
}

public class GuestListDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string IdentityNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;
    public bool IsVip { get; set; }
    public int TotalStays { get; set; }
    public decimal TotalSpent { get; set; }
    public DateTime? LastStayDate { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public class ReservationListDto
{
    public int Id { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public int GuestId { get; set; }
    public string GuestName { get; set; } = string.Empty;
    public string GuestPhone { get; set; } = string.Empty;
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public DateTime? ActualCheckInDate { get; set; }
    public DateTime? ActualCheckOutDate { get; set; }
    public int Nights { get; set; }
    public int Adults { get; set; }
    public int Children { get; set; }
    public BoardType BoardType { get; set; }
    public string BoardTypeDisplay => BoardType.ToTurkish();
    public decimal RoomPricePerNight { get; set; }
    public decimal BoardPricePerNight { get; set; }
    public decimal PrePayment { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Balance { get; set; }
    public ReservationStatus Status { get; set; }
    public string StatusDisplay => Status.ToTurkish();
    public int StatusInt => (int)Status;
    public string Notes { get; set; } = string.Empty;
    public string DisplaySubject => $"{GuestName} ({ReservationCode})";
    public string DisplayDescription => $"Oda: {RoomNumber} | {BoardType.ToTurkish()} | {Adults} Yet. {Children} Çoc. | {Status.ToTurkish()}";
}

public class FolioItemDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public FolioItemType ItemType { get; set; }
    public string ItemTypeDisplay => ItemType.ToTurkish();
    public string CategoryName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime TransactionDate { get; set; }
    public string AddedByName { get; set; } = string.Empty;
}

public class FolioSummaryDto
{
    public int ReservationId { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string GuestIdentity { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public ReservationStatus Status { get; set; }
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Balance { get; set; }
    public List<FolioItemDto> Items { get; set; } = new();
    public List<PaymentListDto> Payments { get; set; } = new();
}

public class PaymentListDto
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string MethodDisplay => Method.ToTurkish();
    public PaymentType PaymentType { get; set; }
    public string PaymentTypeDisplay => PaymentType.ToTurkish();
    public DateTime PaymentDate { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ReceivedByName { get; set; } = string.Empty;
}

public class HousekeepingTaskDto
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string RoomTypeName { get; set; } = string.Empty;
    public RoomStatus RoomStatus { get; set; }
    public string RoomStatusDisplay => RoomStatus.ToTurkish();
    public int? AssignedToUserId { get; set; }
    public string AssignedToName { get; set; } = "Atanmadı";
    public HousekeepingStatus Status { get; set; }
    public string StatusDisplay => Status.ToTurkish();
    public TaskPriority Priority { get; set; }
    public string PriorityDisplay => Priority.ToTurkish();
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class OccupancyReportItem
{
    public DateTime Date { get; set; }
    public string MonthLabel { get; set; } = string.Empty;
    public int TotalRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int AvailableRooms { get; set; }
    public double OccupancyRate { get; set; }
    public decimal EstimatedRevenue { get; set; }
}

public class RevenueReportItem
{
    public DateTime Date { get; set; }
    public string MonthLabel { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class GuestReportItem
{
    public string FullName { get; set; } = string.Empty;
    public string IdentityNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;
    public bool IsVip { get; set; }
    public int StayCount { get; set; }
    public int TotalNights { get; set; }
    public decimal TotalSpent { get; set; }
    public string PreferredRoomType { get; set; } = string.Empty;
    public DateTime? LastCheckIn { get; set; }
}

public class InvoicePrintDto
{
    public string HotelName { get; set; } = string.Empty;
    public string HotelAddress { get; set; } = string.Empty;
    public string HotelPhone { get; set; } = string.Empty;
    public string HotelEmail { get; set; } = string.Empty;
    public string HotelWebsite { get; set; } = string.Empty;
    public string TaxOffice { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public string GuestName { get; set; } = string.Empty;
    public string GuestIdentity { get; set; } = string.Empty;
    public string GuestPhone { get; set; } = string.Empty;
    public string GuestAddress { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public int Nights { get; set; }
    public string BoardTypeDisplay { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Balance { get; set; }
    public List<FolioItemDto> Items { get; set; } = new();
    public List<PaymentListDto> Payments { get; set; } = new();
}
