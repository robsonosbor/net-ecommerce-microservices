using Microsoft.EntityFrameworkCore;
using SalesService.Domain.Entities;
using SalesService.Infrastructure.Context;
using SalesService.Domain.Interfaces;


namespace SalesService.Infrastructure.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly SalesDbContext _context;

        public OrderRepository(SalesDbContext context)
        {
            _context = context;
        }

        public async Task<Order?> GetByIdAsync(Guid id)
        {
            return await _context.Orders
                     .Include(o => o.Items)
                     .FirstOrDefaultAsync(o => o.Id == id)
                     !; // suprime o nullable
        }

        public async Task<IEnumerable<Order>> GetAllAsync()
        {
            return await _context.Orders
                                 .Include(o => o.Items)
                                 .ToListAsync();
        }

        public async Task AddAsync(Order order)
        {
            await _context.Orders.AddAsync(order);
        }

        public async Task UpdateAsync(Order order)
        {
            var existing = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == order.Id);
            if (existing == null) return;

            existing.CustomerId = order.CustomerId;
            existing.Items.Clear();
            foreach (var it in order.Items)
            {
                existing.Items.Add(it);
            }
        }

        public async Task DeleteAsync(Guid id)
        {
            var existing = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
            if (existing == null) return;
            _context.Orders.Remove(existing);
        }

        public Task SaveChangesAsync()
        {
            return _context.SaveChangesAsync();
        }
    }
}
