# Near Cafe Finder

## Run

1. Open a terminal in `NearCafeFinder`.
2. Run `dotnet restore`
3. Before the first run with a new, empty database, set passwords for the seeded demo accounts in PowerShell:

   ```powershell
   $env:SeedUsers__AdminPassword = "choose-a-strong-admin-password"
   $env:SeedUsers__OwnerPassword = "choose-a-strong-owner-password"
   $env:SeedUsers__UserPassword = "choose-a-strong-user-password"
   ```

4. Run `dotnet run`
5. Open the URL printed in the terminal.

The application automatically creates `NearCafeFinder.db` and demo data at startup. The seeded account emails are `admin@cafe.local`, `owner@cafe.local`, and `user@cafe.local`; their passwords come from the environment variables above and are not stored in the repository. Existing databases with users are not reseeded.

## Technologies

- ASP.NET Core 8 MVC
- C#
- Entity Framework Core 8
- SQLite
- Bootstrap 5
- HTML, CSS and JavaScript
- Leaflet and OpenStreetMap
- Visual Studio / VS Code
- Git and GitHub

## Implemented features

- Role-based registration and login with PBKDF2 password hashing
- Cafe search by area and browser geolocation
- Haversine distance calculation
- Rating, Wi-Fi and parking filters
- Approved-cafe details, menus, reviews and directions
- Owner cafe submission and menu management
- Address-based map coordinates using OpenStreetMap Nominatim
- Admin counts, listing approval/rejection and review removal
- Mobile-responsive interface
