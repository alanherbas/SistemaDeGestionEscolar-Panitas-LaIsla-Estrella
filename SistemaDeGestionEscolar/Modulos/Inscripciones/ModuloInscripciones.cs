using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Data;
using SistemaDeGestionEscolar.Seguridad;

namespace SistemaDeGestionEscolar.Modulos.Inscripciones;

/// <summary>
/// Punto de entrada de CU05 y CU06 (Cristhian Bullain). Se registra en Program.cs como servicio por
/// solicitud: arma los controladores con la cadena de conexión y con el usuario de la sesión iniciada.
/// </summary>
public sealed class ModuloInscripciones
{
    public ModuloInscripciones(IConfiguration configuracion, UsuarioActual usuario)
    {
        var bd = new BaseDatosInscripciones(configuracion);
        var operador = new OperadorActual(usuario.IdUsuario);
        Repositorio = new InscripcionesRepositorio(bd);
        Registro = new ControladorRegistrarInscripcion(bd, operador);
        Modificacion = new ControladorModificarInscripcion(bd, operador);
    }

    public InscripcionesRepositorio Repositorio { get; }

    /// <summary>CU05.</summary>
    public ControladorRegistrarInscripcion Registro { get; }

    /// <summary>CU06.</summary>
    public ControladorModificarInscripcion Modificacion { get; }
}
