namespace SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;

/// <summary>
/// PersonalAdministrativo que opera CU05/CU06. En la integración de los 3 grupos el usuario ya no se
/// lee de Sesion:IdUsuario: viene de la sesión iniciada (claim idUsuario), que ModuloInscripciones
/// recibe de SistemaDeGestionEscolar.Seguridad.UsuarioActual.
/// </summary>
public class OperadorActual(int idUsuario)
{
    public int IdUsuario { get; } = idUsuario;
}
