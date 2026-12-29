# Shahna (شحنة): EV Charging Station Management

[![Build and test](https://github.com/aymanalwani/Shahna-EV-Charging/actions/workflows/build.yml/badge.svg)](https://github.com/aymanalwani/Shahna-EV-Charging/actions/workflows/build.yml)

A web system for running a network of electric-vehicle charging stations. It covers the station owner, the station managers, the staff at the charger and the drivers, all in one ASP.NET Core MVC app.

The interface is Arabic first (RTL), with an English switch and a dark mode.

> الموقع بالعربي أساساً، وفيه زر للتبديل للإنجليزي ووضع ليلي.

## Live demo

**Link: coming soon.**

Sign in with one of these demo accounts:

| Role | Email | Password |
|---|---|---|
| Station admin | `admin@shahna.local` | `ShahnaAdmin2005@@` |
| Staff | `staff@shahna.local` | `ShahnaStaff2005##` |
| Customer | `customer@shahna.local` | `ShahnaCustomer2005$$` |

**Try the full flow:**
1. Sign in as **Staff** and start a session with a new plate number, for example `33-12345`.
2. The plate isn't registered yet, so you'll be asked to add the customer. A temporary password appears on screen, so any email works for the tour. To also try the email codes (forgot password, change password), use an email you can open.
3. Sign out and sign in as your new customer. You'll set your own password, then see the session in progress.
4. Back as **Staff**, end the session with a kWh reading and any photo. The customer now has the price and the points.
5. Sign in as **Station admin** to see the session in the reports, plus pricing, offers and staff.

Demo data, including any email you enter, is deleted from time to time. Only use an email that belongs to you.

## Screenshots

**Owner:** network overview and stations

![Owner overview](docs/screenshots/owner-dashboard.png)
![Owner stations](docs/screenshots/owner-stations.png)

**Station admin:** dark mode and the English interface

![Station admin overview in dark mode](docs/screenshots/admin-dashboard-dark.png)
![Pricing in English](docs/screenshots/admin-pricing-en.png)

**Staff and customer:** built for the phone

<p>
  <img src="docs/screenshots/staff-active-sessions.png" width="24%" alt="Staff: sessions charging now">
  <img src="docs/screenshots/customer-home.png" width="24%" alt="Customer home">
  <img src="docs/screenshots/customer-wallet.png" width="24%" alt="Customer points wallet">
  <img src="docs/screenshots/customer-stations.png" width="24%" alt="Stations map">
</p>

## What each role can do

**Owner** (runs the whole network)
- Add, edit and disable stations, with the location picked on a map
- Create station admin accounts and manage their subscriptions
- Set loyalty tiers (Bronze, Silver, Gold, Platinum), points per dinar and connector types
- Add reward partners whose offers customers buy with points
- Answer support tickets from admins and customers

**Station admin** (manages one station)
- Price schedule by time of day (a session that crosses two time slots is priced per slot)
- "Happy hour" offers that multiply the points earned
- Add and manage staff, and see each staff member's daily log
- Daily and monthly reports, customer reviews and the meter photo of each session

**Staff** (at the charger)
- Start a session by plate number and register a new customer on the spot
- End the session with the kWh reading and a photo of the meter; price and points are calculated automatically

**Customer** (the driver)
- Station map, charging history and the current session
- Points wallet, tier progress and redeeming partner rewards for a coupon code
- Rate a finished session and open support tickets

## Tech stack

- ASP.NET Core MVC on .NET 10, Razor views
- SQL Server with Entity Framework Core 10 (database first)
- Bootstrap 5.3 (RTL and LTR builds), Bootstrap Icons and the IBM Plex Sans Arabic font, all served locally
- Leaflet and OpenStreetMap for the maps
- BCrypt for passwords, MailKit for email codes

## Security

- Passwords are hashed with BCrypt; temporary passwords are random and must be changed on first sign-in
- An account locks for 15 minutes after 5 failed sign-ins, and changing the password signs out other devices
- Every role has its own area, and every query is scoped to the signed-in user, so a user can't open another user's records by changing an id in the URL
- Every form is protected against CSRF; Razor encodes all output, so there's no raw HTML from users
- Sign-in, forgot password and code pages are rate limited (5 tries per 5 minutes)
- Uploaded meter photos are checked by file content, not only by extension, and are stored outside the public web folder
- Security headers (X-Frame-Options, X-Content-Type-Options, Referrer-Policy) and HSTS in production
- No secrets in the repository: the email password lives in .NET user secrets locally and in the host settings in production
- "Deleting" a station, admin or staff member disables it, so past sessions and reports stay intact

## Project structure

```
ChargingStation/
├── Controllers/   one controller per role, plus Account (sign-in, codes, passwords)
├── Models/        EF Core entities and the DbContext
├── Services/      session pricing and points (no database access, unit tested)
├── Helpers/       validation, password rules, session auth filter, language helper
├── Views/         Razor views per role, plus shared layouts
└── wwwroot/brand/ design system (CSS tokens, scripts, fonts, icons)
ChargingStation.Tests/     xUnit tests for pricing and points
Database/
└── ChargingStation.sql   full schema and starter data
```
