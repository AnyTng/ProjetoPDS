using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RESTful_API.Controllers;
using RESTful_API.Models;
using Xunit;

namespace Unit_Tests
{
    public class EmpresasControllerTests
    {
        private PdsContext GetDbContextWithData(string dbName = null)
        {
            var options = new DbContextOptionsBuilder<PdsContext>()
                .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
                .Options;
            var context = new PdsContext(options);

            // Add basic seed data
            var codigoPostal = new CodigoPostal { Cp = 1234567, Localidade = "Localidade Teste" };
            context.CodigoPostals.Add(codigoPostal);

            var login = new Login
            {
                Idlogin = 1,
                Email = "empresa@teste.com",
                HashPassword = "password_hash",
                TipoLoginIdtlogin = 2
            };
            context.Logins.Add(login);

            var empresa1 = new Empresa
            {
                Idempresa = 1,
                FuncionarioEmpresa = "Funcionario 1",
                NomeEmpresa = "Empresa 1",
                NifEmpresa = 123456789,
                RuaEmpresa = "Rua 1",
                CodigoPostalCp = 1234567,
                LoginIdlogin = 1
            };
            context.Empresas.Add(empresa1);

            context.SaveChanges();

            return context;
        }

        [Fact]
        public async Task GetEmpresas_ReturnsAllEmpresas()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Act
            var result = await controller.GetEmpresas();

            // Assert
            var actionResult = Assert.IsType<ActionResult<IEnumerable<Empresa>>>(result);
            var model = Assert.IsAssignableFrom<IEnumerable<Empresa>>(actionResult.Value);
            Assert.Single(model);
            Assert.Equal("Empresa 1", model.First().NomeEmpresa);
        }

        [Fact]
        public async Task DeleteEmpresa_ExistingId_ReturnsNoContent()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Act
            var result = await controller.DeleteEmpresa(1);

            // Assert
            Assert.IsType<NoContentResult>(result);
            Assert.Null(context.Empresas.Find(1));
        }

        [Fact]
        public async Task DeleteEmpresa_NonExistingId_ReturnsNotFound()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Act
            var result = await controller.DeleteEmpresa(99);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetEmpresa_ValidToken_ReturnsEmpresa()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Mock an authenticated user with IdLogin = 1 and roleId = 2 (Empresa)
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim("roleId", "2")
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            // Act
            var result = await controller.GetEmpresa();

            // Assert
            var actionResult = Assert.IsType<ActionResult<Empresa>>(result);
            Assert.NotNull(actionResult.Value);
            Assert.Equal(1, actionResult.Value.Idempresa);
        }

        [Fact]
        public async Task GetEmpresa_InvalidTokenRole_ReturnsForbid()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Mock an authenticated user with IdLogin = 1 but roleId = 1 (Cliente)
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim("roleId", "1")
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            // Act
            var result = await controller.GetEmpresa();

            // Assert
            var forbidResult = Assert.IsType<ForbidResult>(result.Result);
            // .NET Core ForbidResult doesn't directly expose the message or object without configuring Authentication schemes,
            // but the test confirms it hits the `Forbid` path.
        }

        [Fact]
        public async Task PostEmpresa_ValidData_ReturnsCreated()
        {
            // Arrange
            var context = GetDbContextWithData();

            // Need a new login that doesn't have an Empresa yet
            var newLogin = new Login
            {
                Idlogin = 2,
                Email = "novaempresa@teste.com",
                HashPassword = "password_hash",
                TipoLoginIdtlogin = 2
            };
            context.Logins.Add(newLogin);
            context.SaveChanges();

            var controller = new EmpresasController(context);

            var empresaDto = new EmpresaDTO
            {
                FuncionarioEmpresa = "Novo Funcionario",
                NomeEmpresa = "Nova Empresa",
                NifEmpresa = 987654321,
                RuaEmpresa = "Rua Nova",
                CodigoPostal = "1234-567",
                LoginIdlogin = 2
            };

            // Act
            var result = await controller.PostEmpresa(empresaDto);

            // Assert
            var actionResult = Assert.IsType<CreatedAtActionResult>(result.Result);
            var createdEmpresa = Assert.IsType<Empresa>(actionResult.Value);
            Assert.Equal("Nova Empresa", createdEmpresa.NomeEmpresa);
        }

        [Fact]
        public async Task PostEmpresa_MissingName_ReturnsBadRequest()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            var empresaDto = new EmpresaDTO
            {
                FuncionarioEmpresa = "Novo Funcionario",
                NomeEmpresa = "", // Missing name
                CodigoPostal = "1234-567",
                LoginIdlogin = 2
            };

            // Act
            var result = await controller.PostEmpresa(empresaDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Nome da empresa é obrigatório.", badRequestResult.Value);
        }

        [Fact]
        public async Task PostEmpresa_InvalidPostalCode_ReturnsBadRequest()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            var empresaDto = new EmpresaDTO
            {
                FuncionarioEmpresa = "Novo Funcionario",
                NomeEmpresa = "Nova Empresa",
                CodigoPostal = "1234", // Invalid format
                LoginIdlogin = 2
            };

            // Act
            var result = await controller.PostEmpresa(empresaDto);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Formato inválido para Código Postal.", badRequestResult.Value);
        }

        [Fact]
        public async Task PutEmpresa_ValidData_ReturnsNoContent()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Mock an authenticated user with IdLogin = 1 and roleId = 2 (Empresa)
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim("roleId", "2")
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            var empresaDtoEdit = new EmpresaDTOEdit
            {
                FuncionarioEmpresa = "Novo Funcionario Atualizado",
                RuaEmpresa = "Rua Atualizada",
                CodigoPostal = "1234-567"
            };

            // Act
            var result = await controller.PutEmpresa(empresaDtoEdit);

            // Assert
            Assert.IsType<NoContentResult>(result);

            // Verify changes in DB
            var updatedEmpresa = context.Empresas.Find(1);
            Assert.Equal("Novo Funcionario Atualizado", updatedEmpresa.FuncionarioEmpresa);
        }

        [Fact]
        public async Task PutEmpresa_Unauthorized_ReturnsForbid()
        {
            // Arrange
            var context = GetDbContextWithData();
            var controller = new EmpresasController(context);

            // Mock an authenticated user with IdLogin = 1 but roleId = 1 (Cliente)
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim("roleId", "1")
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            var empresaDtoEdit = new EmpresaDTOEdit
            {
                FuncionarioEmpresa = "Novo Funcionario Atualizado",
                RuaEmpresa = "Rua Atualizada",
                CodigoPostal = "1234-567"
            };

            // Act
            var result = await controller.PutEmpresa(empresaDtoEdit);

            // Assert
            var forbidResult = Assert.IsType<ForbidResult>(result);
        }
    }
}