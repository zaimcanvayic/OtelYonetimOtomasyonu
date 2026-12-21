using Microsoft.EntityFrameworkCore;
using OtelYonetim.Data.Context;
using OtelYonetim.Data.Security;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;

namespace OtelYonetim.Data.Seed;

public static class DbSeeder
{
    public static async Task InitializeAsync(OtelDbContext db)
    {
        await db.Database.MigrateAsync();

        if (!await db.HotelSettings.AnyAsync())
        {
            db.HotelSettings.Add(new HotelSetting
            {
                HotelName = "Grand Horizon Otel",
                Address = "Kordon Boyu Cad. No:42, Alsancak, İzmir",
                Phone = "+90 (232) 444 00 42",
                Email = "info@grandhorizonotel.com",
                Website = "www.grandhorizonotel.com",
                TaxOffice = "Konak Vergi Dairesi",
                TaxNumber = "4820917364",
                CurrencySymbol = "₺",
                DefaultVatRate = 10m,
                SeasonalMultiplier = 1.0m,
                SeasonName = "Kış Sezonu",
                CheckInTime = "14:00",
                CheckOutTime = "12:00",
                EarlyCheckInFeePercent = 25m,
                LateCheckOutFeePercent = 30m,
                InvoicePrefix = "FTR",
                ReservationPrefix = "RZV",
                ThemeName = "WXI",
                PaletteName = "Clearness",
                UpdatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new User
                {
                    Username = "admin",
                    PasswordHash = PasswordHasher.Hash("admin123"),
                    FullName = "Ahmet Yılmaz",
                    Role = UserRole.Admin,
                    Email = "admin@grandhorizonotel.com",
                    Phone = "0532 100 00 01",
                    IsActive = true
                },
                new User
                {
                    Username = "resepsiyon",
                    PasswordHash = PasswordHasher.Hash("res123"),
                    FullName = "Elif Demir",
                    Role = UserRole.Reception,
                    Email = "resepsiyon@grandhorizonotel.com",
                    Phone = "0532 100 00 02",
                    IsActive = true
                },
                new User
                {
                    Username = "housekeeping",
                    PasswordHash = PasswordHasher.Hash("hk123"),
                    FullName = "Fatma Kaya",
                    Role = UserRole.Housekeeping,
                    Email = "housekeeping@grandhorizonotel.com",
                    Phone = "0532 100 00 03",
                    IsActive = true
                },
                new User
                {
                    Username = "hk2",
                    PasswordHash = PasswordHasher.Hash("hk123"),
                    FullName = "Ayşe Şahin",
                    Role = UserRole.Housekeeping,
                    Email = "ayse@grandhorizonotel.com",
                    Phone = "0532 100 00 04",
                    IsActive = true
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RoomTypes.AnyAsync())
        {
            db.RoomTypes.AddRange(
                new RoomType
                {
                    Name = "Tek",
                    Code = "STD-S",
                    BasePrice = 1800m,
                    DefaultCapacity = 1,
                    BedInfo = "1 Tek Kişilik Yatak",
                    AreaSqm = 20,
                    Amenities = "Wi-Fi, Klima, Smart TV, Minibar, Kasa, Saç Kurutma",
                    Description = "İş seyahatleri ve solo konaklamalar için konforlu standart oda.",
                    ColorHex = "#0EA5E9"
                },
                new RoomType
                {
                    Name = "Çift",
                    Code = "STD-D",
                    BasePrice = 2800m,
                    DefaultCapacity = 2,
                    BedInfo = "1 Çift Kişilik (Queen) Yatak",
                    AreaSqm = 28,
                    Amenities = "Wi-Fi, Klima, Smart TV, Minibar, Kasa, Balkon, Kahve Makinesi",
                    Description = "Şehir veya kısmi deniz manzaralı ferah çift kişilik oda.",
                    ColorHex = "#2563EB"
                },
                new RoomType
                {
                    Name = "Suit",
                    Code = "SUITE",
                    BasePrice = 5200m,
                    DefaultCapacity = 3,
                    BedInfo = "1 King Yatak + Oturma Grubu",
                    AreaSqm = 48,
                    Amenities = "Wi-Fi, Klima, 2 Smart TV, Jakuzi, Minibar, Balkon, Espresso, Bornoz",
                    Description = "Panoramik deniz manzaralı ayrı oturma alanlı lüks suit.",
                    ColorHex = "#7C3AED"
                },
                new RoomType
                {
                    Name = "Aile",
                    Code = "FAM",
                    BasePrice = 4200m,
                    DefaultCapacity = 4,
                    BedInfo = "1 Çift Kişilik + 2 Tek Kişilik Yatak",
                    AreaSqm = 42,
                    Amenities = "Wi-Fi, Klima, Smart TV, Minibar, Balkon, Çocuk Yatağı, Geniş Banyo",
                    Description = "Aileler için özel tasarlanmış bağlantılı geniş oda.",
                    ColorHex = "#059669"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Rooms.AnyAsync())
        {
            var rtSingle = await db.RoomTypes.FirstAsync(x => x.Code == "STD-S");
            var rtDouble = await db.RoomTypes.FirstAsync(x => x.Code == "STD-D");
            var rtSuite = await db.RoomTypes.FirstAsync(x => x.Code == "SUITE");
            var rtFamily = await db.RoomTypes.FirstAsync(x => x.Code == "FAM");

            var rooms = new List<Room>();
            // 3 kat x 10 oda = 30 oda
            for (int floor = 1; floor <= 3; floor++)
            {
                for (int num = 1; num <= 10; num++)
                {
                    var roomNo = $"{floor}{num:00}";
                    RoomType rt;
                    string extraFeatures;
                    decimal priceOffset = (floor - 1) * 150m;

                    if (num <= 3) { rt = rtSingle; extraFeatures = floor == 3 ? "Üst Kat, Sessiz" : "Şehir Manzarası"; }
                    else if (num <= 6) { rt = rtDouble; extraFeatures = floor >= 2 ? "Kısmi Deniz Manzarası, Balkon" : "Bahçe Manzarası, Balkon"; }
                    else if (num <= 8) { rt = rtFamily; extraFeatures = "Geniş Balkon, Bağlantılı Alan"; }
                    else { rt = rtSuite; extraFeatures = "Tam Deniz Manzarası, Jakuzi, Teras"; }

                    rooms.Add(new Room
                    {
                        RoomNumber = roomNo,
                        Floor = floor,
                        RoomTypeId = rt.Id,
                        Capacity = rt.DefaultCapacity,
                        NightlyPrice = rt.BasePrice + priceOffset,
                        Features = $"{rt.Amenities}; {extraFeatures}",
                        Status = RoomStatus.Available,
                        IsActive = true
                    });
                }
            }
            db.Rooms.AddRange(rooms);
            await db.SaveChangesAsync();
        }

        if (!await db.ServiceDefinitions.AnyAsync())
        {
            db.ServiceDefinitions.AddRange(
                new ServiceDefinition { Name = "Minibar Su / Soda", Category = ServiceCategory.Minibar, UnitPrice = 45m, VatRate = 10m, Unit = "Adet", Description = "Cam şişe su veya maden suyu" },
                new ServiceDefinition { Name = "Minibar Soğuk İçecek", Category = ServiceCategory.Minibar, UnitPrice = 85m, VatRate = 10m, Unit = "Adet", Description = "Kola, meyve suyu, buzlu çay" },
                new ServiceDefinition { Name = "Minibar Atıştırmalık", Category = ServiceCategory.Minibar, UnitPrice = 120m, VatRate = 10m, Unit = "Adet", Description = "Çikolata, kuruyemiş, cips" },
                new ServiceDefinition { Name = "Açık Büfe Kahvaltı (Ekstra)", Category = ServiceCategory.Restaurant, UnitPrice = 350m, VatRate = 10m, Unit = "Kişi", Description = "Sadece oda konaklamalarında ekstra kahvaltı" },
                new ServiceDefinition { Name = "Akşam Yemeği (A La Carte)", Category = ServiceCategory.Restaurant, UnitPrice = 750m, VatRate = 10m, Unit = "Kişi", Description = "3 çeşit şef menüsü" },
                new ServiceDefinition { Name = "Oda Servisi Menü", Category = ServiceCategory.RoomService, UnitPrice = 480m, VatRate = 10m, Unit = "Porsiyon", Description = "Sıcak oda servisi siparişi" },
                new ServiceDefinition { Name = "Gömlek / Elbise Ütü", Category = ServiceCategory.Laundry, UnitPrice = 150m, VatRate = 20m, Unit = "Adet", Description = "Aynı gün teslim ütü hizmeti" },
                new ServiceDefinition { Name = "Kuru Temizleme", Category = ServiceCategory.Laundry, UnitPrice = 320m, VatRate = 20m, Unit = "Adet", Description = "Takım elbise veya kaban" },
                new ServiceDefinition { Name = "Spa & Sauna Girişi", Category = ServiceCategory.Spa, UnitPrice = 600m, VatRate = 20m, Unit = "Kişi", Description = "Günlük hamam, sauna, buhar odası" },
                new ServiceDefinition { Name = "Aromaterapi Masajı (60 dk)", Category = ServiceCategory.Spa, UnitPrice = 1450m, VatRate = 20m, Unit = "Seans", Description = "Klasik veya aromaterapi masaj" },
                new ServiceDefinition { Name = "Havalimanı Transferi", Category = ServiceCategory.Other, UnitPrice = 950m, VatRate = 20m, Unit = "Tek Yön", Description = "VIP araç ile transfer" },
                new ServiceDefinition { Name = "Ekstra Yatak", Category = ServiceCategory.Other, UnitPrice = 500m, VatRate = 10m, Unit = "Gece", Description = "Katlanabilir konforlu ek yatak" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Guests.AnyAsync())
        {
            var guestData = new (string Fn, string Ln, string IdNo, string Phone, string Email, string City, string Nat, bool Vip)[]
            {
                ("Mehmet", "Öztürk", "12345678902", "0532 211 33 44", "mehmet.ozturk@mail.com", "İstanbul", "T.C.", true),
                ("Zeynep", "Arslan", "23456789014", "0533 322 44 55", "zeynep.arslan@mail.com", "Ankara", "T.C.", false),
                ("Can", "Yıldırım", "34567890126", "0535 433 55 66", "can.yildirim@mail.com", "İzmir", "T.C.", true),
                ("Selin", "Aydın", "45678901238", "0536 544 66 77", "selin.aydin@mail.com", "Bursa", "T.C.", false),
                ("Burak", "Çelik", "56789012340", "0537 655 77 88", "burak.celik@mail.com", "Antalya", "T.C.", false),
                ("Ece", "Koç", "67890123452", "0538 766 88 99", "ece.koc@mail.com", "İstanbul", "T.C.", true),
                ("Emre", "Şen", "78901234564", "0542 877 99 00", "emre.sen@mail.com", "Eskişehir", "T.C.", false),
                ("Deniz", "Korkmaz", "89012345676", "0543 988 00 11", "deniz.korkmaz@mail.com", "Muğla", "T.C.", false),
                ("Merve", "Aksoy", "19283746508", "0544 123 45 67", "merve.aksoy@mail.com", "Adana", "T.C.", false),
                ("Okan", "Kurt", "28374650192", "0545 234 56 78", "okan.kurt@mail.com", "Trabzon", "T.C.", false),
                ("Hakan", "Yalçın", "37465019284", "0546 345 67 89", "hakan.yalcin@mail.com", "Konya", "T.C.", false),
                ("İrem", "Güneş", "46501928376", "0552 456 78 90", "irem.gunes@mail.com", "İzmir", "T.C.", true),
                ("Serkan", "Polat", "55617283948", "0553 567 89 01", "serkan.polat@mail.com", "Gaziantep", "T.C.", false),
                ("Büşra", "Tekin", "64728394050", "0554 678 90 12", "busra.tekin@mail.com", "Kayseri", "T.C.", false),
                ("Tolga", "Karaca", "73839405162", "0555 789 01 23", "tolga.karaca@mail.com", "Samsun", "T.C.", false),
                ("Derya", "Erdoğan", "82940516274", "0530 890 12 34", "derya.erdogan@mail.com", "Mersin", "T.C.", false),
                ("Kaan", "Demirtaş", "91051627386", "0531 901 23 45", "kaan.demirtas@mail.com", "İstanbul", "T.C.", false),
                ("Melis", "Taş", "10987654328", "0539 012 34 56", "melis.tas@mail.com", "Ankara", "T.C.", false),
                ("Michael", "Weber", "DE92837465", "+49 171 555 1234", "m.weber@example.de", "Berlin", "Almanya", true),
                ("Sophia", "Laurent", "FR81726354", "+33 6 12 34 56 78", "s.laurent@example.fr", "Paris", "Fransa", false)
            };

            foreach (var g in guestData)
            {
                db.Guests.Add(new Guest
                {
                    FirstName = g.Fn,
                    LastName = g.Ln,
                    IdentityNumber = g.IdNo,
                    Phone = g.Phone,
                    Email = g.Email,
                    Address = $"{g.City} Merkez",
                    City = g.City,
                    Nationality = g.Nat,
                    IsVip = g.Vip,
                    Notes = g.Vip ? "VIP misafir — yüksek kat ve deniz manzarası tercih ediyor." : string.Empty,
                    CreatedAt = DateTime.Now.AddDays(-60)
                });
            }
            await db.SaveChangesAsync();
        }

        if (!await db.Reservations.AnyAsync())
        {
            var admin = await db.Users.FirstAsync(x => x.Username == "admin");
            var reception = await db.Users.FirstAsync(x => x.Username == "resepsiyon");
            var hk = await db.Users.FirstAsync(x => x.Username == "housekeeping");
            var guests = await db.Guests.OrderBy(x => x.Id).ToListAsync();
            var rooms = await db.Rooms.Include(x => x.RoomType).OrderBy(x => x.RoomNumber).ToListAsync();
            var services = await db.ServiceDefinitions.ToListAsync();
            var today = DateTime.Today;
            var vatRate = 10m;

            // 15 anlamlı rezervasyon: geçmiş (CheckedOut), mevcut (CheckedIn), bugünkü giriş (Confirmed), gelecek (Confirmed/Pending), iptal/no-show
            var defs = new (int GuestIdx, string RoomNo, int StartOffset, int EndOffset, int Adults, int Children, BoardType Board, ReservationStatus Status, decimal PrePay)[]
            {
                // Geçmiş konaklamalar (gelir grafiği ve raporlar için)
                (0, "101", -25, -22, 1, 0, BoardType.BedAndBreakfast, ReservationStatus.CheckedOut, 2000m),
                (1, "104", -20, -17, 2, 0, BoardType.HalfBoard, ReservationStatus.CheckedOut, 3000m),
                (2, "209", -16, -12, 2, 1, BoardType.FullBoard, ReservationStatus.CheckedOut, 5000m),
                (3, "307", -12, -9, 2, 2, BoardType.HalfBoard, ReservationStatus.CheckedOut, 4000m),
                (4, "205", -8, -5, 2, 0, BoardType.BedAndBreakfast, ReservationStatus.CheckedOut, 2500m),

                // Şu an otelde olanlar (CheckedIn -> Oda Dolu)
                (5, "309", -2, 2, 2, 0, BoardType.FullBoard, ReservationStatus.CheckedIn, 6000m),
                (6, "105", -3, 0, 2, 0, BoardType.BedAndBreakfast, ReservationStatus.CheckedIn, 3000m), // Bugün check-out!
                (7, "204", -1, 3, 2, 1, BoardType.HalfBoard, ReservationStatus.CheckedIn, 4000m),
                (8, "207", -2, 1, 2, 2, BoardType.HalfBoard, ReservationStatus.CheckedIn, 5000m),
                (18, "310", -4, 0, 2, 0, BoardType.FullBoard, ReservationStatus.CheckedIn, 10000m), // Bugün check-out!

                // Bugünkü check-in bekleyenler (Confirmed)
                (9, "102", 0, 3, 1, 0, BoardType.BedAndBreakfast, ReservationStatus.Confirmed, 1500m),
                (10, "206", 0, 4, 2, 0, BoardType.HalfBoard, ReservationStatus.Confirmed, 3000m),
                (13, "201", 0, 2, 1, 0, BoardType.BedAndBreakfast, ReservationStatus.Confirmed, 1200m),
                (14, "302", 0, 5, 2, 0, BoardType.FullBoard, ReservationStatus.Pending, 0m),

                // Gelecek rezervasyonlar
                (11, "308", 2, 6, 2, 2, BoardType.FullBoard, ReservationStatus.Confirmed, 5000m),
                (19, "305", 4, 8, 2, 0, BoardType.BedAndBreakfast, ReservationStatus.Pending, 0m),

                // İptal / No-Show
                (12, "103", -5, -3, 1, 0, BoardType.RoomOnly, ReservationStatus.Cancelled, 0m)
            };

            int seq = 1;
            foreach (var d in defs)
            {
                var guest = guests[d.GuestIdx];
                var room = rooms.First(r => r.RoomNumber == d.RoomNo);
                var checkIn = today.AddDays(d.StartOffset);
                var checkOut = today.AddDays(d.EndOffset);
                var nights = Math.Max(1, (checkOut - checkIn).Days);
                var boardPerNight = d.Board.GetExtraPricePerPerson() * (d.Adults + (d.Children * 0.5m));
                var totalAccommodation = (room.NightlyPrice + boardPerNight) * nights;

                var res = new Reservation
                {
                    ReservationCode = $"RZV-{today.Year}-{seq:0000}",
                    GuestId = guest.Id,
                    RoomId = room.Id,
                    CheckInDate = checkIn,
                    CheckOutDate = checkOut,
                    ActualCheckInDate = d.Status is ReservationStatus.CheckedIn or ReservationStatus.CheckedOut ? checkIn.AddHours(14) : null,
                    ActualCheckOutDate = d.Status == ReservationStatus.CheckedOut ? checkOut.AddHours(11) : null,
                    Adults = d.Adults,
                    Children = d.Children,
                    BoardType = d.Board,
                    RoomPricePerNight = room.NightlyPrice,
                    BoardPricePerNight = boardPerNight,
                    SeasonalMultiplier = 1.0m,
                    PrePayment = d.PrePay,
                    TotalAmount = totalAccommodation,
                    Status = d.Status,
                    Notes = d.Status == ReservationStatus.Cancelled ? "Misafir talebiyle iptal edildi." : string.Empty,
                    CreatedByUserId = reception.Id,
                    CreatedAt = checkIn.AddDays(-5)
                };
                db.Reservations.Add(res);
                await db.SaveChangesAsync();

                // Konaklama Folio satırı (iptal hariç)
                if (d.Status != ReservationStatus.Cancelled)
                {
                    var sub = Math.Round(totalAccommodation / (1 + vatRate / 100m), 2);
                    var vat = totalAccommodation - sub;
                    db.FolioItems.Add(new FolioItem
                    {
                        ReservationId = res.Id,
                        ItemType = FolioItemType.Accommodation,
                        Description = $"Oda {room.RoomNumber} Konaklama ({nights} gece, {d.Board.ToTurkish()})",
                        Quantity = nights,
                        UnitPrice = room.NightlyPrice + boardPerNight,
                        VatRate = vatRate,
                        SubTotal = sub,
                        VatAmount = vat,
                        TotalAmount = totalAccommodation,
                        TransactionDate = checkIn,
                        AddedByUserId = reception.Id
                    });

                    // Ekstra hizmet satırları
                    if (seq % 2 == 0)
                    {
                        var svc = services[seq % services.Count];
                        var qty = seq % 3 == 0 ? 2m : 1m;
                        var total = svc.UnitPrice * qty;
                        var sSub = Math.Round(total / (1 + svc.VatRate / 100m), 2);
                        db.FolioItems.Add(new FolioItem
                        {
                            ReservationId = res.Id,
                            ServiceDefinitionId = svc.Id,
                            ItemType = FolioItemType.ExtraService,
                            Description = svc.Name,
                            Quantity = qty,
                            UnitPrice = svc.UnitPrice,
                            VatRate = svc.VatRate,
                            SubTotal = sSub,
                            VatAmount = total - sSub,
                            TotalAmount = total,
                            TransactionDate = d.Status == ReservationStatus.CheckedOut ? checkIn.AddDays(1) : today,
                            AddedByUserId = reception.Id
                        });
                        totalAccommodation += total;
                    }

                    // Ödemeler
                    if (d.PrePay > 0)
                    {
                        db.Payments.Add(new Payment
                        {
                            ReservationId = res.Id,
                            Amount = d.PrePay,
                            Method = seq % 2 == 0 ? PaymentMethod.CreditCard : PaymentMethod.BankTransfer,
                            PaymentType = PaymentType.Deposit,
                            PaymentDate = checkIn.AddDays(-2),
                            ReferenceNo = $"REF-{today.Year}-{seq:000}A",
                            Description = "Rezervasyon ön ödemesi",
                            ReceivedByUserId = reception.Id
                        });
                    }

                    if (d.Status == ReservationStatus.CheckedOut)
                    {
                        var remaining = totalAccommodation - d.PrePay;
                        if (remaining > 0)
                        {
                            db.Payments.Add(new Payment
                            {
                                ReservationId = res.Id,
                                Amount = remaining,
                                Method = seq % 3 == 0 ? PaymentMethod.Cash : PaymentMethod.CreditCard,
                                PaymentType = PaymentType.Checkout,
                                PaymentDate = checkOut.AddHours(11),
                                ReferenceNo = $"REF-{today.Year}-{seq:000}B",
                                Description = "Check-out hesap kapatma ödemesi",
                                ReceivedByUserId = reception.Id
                            });
                        }

                        var invSub = Math.Round(totalAccommodation / 1.10m, 2);
                        db.Invoices.Add(new Invoice
                        {
                            InvoiceNumber = $"FTR-{today.Year}-{seq:0000}",
                            ReservationId = res.Id,
                            GuestId = guest.Id,
                            IssueDate = checkOut.AddHours(11),
                            SubTotal = invSub,
                            VatRate = 10m,
                            VatAmount = totalAccommodation - invSub,
                            DiscountAmount = 0m,
                            TotalAmount = totalAccommodation,
                            PaidAmount = totalAccommodation,
                            Balance = 0m,
                            Notes = "Teşekkür eder, tekrar bekleriz.",
                            IssuedByUserId = admin.Id
                        });
                    }
                }

                // Oda durum tutarlılığı
                if (d.Status == ReservationStatus.CheckedIn)
                {
                    room.Status = RoomStatus.Occupied;
                }

                seq++;
            }

            // Bazı kirli ve bakımda odalar (gerçekçi otel görünümü ve Housekeeping ekranı için)
            var dirtyRoomNos = new[] { "101", "104", "205" };
            foreach (var rNo in dirtyRoomNos)
            {
                var r = rooms.First(x => x.RoomNumber == rNo);
                r.Status = RoomStatus.Dirty;
                db.HousekeepingTasks.Add(new HousekeepingTask
                {
                    RoomId = r.Id,
                    AssignedToUserId = rNo == "101" ? hk.Id : null,
                    Status = rNo == "101" ? HousekeepingStatus.Cleaning : HousekeepingStatus.Dirty,
                    Priority = rNo == "104" ? TaskPriority.High : TaskPriority.Normal,
                    Notes = rNo == "104" ? "Erken check-in bekleniyor, öncelikli temizlik." : "Check-out sonrası standart temizlik.",
                    CreatedAt = DateTime.Now.AddHours(-3),
                    StartedAt = rNo == "101" ? DateTime.Now.AddMinutes(-45) : null
                });
            }

            var maintRoom = rooms.First(x => x.RoomNumber == "110");
            maintRoom.Status = RoomStatus.Maintenance;
            maintRoom.Notes = "Klima bakımı nedeniyle geçici olarak kapalı.";

            db.ActivityLogs.Add(new ActivityLog
            {
                UserId = admin.Id,
                Username = "admin",
                Module = "Sistem",
                Action = "İlk Kurulum",
                Details = "Örnek veriler (30 oda, 4 oda tipi, 20 müşteri, 15 rezervasyon, 4 kullanıcı) başarıyla yüklendi.",
                CreatedAt = DateTime.Now
            });

            await db.SaveChangesAsync();
        }
    }
}
