using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TaskManagerSystem.Common;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Services;

namespace TaskManagerSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IUserService userService, ILogger<AuthController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// 用户注册
    /// </summary>
    /// <param name="registerDto">注册信息</param>
    /// <returns>注册成功返回用户信息和Token</returns>
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Register([FromBody] RegisterDto registerDto)
    {
        var stopwatch = Stopwatch.StartNew();
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["Username"] = registerDto.Username,
            ["Email"] = registerDto.Email,
            ["Operation"] = "Register"
        }))
        {
            _logger.LogInformation("开始处理用户注册请求");

            try
            {
                var result = await _userService.RegisterAsync(registerDto);
                stopwatch.Stop();

                _logger.LogInformation(
                    "用户注册成功 - UserId: {UserId}, 耗时: {ElapsedMilliseconds}ms",
                    result.User.Id,
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<LoginResponseDto>.Ok(result, "注册成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "用户注册失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    /// <summary>
    /// 用户登录
    /// </summary>
    /// <param name="loginDto">登录信息</param>
    /// <returns>登录成功返回用户信息和Token</returns>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login([FromBody] LoginDto loginDto)
    {
        var stopwatch = Stopwatch.StartNew();
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UsernameOrEmail"] = loginDto.UsernameOrEmail,
            ["Operation"] = "Login"
        }))
        {
            _logger.LogInformation("开始处理用户登录请求");

            try
            {
                var result = await _userService.LoginAsync(loginDto);
                stopwatch.Stop();

                _logger.LogInformation(
                    "用户登录成功 - UserId: {UserId}, 耗时: {ElapsedMilliseconds}ms",
                    result.User.Id,
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<LoginResponseDto>.Ok(result, "登录成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogWarning(
                    "用户登录失败 - 耗时: {ElapsedMilliseconds}ms, 原因: {Message}",
                    stopwatch.ElapsedMilliseconds,
                    ex.Message);
                throw;
            }
        }
    }
}
