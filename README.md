# Booking Desk

Booking Desk is a Windows desktop application for managing rooms, events, and reservations. Its WPF interface uses a light neutral palette with a muted green accent. It stores data locally in SQLite and works offline after installation.

## Run on Windows

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then run these commands from the repository root.

```powershell
dotnet build BookingDesk/BookingDesk.csproj -c Release
dotnet run --project BookingDesk
```

You can also open `BookingDesk/BookingDesk.csproj` in Visual Studio with the **.NET desktop development** workload. The first launch creates and seeds `%LOCALAPPDATA%\BookingDesk\booking_system.db`. For a consistent backup, close all instances of the app before copying the database.

## Book a room

- Use **Rooms** to add, edit, search, and filter rooms. Mark a room unavailable to retire it while keeping booking history.
- Use **Events** to maintain event details. Select an event and click **Book room** to open a linked booking with the event date and times filled in.
- Use **Bookings** to create or edit standalone and linked reservations, filter by date and status, and confirm, cancel, or complete a booking.
- The dashboard shows today’s bookings and upcoming events. Active bookings are pending or confirmed and have yet to end. Total revenue sums completed bookings.

Times use local 24-hour time (`HH:mm`) and each booking fits within a single day. Reservations for the same room can touch at their boundaries. All statuses except Cancelled reserve the time slot. The amount updates as you edit the slot, and existing bookings retain their original amount when the room rate changes unless the reservation is rescheduled. Deleting an event clears its booking links while retaining the reservations.

## Verify or publish

Run the SQLite and view-model smoke checks on Windows or Linux with the .NET 8 SDK.

```sh
dotnet run --project tests/BookingDesk.Smoke -c Release
```

To build a self-contained Windows x64 distribution, run the following command and distribute the full publish directory.

```powershell
dotnet publish BookingDesk/BookingDesk.csproj -c Release -r win-x64 --self-contained true
```

## Local sign-in

On first launch, the person deploying Booking Desk sets distinct passwords for the built-in `admin` and `employee` accounts. Each password must be at least 12 characters. Keep the admin password private and share only the employee password with the employee.

- **Admin** can manage rooms and events, create and edit bookings, change their status, and view revenue.
- **Employee** can view rooms and events and create pending standalone or event-linked bookings. An admin can review those bookings and change their status.

Use **Sign out** to switch accounts. Both app accounts share the bookings database when they use the same Windows profile. Separate Windows profiles and separate PCs have separate databases. Access to the SQLite file is governed by Windows file permissions.
