window.CihazForm = (() => {
    const anaCihazAramaMesaji = "Ana cihaz kodu veya adı yazarak arayın. En fazla 20 sonuç gösterilir.";

    function eleman(id) {
        return document.getElementById(id);
    }

    function mesajYaz(element, metin, tip = "muted") {
        if (!element) {
            return;
        }

        element.textContent = metin;
        element.className = `form-text text-${tip}`;
    }

    function garantiAlaniniHazirla() {
        const garantiSecimi = eleman("GarantiVarMi");
        const garantiTarihiAlani = eleman("garantiTarihiAlani");
        const garantiTarihi = eleman("GarantiBitisTarihi");

        if (!garantiSecimi || !garantiTarihiAlani || !garantiTarihi) {
            return;
        }

        const garantiAlaniniGuncelle = () => {
            const garantiVar = garantiSecimi.checked;
            garantiTarihiAlani.classList.toggle("d-none", !garantiVar);
            garantiTarihi.disabled = !garantiVar;

            if (!garantiVar) {
                garantiTarihi.value = "";
            }
        };

        garantiSecimi.addEventListener("change", garantiAlaniniGuncelle);
        garantiAlaniniGuncelle();
    }

    function aramaMetniHazirla(metin) {
        return (metin ?? "")
            .toLocaleLowerCase("tr-TR")
            .replaceAll("ı", "i")
            .replaceAll("ç", "c")
            .replaceAll("ğ", "g")
            .replaceAll("ö", "o")
            .replaceAll("ş", "s")
            .replaceAll("ü", "u")
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "");
    }

    function secenekleriFiltrele(selectElement, aramaMetni) {
        const arama = aramaMetniHazirla(aramaMetni);
        const seciliDeger = selectElement.value;
        let eslesenSayisi = 0;

        Array.from(selectElement.options).forEach((option) => {
            if (option.value === "") {
                option.hidden = false;
                return;
            }

            const eslesti = arama === "" || aramaMetniHazirla(option.textContent).includes(arama);
            option.hidden = !eslesti;

            if (eslesti) {
                eslesenSayisi++;
            }
        });

        const seciliOption = Array.from(selectElement.options).find((option) => option.value === seciliDeger);
        if (seciliOption?.hidden) {
            selectElement.value = "";
        }

        return eslesenSayisi;
    }

    function ustCihazAramasiniHazirla(config) {
        const ustCihazId = eleman("UstCihazId");
        const ustCihazArama = eleman("ustCihazArama");
        const ustCihazTemizle = eleman("ustCihazTemizle");
        const ustCihazSeciliBilgi = eleman("ustCihazSeciliBilgi");
        const ustCihazSonuclari = eleman("ustCihazSonuclari");
        const ustCihazDurumMesaji = eleman("ustCihazDurumMesaji");
        let ustCihazTemelMesaji = config.temelMesaj ?? anaCihazAramaMesaji;
        let ustCihazTemelMesajTipi = "muted";
        let ustCihazAramaZamanlayici;

        function sonuclariGizle() {
            ustCihazSonuclari.innerHTML = "";
            ustCihazSonuclari.classList.add("d-none");
        }

        function secimiTemizle() {
            ustCihazId.value = "";
            ustCihazArama.value = "";
            ustCihazSeciliBilgi.textContent = "Ana cihaz seçilmedi.";
            sonuclariGizle();
        }

        function alaniniAyarla(aktif, secimiSifirla = true) {
            ustCihazArama.disabled = !aktif;
            ustCihazTemizle.disabled = !aktif;

            if (!aktif && secimiSifirla) {
                secimiTemizle();
            }
        }

        function temelMesajiAyarla(metin, tip = "muted") {
            ustCihazTemelMesaji = metin;
            ustCihazTemelMesajTipi = tip;
            mesajYaz(ustCihazDurumMesaji, ustCihazTemelMesaji, ustCihazTemelMesajTipi);
        }

        function seciliBilgiyiYaz() {
            ustCihazSeciliBilgi.textContent = ustCihazId.value
                ? `Seçilen ana cihaz: ${ustCihazArama.value}`
                : "Ana cihaz seçilmedi.";
        }

        function sonuclariGoster(sonuclar) {
            ustCihazSonuclari.innerHTML = "";

            if (sonuclar.length === 0) {
                ustCihazSonuclari.innerHTML = '<div class="list-group-item text-muted small">Eşleşen ana cihaz bulunamadı.</div>';
                ustCihazSonuclari.classList.remove("d-none");
                return;
            }

            sonuclar.forEach((sonuc) => {
                const button = document.createElement("button");
                button.type = "button";
                button.className = "list-group-item list-group-item-action";
                button.textContent = sonuc.text;
                button.addEventListener("click", () => {
                    ustCihazId.value = sonuc.id;
                    ustCihazArama.value = sonuc.text;
                    ustCihazSeciliBilgi.textContent = `Seçilen ana cihaz: ${sonuc.text}`;
                    sonuclariGizle();
                });

                ustCihazSonuclari.appendChild(button);
            });

            ustCihazSonuclari.classList.remove("d-none");
        }

        async function ustCihazAra() {
            const arama = ustCihazArama.value.trim();
            ustCihazId.value = "";

            if (arama.length < 2) {
                sonuclariGizle();
                mesajYaz(ustCihazDurumMesaji, ustCihazTemelMesaji, ustCihazTemelMesajTipi);
                return;
            }

            mesajYaz(ustCihazDurumMesaji, "Ana cihazlar aranıyor...");
            const adres = new URL(config.ustCihazAramaAdresi, window.location.origin);
            adres.searchParams.set("arama", arama);

            if (config.haricCihazId) {
                adres.searchParams.set("haricCihazId", config.haricCihazId);
            }

            try {
                const yanit = await fetch(adres);
                const sonuclar = await yanit.json();
                sonuclariGoster(sonuclar);
                mesajYaz(ustCihazDurumMesaji, ustCihazTemelMesaji, ustCihazTemelMesajTipi);
            } catch {
                sonuclariGizle();
                mesajYaz(ustCihazDurumMesaji, "Ana cihaz araması sırasında hata oluştu.", "danger");
            }
        }

        ustCihazArama.addEventListener("input", () => {
            clearTimeout(ustCihazAramaZamanlayici);
            ustCihazAramaZamanlayici = setTimeout(ustCihazAra, 250);
        });

        ustCihazTemizle.addEventListener("click", () => {
            secimiTemizle();
            mesajYaz(ustCihazDurumMesaji, ustCihazTemelMesaji, ustCihazTemelMesajTipi);
        });

        return {
            alaniniAyarla,
            temelMesajiAyarla,
            seciliBilgiyiYaz,
            secimiTemizle
        };
    }

    function cihazKoduBilgisiniGuncelle(cihazKoduBilgi, kural) {
        if (!kural) {
            cihazKoduBilgi.textContent = "Kategori seçilince cihaz kodu formatı burada gösterilir.";
            cihazKoduBilgi.className = "alert alert-info py-2 px-3 mt-2 mb-0 small";
            return;
        }

        cihazKoduBilgi.textContent = `Cihaz kodu kayıt sırasında sistem tarafından üretilecek. Örnek format: ${kural.KodOnEki}-000001.`;
        cihazKoduBilgi.className = "alert alert-primary py-2 px-3 mt-2 mb-0 small";
    }

    function initCreate(config) {
        garantiAlaniniHazirla();

        const kategoriArama = eleman("kategoriArama");
        const kategoriSecimi = eleman("KategoriId");
        const kategoriDurumMesaji = eleman("kategoriDurumMesaji");
        const cihazKoduBilgi = eleman("cihazKoduBilgi");
        const kategoriKurallari = config.kategoriKurallari ?? [];
        const ustCihazArama = ustCihazAramasiniHazirla(config);

        function kategoriVeUstCihazDurumunuGuncelle(aramaSonucuYok = false) {
            const kategoriId = Number(kategoriSecimi.value);
            const kural = kategoriKurallari.find((item) => item.KategoriId === kategoriId);
            const kategoriSecildi = kategoriId > 0 && kural;
            const ustCihazaBaglanabilir = Boolean(kural?.UstCihazaBaglanabilirMi);
            const anaCihazOlabilir = Boolean(kural?.AnaCihazOlabilirMi);

            cihazKoduBilgisiniGuncelle(cihazKoduBilgi, kategoriSecildi ? kural : null);

            if (aramaSonucuYok) {
                mesajYaz(kategoriDurumMesaji, "Eşleşen kategori bulunamadı.", "danger");
            } else if (!kategoriSecildi) {
                mesajYaz(kategoriDurumMesaji, "");
            } else if (anaCihazOlabilir) {
                mesajYaz(kategoriDurumMesaji, "Bu kategori ana cihaz olarak takip edilir.");
            } else if (ustCihazaBaglanabilir) {
                mesajYaz(kategoriDurumMesaji, "Bu kategori gerektiğinde ana cihaza bağlanabilir.");
            } else {
                mesajYaz(kategoriDurumMesaji, "Bu kategori bağımsız cihaz olarak takip edilir.");
            }

            if (!kategoriSecildi || !ustCihazaBaglanabilir) {
                const mesaj = kategoriSecildi
                    ? "Bu kategori için ana cihaz seçimi yapılmaz."
                    : "Kategori seçilince bu alan netleşir.";

                ustCihazArama.temelMesajiAyarla(mesaj);
                ustCihazArama.alaniniAyarla(false);
                return;
            }

            ustCihazArama.alaniniAyarla(true, false);
            ustCihazArama.temelMesajiAyarla(anaCihazAramaMesaji);
        }

        kategoriArama.addEventListener("input", () => {
            const eslesenSayisi = secenekleriFiltrele(kategoriSecimi, kategoriArama.value);
            const aramaYapildi = kategoriArama.value.trim() !== "";
            kategoriVeUstCihazDurumunuGuncelle(aramaYapildi && eslesenSayisi === 0);
        });

        kategoriSecimi.addEventListener("change", () => {
            kategoriArama.value = "";
            secenekleriFiltrele(kategoriSecimi, "");
            kategoriVeUstCihazDurumunuGuncelle();
        });

        kategoriVeUstCihazDurumunuGuncelle();
    }

    function initEdit(config) {
        garantiAlaniniHazirla();

        const ustCihazArama = ustCihazAramasiniHazirla(config);
        if (!config.ustCihazaBaglanabilirMi) {
            ustCihazArama.secimiTemizle();
            ustCihazArama.alaniniAyarla(false);
            ustCihazArama.temelMesajiAyarla("Bu kategori için ana cihaz seçimi yapılmaz.");
            return;
        }

        ustCihazArama.seciliBilgiyiYaz();
        ustCihazArama.temelMesajiAyarla(anaCihazAramaMesaji);
        ustCihazArama.alaniniAyarla(true, false);
    }

    return {
        initCreate,
        initEdit
    };
})();
