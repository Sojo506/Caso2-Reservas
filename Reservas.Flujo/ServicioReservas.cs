using Reservas.Abstracciones;

namespace Reservas.Flujo;

public class ServicioReservas : IServicioReservas
{
    private readonly IRepositorioReservas _reservas;
    private readonly IRepositorioSalas _salas;

    public ServicioReservas(IRepositorioReservas reservas, IRepositorioSalas salas)
    {
        _reservas = reservas;
        _salas = salas;
    }

    public IReadOnlyList<Sala> ListarSalas() => _salas.ObtenerTodas();

    public Reserva Crear(NuevaReservaDto dto, string usuarioCorreo)
    {
        var ocupada = _reservas.ObtenerTodas().Any(r =>
            r.SalaId == dto.SalaId
            && r.Estado == EstadoReserva.Confirmada
            && dto.Inicio >= r.Inicio
            && dto.Inicio < r.Fin);

        if (ocupada)
            throw new ReglaNegocioException("La sala ya está reservada en ese horario.");

        var reserva = new Reserva
        {
            SalaId = dto.SalaId,
            UsuarioCorreo = usuarioCorreo,
            Inicio = dto.Inicio,
            Fin = dto.Fin,
            Motivo = dto.Motivo.Trim(),
            Estado = EstadoReserva.Confirmada
        };

        _reservas.Agregar(reserva);
        return reserva;
    }

    public Reserva Obtener(int id, string usuarioCorreo, bool esAdmin)
    {
        var reserva = _reservas.ObtenerPorId(id) ?? throw new NoEncontradoException("Reserva", id);
        if (!esAdmin && !string.Equals(reserva.UsuarioCorreo, usuarioCorreo, StringComparison.OrdinalIgnoreCase))
            throw new AccesoDenegadoException();

        return reserva;
    }

    public void Cancelar(int id, string usuarioCorreo, bool esAdmin)
    {
        var reserva = Obtener(id, usuarioCorreo, esAdmin);
        reserva.Estado = EstadoReserva.Cancelada;
        _reservas.Actualizar(reserva);
    }

    public IReadOnlyList<Reserva> MisReservas(string correo) =>
        _reservas.ObtenerPorUsuario(correo).OrderBy(r => r.Inicio).ToList();

    public IReadOnlyList<Reserva> Todas() => _reservas.ObtenerTodas().OrderBy(r => r.Inicio).ToList();
}
