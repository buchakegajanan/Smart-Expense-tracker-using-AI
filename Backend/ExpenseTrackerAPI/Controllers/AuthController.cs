using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Data;
using ExpenseTrackerAPI.DTOs;
using ExpenseTrackerAPI.Models;
using ExpenseTrackerAPI.Services;

namespace ExpenseTrackerAPI.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(AppDbContext db, ITokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        if (await db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict(new { message = "Email already registered" });

        var user = new User
        {
            Name = req.Name,
            Email = req.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await CreateNotification(user.Id, "Welcome! 🎉",
            "Your account is ready. Start tracking your expenses!", "success");

        return Ok(await BuildAuthResponse(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email && u.IsActive);
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid credentials" });

        return Ok(await BuildAuthResponse(user));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest req)
    {
        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == req.Token && t.ExpiresAt > DateTime.UtcNow);

        if (token == null) return Unauthorized(new { message = "Invalid or expired refresh token" });

        db.RefreshTokens.Remove(token);
        return Ok(await BuildAuthResponse(token.User));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest req)
    {
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == req.Token);
        if (token != null) db.RefreshTokens.Remove(token);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<AuthResponse> BuildAuthResponse(User user)
    {
        var refreshToken = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        });
        await db.SaveChangesAsync();

        return new AuthResponse(
            tokenService.GenerateAccessToken(user),
            refreshToken,
            ToDto(user));
    }

    private async Task CreateNotification(int userId, string title, string message, string type)
    {
        db.Notifications.Add(new Notification { UserId = userId, Title = title, Message = message, Type = type });
        await db.SaveChangesAsync();
    }

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Name, u.Email, u.AvatarUrl, u.Currency, u.Theme, u.MonthlyBudget, u.CreatedAt);
}
