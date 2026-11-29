# Member 4 SQL Objects

## Payment status and total maintenance

`database/triggers.sql` keeps the settled payment total and aggregate payment status on `Project_Assignment` synchronized with `Payment` rows. It handles inserts, updates, deletes, status changes, and moving a payment between assignments. A payment is included in the total only while its `Payment_Status` is `Paid`. The triggers reject a paid amount that would exceed the assignment price.

This is one Member 4 payment-maintenance responsibility implemented with three event-specific MariaDB triggers, because MariaDB triggers are defined separately for insert, update, and delete events.

## Average rating function

`database/functions.sql` defines `fn_average_freelancer_rating(p_freelancer_id)`. It returns the average of `Review.Rating` for rows where `Review.Receiver_ID` equals the freelancer's user ID, rounded to two decimal places. It returns `NULL` when there are no ratings, which distinguishes an unrated freelancer from a freelancer with a zero rating.

Example call after the shared schema is loaded:

```sql
SELECT fn_average_freelancer_rating(17) AS average_rating;
```

## Required shared schema contract

The repository's shared schema is still pending, so load that schema before these routines. It must provide:

### `Project_Assignment`

- `Project_ID` and `Freelancer_ID` as the assignment key.
- `Price DECIMAL(10,2) NOT NULL`.
- `Amount_Paid DECIMAL(12,2) NOT NULL DEFAULT 0.00`.
- `Payment_Status` able to store `Unpaid`, `Partially Paid`, or `Paid`, defaulting to `Unpaid`.

### `Payment`

- `Payment_ID` primary key.
- `Project_ID` and `Freelancer_ID` that identify the assigned project/freelancer pair.
- `Amount DECIMAL(10,2) NOT NULL` and a constraint that it is greater than zero.
- `Payment_Status` with the value `Paid` for settled transactions; other allowed values may include `Pending`, `Failed`, or `Refunded`.
- The payment's project/freelancer pair should reference `Project_Assignment(Project_ID, Freelancer_ID)`.

### `Review`

- `Receiver_ID` identifying the reviewed user's ID.
- `Rating` containing values from 1 through 5.

Use InnoDB for the payment and assignment tables so a rejected payment rolls back with the statement. Confirm these names and status values with the shared-schema owner before integration; the existing draft SQL has not finalized them.

## Install order

1. Create the shared user, project, and assignment tables.
2. Add the Member 4 payment/review columns and constraints above.
3. Run `database/functions.sql` and `database/triggers.sql` in MariaDB (for example, through the MariaDB CLI or phpMyAdmin).

These files use MariaDB syntax, consistent with the project README. The old `origin/shared/sql:SQL_query.sql` draft uses SQL Server syntax and must not be mixed into a MariaDB install unchanged.
