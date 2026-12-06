# DB Hotel Reservation System 🏨

A modern, responsive desktop hotel reservation and front-desk management system built with **C#** and **Windows Forms (.NET)** in Visual Studio.

---

## 🌟 Key Features

### 1. Landing Screen (`Home`)
- **Visual Branding**: Designed with an aesthetic burgundy and warm cream color scheme (`#7A1F3E`, `#3D2A30`, `#F7E3C8`).
- **Hero Banner**: Features background imagery, custom typography, and clear calls to action.
- **Fluid Navigation**: Instant switching to room listings and reservation flows.

### 2. Room & Suite Showcase (`Form2`)
- **Stay Filter**: Check-In / Check-Out date selection with guest count controls.
- **Room Catalog**: Card grid showcasing available accommodations (Standard, Suite, Deluxe) with specifications (bed count, floor area in m², and pricing per night).
- **Direct Booking**: One-click booking triggers directly linked to the reservation pipeline.
- **Availability Check**: Direct link to the front-desk dashboard.

### 3. Reservation & Billing (`Form3`)
- **Guest Details**: Name and phone number collection with clean input styling.
- **Service Add-ons**: Optional checkboxes for extra amenities (Restaurant Meals, Laundry, Spa, Airport Pickup, Gym) with clear itemized rates.
- **Payment Gateway Options**: Support for local and alternative payment methods including CBE, Telebirr, and other providers.
- **Room Summary Card**: Real-time room summary and rate overview prior to confirmation.

### 4. Front-Desk / Admin Dashboard (`Form4`)
- **Key Metrics Overview**: Real-time summary cards for:
  - Total occupied rooms (e.g., 18 of 40)
  - Today's arrivals
  - Today's departures
  - Pending payments
- **Arrivals Tracker**: Tabular overview showing guest name, assigned room number, and payment status tags (`paid` / `pending`).
- **Inventory Overview**: Breakdown of available rooms categorized by type.
- **Sidebar Menu**: Quick access to all core sections of the app.

### 5. UI & Responsiveness Engine
- **Custom Curvature**: Handled via `GraphicsPath` clipping for rounded cards, picture frames, and action buttons.
- **Adaptive Fullscreen Layout**: Centered content columns and standard right-aligned contact headers on wide and high-resolution monitors.

---

## 📋 Business Rules

### Room Availability

- Only rooms with an `Available` status can be assigned to a new reservation.
- The requested room type is matched before another available room is considered.
- When a reservation is confirmed, the assigned room becomes `Occupied`.
- A checked-out room becomes `Cleaning` until an administrator releases it.
- Cleaning staff or an administrator can return a cleaned room to `Available` status.

### Reservations

- A reservation must include the guest's full name and phone number.
- The check-out date must be later than the check-in date.
- Each reservation is assigned a room and contains its room type, dates, guest details, and total price.
- The total price is calculated from the nightly room rate, number of nights, and selected services.
- A reservation cannot be confirmed when no room is available.

### Additional Services

- Guests may select restaurant meals, laundry, spa, airport pickup, and gym services.
- Each selected service adds its applicable fee to the reservation total.
- Service selections are recalculated whenever they are changed.

### Payments

- Supported payment channels include CBE, Telebirr, and other payment methods.
- A payment reference or receipt code is required before a reservation can be submitted.
- New reservations have a `Pending Verification` payment status.
- Administrators can verify or reject reservation payments from the dashboard.

### Dashboard Management

- Administrators can view reservation arrivals, room availability, and pending payments.
- Administrators can search the reservations table by guest, room, or transaction reference.
- An active guest can be checked out only after selecting the reservation.
- Checking out a guest changes the reservation status to `Departed` and the room status to `Cleaning`.
- Reservation, room, service, and user data is persisted in **SQL Server** (`HotelReservationDB`) via the REST API (`HotelReservation.BusinessApi`), with automatic in-memory fallback when offline.

### 6. Location & Directions (`Form7`)
- Interactive map centered on **Debre Berhan University, Ethiopia** (`9.6572, 39.5206`) using `GMap.NET` (`GoogleMap` tiles).
- Calculates straight-line distance, estimated driving distance, and travel time from preset Ethiopian cities, coordinates, or IP-detected location, with one-click Google Maps directions.

### 7. Bilingual Voice Assistance (`VoiceAssistant.cs`)
- Optional accessibility mode (default **OFF**, toggleable via **Voice: OFF/ON** or `Ctrl+M`, language toggle `Ctrl+L`) supporting **English** and **Amharic (አማርኛ)**.
- Provides Text-to-Speech navigation, live microphone listening, and client Q&A for room availability, services, pricing, booking, and hotel location.

---

## 🛠️ Technology Stack

- **Desktop Presentation Layer:** C# / .NET Framework 4.7.2 Windows Forms (`HotelReservation`), `GMap.NET.WindowsForms`, `System.Speech`
- **Business / API Layer:** ASP.NET Core Web API (.NET 10) (`HotelReservation.BusinessApi`), Swagger/OpenAPI, `IPasswordHasher<User>`, `ILogger`
- **Data Layer:** EF Core 10 Code-First (`HotelReservation.Data`) with Microsoft SQL Server (`HotelReservationDB`)
- **UI Engine:** GDI+ (`System.Drawing`, `System.Drawing.Drawing2D`)
- **IDE:** Visual Studio 2022 / 2026

---

## 📂 Three-Tier Project Architecture

```text
HotelReservation.slnx
├── HotelReservation/                  # Presentation Layer (WinForms Desktop App)
│   ├── ApiClient.cs                   # HttpClient wrapper communicating with BusinessApi
│   ├── DataStore.cs                   # API-synchronized client cache
│   ├── VoiceAssistant.cs              # Bilingual English/Amharic voice & Q&A assistant
│   ├── Form1.cs                       # Home, AdminLoginForm, RegisterStaffForm
│   ├── Form2.cs                       # Rooms & Suites catalog & filter
│   ├── Form3.cs                       # Reservation, Services & Payment submission
│   ├── Form4.cs                       # Admin dashboard & arrivals management
│   ├── Form6.cs                       # Room & service price/status management
│   └── Form7.cs                       # Debre Berhan University map & directions
├── HotelReservation.BusinessApi/      # Business / API Layer (ASP.NET Core Web API)
│   ├── Controllers/                   # Users, Rooms, Services, Reservations CRUD
│   ├── DTOs/                          # Request/Response DTOs with validation
│   ├── Services/                      # Business logic interfaces & implementations
│   ├── Middleware/                    # Global exception handling
│   └── Seed/DbSeeder.cs               # Initial rooms, services, reservations, admin user
└── HotelReservation.Data/             # Data Layer (EF Core Code-First)
    ├── Entities/                      # User, UserProfile, Room, Reservation, HotelService, ReservationService
    ├── Context/AppDbContext.cs        # DbSets & Fluent API relationship mappings
    └── Migrations/                    # EF Core migrations for SQL Server
```

### Database Setup & Running in Visual Studio
1. Apply migrations (or start `HotelReservation.BusinessApi` which runs `MigrateAsync()` and seeds automatically):
   ```powershell
   dotnet ef database update --project HotelReservation.Data --startup-project HotelReservation.BusinessApi
   ```
2. In Visual Studio, right-click the **Solution** → **Configure Startup Projects...** → **Multiple startup projects** → set **Start** for both `HotelReservation.BusinessApi` (`http` profile on `http://localhost:5050`) and `HotelReservation`.
