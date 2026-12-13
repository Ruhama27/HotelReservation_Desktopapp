# DB Hotel Reservation System 🏨

A modern, three-tier, event-driven hotel reservation and front-desk management system built with **C#**, **Windows Forms (.NET Framework 4.7.2)**, **ASP.NET Core Web API (.NET 10)**, and **Entity Framework Core (SQL Server)** in Visual Studio for **Debre Berhan University (Group 4)**.

---

## 🌟 Key Features

### 1. Landing Screen (`Home` / `Form1`)
- **Visual Branding**: Burgundy and warm cream color scheme (`#7A1F3E`, `#3D2A30`, `#F7E3C8`).
- **Fluid Navigation**: Header links to **Home**, **Rooms and Suites**, **Services**, **View Location**, **Dashboard**, and **Book Now**.
- **Protected Admin Access & Registration**: `AdminLoginForm` authenticates against `/api/users/login` (`IPasswordHasher<User>`) and includes `RegisterStaffForm` (`/api/users/register`).

### 2. Room & Suite Showcase (`Form2`)
- **Category & Bed Filtering**: Exact-match filtering by **Room Category** (`Standard`, `Deluxe`, `Suite`) and **Number of Beds** (`1 Bed`, `2 Beds`, `3 Beds`) with live grid reflow.
- **Synced Room Catalog**: Responsive card grid showcasing rooms (`Standard`, `Deluxe`, `Family / Executive Suites`) synced with admin updates in `Form6` (room type, bed count, nightly price, and availability status) with one-click booking.

### 3. Reservation, Services & Billing (`Form3`)
- **Guest Intake & Validation**: Validates guest name, phone number, check-in/check-out dates (up to **7 days / 1 week** before arrival), and payment reference.
- **Dynamic Add-on Services**: Live-synced hotel services from SQL Server (e.g., Restaurant meals, Laundry, Spa, Airport pickup, Gym) with real-time total calculation.
- **Payment Channels**: Supports **CBE**, **Telebirr**, and **Cash on Arrival**.
- **API Booking**: Submits `POST /api/reservations` (using ISO-8601 dates) to allocate an available room, record selected services, and mark the room `Occupied` in SQL Server.

### 4. Front-Desk / Admin Dashboard (`Form4`)
- **Live Metrics Overview**: Real-time summary cards for occupied rooms, today's arrivals, today's departures, pending payments, and room availability by type.
- **Arrivals & Payments Table**: Searchable `DataGridView` with **Verify Payment**, **Reject**, **Check Out**, and **Delete** actions synced with SQL Server.
- **Admin Profile & Navigation**: **Admin Profile** button to view and update full name, phone, email, and profile image, plus a **Back** button to return to Home.
- **Admin Room Release**: Move checked-out rooms from `Cleaning` back to `Available`.

### 5. Room & Service Management (`Form6`)
- **Full CRUD Management**:
  - **`+ Add Room`** / **`Remove Room`** (with **Number of Beds** support and a safety check preventing deletion of rooms with reservation history).
  - **`+ Add Service`** / **`Remove Service`** to customize service offerings.
  - Inline editing of room types, **Number of Beds**, nightly prices, room statuses, and service prices/availability saved via `PUT /api/rooms/{id}` and `PUT /api/services/{id}` and synced to `Form2`.

### 6. Location & Directions (`Form7`)
- **Interactive Map**: Centered on **Debre Berhan University, Ethiopia** (`9.6572, 39.5206`) using `GMap.NET` (`GoogleMap` tiles).
- **Distance & Route Finder**: Calculates direct distance, estimated driving distance, and travel time from Ethiopian cities, coordinates, or IP-detected location, plus one-click **Open Directions in Google Maps**.

### 7. UI & Responsiveness Engine
- **Custom Curvature**: `GraphicsPath` clipping for rounded cards, frames, and action buttons.
- **Adaptive Layout**: Responsive headers, centered grids, and clean resizing across screen sizes.

---

## 📋 Business Rules

### Room Availability
- Only rooms with an `Available` status can be assigned to a new reservation.
- The requested room type is matched before any fallback available room is considered.
- Confirming a reservation changes the assigned room status to `Occupied`.
- Checking out a guest changes the reservation status to `Departed` and the room status to `Cleaning` until released to `Available`.

### Reservations & Services
- Guest full name, phone number, valid date range (`CheckOut > CheckIn`, `CheckIn` between today and 7 days ahead), and payment reference are required.
- Unverified `"Active"` reservations where the guest does not appear within 7 days of check-in are automatically marked `"Cancelled"` and their assigned room is released to `Available`.
- Total price is calculated from `(Nights × NightlyRate) + SelectedServices`.
- Admin additions, removals, or updates in `Form6` immediately reflect across booking (`Form3`) and the room showcase (`Form2`).

### Data Persistence & Security
- Passwords are hashed using ASP.NET Core `IPasswordHasher<User>` and never returned in API DTOs.
- All rooms, services, reservations, and staff accounts are persisted in **SQL Server** (`HotelReservationDB`) via `HotelReservation.BusinessApi`, with graceful in-memory fallback if the API is offline.

---

## 🛠️ Technology Stack

- **Desktop Presentation Layer:** C# / .NET Framework 4.7.2 Windows Forms (`HotelReservation`), `GMap.NET.WindowsForms`
- **Business / API Layer:** ASP.NET Core Web API (.NET 10) (`HotelReservation.BusinessApi`), Swagger/OpenAPI, `IPasswordHasher<User>`, `ILogger`
- **Data Layer:** EF Core 10 Code-First (`HotelReservation.Data`) with Microsoft SQL Server (`HotelReservationDB`)
- **UI Engine:** GDI+ (`System.Drawing`, `System.Drawing.Drawing2D`)
- **IDE:** Visual Studio 2022 / 2026

---

## 🗄️ Database Design & REST API

### Entity Relationships (`HotelReservation.Data`)
- **One-to-One (`1 : 1`)**: `User` ↔ `UserProfile`
- **One-to-Many (`1 : N`)**: `Room` → `Reservations`
- **Many-to-Many (`M : N`)**: `Reservation` ↔ `HotelService` via `ReservationService`

### API Endpoints (`HotelReservation.BusinessApi`)
| Controller | Endpoints | Description |
|---|---|---|
| `UsersController` | `GET /api/users`, `GET /api/users/{username}`, `PUT /api/users/profile`, `POST /api/users/register`, `POST /api/users/login`, `POST /api/users/change-password` | Staff registration, hashed login, user listing & profile updates |
| `RoomsController` | `GET/POST/PUT/DELETE /api/rooms`, `PATCH /api/rooms/{roomNumber}/available` | Room inventory CRUD & cleaning release |
| `ServicesController` | `GET/POST/PUT/DELETE /api/services` | Hotel services CRUD |
| `ReservationsController` | `GET/POST/PUT/DELETE /api/reservations`, `GET /api/reservations/summary`, `PATCH .../verify-payment`, `PATCH .../reject-payment`, `PATCH .../checkout` | Reservation CRUD, dashboard statistics, payment & stay actions |
| `Health` | `GET /api/health` | API health check |

---

## 📂 Three-Tier Project Architecture

```text
HotelReservation.slnx
├── HotelReservation/                  # Presentation Layer (WinForms Desktop App)
│   ├── ApiClient.cs                   # HttpClient wrapper communicating with BusinessApi
│   ├── DataStore.cs                   # API-synchronized client cache
│   ├── Form1.cs                       # Home, AdminLoginForm, RegisterStaffForm
│   ├── Form2.cs                       # Rooms & Suites catalog & filter
│   ├── Form3.cs                       # Reservation, Services & Payment submission
│   ├── Form4.cs                       # Admin dashboard & arrivals management
│   ├── Form6.cs                       # Room & service add/remove/edit management
│   └── Form7.cs                       # Debre Berhan University map & directions
├── HotelReservation.BusinessApi/      # Business / API Layer (ASP.NET Core Web API)
│   ├── Controllers/                   # Users, Rooms, Services, Reservations CRUD
│   ├── DTOs/                          # Request/Response DTOs with validation
│   ├── Services/                      # Business logic interfaces & implementations
│   ├── Middleware/                    # Global exception handling
│   └── Seed/DbSeeder.cs               # Initial rooms, services, reservations, admin user
├── HotelReservation.Data/             # Data Layer (EF Core Code-First)
│   ├── Entities/                      # User, UserProfile, Room, Reservation, HotelService, ReservationService
│   ├── Context/AppDbContext.cs        # DbSets & Fluent API relationship mappings
│   └── Migrations/                    # EF Core migrations for SQL Server
└── DB_Hotel_Reservation_Presentation.pptx
```

### Database Setup & Running in Visual Studio
1. Apply migrations (or start `HotelReservation.BusinessApi` which runs `MigrateAsync()` and seeds automatically):
   ```powershell
   dotnet ef database update --project HotelReservation.Data --startup-project HotelReservation.BusinessApi
   ```
2. In Visual Studio, right-click the **Solution** → **Configure Startup Projects...** → **Multiple startup projects** → set **Start** for both `HotelReservation.BusinessApi` (`http` profile on `http://localhost:5050`) and `HotelReservation` (keep `HotelReservation.Data` as **None**).
