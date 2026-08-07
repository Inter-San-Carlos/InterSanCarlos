const STORAGE_KEY = "isc.authTest.deviceFingerprint";
const LOCALE = "es-CR";

const ui = {
    appShell: document.getElementById("app-shell"),
    feedback: document.getElementById("feedback"),
    statusBadge: document.getElementById("status-badge"),
    statusText: document.getElementById("status-text"),
    loadingIndicator: document.getElementById("loading-indicator"),
    loginPanel: document.getElementById("login-panel"),
    authenticatedArea: document.getElementById("authenticated-area"),
    providerList: document.getElementById("provider-list"),
    rememberMe: document.getElementById("remember-me"),
    deviceName: document.getElementById("device-name"),
    userFullName: document.getElementById("user-full-name"),
    userEmail: document.getElementById("user-email"),
    userId: document.getElementById("user-id"),
    personId: document.getElementById("person-id"),
    sessionId: document.getElementById("session-id"),
    sessionExpiresAt: document.getElementById("session-expires-at"),
    permissionCount: document.getElementById("permission-count"),
    permissionsDetails: document.getElementById("permissions-details"),
    permissionList: document.getElementById("permission-list"),
    roleChips: document.getElementById("role-chips"),
    linkedLogins: document.getElementById("linked-logins"),
    linkedLoginsEmpty: document.getElementById("linked-logins-empty"),
    sessionsList: document.getElementById("sessions-list"),
    sessionsEmpty: document.getElementById("sessions-empty"),
    refreshButton: document.getElementById("refresh-button"),
    logoutButton: document.getElementById("logout-button")
};

const state = {
    providers: [],
    user: null,
    linkedLogins: [],
    sessions: []
};

document.addEventListener("DOMContentLoaded", () =>
{
    void initialize();
});

async function initialize()
{
    wireEvents();
    ui.deviceName.value = buildDefaultDeviceName();

    processCallbackParameters();
    await refreshDashboard();
}

function wireEvents()
{
    ui.refreshButton.addEventListener("click", () =>
    {
        void refreshDashboard({ announceRefresh: true });
    });

    ui.logoutButton.addEventListener("click", () =>
    {
        void logout();
    });
}

async function refreshDashboard(options = {})
{
    setBusy(true);
    setStatus("loading", "Consultando estado...");

    const providersPromise = loadProviders();
    const authOutcome = await loadCurrentUser();
    await providersPromise;

    if (authOutcome === "authenticated")
    {
        await Promise.all([
            loadLinkedLogins(),
            loadSessions()
        ]);
    }
    else
    {
        clearAuthenticatedCollections();
    }

    renderVisibility();
    setBusy(false);

    if (options.announceRefresh)
    {
        setFeedback("info", "Estado actualizado.");
    }
}

async function loadProviders()
{
    ui.providerList.setAttribute("aria-busy", "true");

    try
    {
        const response = await fetch("/api/auth/external/providers", {
            credentials: "include",
            headers: {
                "Accept": "application/json"
            }
        });

        if (!response.ok)
        {
            throw await buildHttpError(
                response,
                "No fue posible cargar los proveedores disponibles.");
        }

        const data = await response.json();
        state.providers = Array.isArray(data) ? data : [];
        renderProviders();
    }
    catch (error)
    {
        state.providers = [];
        renderProviders();
        setFeedback("error", getFriendlyErrorMessage(
            error,
            "No fue posible cargar los proveedores disponibles."));
    }
    finally
    {
        ui.providerList.setAttribute("aria-busy", "false");
    }
}

async function loadCurrentUser()
{
    try
    {
        const response = await fetch("/api/auth/me", {
            credentials: "include",
            headers: {
                "Accept": "application/json"
            }
        });

        if (response.status === 401)
        {
            state.user = null;
            renderCurrentUser(null);
            setStatus("anonymous", "No has iniciado sesion.");
            return "anonymous";
        }

        if (!response.ok)
        {
            throw await buildHttpError(
                response,
                "No fue posible consultar el usuario autenticado.");
        }

        state.user = await response.json();
        renderCurrentUser(state.user);
        setStatus("authenticated", "Sesion autenticada.");
        return "authenticated";
    }
    catch (error)
    {
        state.user = null;
        renderCurrentUser(null);
        setStatus("error", "No fue posible consultar el estado actual.");
        setFeedback("error", getFriendlyErrorMessage(
            error,
            "No fue posible consultar el usuario autenticado."));
        return "error";
    }
}

async function loadLinkedLogins()
{
    try
    {
        const response = await fetch("/api/auth/external/logins", {
            credentials: "include",
            headers: {
                "Accept": "application/json"
            }
        });

        if (!response.ok)
        {
            throw await buildHttpError(
                response,
                "No fue posible cargar los proveedores vinculados.");
        }

        const data = await response.json();
        state.linkedLogins = Array.isArray(data) ? data : [];
    }
    catch (error)
    {
        state.linkedLogins = [];
        setFeedback("error", getFriendlyErrorMessage(
            error,
            "No fue posible cargar los proveedores vinculados."));
    }

    renderLinkedLogins();
}

async function loadSessions()
{
    ui.sessionsList.setAttribute("aria-busy", "true");

    try
    {
        const response = await fetch("/api/auth/sessions", {
            credentials: "include",
            headers: {
                "Accept": "application/json"
            }
        });

        if (!response.ok)
        {
            throw await buildHttpError(
                response,
                "No fue posible cargar las sesiones activas.");
        }

        const data = await response.json();
        state.sessions = Array.isArray(data) ? data : [];
    }
    catch (error)
    {
        state.sessions = [];
        setFeedback("error", getFriendlyErrorMessage(
            error,
            "No fue posible cargar las sesiones activas."));
    }
    finally
    {
        ui.sessionsList.setAttribute("aria-busy", "false");
    }

    renderSessions();
}

function renderProviders()
{
    ui.providerList.replaceChildren();

    if (state.providers.length === 0)
    {
        const empty = document.createElement("p");
        empty.className = "empty-state";
        empty.textContent =
            "No hay proveedores habilitados para esta API.";
        ui.providerList.append(empty);
        return;
    }

    for (const provider of state.providers)
    {
        const button = document.createElement("button");
        button.type = "button";
        button.className = "provider-button";
        button.disabled = !provider.enabled;
        button.addEventListener("click", () =>
        {
            startExternalLogin(provider.scheme);
        });

        const meta = document.createElement("span");
        meta.className = "provider-button__meta";

        const glyph = document.createElement("span");
        glyph.className = "provider-button__glyph";
        glyph.textContent = getProviderGlyph(provider.scheme);

        const textBlock = document.createElement("span");

        const title = document.createElement("span");
        title.className = "provider-button__title";
        title.textContent = provider.displayName;

        const hint = document.createElement("span");
        hint.className = "provider-button__hint";
        hint.textContent = provider.enabled
            ? "Abrir flujo OAuth"
            : "Proveedor no disponible";

        textBlock.append(title, hint);
        meta.append(glyph, textBlock);

        const arrow = document.createElement("span");
        arrow.setAttribute("aria-hidden", "true");
        arrow.textContent = "Abrir";

        button.append(meta, arrow);
        ui.providerList.append(button);
    }
}

function renderCurrentUser(user)
{
    if (!user)
    {
        ui.userFullName.textContent = "-";
        ui.userEmail.textContent = "-";
        ui.userId.textContent = "-";
        ui.personId.textContent = "-";
        ui.sessionId.textContent = "-";
        ui.sessionExpiresAt.textContent = "-";
        ui.permissionCount.textContent = "0";
        ui.roleChips.replaceChildren();
        ui.permissionList.replaceChildren();
        ui.permissionsDetails.open = false;
        return;
    }

    ui.userFullName.textContent = user.fullName;
    ui.userEmail.textContent = user.email;
    ui.userId.textContent = user.userId;
    ui.personId.textContent = user.personId;
    ui.sessionId.textContent = user.currentSessionId;
    ui.sessionExpiresAt.textContent =
        formatDateTime(user.sessionExpiresAtUtc);
    ui.permissionCount.textContent =
        Array.isArray(user.permissions)
            ? String(user.permissions.length)
            : "0";

    ui.roleChips.replaceChildren();

    for (const role of user.roles ?? [])
    {
        const chip = document.createElement("span");
        chip.className = "chip chip--role";
        chip.textContent = role;
        ui.roleChips.append(chip);
    }

    ui.permissionList.replaceChildren();

    for (const permission of user.permissions ?? [])
    {
        const item = document.createElement("li");
        item.textContent = permission;
        ui.permissionList.append(item);
    }
}

function renderLinkedLogins()
{
    ui.linkedLogins.replaceChildren();

    const hasItems = state.linkedLogins.length > 0;
    ui.linkedLoginsEmpty.hidden = hasItems;

    for (const login of state.linkedLogins)
    {
        const item = document.createElement("li");
        item.className = "linked-item";

        const scheme = document.createElement("span");
        scheme.className = "linked-item__scheme";
        scheme.textContent = login.scheme;

        const display = document.createElement("span");
        display.className = "linked-item__display";
        display.textContent = login.displayName;

        item.append(scheme, display);
        ui.linkedLogins.append(item);
    }
}

function renderSessions()
{
    ui.sessionsList.replaceChildren();

    const hasItems = state.sessions.length > 0;
    ui.sessionsEmpty.hidden = hasItems;

    for (const session of state.sessions)
    {
        const card = document.createElement("article");
        card.className = "session-card";

        if (session.isCurrent)
        {
            card.classList.add("session-card--current");
        }

        const header = document.createElement("div");
        header.className = "session-card__header";

        const title = document.createElement("h3");
        title.className = "session-card__title";
        title.textContent = session.deviceName || "Dispositivo sin nombre";

        const tags = document.createElement("div");
        tags.className = "session-card__tags";
        tags.append(
            createTag(session.riskLevel, `tag--risk-${normalizeRisk(session.riskLevel)}`),
            createTag(
                session.revokedAtUtc ? "Revocada" : "Activa",
                session.revokedAtUtc ? "tag--revoked" : "tag--active")
        );

        if (session.isCurrent)
        {
            tags.append(createTag("Sesion actual", "tag--current"));
        }

        header.append(title, tags);

        const meta = document.createElement("div");
        meta.className = "session-card__meta";

        meta.append(
            createMetaItem("IP", session.ipAddressMasked || "No disponible"),
            createMetaItem("Inicio", formatDateTime(session.issuedAtUtc)),
            createMetaItem("Ultima actividad", formatDateTime(session.lastActivityAtUtc)),
            createMetaItem("Vence", formatDateTime(session.expiresAtUtc)),
            createMetaItem(
                "Revocada",
                session.revokedAtUtc
                    ? formatDateTime(session.revokedAtUtc)
                    : "No"),
            createMetaItem(
                "Motivo",
                session.revocationReason || "Sin motivo")
        );

        card.append(header, meta);
        ui.sessionsList.append(card);
    }
}

function renderVisibility()
{
    const authenticated = Boolean(state.user);

    ui.loginPanel.hidden = authenticated;
    ui.authenticatedArea.hidden = !authenticated;
    ui.logoutButton.disabled = !authenticated;
}

function clearAuthenticatedCollections()
{
    state.linkedLogins = [];
    state.sessions = [];
    renderLinkedLogins();
    renderSessions();
}

function processCallbackParameters()
{
    const params = new URLSearchParams(window.location.search);

    const status = params.get("status");
    const provider = params.get("provider");
    const flow = params.get("flow");
    const created = params.get("created");
    const error = params.get("error");

    if (!status && !error)
    {
        return;
    }

    const providerName = getProviderName(provider);

    if (status === "success")
    {
        if (flow === "link")
        {
            setFeedback(
                "success",
                `Proveedor ${providerName} vinculado correctamente.`);
        }
        else
        {
            let message =
                `Inicio de sesion con ${providerName} completado correctamente.`;

            if (created === "true")
            {
                message +=
                    " Se creo una nueva cuenta con el rol publico fan.";
            }

            setFeedback("success", message);
        }
    }
    else if (error)
    {
        setFeedback("error", getFriendlyOutcomeMessage(error, providerName));
    }

    history.replaceState({}, document.title, "/auth-test/");
}

function setStatus(mode, text)
{
    ui.statusBadge.className = `status-pill status-pill--${mode}`;

    switch (mode)
    {
        case "authenticated":
            ui.statusBadge.textContent = "Sesion autenticada";
            break;
        case "anonymous":
            ui.statusBadge.textContent = "No has iniciado sesion";
            break;
        case "error":
            ui.statusBadge.textContent = "Estado no disponible";
            break;
        default:
            ui.statusBadge.textContent = "Consultando estado...";
            break;
    }

    ui.statusText.textContent = text;
}

function setBusy(isBusy)
{
    ui.appShell.setAttribute("aria-busy", isBusy ? "true" : "false");
    ui.loadingIndicator.hidden = !isBusy;
    ui.refreshButton.disabled = isBusy;
}

function setFeedback(kind, message)
{
    if (!message)
    {
        ui.feedback.hidden = true;
        ui.feedback.textContent = "";
        ui.feedback.className = "feedback";
        return;
    }

    ui.feedback.hidden = false;
    ui.feedback.className = `feedback feedback--${kind}`;
    ui.feedback.textContent = message;
}

function getProviderGlyph(scheme)
{
    if (scheme === "Google")
    {
        return "G";
    }

    if (scheme === "Facebook")
    {
        return "f";
    }

    return scheme?.slice(0, 1)?.toUpperCase() || "?";
}

function getProviderName(provider)
{
    if (provider === "Facebook")
    {
        return "Facebook";
    }

    if (provider === "Google")
    {
        return "Google";
    }

    return provider || "el proveedor";
}

function getFriendlyOutcomeMessage(error, providerName)
{
    const messages = {
        ExistingEmailConflict:
            "Ya existe una cuenta con ese correo. Debes iniciar sesion " +
            "con el metodo original y vincular el proveedor desde tu perfil.",
        EmailMissing:
            "El proveedor no entrego un correo electronico disponible.",
        UserInactive:
            "La cuenta esta inactiva.",
        ExternalIdentityUnavailable:
            `No fue posible completar la autenticacion con ${providerName}.`,
        AutoProvisioningDisabled:
            "El autorregistro externo no esta habilitado.",
        ProviderNotEnabled:
            "El proveedor solicitado no esta habilitado.",
        ProviderMismatch:
            "No fue posible validar el proveedor que inicio el flujo.",
        UserProvisioningFailed:
            "No fue posible crear o localizar la cuenta local.",
        LinkConflict:
            "El proveedor ya esta vinculado a otra cuenta.",
        InvalidLinkState:
            "No fue posible validar la vinculacion del proveedor."
    };

    return messages[error] ||
        `No fue posible completar la autenticacion con ${providerName}.`;
}

function buildDefaultDeviceName()
{
    return `${detectBrowser()} en ${detectOperatingSystem()}`;
}

function detectBrowser()
{
    const userAgent = navigator.userAgent;

    if (userAgent.includes("Edg/"))
    {
        return "Microsoft Edge";
    }

    if (userAgent.includes("Firefox/"))
    {
        return "Firefox";
    }

    if (userAgent.includes("Chrome/") && !userAgent.includes("Edg/"))
    {
        return "Chrome";
    }

    if (userAgent.includes("Safari/") && !userAgent.includes("Chrome/"))
    {
        return "Safari";
    }

    return "Navegador";
}

function detectOperatingSystem()
{
    const userAgent = navigator.userAgent;

    if (userAgent.includes("Windows"))
    {
        return "Windows";
    }

    if (userAgent.includes("Android"))
    {
        return "Android";
    }

    if (userAgent.includes("iPhone") || userAgent.includes("iPad"))
    {
        return "iOS";
    }

    if (userAgent.includes("Mac OS X"))
    {
        return "macOS";
    }

    if (userAgent.includes("Linux"))
    {
        return "Linux";
    }

    return "tu equipo";
}

function getDeviceFingerprint()
{
    const existing = window.localStorage.getItem(STORAGE_KEY);

    if (existing)
    {
        return existing;
    }

    const generated = createUuid();
    window.localStorage.setItem(STORAGE_KEY, generated);
    return generated;
}

function createUuid()
{
    if (window.crypto?.randomUUID)
    {
        return window.crypto.randomUUID();
    }

    if (window.crypto?.getRandomValues)
    {
        const bytes = new Uint8Array(16);
        window.crypto.getRandomValues(bytes);

        bytes[6] = (bytes[6] & 0x0f) | 0x40;
        bytes[8] = (bytes[8] & 0x3f) | 0x80;

        const hex = [...bytes].map((byte) =>
            byte.toString(16).padStart(2, "0"));

        return [
            hex.slice(0, 4).join(""),
            hex.slice(4, 6).join(""),
            hex.slice(6, 8).join(""),
            hex.slice(8, 10).join(""),
            hex.slice(10, 16).join("")
        ].join("-");
    }

    return `dev-${Date.now()}-${Math.random().toString(16).slice(2, 10)}`;
}

function startExternalLogin(scheme)
{
    const url = new URL(
        `/api/auth/external/${encodeURIComponent(scheme)}/start`,
        window.location.origin);

    url.searchParams.set(
        "rememberMe",
        ui.rememberMe.checked ? "true" : "false");

    url.searchParams.set(
        "deviceName",
        ui.deviceName.value.trim());

    url.searchParams.set(
        "deviceFingerprint",
        getDeviceFingerprint());

    window.location.assign(url.toString());
}

async function logout()
{
    try
    {
        ui.logoutButton.disabled = true;

        const csrfResponse = await fetch("/api/auth/csrf-token", {
            credentials: "include",
            headers: {
                "Accept": "application/json"
            }
        });

        if (!csrfResponse.ok)
        {
            throw await buildHttpError(
                csrfResponse,
                "No fue posible obtener el token CSRF.");
        }

        const csrf = await csrfResponse.json();

        const logoutResponse = await fetch("/api/auth/logout", {
            method: "POST",
            credentials: "include",
            headers: {
                "Accept": "application/json",
                "Content-Type": "application/json",
                "X-CSRF-TOKEN": csrf.token
            },
            body: "{}"
        });

        if (!logoutResponse.ok)
        {
            throw await buildHttpError(
                logoutResponse,
                "No fue posible cerrar la sesion.");
        }

        clearAuthenticatedCollections();
        renderCurrentUser(null);
        state.user = null;
        renderVisibility();
        setFeedback("success", "Sesion cerrada correctamente.");
        await refreshDashboard();
    }
    catch (error)
    {
        setFeedback("error", getFriendlyErrorMessage(
            error,
            "No fue posible cerrar la sesion."));
        ui.logoutButton.disabled = !state.user;
    }
}

async function buildHttpError(response, fallbackMessage)
{
    const problem = await readProblemDetails(response);
    const error = new Error(fallbackMessage);
    error.status = response.status;
    error.problem = problem;
    return error;
}

async function readProblemDetails(response)
{
    const contentType = response.headers.get("content-type") || "";

    if (!contentType.includes("application/json"))
    {
        return null;
    }

    try
    {
        return await response.json();
    }
    catch
    {
        return null;
    }
}

function getFriendlyErrorMessage(error, fallbackMessage)
{
    if (error?.problem?.title &&
        typeof error.problem.title === "string")
    {
        return error.problem.title;
    }

    return fallbackMessage;
}

function createTag(text, className)
{
    const tag = document.createElement("span");
    tag.className = `tag ${className}`;
    tag.textContent = text;
    return tag;
}

function createMetaItem(label, value)
{
    const wrapper = document.createElement("div");
    wrapper.className = "session-card__meta-item";

    const name = document.createElement("span");
    name.textContent = label;

    const content = document.createElement("span");
    content.textContent = value;

    wrapper.append(name, content);
    return wrapper;
}

function normalizeRisk(riskLevel)
{
    const normalized = String(riskLevel || "").toLowerCase();

    if (normalized.includes("high") || normalized.includes("alto"))
    {
        return "high";
    }

    if (normalized.includes("medium") || normalized.includes("medio"))
    {
        return "medium";
    }

    return "low";
}

function formatDateTime(value)
{
    if (!value)
    {
        return "No disponible";
    }

    const date = new Date(value);

    if (Number.isNaN(date.getTime()))
    {
        return "No disponible";
    }

    return new Intl.DateTimeFormat(LOCALE, {
        dateStyle: "medium",
        timeStyle: "short"
    }).format(date);
}
