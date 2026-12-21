using Tazkarti.Api.Contracts.Admin;

namespace Tazkarti.Api.Services;

public interface IAdminService
{
    Task<IReadOnlyList<AdminEventResponse>> GetEventsAsync(int offset, int limit, CancellationToken cancellationToken);
    Task<AdminEventResponse?> GetEventAsync(int eventId, CancellationToken cancellationToken);
    Task<AdminEventResponse> CreateEventAsync(CreateEventRequest request, CancellationToken cancellationToken);
    Task<AdminEventResponse?> UpdateEventAsync(int eventId, UpdateEventRequest request, CancellationToken cancellationToken);
    Task<AdminEventResponse?> DeactivateEventAsync(int eventId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminBookingResponse>> GetBookingsAsync(int offset, int limit, CancellationToken cancellationToken);
    Task<AdminSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken);
    Task<AdminSalesResponse> GetSalesAsync(CancellationToken cancellationToken);
}