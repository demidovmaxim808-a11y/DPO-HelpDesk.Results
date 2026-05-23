using HelpDesk.Results.Models;

namespace HelpDesk.Results.Repositories;

public sealed class InMemoryTicketRepository : ITicketRepository
{
    private readonly List<Ticket> _tickets = new()
    {
        new Ticket(1, "Принтер не печатает", "Open", 2, DateTime.Now.AddDays(-5)),
        new Ticket(2, "Не загружается Windows", "InProgress", 1, DateTime.Now.AddDays(-3)),
        new Ticket(3, "Сброс пароля", "Closed", 3, DateTime.Now.AddDays(-1))
    };
    private int _nextId = 4;

    public IEnumerable<Ticket> GetAll() => _tickets;

    public Ticket? GetById(int id) => _tickets.FirstOrDefault(t => t.Id == id);

    public Ticket Create(string title, int priority)
    {
        var ticket = new Ticket(_nextId++, title, "Open", priority, DateTime.Now);
        _tickets.Add(ticket);
        return ticket;
    }
}