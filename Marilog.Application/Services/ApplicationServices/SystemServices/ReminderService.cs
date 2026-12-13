using Marilog.Application.Interfaces.UserIdentity;
using Marilog.Contracts.DTOs.Requests.ReminderDTOs;
using Marilog.Contracts.DTOs.Responses;
using Marilog.Contracts.Interfaces.Services.SystemServices;
using Marilog.Domain.Entities.SystemEntities;
using Marilog.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Marilog.Application.Services.ApplicationServices.SystemServices
{
    // Every query is limited to the current user: someone else's reminder is "not found".
    public class ReminderService : IReminderService
    {
        private readonly IRepository<Reminder> _repo;
        private readonly ICurrentUserService _currentUser;

        public ReminderService(IRepository<Reminder> repo, ICurrentUserService currentUser)
        {
            _repo = repo;
            _currentUser = currentUser;
        }

        private Guid UserId => _currentUser.UserId
            ?? throw new UnauthorizedAccessException("Unable to identify the authenticated user.");

        public async Task<IReadOnlyList<ReminderResponse>> GetMineAsync(CancellationToken ct = default)
        {
            var userId = UserId;
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.Date)
                .Select(ToResponse)
                .ToListAsync(ct);
        }

        public async Task<ReminderResponse?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var userId = UserId;
            return await _repo.Query()
                .AsNoTracking()
                .Where(x => x.Id == id && x.UserId == userId)
                .Select(ToResponse)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<ReminderResponse> CreateAsync(ReminderRequest request, CancellationToken ct = default)
        {
            var reminder = Reminder.Create(UserId, request.Title, request.Notes, request.Date,
                request.Repeat, request.RepeatEvery, request.RepeatUntil, request.NotifyDaysBefore);

            await _repo.AddAsync(reminder, ct);
            await _repo.SaveChangesAsync(ct);

            return ToResponse.Compile()(reminder);
        }

        public async Task UpdateAsync(int id, ReminderRequest request, CancellationToken ct = default)
        {
            var reminder = await GetOwnOrThrowAsync(id, ct);

            reminder.Update(request.Title, request.Notes, request.Date,
                request.Repeat, request.RepeatEvery, request.RepeatUntil, request.NotifyDaysBefore);

            _repo.Update(reminder);
            await _repo.SaveChangesAsync(ct);
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var reminder = await GetOwnOrThrowAsync(id, ct);
            _repo.HardDelete(reminder);
            await _repo.SaveChangesAsync(ct);
        }

        private async Task<Reminder> GetOwnOrThrowAsync(int id, CancellationToken ct)
        {
            var userId = UserId;
            return await _repo.Query().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct)
                ?? throw new KeyNotFoundException($"Reminder {id} not found.");
        }

        private static readonly Expression<Func<Reminder, ReminderResponse>> ToResponse = x => new ReminderResponse
        {
            Id = x.Id,
            Title = x.Title,
            Notes = x.Notes,
            Date = x.Date,
            Repeat = x.Repeat,
            RepeatEvery = x.RepeatEvery,
            RepeatUntil = x.RepeatUntil,
            NotifyDaysBefore = x.NotifyDaysBefore
        };
    }
}