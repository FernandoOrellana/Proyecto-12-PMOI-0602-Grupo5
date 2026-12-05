using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PetCare.Application.Abstracciones;
using PetCare.Application.Common;
using PetCare.Application.Contratos;
using PetCare.Application.Servicios;
using PetCare.Domain;

namespace PetCare.Tests.Unitarias;

public class TiendaServiceTests
{
    private readonly Mock<IProductoRepositorio> _productos = new();
    private readonly Mock<IPedidoRepositorio> _pedidos = new();
    private readonly Mock<ICobroRepositorio> _cobros = new();
    private readonly Mock<IUsuarioRepositorio> _usuarios = new();
    private readonly Mock<INotificacionRepositorio> _notificaciones = new();
    private readonly Mock<IPushSender> _push = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    public TiendaServiceTests()
    {
        _usuarios.Setup(u => u.PorRolAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Usuario>());
        _notificaciones.Setup(n => n.TokensDeUsuarioAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
    }

    private TiendaService Crear() => new(_productos.Object, _pedidos.Object, _cobros.Object,
        _usuarios.Object, _notificaciones.Object, _push.Object, _uow.Object,
        Mocks.Reloj(new DateTime(2030, 1, 1, 9, 0, 0)).Object, Mocks.Mapeador(),
        NullLogger<TiendaService>.Instance);

    private static Producto Collar(int stock) =>
        new() { Id = 1, Nombre = "Collar", Precio = 150.50m, Stock = stock, Activo = true };

    [Fact]
    public async Task CrearPedido_CalculaElTotalEnElServidorYDescuentaStock()
    {
        var collar = Collar(stock: 5);
        _productos.Setup(p => p.PorIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([collar]);
        _pedidos.Setup(p => p.PorIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = 1, Cliente = Datos.Usuario(5, Roles.Dueno), Estado = EstadoPedido.PENDIENTE, Fecha = DateTime.Now });

        await Crear().CrearPedidoAsync(new Actor(5, Roles.Dueno),
            new PedidoRequest([new ItemPedidoRequest(1, 2), new ItemPedidoRequest(1, 1)]), default);

        Assert.Equal(2, collar.Stock);
        _pedidos.Verify(p => p.Agregar(It.Is<Pedido>(x => x.Total == 451.50m && x.Items.Single().Cantidad == 3)), Times.Once);
    }

    [Fact]
    public async Task CrearPedido_RechazaUnPedidoQueSuperaElStock()
    {
        _productos.Setup(p => p.PorIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>())).ReturnsAsync([Collar(stock: 1)]);

        await Assert.ThrowsAsync<ValidacionException>(() => Crear().CrearPedidoAsync(new Actor(5, Roles.Dueno),
            new PedidoRequest([new ItemPedidoRequest(1, 3)]), default));
        _pedidos.Verify(p => p.Agregar(It.IsAny<Pedido>()), Times.Never);
    }

    [Fact]
    public async Task CambiarEstado_RechazaUnaTransicionNoPermitida()
    {
        _pedidos.Setup(p => p.PorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = 1, Cliente = Datos.Usuario(5, Roles.Dueno), Estado = EstadoPedido.ENTREGADO, Fecha = DateTime.Now });

        await Assert.ThrowsAsync<ValidacionException>(() => Crear().CambiarEstadoAsync(1, EstadoPedido.CANCELADO, default));
    }

    [Fact]
    public async Task CambiarEstado_AEntregado_RechazaSiNoTieneCobro()
    {
        _pedidos.Setup(p => p.PorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = 1, Cliente = Datos.Usuario(5, Roles.Dueno), Estado = EstadoPedido.LISTO_PARA_RECOGER, Fecha = DateTime.Now });
        _cobros.Setup(c => c.PorOrigenAsync(true, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cobro?)null);

        await Assert.ThrowsAsync<ConflictoException>(() => Crear().CambiarEstadoAsync(1, EstadoPedido.ENTREGADO, default));
    }

    [Fact]
    public async Task CambiarEstado_AEntregado_PermiteSiTieneCobro()
    {
        _pedidos.Setup(p => p.PorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = 1, Cliente = Datos.Usuario(5, Roles.Dueno), Estado = EstadoPedido.LISTO_PARA_RECOGER, Fecha = DateTime.Now });
        _cobros.Setup(c => c.PorOrigenAsync(true, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cobro { Id = 10, PedidoId = 1 });

        var resultado = await Crear().CambiarEstadoAsync(1, EstadoPedido.ENTREGADO, default);

        Assert.Equal("ENTREGADO", resultado.Estado);
    }

    [Fact]
    public async Task CrearPedido_NotificaATodosLosAdministradores()
    {
        var collar = Collar(stock: 5);
        _productos.Setup(p => p.PorIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([collar]);
        _usuarios.Setup(u => u.PorRolAsync(Roles.Administrador, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Datos.Usuario(1, Roles.Administrador), Datos.Usuario(2, Roles.Administrador)]);
        _pedidos.Setup(p => p.PorIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = 1, Cliente = Datos.Usuario(5, Roles.Dueno), Estado = EstadoPedido.PENDIENTE, Fecha = DateTime.Now });

        await Crear().CrearPedidoAsync(new Actor(5, Roles.Dueno),
            new PedidoRequest([new ItemPedidoRequest(1, 2)]), default);

        _notificaciones.Verify(n => n.Agregar(It.Is<Notificacion>(x =>
            x.UsuarioId == 1 && x.Titulo == "Nuevo pedido recibido")), Times.Once);
        _notificaciones.Verify(n => n.Agregar(It.Is<Notificacion>(x =>
            x.UsuarioId == 2 && x.Titulo == "Nuevo pedido recibido")), Times.Once);
    }

    [Fact]
    public async Task CambiarEstado_ListoParaRecoger_NotificaAlDueno()
    {
        var pedido = new Pedido
        {
            Id = 1,
            ClienteId = 5,
            Cliente = Datos.Usuario(5, Roles.Dueno),
            Estado = EstadoPedido.PENDIENTE,
            Total = 451.50m,
            Fecha = DateTime.Now,
        };
        _pedidos.Setup(p => p.PorIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(pedido);
        _notificaciones.Setup(n => n.TokensDeUsuarioAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(["fcm-dueno"]);
        _push.Setup(p => p.EnviarAsync(
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoPush(1, []));

        await Crear().CambiarEstadoAsync(1, EstadoPedido.LISTO_PARA_RECOGER, default);

        _notificaciones.Verify(n => n.Agregar(It.Is<Notificacion>(x =>
            x.UsuarioId == 5 && x.Titulo == "Pedido listo para recoger")), Times.Once);
        _push.Verify(p => p.EnviarAsync(
            It.Is<IReadOnlyList<string>>(t => t.Contains("fcm-dueno")),
            "Pedido listo para recoger",
            It.IsAny<string>(),
            It.IsAny<IReadOnlyDictionary<string, string>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
