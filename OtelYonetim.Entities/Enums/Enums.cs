namespace OtelYonetim.Entities.Enums;

public enum UserRole
{
    Admin = 1,
    Reception = 2,
    Housekeeping = 3
}

public enum RoomStatus
{
    Available = 1,
    Occupied = 2,
    Dirty = 3,
    Maintenance = 4
}

public enum HousekeepingStatus
{
    Dirty = 1,
    Cleaning = 2,
    Ready = 3
}

public enum ReservationStatus
{
    Pending = 1,
    Confirmed = 2,
    CheckedIn = 3,
    CheckedOut = 4,
    Cancelled = 5,
    NoShow = 6
}

public enum BoardType
{
    RoomOnly = 1,
    BedAndBreakfast = 2,
    HalfBoard = 3,
    FullBoard = 4
}

public enum PaymentMethod
{
    Cash = 1,
    CreditCard = 2,
    BankTransfer = 3
}

public enum PaymentType
{
    Deposit = 1,
    Interim = 2,
    Checkout = 3,
    Refund = 4
}

public enum FolioItemType
{
    Accommodation = 1,
    ExtraService = 2,
    EarlyCheckIn = 3,
    LateCheckOut = 4,
    Discount = 5
}

public enum ServiceCategory
{
    Minibar = 1,
    Restaurant = 2,
    Laundry = 3,
    Spa = 4,
    RoomService = 5,
    Other = 6
}

public enum TaskPriority
{
    Low = 1,
    Normal = 2,
    High = 3
}

public static class EnumDisplayHelper
{
    public static string ToTurkish(this UserRole role) => role switch
    {
        UserRole.Admin => "Yönetici",
        UserRole.Reception => "Resepsiyon",
        UserRole.Housekeeping => "Housekeeping",
        _ => role.ToString()
    };

    public static string ToTurkish(this RoomStatus status) => status switch
    {
        RoomStatus.Available => "Boş",
        RoomStatus.Occupied => "Dolu",
        RoomStatus.Dirty => "Kirli",
        RoomStatus.Maintenance => "Bakımda",
        _ => status.ToString()
    };

    public static string ToTurkish(this HousekeepingStatus status) => status switch
    {
        HousekeepingStatus.Dirty => "Kirli",
        HousekeepingStatus.Cleaning => "Temizleniyor",
        HousekeepingStatus.Ready => "Hazır",
        _ => status.ToString()
    };

    public static string ToTurkish(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "Onay Bekliyor",
        ReservationStatus.Confirmed => "Onaylandı",
        ReservationStatus.CheckedIn => "Giriş Yapıldı",
        ReservationStatus.CheckedOut => "Çıkış Yapıldı",
        ReservationStatus.Cancelled => "İptal Edildi",
        ReservationStatus.NoShow => "Gelmedi (No-Show)",
        _ => status.ToString()
    };

    public static string ToTurkish(this BoardType board) => board switch
    {
        BoardType.RoomOnly => "Sadece Oda",
        BoardType.BedAndBreakfast => "Oda-Kahvaltı",
        BoardType.HalfBoard => "Yarım Pansiyon",
        BoardType.FullBoard => "Tam Pansiyon",
        _ => board.ToString()
    };

    public static decimal GetExtraPricePerPerson(this BoardType board) => board switch
    {
        BoardType.RoomOnly => 0m,
        BoardType.BedAndBreakfast => 250m,
        BoardType.HalfBoard => 550m,
        BoardType.FullBoard => 900m,
        _ => 0m
    };

    public static string ToTurkish(this PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Nakit",
        PaymentMethod.CreditCard => "Kredi Kartı",
        PaymentMethod.BankTransfer => "Havale / EFT",
        _ => method.ToString()
    };

    public static string ToTurkish(this PaymentType type) => type switch
    {
        PaymentType.Deposit => "Ön Ödeme",
        PaymentType.Interim => "Ara Ödeme",
        PaymentType.Checkout => "Hesap Kapatma",
        PaymentType.Refund => "İade",
        _ => type.ToString()
    };

    public static string ToTurkish(this FolioItemType type) => type switch
    {
        FolioItemType.Accommodation => "Konaklama",
        FolioItemType.ExtraService => "Ekstra Hizmet",
        FolioItemType.EarlyCheckIn => "Erken Giriş",
        FolioItemType.LateCheckOut => "Geç Çıkış",
        FolioItemType.Discount => "İndirim",
        _ => type.ToString()
    };

    public static string ToTurkish(this ServiceCategory category) => category switch
    {
        ServiceCategory.Minibar => "Minibar",
        ServiceCategory.Restaurant => "Restoran",
        ServiceCategory.Laundry => "Çamaşırhane",
        ServiceCategory.Spa => "Spa & Wellness",
        ServiceCategory.RoomService => "Oda Servisi",
        ServiceCategory.Other => "Diğer",
        _ => category.ToString()
    };

    public static string ToTurkish(this TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "Düşük",
        TaskPriority.Normal => "Normal",
        TaskPriority.High => "Yüksek",
        _ => priority.ToString()
    };
}
