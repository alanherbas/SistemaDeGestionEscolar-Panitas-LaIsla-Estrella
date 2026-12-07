"use strict";
document.getElementById("IdCurso")?.addEventListener("change", event => {
    if (document.getElementById("confirmar")?.disabled === false && !confirm("Hay cambios sin guardar. ¿Deseas descartarlos?")) {
        event.target.value = [...new URL(location.href).searchParams].find(([key]) => key.toLowerCase() === "idcurso")?.[1] ?? "";
        return;
    }
    const url = new URL(location.href);
    url.search = "";
    url.searchParams.set("IdGestion", document.getElementById("IdGestion").value);
    url.searchParams.set("IdCurso", event.target.value);
    location.assign(url);
});
