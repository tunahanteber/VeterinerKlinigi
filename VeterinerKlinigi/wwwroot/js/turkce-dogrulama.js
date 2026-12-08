// jQuery Validation, ondalık ayırıcı olarak varsayılan olarak NOKTA bekler (750.50).
// Türkçede VİRGÜL kullanıldığı için (750,50) sayı ve aralık kurallarını Türkçe biçime uyarlıyoruz.
// Kabul edilen örnekler: 750 | 750,5 | 1.500 | 1.500,75
(function ($) {
    if (!$ || !$.validator) return;

    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(/\./g, '').replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$/.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        var sayi = sayiyaCevir(value);
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };
})(window.jQuery);
