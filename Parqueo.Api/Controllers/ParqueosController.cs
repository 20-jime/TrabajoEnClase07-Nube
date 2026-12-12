using Microsoft.AspNetCore.Mvc;
using Parqueo.Repositorio.Interfaces;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParqueosController : ControllerBase
{
    private readonly IParqueoRepositorio _repositorio;

    public ParqueosController(IParqueoRepositorio repositorio) => _repositorio = repositorio;

    /// <summary>GET api/parqueos/provincias</summary>
    [HttpGet("provincias")]
    public async Task<ActionResult<List<string>>> ObtenerProvincias() =>
        await _repositorio.ObtenerProvinciasAsync();

    /// <summary>GET api/parqueos?provincia=San José</summary>
    [HttpGet]
    public async Task<ActionResult<List<PrqParqueo>>> ObtenerPorProvincia([FromQuery] string provincia) =>
        await _repositorio.ObtenerParqueosPorProvinciaAsync(provincia);

    /// <summary>GET api/parqueos/5</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PrqParqueo>> ObtenerPorId(int id)
    {
        var parqueo = await _repositorio.ObtenerParqueoAsync(id);
        return parqueo is null ? NotFound() : parqueo;
    }

    /// <summary>GET api/parqueos/automoviles</summary>
    [HttpGet("automoviles")]
    public async Task<ActionResult<List<PrqAutomovil>>> ObtenerAutomoviles() =>
        await _repositorio.ObtenerAutomovilesAsync();
}
