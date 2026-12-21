using OtelYonetim.Entities.Enums;

namespace OtelYonetim.Entities.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? LastLoginAt { get; set; }

    public string RoleDisplay => Role.ToTurkish();
}

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public int DefaultCapacity { get; set; } = 2;
    public string BedInfo { get; set; } = string.Empty;
    public int AreaSqm { get; set; } = 24;
    public string Amenities { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#2563EB";

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}

public class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; } = 1;
    public int RoomTypeId { get; set; }
    public RoomType? RoomType { get; set; }
    public int Capacity { get; set; } = 2;
    public decimal NightlyPrice { get; set; }
    public string Features { get; set; } = string.Empty;
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public bool IsActive { get; set; } = true;
    public string Notes { get; set; } = string.Empty;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<HousekeepingTask> HousekeepingTasks { get; set; } = new List<HousekeepingTask>();
}

public class Guest
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string IdentityNumber { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Nationality { get; set; } = "T.C.";
    public DateTime? BirthDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool IsVip { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public class Reservation
{
    public int Id { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public int GuestId { get; set; }
    public Guest? Guest { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public DateTime? ActualCheckInDate { get; set; }
    public DateTime? ActualCheckOutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public BoardType BoardType { get; set; } = BoardType.BedAndBreakfast;
    public decimal RoomPricePerNight { get; set; }
    public decimal BoardPricePerNight { get; set; }
    public decimal SeasonalMultiplier { get; set; } = 1.0m;
    public decimal PrePayment { get; set; }
    public decimal TotalAmount { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;
    public string Notes { get; set; } = string.Empty;
    public int? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }

    public int Nights => Math.Max(1, (CheckOutDate.Date - CheckInDate.Date).Days);

    public ICollection<FolioItem> FolioItems { get; set; } = new List<FolioItem>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public class ServiceDefinition
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ServiceCategory Category { get; set; } = ServiceCategory.Minibar;
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public string Unit { get; set; } = "Adet";
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<FolioItem> FolioItems { get; set; } = new List<FolioItem>();
}

public class FolioItem
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public int? ServiceDefinitionId { get; set; }
    public ServiceDefinition? ServiceDefinition { get; set; }
    public FolioItemType ItemType { get; set; } = FolioItemType.ExtraService;
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public decimal SubTotal { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime TransactionDate { get; set; } = DateTime.Now;
    public int? AddedByUserId { get; set; }
    public User? AddedByUser { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.CreditCard;
    public PaymentType PaymentType { get; set; } = PaymentType.Interim;
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    public string ReferenceNo { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? ReceivedByUserId { get; set; }
    public User? ReceivedByUser { get; set; }
}

public class Invoice
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int ReservationId { get; set; }
    public Reservation? Reservation { get; set; }
    public int GuestId { get; set; }
    public Guest? Guest { get; set; }
    public DateTime IssueDate { get; set; } = DateTime.Now;
    public decimal SubTotal { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public decimal VatAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Balance { get; set; }
    public string Notes { get; set; } = string.Empty;
    public int? IssuedByUserId { get; set; }
    public User? IssuedByUser { get; set; }
}

public class HousekeepingTask
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public Room? Room { get; set; }
    public int? AssignedToUserId { get; set; }
    public User? AssignedToUser { get; set; }
    public HousekeepingStatus Status { get; set; } = HousekeepingStatus.Dirty;
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class HotelSetting
{
    public int Id { get; set; }
    public string HotelName { get; set; } = "Grand Horizon Otel";
    public string Address { get; set; } = "Kordon Boyu Cad. No:42, Alsancak, İzmir";
    public string Phone { get; set; } = "+90 (232) 444 00 42";
    public string Email { get; set; } = "info@grandhorizonotel.com";
    public string Website { get; set; } = "www.grandhorizonotel.com";
    public string TaxOffice { get; set; } = "Konak Vergi Dairesi";
    public string TaxNumber { get; set; } = "4820917364";
    public string CurrencySymbol { get; set; } = "₺";
    public decimal DefaultVatRate { get; set; } = 10m;
    public decimal SeasonalMultiplier { get; set; } = 1.0m;
    public string SeasonName { get; set; } = "Kış Sezonu";
    public string CheckInTime { get; set; } = "14:00";
    public string CheckOutTime { get; set; } = "12:00";
    public decimal EarlyCheckInFeePercent { get; set; } = 25m;
    public decimal LateCheckOutFeePercent { get; set; } = 30m;
    public string InvoicePrefix { get; set; } = "FTR";
    public string ReservationPrefix { get; set; } = "RZV";
    public string ThemeName { get; set; } = "WXI";
    public string PaletteName { get; set; } = "Clearness";
    public DateTime? LastBackupAt { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public class ActivityLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public string Username { get; set; } = "Sistem";
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
