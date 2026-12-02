using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPI.Services
{
    public class ResourceHandler : IResourceHandler
    {
        private readonly IFinancialTrackingContext _context;

        public ResourceHandler(IFinancialTrackingContext context)
        {
            _context = context;
        }

        public async Task<Guid> AddAsync(ResourceDto dto, CancellationToken cancellationToken)
        {
            var tbl = FromDto(dto);
            tbl.Id = Guid.Empty;
            _context.Resources.Add(tbl);
            await _context.SaveChangesAsync(cancellationToken);
            return tbl.Id;
        }

        public async Task CheckInAsync(Guid id, decimal amount, CancellationToken cancellationToken)
        {
            if (decimal.Round(amount, 2) != amount) throw new ArgumentException("Provided amount contains more than two decimal places", nameof(amount));
            if (amount! > long.MaxValue / 100M) throw new ArgumentException("Provided amount too large; unable to store", nameof(amount));
            var existing = await _context.Resources.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            existing.ResourceHistory.Add(new()
            {
                CheckinDate = DateTime.Now,
                AmountCents = (long)(amount * 100)
            });
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var existing = await _context.Resources.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            _context.Resources.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<ResourceStateDto>> GetAllAsync(CancellationToken cancellationToken)
            => (await _context.Resources.Include(r => r.ResourceHistory).ToListAsync(cancellationToken)).Select(ToStateDto).ToList();
        //history should be low volume in all cases

        public async Task<List<ResourceStateDto>> GetCheckinReadyAsync(CancellationToken cancellationToken)
            => (await GetAllAsync(cancellationToken)).Where(r => r.LastCheckin == null || r.LastCheckin.Value.AddDays(r.CheckInDays).Date <= DateTime.Today).ToList();

        public async Task UpdateAsync(ResourceDto dto, CancellationToken cancellationToken)
        {
            var newTbl = FromDto(dto);
            var existing = await _context.Resources.FirstOrDefaultAsync(e => e.Id == dto.Id, cancellationToken);
            if (existing == null) throw new KeyNotFoundException("Unable to find specified id");
            existing.Name = newTbl.Name;
            existing.CheckInDays = newTbl.CheckInDays;
            existing.IncomeCents = newTbl.IncomeCents;
            await _context.SaveChangesAsync(cancellationToken);
        }


        private ResourceStateDto ToStateDto(Resource tbl)
        {
            var lastCheckin = tbl.ResourceHistory?.OrderByDescending(h => h.CheckinDate).FirstOrDefault();
            return new()
            {
                Id = tbl.Id,
                Name = tbl.Name,
                CheckInDays = tbl.CheckInDays,
                Income = tbl.IncomeCents / 100M,
                Amount = lastCheckin == null ? null : lastCheckin.AmountCents / 100M,
                LastCheckin = lastCheckin == null ? null : lastCheckin.CheckinDate
            };
        }

        private Resource FromDto(ResourceDto dto)
        {
            if (decimal.Round(dto.Income, 2) != dto.Income) throw new ArgumentException("Provided income contains more than two decimal places", nameof(dto.Income));
            if (dto.CheckInDays < 1) throw new ArgumentException("Provided checkin days must be positive", nameof(dto.CheckInDays));
            return new()
            {
                Id = dto.Id,
                Name = dto.Name,
                CheckInDays = dto.CheckInDays,
                IncomeCents = (long)(dto.Income * 100)
            };
        }
    }
}
