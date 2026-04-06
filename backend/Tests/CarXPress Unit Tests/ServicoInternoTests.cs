using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using RESTful_API.Models;
using RESTful_API.Service;
using RESTful_API.Interface;

namespace CarXPress_Unit_Tests
{
    public class ServicoInternoTests
    {
        [Fact]
        public async Task Test_Executar_Performance_Multas()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<PdsContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            using (var context = new PdsContext(options))
            {
                // Setup mock data for 1000 multas
                var cliente = new Cliente { Idcliente = 1, NomeCliente = "Test User", CodigoPostalCp = 1000, LoginIdloginNavigation = new Login { Email = "test@example.com" } };
                context.Clientes.Add(cliente);

                var veiculo = new Veiculo { Idveiculo = 1, EstadoVeiculo = "Alugado" };
                context.Veiculos.Add(veiculo);

                for (int i = 1; i <= 1000; i++)
                {
                    var aluguer = new Aluguer { Idaluguer = i, ClienteIdcliente = 1, VeiculoIdveiculo = 1, EstadoAluguer = "Alugado" };
                    context.Aluguers.Add(aluguer);

                    var multa = new Infracao { Idinfracao = i, AluguerIdaluguer = i, EstadoInfracao = "Pendente" };
                    context.Infracoes.Add(multa);
                }

                await context.SaveChangesAsync();
            }

            using (var context = new PdsContext(options))
            {
                var loggerMock = new Mock<ILogger<ServicoInterno>>();
                var emailServiceMock = new Mock<IEmailService>();
                var configMock = new Mock<IConfiguration>();

                var service = new ServicoInterno(loggerMock.Object, emailServiceMock.Object, configMock.Object, context);

                var watch = System.Diagnostics.Stopwatch.StartNew();

                // Act
                await service.Executar();

                watch.Stop();

                Console.WriteLine($"Executar took {watch.ElapsedMilliseconds} ms");
            }
        }
    }
}
