using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using DClutterAPI.Models;
using DClutterAPI.Services;

namespace DClutterAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DatabaseService _db;

    public AuthController(DatabaseService db)
    {
        _db = db;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        try
        {
            using var conn = _db.GetConnection();
            await conn.OpenAsync();

            using var cmd = new SqlCommand(@"
                SELECT User_ID, User_DisplayName, User_Name, User_Email
                FROM dbo.Tbl_UserID
                WHERE (User_Email = @username OR User_Name = @username)
                  AND User_Password = @password
                  AND is_UserID_Active = 1", conn);

            cmd.Parameters.AddWithValue("@username", request.Username);
            cmd.Parameters.AddWithValue("@password", request.Password);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new LoginResponse
                {
                    Success = true,
                    Message = "Login successful",
                    User = new UserInfo
                    {
                        UserId      = Convert.ToInt32(reader["User_ID"]),
                        Username    = reader["User_Name"]?.ToString() ?? "",
                        Email       = reader["User_Email"]?.ToString() ?? "",
                        DisplayName = reader["User_DisplayName"]?.ToString() ?? ""
                    }
                });
            }

            return Unauthorized(new LoginResponse { Success = false, Message = "Invalid email or password" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new LoginResponse { Success = false, Message = "Server error: " + ex.Message });
        }
    }
}
