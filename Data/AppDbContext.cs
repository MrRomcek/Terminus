// ============================================================================
// AppDbContext.cs — Контекст базы данных
// ============================================================================
// DbContext — это "мост" между приложением и базой данных.
// Через него мы выполняем все операции: чтение, создание, обновление, удаление.
// Entity Framework автоматически преобразует наши C# запросы в SQL.
// ============================================================================

using Microsoft.EntityFrameworkCore;
using Terminus.Models;

namespace Terminus.Data;

/// <summary>
/// Контекст базы данных — главный класс для работы с БД.
/// Наследуется от DbContext (Entity Framework Core).
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// Конструктор принимает настройки подключения к БД.
    /// Настройки передаются через Dependency Injection из Program.cs.
    /// </summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // -------------------------------------------------------------------------
    // DbSet — это коллекции для работы с таблицами.
    // Каждый DbSet соответствует одной таблице в базе данных.
    // Через них мы делаем запросы: _context.Terms.Where(...), _context.Subjects.Add(...)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Таблица терминов.
    /// </summary>
    public DbSet<Term> Terms => Set<Term>();

    /// <summary>
    /// Таблица предметов.
    /// </summary>
    public DbSet<Subject> Subjects => Set<Subject>();

    /// <summary>
    /// Таблица администраторов.
    /// </summary>
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();

    /// <summary>
    /// Настройка модели базы данных.
    /// Вызывается при создании БД для настройки индексов, связей и начальных данных.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Создаём уникальный индекс на поле Username,
        // чтобы не было двух администраторов с одинаковым логином
        modelBuilder.Entity<AdminUser>()
            .HasIndex(a => a.Username)
            .IsUnique();

        // Загружаем начальные данные (предметы и термины) из SeedData.cs
        // Эти данные добавятся при первом создании базы данных
        modelBuilder.Entity<Subject>().HasData(SeedData.GetSubjects());
        modelBuilder.Entity<Term>().HasData(SeedData.GetTerms());
    }
}
