using dotnetapp.Models.DTOs;

namespace dotnetapp.Services.Interfaces
{
    public interface IMembershipService
    {
        Task<List<MembershipPlanDto>> GetPlansAsync(bool includeInactive = false, string? search = null);
        Task<(bool Success, MembershipPlanDto? Data, string Message)> CreatePlanAsync(CreateMembershipPlanRequest request);
        Task<(bool Success, MembershipPlanDto? Data, string Message)> UpdatePlanByNameAsync(string currentName, UpdateMembershipPlanRequest request);
        Task<(bool Success, string Message)> DeletePlanByNameAsync(string name);

        Task<(bool Success, SubscribeMembershipResponseDto? Data, string Message)> InitiateSubscriptionAsync(int userId, SubscribeMembershipRequest request);
        Task<UserMembershipDto?> GetActiveUserMembershipAsync(int userId);
        Task<List<UserMembershipDto>> GetUserMembershipHistoryAsync(int userId);
        Task<List<UserMembershipDto>> GetAllUserMembershipsAsync(string? planSearch = null, bool? activeOnly = null);
    }
}