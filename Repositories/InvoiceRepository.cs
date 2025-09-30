using Microsoft.EntityFrameworkCore;
using invoice-api.Data;
using invoice-api.Models;

namespace invoice-api.Repositories
{
    public class InvoiceRepository : IInvoiceRepository
    {
        private readonly InvoiceContext _context;

        public InvoiceRepository(InvoiceContext context)
        {
            _context = context;
        }

        public async Task<Invoice?> GetByIdAsync(int id)
        {
            return await _context.Invoices
                .Include(n => n.Items)
                .FirstOrDefaultAsync(n => n.Id == id);
        }

        public async Task<Invoice?> GetByNumberAsync(string numero)
        {
            return await _context.Invoices
                .Include(n => n.Items)
                .FirstOrDefaultAsync(n => n.Number == numero);
        }

        public async Task<IEnumerable<Invoice>> GetAllAsync()
        {
            return await _context.Invoices
                .Include(n => n.Items)
                .OrderByDescending(n => n.CreationDate)
                .ToListAsync();
        }

        public async Task<Invoice> CreateAsync(Invoice invoice)
        {
            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();
            return invoice;
        }

        public async Task<Invoice> UpdateAsync(Invoice invoice)
        {
            _context.Invoices.Update(invoice);
            await _context.SaveChangesAsync();
            return invoice;
        }

        public async Task<bool> ExistsNumberAsync(string numero)
        {
            return await _context.Invoices
                .AnyAsync(n => n.Number == numero);
        }

        public async Task<string> GenerateNextNumberAsync()
        {
            var lastInvoice = await _context.Invoices
                .OrderByDescending(n => n.Id)
                .FirstOrDefaultAsync();

            if (lastInvoice == null)
            {
                return "NF000001";
            }

            var lastNumber = lastInvoice.Number;
            if (int.TryParse(lastNumber.Replace("NF", ""), out int numero))
            {
                return $"NF{(numero + 1):D6}";
            }

            return $"NF{DateTime.Now:yyyyMMddHHmmss}";
        }
    }
}
