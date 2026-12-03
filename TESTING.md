# Testing

## Automated tests (xUnit)

Run with `dotnet test`. All tests pass (23/23).

| # | Test class | Test | Purpose |
| --- | --- | --- | --- |
| 1 | LeaveCalculatorTests | BusinessDays_MondayToFridayCountsFive | Counts five working days |
| 2 | LeaveCalculatorTests | BusinessDays_ExcludesWeekends | Friday-to-Monday counts two days |
| 3 | LeaveCalculatorTests | BusinessDays_EndBeforeStart_ReturnsZero | Rejects inverted ranges |
| 4 | LeaveCalculatorTests | BusinessDays_WeekendOnly_ReturnsZero | Weekend-only selection yields zero |
| 5 | LeaveCalculatorTests | Overlaps (5 cases) | Date-range overlap logic |
| 6 | LeaveCalculatorTests | HoursBetween (4 cases) | Undertime hour calculation |
| 7 | LeaveCalculatorTests | FormatTime_RendersTwelveHourTime | 24-hour to 12-hour formatting |
| 8 | PasswordHasherTests | Hash_VerifyRoundTrip | Password hashing round trips |
| 9 | PasswordHasherTests | Verify_RejectsWrongPassword | Wrong password rejected |
| 10 | PasswordHasherTests | Verify_RejectsEmptyInput | Empty input rejected |
| 11 | PasswordHasherTests | Hash_ProducesDifferentSalts | Salts are random |
| 12 | PasswordHasherTests | Verify_RejectsMalformedHash | Malformed hash rejected |
| 13 | ReviewServiceTests | ApproveLeave_DeductsBalance | Approval deducts leave credits |
| 14 | ReviewServiceTests | ApproveLeave_InsufficientBalance_Fails | Insufficient balance blocks approval |
| 15 | ReviewServiceTests | ReviewLeave_AlreadyProcessed_Fails | Re-reviewing is blocked |
| 16 | ReviewServiceTests | ApproveOvertime_UpdatesStatus | Overtime approval updates status |

## Manual UI test cases

| # | Area | Steps | Expected |
| --- | --- | --- | --- |
| 1 | Login | Sign in as `admin` / `Password123!` | Redirects to dashboard |
| 2 | Login | Sign in with wrong password | Shows "Invalid username or password." |
| 3 | Login | Sign in as `juan.delacruz` | Dashboard shows employee view (no review queue) |
| 4 | Employees | Add a new employee with duplicate username | Validation error shown |
| 5 | Employees | Delete an employee with request history | Blocked with explanatory message |
| 6 | Departments | Delete a department with employees | Blocked with count shown |
| 7 | Leave types | Delete a leave type in use | Blocked |
| 8 | Leave | File leave spanning a weekend | Working days exclude weekends |
| 9 | Leave | File leave exceeding the balance | Server-side error shown |
| 10 | Leave | Approve leave as manager | Balance deducted, status Approved |
| 11 | Overtime | File overtime with 0 hours | Client + server validation reject |
| 12 | Undertime | File undertime where end time is earlier | Validation error |
| 13 | Review queue | Approve from the dashboard | Row updates and queue refreshes (AJAX) |
| 14 | SmartReview | Open a pending request as manager | Advice panel shows recommendation |
| 15 | Search | Type in the employee search box | Table filters live (AJAX) |
| 16 | Access | Employee opens `/Employees` | Access denied page |

## Notes

- Validation is enforced both client-side (jQuery Unobtrusive) and server-side
  (DataAnnotations + IValidatableObject + business rules).
- All database queries use bound parameters; ownership is checked by the
  signed-in user's id rather than a client-supplied value.
