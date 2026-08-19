(() => {
    const alanTipi = document.getElementById("AlanTipi");
    const birimAlani = document.getElementById("birimAlani");
    const birim = document.getElementById("Birim");
    const seceneklerAlani = document.getElementById("seceneklerAlani");
    const seceneklerMetni = document.getElementById("SeceneklerMetni");

    if (!alanTipi || !birimAlani || !seceneklerAlani) {
        return;
    }

    function alanlariGuncelle() {
        const secimTipi = alanTipi.value === "Secim";
        const sayiTipi = alanTipi.value === "Sayi";

        seceneklerAlani.classList.toggle("d-none", !secimTipi);
        seceneklerMetni.disabled = !secimTipi;

        birimAlani.classList.toggle("d-none", !sayiTipi);
        birim.disabled = !sayiTipi;

        if (!sayiTipi) {
            birim.value = "";
        }
    }

    alanTipi.addEventListener("change", alanlariGuncelle);
    alanlariGuncelle();
})();
