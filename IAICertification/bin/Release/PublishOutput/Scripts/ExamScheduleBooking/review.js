(function ($) {
    'use strict';
    var page = $('#booking-review-page');
    var location = page.attr('data-location'), membership = page.attr('data-membership');
    var certification = page.attr('data-certification');
    var token = page.find('input[name="__RequestVerificationToken"]').val();
    var selection = { 'Ids[0].Key': location, 'Ids[0].Value': true, MembershipType: membership };
    var busy = false, ready = false;
    var uploaded = Object.create(null);
    function error(message) { $('#review-error').text(message || 'Terjadi kesalahan. Silakan coba lagi.'); }
    function updateButtons() {
        $('#review-submit').prop('disabled', busy || !ready);
        $('.review-upload').prop('disabled', busy);
    }
    function post(url, data) {
        return $.ajax({ url: url, type: 'POST', dataType: 'json',
            data: $.extend({}, data, { __RequestVerificationToken: token }) });
    }
    function success(response) {
        if (response && response.status === 'success') return true;
        error(response && response.message);
        return false;
    }
    function renderDocuments(documents) {
        var container = $('#review-documents').empty();
        if (!documents.length) $('<p/>').text('Tidak ada dokumen persyaratan.').appendTo(container);
        documents.forEach(function (doc) {
            var row = $('<div class="booking-review-doc"/>').appendTo(container);
            $('<strong/>').text(doc.Name).appendTo(row);
            $('<span class="br-doc-status"/>').text(doc.Status || 'Belum diunggah').appendTo(row);
            if (doc.Download) $('<a target="_blank" rel="noopener"/>').attr('href', doc.Download).text('Lihat dokumen').appendTo(row);
            var file = $('<input type="file" class="form-control"/>').attr('aria-label', 'Pilih file untuk ' + doc.Name).appendTo(row);
            var feedback = $('<div class="br-upload-feedback"/>').appendTo(row);
            var progress = $('<progress max="100" hidden/>').attr('aria-label', 'Progres unggah ' + doc.Name).appendTo(feedback);
            var status = $('<p role="status"/>').appendTo(feedback);
            function report(message, state) { status.attr('class', state || '').text(message); }
            if (uploaded[doc.Id]) report('File berhasil diunggah.', 'is-success');
            $('<button type="button" class="btn btn-default review-upload"/>').text('Unggah').insertBefore(feedback)
                .on('click', function () {
                    if (busy) return;
                    if (!file[0].files.length) { report('Pilih file terlebih dahulu.', 'is-error'); file.focus(); return; }
                    var form = new FormData();
                    form.append('file', file[0].files[0]);
                    form.append('typeId', doc.Id);
                    form.append('certification', certification);
                    form.append('__RequestVerificationToken', token);
                    busy = true; updateButtons(); $('#review-error').empty();
                    file.prop('disabled', true);
                    progress.prop('hidden', false).removeAttr('value');
                    report('Mengunggah file...');
                    $.ajax({ url: page.attr('data-upload-url'), type: 'POST', data: form,
                        processData: false, contentType: false, dataType: 'json',
                        xhr: function () {
                            var xhr = $.ajaxSettings.xhr();
                            if (xhr.upload) xhr.upload.addEventListener('progress', function (event) {
                                if (!event.lengthComputable || !event.total) return;
                                var percent = Math.floor(100 * event.loaded / event.total);
                                progress.val(percent);
                                report(percent < 100 ? 'Mengunggah file: ' + percent + '%' : 'File terkirim. Menunggu konfirmasi...');
                            });
                            return xhr;
                        } })
                        .done(function (response) {
                            if (response && response.status === 'success') {
                                uploaded[doc.Id] = true;
                                file.val('');
                                report('File berhasil diunggah.', 'is-success');
                                loadDocuments();
                            } else {
                                busy = false; updateButtons();
                                report('Unggahan gagal. ' + (response && typeof response.message === 'string' ? response.message : 'Silakan coba lagi.'), 'is-error');
                            }
                        }).fail(function () {
                            busy = false; updateButtons();
                            report('Unggahan tidak dapat dikonfirmasi. Periksa status dokumen sebelum mencoba lagi.', 'is-error');
                        }).always(function () {
                            progress.prop('hidden', true);
                            file.prop('disabled', false);
                        });
                });
        });
    }
    function loadDocuments() {
        ready = false; busy = true; updateButtons();
        post(page.attr('data-documents-url'), { Id: certification })
            .done(function (response) {
                if (success(response)) {
                    try { renderDocuments(JSON.parse(response.message)); ready = true; }
                    catch (e) { error('Dokumen gagal dimuat.'); }
                }
            }).fail(function () { error('Dokumen gagal dimuat.'); })
            .always(function () { busy = false; updateButtons(); });
    }
    busy = true; updateButtons();
    post(page.attr('data-validate-url'), selection)
        .done(function (response) {
            if (!success(response)) { $('#review-price').text('Tidak tersedia'); busy = false; updateButtons(); return; }
            try {
                $('#review-price').text(JSON.parse(response.message).priceText);
                loadDocuments();
            } catch (e) { busy = false; updateButtons(); error('Biaya gagal dimuat.'); }
        }).fail(function () { busy = false; updateButtons(); error('Biaya gagal dimuat.'); });
    $('#review-submit').on('click', function () {
        if (busy || !ready) return;
        if (!$('#review-agree').prop('checked')) { error('Setujui surat pernyataan terlebih dahulu.'); return; }
        busy = true; updateButtons(); $('#review-error').empty();
        post(page.attr('data-eligible-url'), { id: certification })
            .done(function (response) {
                if (!success(response)) { busy = false; updateButtons(); return; }
                post(page.attr('data-submit-url'), $.extend({}, selection, { Agreement: true }))
                    .done(function (result) {
                        if (result.status === 'successAndRedirect' && result.message && result.message.url)
                            window.location.href = result.message.url;
                        else { busy = false; updateButtons(); error(result.message); }
                    }).fail(function () { busy = false; updateButtons(); error('Periksa riwayat sebelum mencoba pendaftaran lagi.'); });
            }).fail(function () { busy = false; updateButtons(); error(); });
    });
}(jQuery));
