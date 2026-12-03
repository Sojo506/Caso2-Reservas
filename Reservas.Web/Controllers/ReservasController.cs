using Microsoft.AspNetCore.Mvc;
using Reservas.Abstracciones;
using Reservas.Web.Models;

namespace Reservas.Web.Controllers;

public class ReservasController : Controller
{
    private readonly IServicioReservas _servicio;

    public ReservasController(IServicioReservas servicio) => _servicio = servicio;

    public IActionResult Index() => View(Mapear(_servicio.MisReservas(User.Identity!.Name!)));

    [HttpGet]
    public IActionResult Crear(int? salaId)
    {
        ViewBag.Salas = _servicio.ListarSalas().Where(s => s.Activa).ToList();
        var inicio = DateTime.Now.AddDays(1).Date.AddHours(9);
        return View(new NuevaReservaVm { SalaId = salaId ?? 0, Inicio = inicio, Fin = inicio.AddHours(1) });
    }

    [HttpPost]
    public IActionResult Crear(NuevaReservaVm vm)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Salas = _servicio.ListarSalas().Where(s => s.Activa).ToList();
            return View(vm);
        }

        try
        {
            var dto = new NuevaReservaDto(vm.SalaId, vm.Inicio!.Value, vm.Fin!.Value, vm.Motivo);
            _servicio.Crear(dto, User.Identity!.Name!);
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            ViewBag.Salas = _servicio.ListarSalas().Where(s => s.Activa).ToList();
            return View(vm);
        }

        TempData["Exito"] = "Reserva creada.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Detalle(int id)
    {
        try
        {
            var reserva = _servicio.Obtener(id, User.Identity!.Name!, User.IsInRole(nameof(RolUsuario.Admin)));
            return View(MapearUna(reserva));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }
    }

    [HttpPost]
    public IActionResult Cancelar(int id)
    {
        try
        {
            _servicio.Cancelar(id, User.Identity!.Name!, User.IsInRole(nameof(RolUsuario.Admin)));
            TempData["Exito"] = "Reserva cancelada.";
            return RedirectToAction(nameof(Index));
        }
        catch (NoEncontradoException)
        {
            return NotFound();
        }
        catch (AccesoDenegadoException)
        {
            return Forbid();
        }
    }

    private ReservaVm MapearUna(Reserva r, IReadOnlyDictionary<int, string>? salas = null)
    {
        var salaNombre = salas is not null
            ? salas.GetValueOrDefault(r.SalaId, "Sala desconocida")
            : _servicio.ListarSalas().FirstOrDefault(s => s.Id == r.SalaId)?.Nombre ?? "Sala desconocida";
        return new ReservaVm
        {
            Id = r.Id,
            SalaNombre = salaNombre,
            UsuarioCorreo = r.UsuarioCorreo,
            Inicio = r.Inicio,
            Fin = r.Fin,
            Motivo = r.Motivo,
            Estado = r.Estado.ToString()
        };
    }

    private List<ReservaVm> Mapear(IEnumerable<Reserva> reservas)
    {
        var salas = _servicio.ListarSalas().ToDictionary(s => s.Id, s => s.Nombre);
        return reservas.Select(r => MapearUna(r, salas)).ToList();
    }
}
