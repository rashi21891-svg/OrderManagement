using OrderManagement.Business.DTOs.Auth;

namespace OrderManagement.Business.Interfaces;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}