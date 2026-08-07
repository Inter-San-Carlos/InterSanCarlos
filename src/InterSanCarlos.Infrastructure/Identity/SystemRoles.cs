namespace InterSanCarlos.Infrastructure.Identity;

public static class SystemRoles
{
    public const string SuperAdmin = "super_admin";
    public const string AdminClub = "admin_club";
    public const string Coach = "coach";
    public const string AssistantCoach = "assistant_coach";
    public const string MedicalStaff = "medical_staff";
    public const string Scout = "scout";
    public const string Analyst = "analyst";
    public const string Player = "player";
    public const string Parent = "parent";
    public const string Fan = "fan";
    public const string Sponsor = "sponsor";
    public const string Guest = "guest";

    public static readonly IReadOnlyDictionary<string, string> All =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [SuperAdmin] = "Superadministrador con control total del sistema.",
            [AdminClub] = "Administrador general del club.",
            [Coach] = "Entrenador responsable de uno o varios equipos.",
            [AssistantCoach] = "Asistente tecnico de uno o varios equipos.",
            [MedicalStaff] = "Personal autorizado para informacion medica.",
            [Scout] = "Scout o visor encargado de prospectos.",
            [Analyst] = "Analista deportivo y de estadisticas.",
            [Player] = "Jugador con acceso a su propia informacion.",
            [Parent] = "Padre o encargado de jugadores vinculados.",
            [Fan] = "Aficionado registrado.",
            [Sponsor] = "Patrocinador o representante comercial.",
            [Guest] = "Invitado con acceso publico limitado."
        };
}
