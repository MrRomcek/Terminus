// ============================================================================
// AuthService.cs — Сервис авторизации
// ============================================================================
// Этот сервис отвечает за:
// 1. Хеширование паролей (HashPassword) — преобразование пароля в безопасный хеш
// 2. Проверку паролей (VerifyPassword) — сравнение введённого пароля с хешем
// 3. Авторизацию (ValidateLoginAsync) — проверка логина и пароля
// 4. Создание сессии (CreateClaimsPrincipal) — формирование данных для куки
//
// ВАЖНО О БЕЗОПАСНОСТИ ПАРОЛЕЙ:
// - Пароль никогда не хранится в открытом виде
// - Используется алгоритм PBKDF2 с SHA256 (100 000 итераций)
// - Каждый пароль имеет уникальную "соль" (salt), защищающую от радужных таблиц
// ============================================================================

using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Services;

/// <summary>
/// Сервис для работы с авторизацией администраторов.
/// Обеспечивает безопасное хранение паролей и проверку учётных данных.
/// </summary>
public class AuthService
{
    // Контекст базы данных для работы с таблицей AdminUsers
    private readonly AppDbContext _context;

    // Настройки хеширования паролей (константы безопасности)
    private const int SaltSize = 16;       // Размер соли в байтах
    private const int HashSize = 32;       // Размер хеша в байтах
    private const int Iterations = 100000; // Количество итераций (больше = безопаснее, но медленнее)

    /// <summary>
    /// Конструктор с внедрением зависимости (Dependency Injection).
    /// ASP.NET автоматически передаёт сюда контекст базы данных.
    /// </summary>
    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Создаёт безопасный хеш из пароля.
    /// Результат: "100000:base64_соль:base64_хеш"
    /// </summary>
    /// <param name="password">Пароль в открытом виде</param>
    /// <returns>Строка с хешем для хранения в БД</returns>
    public static string HashPassword(string password)
    {
        // Генерируем случайную соль (уникальная для каждого пароля)
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);

        // Вычисляем хеш с использованием PBKDF2
        // PBKDF2 — алгоритм, специально разработанный для хеширования паролей
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        // Формат хранения: iterations:salt:hash (всё в Base64)
        return $"{Iterations}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// Проверяет, соответствует ли пароль сохранённому хешу.
    /// </summary>
    /// <param name="password">Введённый пользователем пароль</param>
    /// <param name="passwordHash">Хеш из базы данных</param>
    /// <returns>true, если пароль верный</returns>
    public static bool VerifyPassword(string password, string passwordHash)
    {
        try
        {
            // Разбираем сохранённый хеш на компоненты
            string[] parts = passwordHash.Split(':');
            if (parts.Length != 3) return false;

            int iterations = int.Parse(parts[0]);
            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] hash = Convert.FromBase64String(parts[2]);

            // Вычисляем хеш введённого пароля с той же солью
            byte[] testHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                hash.Length);

            // FixedTimeEquals защищает от timing-атак (всегда одинаковое время сравнения)
            return CryptographicOperations.FixedTimeEquals(hash, testHash);
        }
        catch
        {
            // При любой ошибке считаем пароль неверным
            return false;
        }
    }

    /// <summary>
    /// Проверяет логин и пароль при входе в систему.
    /// </summary>
    /// <param name="username">Имя пользователя</param>
    /// <param name="password">Пароль</param>
    /// <returns>Объект AdminUser, если вход успешен, иначе null</returns>
    public async Task<AdminUser?> ValidateLoginAsync(string username, string password)
    {
        // Ищем пользователя по логину (без учёта регистра)
        var admin = await _context.AdminUsers
            .FirstOrDefaultAsync(a => a.Username.ToLower() == username.ToLower());

        // Пользователь не найден
        if (admin == null) return null;

        // Проверяем пароль
        if (!VerifyPassword(password, admin.PasswordHash))
            return null;

        // Обновляем время последнего входа
        admin.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return admin;
    }

    /// <summary>
    /// Создаёт ClaimsPrincipal — объект, представляющий авторизованного пользователя.
    /// Claims (утверждения) — это данные о пользователе, сохраняемые в куки.
    /// </summary>
    public async Task<ClaimsPrincipal> CreateClaimsPrincipal(AdminUser admin)
    {
        // Создаём список утверждений о пользователе
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),  // ID пользователя
            new(ClaimTypes.Name, admin.Username),                  // Имя пользователя
            new(ClaimTypes.Role, "Admin")                          // Роль (для авторизации)
        };

        // ClaimsIdentity — идентификатор с методом аутентификации
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // ClaimsPrincipal — объект, который ASP.NET хранит в HttpContext.User
        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Создаёт администратора по умолчанию, если в базе нет ни одного.
    /// Вызывается при запуске приложения из Program.cs.
    /// </summary>
    public async Task EnsureAdminExistsAsync(string username, string password)
    {
        // Проверяем, есть ли хоть один администратор
        if (!await _context.AdminUsers.AnyAsync())
        {
            // Создаём нового администратора с захешированным паролем
            var admin = new AdminUser
            {
                Username = username,
                PasswordHash = HashPassword(password)
            };
            _context.AdminUsers.Add(admin);
            await _context.SaveChangesAsync();
        }
    }
}
