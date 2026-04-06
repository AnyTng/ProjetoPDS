using System;
using System.Linq;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Moq;
using RESTful_API.Models;
using RESTful_API.Service;
using RESTful_API.Interface;
using Microsoft.Data.Sqlite;
using System.Data.Common;

[MemoryDiagnoser]
public class ServicoInternoBenchmark
{
    private PdsContext _context = null!;
    private DbConnection _connection = null!;

    [GlobalSetup]
    public void Setup()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PdsContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new PdsContext(options);
        _context.Database.EnsureCreated();

        _context.Database.ExecuteSqlRaw("PRAGMA foreign_keys = OFF;");

        // Seed data
        var login = new Login { Idlogin = 1, Email = "test@test.com" };
        _context.Logins.Add(login);

        for (int i = 1; i <= 200; i++)
        {
            var cliente = new Cliente { Idcliente = i, NomeCliente = "Cliente " + i, LoginIdlogin = 1 };
            _context.Clientes.Add(cliente);

            var aluguer1 = new Aluguer {
                Idaluguer = i * 2 - 1,
                ClienteIdcliente = i,
                EstadoAluguer = "Alugado",
                DataEntregaPrevista = DateTime.Now.AddDays(-1),
                VeiculoIdveiculo = 1,
            };

            _context.Aluguers.Add(aluguer1);
        }

        var loginNav = new Login { Idlogin = 2, Email = "test2@test.com" };
        _context.Logins.Add(loginNav);
        _context.SaveChanges();

        _context.ChangeTracker.Clear();
    }

    [IterationSetup]
    public void IterationSetup()
    {
        _context.ChangeTracker.Clear();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _connection.Dispose();
        _context.Dispose();
    }

    [Benchmark(Baseline = true)]
    public async Task NPlusOne()
    {
        var aluguers = await _context.Aluguers
            .Include(a=>a.ClienteIdclienteNavigation)
            .Where(a=>a.EstadoAluguer=="Aguarda Levantamento" || a.EstadoAluguer == "Alugado")
            .ToListAsync();

        foreach (var aluguer in aluguers)
        {
            if (aluguer.DataEntregaPrevista < DateTime.Now && aluguer.EstadoAluguer == "Alugado")
            {
                var cliente = await _context.Clientes
                    .Include(c => c.LoginIdloginNavigation)
                    .FirstOrDefaultAsync(c => c.Idcliente == aluguer.ClienteIdcliente);
            }
        }
    }

    [Benchmark]
    public async Task Optimized()
    {
        var aluguers = await _context.Aluguers
            .Include(a=>a.ClienteIdclienteNavigation)
            .ThenInclude(c => c.LoginIdloginNavigation)
            .Where(a=>a.EstadoAluguer=="Aguarda Levantamento" || a.EstadoAluguer == "Alugado")
            .ToListAsync();

        foreach (var aluguer in aluguers)
        {
            if (aluguer.DataEntregaPrevista < DateTime.Now && aluguer.EstadoAluguer == "Alugado")
            {
                var cliente = aluguer.ClienteIdclienteNavigation;
            }
        }
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        var summary = BenchmarkRunner.Run<ServicoInternoBenchmark>();
    }
}
