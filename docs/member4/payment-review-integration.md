# Member 4 payment and review integration

The payment and review pages use the ASP.NET Core MVC application in `FreelancingPlatform` and its SQL Server `FreelancingDbContext`.

## What is connected

- MVC cookie sign-in validates the stored ASP.NET Identity password hash and issues a user ID and approved role claim.
- Payment history is loaded from `Payment` and scoped to the signed-in client's projects or freelancer account. Admin and manager pages show platform records.
- Review cards are loaded from `Review` and scoped to the signed-in receiver. The freelancer page calls `dbo.fn_average_freelancer_rating` for the average shown above the cards.
- Forms that sign users out use POST and the MVC antiforgery token.
- Payment pages display recorded entries only; they do not collect card details or process charges.

## Database requirements

Use the SQL Server schema and objects from `FreelancingPlatform/DatabaseScripts/SQL_query.sql`. The ASP.NET app expects the `DefaultConnection` connection string to be supplied through local user secrets or deployment configuration. Do not commit a real database password.

The user's SQL Server account must have read access to `User`, `Client`, `Freelancer`, `Project`, `Payment`, and `Review`, plus permission to execute `dbo.fn_average_freelancer_rating`.

## Manual verification checklist

1. With the app running over HTTPS and a configured SQL Server database, sign in with a valid account whose password was stored by the existing password-hashing service.
2. Confirm an anonymous request to each payment or review page redirects to Login.
3. Sign in as a client and confirm only payments for that client's projects appear.
4. Sign in as a freelancer and confirm only that freelancer's payments and received reviews appear.
5. Confirm admin and manager accounts can reach their payment monitoring pages, while other roles are denied.
6. Compare the freelancer average on the review page with `SELECT dbo.fn_average_freelancer_rating(<freelancer-user-id>)`.
7. Confirm empty payment or review tables show an empty-state message and no sample records.
8. Sign out and confirm the protected pages require sign-in again.

## Verification status

- The MVC controllers, role checks, login flow, and data-backed views are implemented on `member4/backend-integration`.
- The SQL Server payment trigger handles INSERT, UPDATE, and DELETE statements with set-based earnings deltas; the freelancer-rating function is also present. Their database behavior has not been executed from this environment.
- `dotnet build` could not run because no .NET SDK is installed in this environment.
- The manual database checks and final screenshots remain pending and must be completed on a machine with the .NET 10 SDK and access to the team's configured SQL Server database.
