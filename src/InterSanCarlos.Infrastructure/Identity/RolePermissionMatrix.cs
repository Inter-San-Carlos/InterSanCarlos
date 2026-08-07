namespace InterSanCarlos.Infrastructure.Identity;

public static class RolePermissionMatrix
{
    private static readonly string[] PublicPermissions =
    [
        "public.home.view",
        "public.news.view",
        "public.photos.view",
        "public.videos.view",
        "public.calendar.view",
        "public.results.view",
        "public.standings.view",
        "public.roster.view",
        "public.history.view",
        "public.sponsors.view",
        "public.social.view"
    ];

    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>>
        Assignments { get; } =
        new Dictionary<string, IReadOnlyCollection<string>>
        {
            [SystemRoles.SuperAdmin] = SystemPermissions.Codes,

            [SystemRoles.AdminClub] =
            [
                "login.access",
                "users.view",
                "users.create",
                "users.update",
                "users.delete",
                "roles.view",
                "roles.create",
                "roles.update",
                "roles.delete",
                "permissions.view",
                "permissions.assign",

                "clubs.view",
                "clubs.create",
                "clubs.update",
                "seasons.view",
                "seasons.create",
                "seasons.update",
                "teams.view",
                "teams.create",
                "teams.update",
                "competitions.view",
                "competitions.create",
                "competitions.update",

                "players.view",
                "players.create",
                "players.update",
                "players.delete",
                "players.profile",
                "players.public_view",
                "players.status_update",
                "players.guardians.manage",

                "evaluations.view",
                "evaluations.dashboard",
                "evaluations.report",
                "evaluations.history",

                "matches.view",
                "matches.create",
                "matches.update",
                "matches.delete",
                "matches.publish",
                "matches.results",
                "matches.lineup",
                "matches.events",
                "matches.stats",

                "trainings.view",
                "trainings.create",
                "trainings.update",
                "trainings.delete",
                "trainings.attendance",
                "trainings.loads",
                "trainings.fatigue",
                "trainings.report",

                "injuries.view",

                "scouting.view",
                "scouting.create",
                "scouting.update",
                "scouting.delete",
                "scouting.report.create",
                "scouting.report.update",
                "scouting.recommendation",

                "public.content.view",
                "public.content.create",
                "public.content.update",
                "public.content.publish",

                "store.view",
                "store.products.view",
                "store.orders.view",
                "store.payments.view",

                "tickets.view",
                "tickets.validate",
                "tickets.sales.report",

                "memberships.view",
                "memberships.benefits.manage",

                "sponsors.view",
                "sponsors.create",
                "sponsors.update",
                "sponsors.publish",
                "sponsors.requests.view",

                "reports.view",
                "reports.create",
                "reports.export",
                "reports.sports",
                "reports.commercial",
                "reports.admin",

                "audit.view",
                "audit.filter",
                "audit.export",

                .. PublicPermissions
            ],

            [SystemRoles.Coach] =
            [
                "login.access",
                "clubs.view",
                "seasons.view",
                "teams.view",
                "competitions.view",

                "players.view",
                "players.update",
                "players.profile",
                "players.status_update",

                "evaluations.view",
                "evaluations.create",
                "evaluations.update",
                "evaluations.dashboard",
                "evaluations.report",
                "evaluations.history",

                "matches.view",
                "matches.create",
                "matches.update",
                "matches.results",
                "matches.lineup",
                "matches.events",
                "matches.stats",

                "trainings.view",
                "trainings.create",
                "trainings.update",
                "trainings.attendance",
                "trainings.loads",
                "trainings.fatigue",
                "trainings.report",

                "injuries.view",
                "reports.view",
                "reports.sports"
            ],

            [SystemRoles.AssistantCoach] =
            [
                "login.access",
                "clubs.view",
                "seasons.view",
                "teams.view",
                "competitions.view",

                "players.view",
                "players.profile",

                "evaluations.view",
                "evaluations.create",
                "evaluations.update",
                "evaluations.report",
                "evaluations.history",

                "matches.view",
                "matches.lineup",
                "matches.events",
                "matches.stats",

                "trainings.view",
                "trainings.create",
                "trainings.update",
                "trainings.attendance",
                "trainings.loads",
                "trainings.fatigue",
                "trainings.report",

                "injuries.view",
                "reports.view",
                "reports.sports"
            ],

            [SystemRoles.MedicalStaff] =
            [
                "login.access",
                "clubs.view",
                "teams.view",
                "players.view",
                "players.profile",

                "injuries.view",
                "injuries.create",
                "injuries.update",
                "injuries.delete",
                "injuries.close",
                "injuries.recovery",
                "injuries.history",

                "trainings.view",
                "trainings.fatigue",
                "reports.view"
            ],

            [SystemRoles.Scout] =
            [
                "login.access",
                "clubs.view",
                "teams.view",
                "players.public_view",

                "scouting.view",
                "scouting.create",
                "scouting.update",
                "scouting.delete",
                "scouting.report.create",
                "scouting.report.update",
                "scouting.recommendation",

                "reports.view"
            ],

            [SystemRoles.Analyst] =
            [
                "login.access",
                "clubs.view",
                "seasons.view",
                "teams.view",
                "competitions.view",
                "players.view",
                "players.profile",

                "evaluations.view",
                "evaluations.dashboard",
                "evaluations.report",
                "evaluations.history",

                "matches.view",
                "matches.stats",

                "trainings.view",
                "trainings.fatigue",
                "trainings.report",

                "reports.view",
                "reports.create",
                "reports.export",
                "reports.sports"
            ],

            [SystemRoles.Player] =
            [
                "login.access",
                "clubs.view",
                "teams.view",
                "players.profile",
                "evaluations.view",
                "evaluations.report",
                "evaluations.history",
                "matches.view",
                "trainings.view",
                "trainings.report",
                "injuries.view",
                .. PublicPermissions
            ],

            [SystemRoles.Parent] =
            [
                "login.access",
                "clubs.view",
                "teams.view",
                "players.profile",
                "evaluations.view",
                "evaluations.report",
                "matches.view",
                "trainings.view",
                "trainings.report",
                "injuries.view",
                .. PublicPermissions
            ],

            [SystemRoles.Fan] =
            [
                "login.access",
                "register.access",
                "store.view",
                "store.products.view",
                "tickets.view",
                "tickets.buy",
                "tickets.reserve",
                "memberships.view",
                "memberships.subscribe",
                "memberships.cancel",
                "sponsors.view",
                .. PublicPermissions
            ],

            [SystemRoles.Sponsor] =
            [
                "login.access",
                "register.access",
                "sponsors.view",
                "sponsors.requests.view",
                .. PublicPermissions
            ],

            [SystemRoles.Guest] =
            [
                "register.access",
                .. PublicPermissions
            ]
        };
}
