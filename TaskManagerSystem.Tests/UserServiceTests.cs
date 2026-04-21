using Microsoft.Extensions.Options;
using Moq;
using TaskManagerSystem.Common;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;
using TaskManagerSystem.Repositories;
using TaskManagerSystem.Services;

namespace TaskManagerSystem.Tests;

public class UserServiceTests
{
    private readonly Mock<IRepository<User>> _mockUserRepository;
    private readonly Mock<IOptions<JwtSettings>> _mockJwtSettings;
    private readonly UserService _userService;

    public UserServiceTests()
    {
        _mockUserRepository = new Mock<IRepository<User>>();
        _mockJwtSettings = new Mock<IOptions<JwtSettings>>();
        
        _mockJwtSettings.Setup(x => x.Value).Returns(new JwtSettings
        {
            SecretKey = "YourSuperSecretKeyForJWTTokenMustBeAtLeast32CharactersLong",
            Issuer = "TaskManagerSystem",
            Audience = "TaskManagerUsers",
            ExpirationInMinutes = 60
        });

        _userService = new UserService(_mockUserRepository.Object, _mockJwtSettings.Object);
    }

    #region RegisterAsync Tests

    [Fact]
    public async Task RegisterAsync_UsernameAlreadyExists_ThrowsException()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "existinguser",
            Email = "new@example.com",
            Password = "password123"
        };

        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.Is<System.Linq.Expressions.Expression<System.Func<User, bool>>>(
                expr => GetPredicateValue(expr, new User { Username = "existinguser", Email = "other@example.com" }))))
            .ReturnsAsync(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _userService.RegisterAsync(registerDto));
        Assert.Equal("用户名已存在", exception.Message);
        _mockUserRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_EmailAlreadyExists_ThrowsException()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "newuser",
            Email = "existing@example.com",
            Password = "password123"
        };

        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync((System.Linq.Expressions.Expression<System.Func<User, bool>> expr) =>
            {
                var func = expr.Compile();
                return func(new User { Username = "other", Email = "existing@example.com" });
            });

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _userService.RegisterAsync(registerDto));
        Assert.Equal("邮箱已被注册", exception.Message);
        _mockUserRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_ValidData_CreatesUserAndReturnsLoginResponse()
    {
        // Arrange
        var registerDto = new RegisterDto
        {
            Username = "newuser",
            Email = "new@example.com",
            Password = "password123"
        };

        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(false);

        _mockUserRepository
            .Setup(r => r.AddAsync(It.IsAny<User>()))
            .ReturnsAsync((User user) =>
            {
                user.Id = 1;
                return user;
            });

        // Act
        var result = await _userService.RegisterAsync(registerDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Token);
        Assert.Equal("newuser", result.User.Username);
        Assert.Equal("new@example.com", result.User.Email);
        _mockUserRepository.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
    }

    #endregion

    #region LoginAsync Tests

    [Fact]
    public async Task LoginAsync_UserNotFound_ThrowsException()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            UsernameOrEmail = "nonexistent",
            Password = "password123"
        };

        _mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(new List<User>());

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _userService.LoginAsync(loginDto));
        Assert.Equal("用户名或密码错误", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsException()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            UsernameOrEmail = "testuser",
            Password = "wrongpassword"
        };

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("correctpassword");
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = hashedPassword
        };

        _mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(new List<User> { user });

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _userService.LoginAsync(loginDto));
        Assert.Equal("用户名或密码错误", exception.Message);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsLoginResponse()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            UsernameOrEmail = "testuser",
            Password = "correctpassword"
        };

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("correctpassword");
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = hashedPassword,
            CreatedAt = DateTime.UtcNow
        };

        _mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(new List<User> { user });

        // Act
        var result = await _userService.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Token);
        Assert.Equal("testuser", result.User.Username);
        Assert.Equal("test@example.com", result.User.Email);
    }

    [Fact]
    public async Task LoginAsync_WithEmailInsteadOfUsername_ReturnsLoginResponse()
    {
        // Arrange
        var loginDto = new LoginDto
        {
            UsernameOrEmail = "test@example.com",
            Password = "correctpassword"
        };

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("correctpassword");
        var user = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = hashedPassword,
            CreatedAt = DateTime.UtcNow
        };

        _mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(new List<User> { user });

        // Act
        var result = await _userService.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(result.Token);
        Assert.Equal("testuser", result.User.Username);
        Assert.Equal("test@example.com", result.User.Email);
    }

    #endregion

    #region UsernameExistsAsync Tests

    [Fact]
    public async Task UsernameExistsAsync_UsernameExists_ReturnsTrue()
    {
        // Arrange
        var username = "existinguser";
        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(true);

        // Act
        var result = await _userService.UsernameExistsAsync(username);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task UsernameExistsAsync_UsernameDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var username = "nonexistentuser";
        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(false);

        // Act
        var result = await _userService.UsernameExistsAsync(username);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region EmailExistsAsync Tests

    [Fact]
    public async Task EmailExistsAsync_EmailExists_ReturnsTrue()
    {
        // Arrange
        var email = "existing@example.com";
        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(true);

        // Act
        var result = await _userService.EmailExistsAsync(email);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task EmailExistsAsync_EmailDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var email = "nonexistent@example.com";
        _mockUserRepository
            .Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<User, bool>>>()))
            .ReturnsAsync(false);

        // Act
        var result = await _userService.EmailExistsAsync(email);

        // Assert
        Assert.False(result);
    }

    #endregion

    #region GetUserByIdAsync Tests

    [Fact]
    public async Task GetUserByIdAsync_UserExists_ReturnsUserResponseDto()
    {
        // Arrange
        var userId = 1;
        var user = new User
        {
            Id = userId,
            Username = "testuser",
            Email = "test@example.com",
            CreatedAt = DateTime.UtcNow
        };

        _mockUserRepository
            .Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _userService.GetUserByIdAsync(userId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(userId, result.Id);
        Assert.Equal("testuser", result.Username);
        Assert.Equal("test@example.com", result.Email);
    }

    [Fact]
    public async Task GetUserByIdAsync_UserDoesNotExist_ReturnsNull()
    {
        // Arrange
        var userId = 999;
        _mockUserRepository
            .Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _userService.GetUserByIdAsync(userId);

        // Assert
        Assert.Null(result);
    }

    #endregion

    private static bool GetPredicateValue<T>(System.Linq.Expressions.Expression<System.Func<T, bool>> expr, T instance)
    {
        var func = expr.Compile();
        return func(instance);
    }
}
