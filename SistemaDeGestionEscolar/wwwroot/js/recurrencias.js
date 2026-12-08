const panelDetalle = document.getElementById("panel-detalle");
const errorDetalle = document.getElementById("error-detalle");
let solicitudDetalle;

document.getElementById("resultados")?.addEventListener("click", async evento => {
    const enlace = evento.target.closest("[data-detalle-incidencias]");
    if (!enlace || evento.button !== 0 || evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey) return;

    evento.preventDefault();
    solicitudDetalle?.abort();
    const solicitud = new AbortController();
    solicitudDetalle = solicitud;
    errorDetalle.hidden = true;
    panelDetalle.replaceChildren();
    panelDetalle.setAttribute("aria-busy", "true");

    try {
        const respuesta = await fetch(enlace.href, { signal: solicitud.signal });
        if (respuesta.redirected) {
            window.location.assign(respuesta.url);
            return;
        }
        if (!respuesta.ok) throw new Error();
        const documento = new DOMParser().parseFromString(await respuesta.text(), "text/html");
        const detalle = documento.getElementById("detalle");
        if (solicitud.signal.aborted) return;
        if (!detalle) {
            errorDetalle.textContent = documento.querySelector(".alert[role='alert']")?.textContent.trim()
                || "El detalle ya no está disponible. Actualice la búsqueda.";
            errorDetalle.hidden = false;
            return;
        }
        panelDetalle.replaceChildren(detalle);
        detalle.focus();
    } catch {
        if (!solicitud.signal.aborted) {
            errorDetalle.textContent = "No se pudo cargar el detalle cronológico. La lista sigue disponible.";
            errorDetalle.hidden = false;
        }
    } finally {
        if (!solicitud.signal.aborted) panelDetalle.removeAttribute("aria-busy");
    }
});
