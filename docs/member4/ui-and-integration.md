# Member 4 UI and Integration Notes

## Screens in this branch

| UI number | Screen | Page |
|---|---|---|
| 10 | Freelancer Payments | `payments/freelancer.php` |
| 11 | Freelancer Reviews | `reviews/freelancer.php` |
| 18 | Client Payments | `payments/client.php` |
| 19 | Client Reviews | `reviews/client.php` |
| 26 | Administrator Disputes UI | `admin/disputes.php` |

The payment and review screens follow the supplied SkillForgeAI references. All displayed records are fixtures and must be replaced by records from the integrated backend before presenting the screens as live.

## Disputes coordination with Member 5

The dispute UI follows the proposed fields in `docs/member5/database-design.md`. The screen needs a case identifier, project identifier/title, issue description, status, and a resolution note when an administrator marks a case resolved. Suggested data mapping:

| UI field/action | Proposed dispute field |
|---|---|
| Case | `dispute_id` |
| Project | `project_id` plus the project title from the project record |
| Issue | `description` |
| Status | `status` |
| Mark Resolved / resolution dialog | set `status` to `Resolved`, save `resolution`, set `admin_id` and `resolved_at` |

The dispute data draft is not final: an earlier shared SQL draft uses a `Complaint` table with `Complaint_ID`, `Complaint`, and `Complaint_Status`, while Member 5's design proposal uses a `Dispute` entity. Confirm the final table and column names with Member 5 before wiring the page to database writes. The current action only updates the screen in the browser and does not persist a resolution.

## Preview

Serve the repository through PHP/Apache and open the five page paths above. The repository currently has no shared login/session or database connection implementation, so these pages use a demo-account label and sample rows. Replace fixtures with authorized role-specific data when the team backend is integrated.
