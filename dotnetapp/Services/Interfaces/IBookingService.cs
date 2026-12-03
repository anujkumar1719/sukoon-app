using dotnetapp.Models.DTOs;

namespace dotnetapp.Services.Interfaces
{
    public interface IBookingService
    {
        Task<(bool Success, AvailableSlotsResponseDto? Data, string Message)> GetAvailableSlotsAsync(
            string massageName,
            DateOnly date,
            int? durationMinutes = null);

        Task<(bool Success, PriceQuoteResponseDto? Data, string Message)> CalculatePriceQuoteAsync(int userId, PriceQuoteRequest request);
        Task<(bool Success, BookingResponseDto? Data, string Message)> CreateBookingAsync(int userId, CreateBookingRequest request);
        Task<List<BookingResponseDto>> GetUserBookingsAsync(int userId);
        Task<List<BookingResponseDto>> GetAllBookingsAsync(string? status = null, string? massageSearch = null);
        Task<(bool Success, BookingResponseDto? Data, string Message)> UpdateStatusByAdminAsync(int bookingId, string newStatus);
        Task<(bool Success, string Message)> CancelBookingByUserAsync(int userId, int bookingId);
    }
}