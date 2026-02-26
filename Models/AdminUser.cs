// ============================================================================
// AdminUser.cs — Модель администратора
// ============================================================================
// Хранит данные для входа в админ-панель.
// ВАЖНО: Пароль хранится в виде хеша, а не открытым текстом!
// Это базовое требование безопасности любого приложения.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace Terminus.Models;

/// <summary>
/// Модель администратора системы.
/// Используется для авторизации в админ-панели.
/// </summary>
public class AdminUser
{
    /// <summary>
    /// Уникальный идентификатор администратора.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Логин администратора (уникальный).
    /// </summary>
    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }

    /// <summary>
    /// Хеш пароля в формате: iterations:salt:hash
    /// Никогда не храните пароли открытым текстом!
    /// </summary>
    [Required]
    public required string PasswordHash { get; set; }

    /// <summary>
    /// Дата и время создания учётной записи (UTC).
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Дата и время последнего входа в систему.
    /// Null, если пользователь ещё не входил.
    /// </summary>
    public DateTime? LastLoginAt { get; set; }
}
