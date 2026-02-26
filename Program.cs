// ============================================================================
// Program.cs — Главный файл приложения Terminus
// ============================================================================
// Это точка входа в приложение. Здесь настраиваются все сервисы,
// подключается база данных, настраивается авторизация и запускается сервер.
// ============================================================================

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Services;

// ----------------------------------------------------------------------------
// ШАГ 1: Создание билдера приложения
// ----------------------------------------------------------------------------
// WebApplicationBuilder — это объект для настройки приложения перед запуском.
// Через него мы добавляем все необходимые сервисы (базу данных, авторизацию и т.д.)
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(5000);
});

// ----------------------------------------------------------------------------
// ШАГ 2: Регистрация сервисов (Dependency Injection)
// ----------------------------------------------------------------------------
// Dependency Injection (DI) — это паттерн, позволяющий передавать зависимости
// в классы автоматически. Вместо создания объектов вручную (new MyClass()),
// мы регистрируем их здесь, и ASP.NET сам создаст и передаст их куда нужно.

// Добавляем поддержку Razor Pages — это технология для создания веб-страниц
// Каждая страница состоит из .cshtml (HTML + C#) и .cshtml.cs (логика)
builder.Services.AddRazorPages();

// Подключаем базу данных SQLite
// SQLite — это лёгкая база данных, хранящаяся в одном файле (terminus.db)
// Идеально подходит для небольших проектов и обучения
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=terminus.db"));

// Регистрируем сервис авторизации
// AddScoped означает, что для каждого HTTP-запроса создаётся новый экземпляр
builder.Services.AddScoped<AuthService>();

// Настраиваем аутентификацию через куки (cookies)
// Куки — это небольшие данные, которые браузер хранит и отправляет серверу
// Они используются для "запоминания" авторизованного пользователя
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Куда перенаправлять неавторизованного пользователя
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";

        // Сессия действует 24 часа
        options.ExpireTimeSpan = TimeSpan.FromHours(24);

        // Продлевать сессию при активности пользователя
        options.SlidingExpiration = true;

        // Настройки безопасности куки
        options.Cookie.HttpOnly = true;              // Недоступна из JavaScript (защита от XSS)
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // Только через HTTPS
        options.Cookie.SameSite = SameSiteMode.Strict;            // Защита от CSRF-атак
    });

// Добавляем поддержку авторизации (проверка прав доступа)
builder.Services.AddAuthorization();

// Настраиваем сессии для хранения состояния карточек
// Сессия — это временное хранилище данных пользователя на сервере
builder.Services.AddDistributedMemoryCache();  // Кэш в памяти для хранения сессий
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);  // Сессия живёт 30 минут бездействия
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;               // Обязательная кука (нужна для работы)
});

// ----------------------------------------------------------------------------
// ШАГ 3: Сборка приложения
// ----------------------------------------------------------------------------
// После регистрации всех сервисов создаём само приложение
var app = builder.Build();

// ----------------------------------------------------------------------------
// ШАГ 4: Инициализация базы данных
// ----------------------------------------------------------------------------
// При первом запуске создаём базу данных и добавляем администратора
using (var scope = app.Services.CreateScope())
{
    // Получаем контекст базы данных из DI-контейнера
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // EnsureCreated() создаёт базу данных, если её нет
    // Таблицы создаются на основе моделей (Term, Subject, AdminUser)
    db.Database.EnsureCreated();

    // Создаём администратора по умолчанию (если его ещё нет)
    var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
    await authService.EnsureAdminExistsAsync("admin", "admin123");
}

// ----------------------------------------------------------------------------
// ШАГ 5: Настройка конвейера обработки запросов (Middleware Pipeline)
// ----------------------------------------------------------------------------
// Middleware — это компоненты, которые обрабатывают HTTP-запросы по цепочке.
// Каждый middleware может обработать запрос и передать его следующему.
// Порядок добавления важен!

// В production-режиме показываем красивую страницу ошибки вместо стека вызовов
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");

    // HSTS — заголовок, говорящий браузеру использовать только HTTPS
    app.UseHsts();
}

// Перенаправляем HTTP на HTTPS (безопасное соединение)
app.UseHttpsRedirection();

// Включаем маршрутизацию (определение, какая страница обработает запрос)
app.UseRouting();

// Аутентификация — определяем, КТО пользователь (проверка куки)
app.UseAuthentication();

// Авторизация — определяем, ЧТО пользователь может делать (проверка прав)
app.UseAuthorization();

// Включаем поддержку сессий
app.UseSession();

// Раздаём статические файлы (CSS, JavaScript, изображения) из wwwroot
app.MapStaticAssets();

// Подключаем Razor Pages — теперь страницы из папки Pages доступны по URL
app.MapRazorPages()
   .WithStaticAssets();

// ----------------------------------------------------------------------------
// ШАГ 6: Запуск приложения
// ----------------------------------------------------------------------------
// Приложение начинает слушать входящие HTTP-запросы
app.Run();
