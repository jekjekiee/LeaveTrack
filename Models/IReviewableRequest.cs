namespace LeaveManagement.Models;

/// <summary>
/// Common shape shared by every request type so the base request controller can
/// handle the cross-cutting Index / Details / Delete flows once.
/// </summary>
public interface IReviewableRequest
{
    int Id { get; set; }
    int EmployeeId { get; set; }
    RequestStatus Status { get; set; }
    DateTime FiledAt { get; set; }
    int? ReviewedById { get; set; }
    DateTime? ReviewedAt { get; set; }
    string? ReviewRemarks { get; set; }
}
