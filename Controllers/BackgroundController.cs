using System.Text.RegularExpressions;
using BBB.Data;
using BBB.Models;
using BBB.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class ReminderBackgroundService : BackgroundService
{
    // singleton
    private readonly IServiceProvider _serviceProvider; 

    public ReminderBackgroundService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var _db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var _emailService = scope.ServiceProvider.GetRequiredService<EmailService>();

                // Get users who borrowed games 7 days ago and haven't returned them
                var dueForReminder = await (
                    from bgu in _db.BoardGameUsers
                    join u in _db.Users on bgu.UserId equals u.Id
                    join bg in _db.BoardGames on bgu.BoardGameId equals bg.Id
                    where bgu.ReturnDate == null &&
                        bgu.BorrowDate <= DateTime.UtcNow.AddDays(-7) // for testing use: .AddMinutes(-1) 
                    group bg by new { u.Id, u.Email, u.Username } into g
                    select new
                    {
                        User = new
                        {
                            Id = g.Key.Id,
                            Email = g.Key.Email,
                            Name = g.Key.Username
                        },
                        Games = g.Select(bg => bg.Title).ToList()
                    }).ToListAsync();

                foreach (var entry in dueForReminder)
                {
                    await _emailService.SendReminderEmail(
                        entry.User.Email, 
                        entry.User.Name, 
                        entry.Games
                    );
                }
            }

            // how often it should run (change to .FromSeconds(30) for feature showcasing)
            await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
        }
    }
}
