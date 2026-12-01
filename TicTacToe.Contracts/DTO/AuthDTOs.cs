using System.ComponentModel.DataAnnotations;

namespace TicTacToe.Contracts.DTO
{
    public record LoginRequest(
        [Required, EmailAddress] string Email,
        [Required] string Password);

    public record RegisterRequest(
        [Required, EmailAddress] string Email,
        [Required] string Username,
        [Required] string Password);

    public record AuthResponse(string Token, string Username);
}