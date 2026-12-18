// VetKlinik – sayfa genelinde kullanılan küçük arayüz yardımcıları
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {

        // 1) Başarı mesajları birkaç saniye sonra kendiliğinden kapanır (hata mesajları açık kalır)
        document.querySelectorAll('.alert-success.alert-dismissible').forEach(function (uyari) {
            setTimeout(function () {
                bootstrap.Alert.getOrCreateInstance(uyari).close();
            }, 6000);
        });

        // 2) Sayfa aşağı kaydırıldığında "başa dön" düğmesi görünür
        var yukari = document.querySelector('.yukari-cik');
        if (yukari) {
            var kaydirmaKontrol = function () {
                yukari.classList.toggle('gorunur', window.scrollY > 400);
            };
            window.addEventListener('scroll', kaydirmaKontrol, { passive: true });
            kaydirmaKontrol();
            yukari.addEventListener('click', function () {
                window.scrollTo({ top: 0, behavior: 'smooth' });
            });
        }

        // 3) Gönderilen formlarda düğme kilitlenir; çift tıklamayla aynı kayıt iki kez oluşmaz.
        //    Doğrulama hatası ya da "emin misiniz?" sorusuna hayır cevabı varsa form gönderilmediği için dokunulmaz.
        document.querySelectorAll('form[method="post"]:not([data-kilitleme="yok"])').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                setTimeout(function () {
                    if (e.defaultPrevented) {
                        return;
                    }
                    var gecerli = !(window.jQuery && jQuery(form).data('validator')) || jQuery(form).valid();
                    if (!gecerli) {
                        return;
                    }
                    form.querySelectorAll('button[type="submit"], button:not([type])').forEach(function (d) {
                        d.disabled = true;
                        if (d.closest('.dropdown-menu') === null && !d.classList.contains('btn-link')) {
                            d.insertAdjacentHTML('afterbegin', '<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>');
                        }
                    });
                }, 0);
            });
        });

        // 4) Uzunluk sınırı olan metin alanlarının altında kalan karakter sayısı gösterilir
        document.querySelectorAll('textarea[data-val-length-max], textarea[maxlength]').forEach(function (alan) {
            var sinir = parseInt(alan.getAttribute('data-val-length-max') || alan.getAttribute('maxlength'), 10);
            if (!sinir) {
                return;
            }
            var sayac = document.createElement('div');
            sayac.className = 'karakter-sayaci mt-1';
            alan.insertAdjacentElement('afterend', sayac);
            var guncelle = function () {
                var uzunluk = alan.value.length;
                sayac.textContent = uzunluk + ' / ' + sinir;
                sayac.classList.toggle('sinirda', uzunluk > sinir * 0.9);
            };
            alan.addEventListener('input', guncelle);
            guncelle();
        });

        // 5) title niteliği olan öğelerde Bootstrap ipuçları
        document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (o) {
            bootstrap.Tooltip.getOrCreateInstance(o);
        });
    });
})();
