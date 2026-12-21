using OtelYonetim.Data.Context;
using OtelYonetim.Data.Seed;
using OtelYonetim.Services.Services;

namespace OtelYonetim.Services;

public sealed class AppServices
{
    public Func<OtelDbContext> DbFactory { get; }
    public AuthService Auth { get; }
    public RoomService Rooms { get; }
    public GuestService Guests { get; }
    public ReservationService Reservations { get; }
    public FrontDeskService FrontDesk { get; }
    public FolioService Folio { get; }
    public PaymentService Payments { get; }
    public HousekeepingService Housekeeping { get; }
    public DashboardService Dashboard { get; }
    public ReportService Reports { get; }
    public SettingsService Settings { get; }

    public AppServices(string? dbPath = null)
    {
        DbFactory = () => new OtelDbContext(DatabasePathHelper.CreateOptions(dbPath));
        Auth = new AuthService(DbFactory);
        Rooms = new RoomService(DbFactory);
        Guests = new GuestService(DbFactory);
        Reservations = new ReservationService(DbFactory);
        FrontDesk = new FrontDeskService(DbFactory);
        Folio = new FolioService(DbFactory);
        Payments = new PaymentService(DbFactory);
        Housekeeping = new HousekeepingService(DbFactory);
        Dashboard = new DashboardService(DbFactory);
        Reports = new ReportService(DbFactory);
        Settings = new SettingsService(DbFactory);
    }

    public async Task InitializeDatabaseAsync()
    {
        await using var db = DbFactory();
        await DbSeeder.InitializeAsync(db);
        await Settings.GetSettingsAsync();
    }
}
