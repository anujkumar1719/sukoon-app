using dotnetapp.Models.DTOs;

namespace dotnetapp.Services.Interfaces
{
    public interface IPaymentService
    {
        Task<(bool Success, PaymentTransactionDto? Data, string Message)> VerifyPaymentAsync(int userId, int paymentId, VerifyPaymentRequest request);
        Task<List<PaymentTransactionDto>> GetUserPaymentsAsync(int userId);
        Task<List<PaymentTransactionDto>> GetAllPaymentsAsync(string? status = null, string? purpose = null);
    }
}