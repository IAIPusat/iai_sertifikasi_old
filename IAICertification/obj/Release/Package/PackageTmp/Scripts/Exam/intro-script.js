$(document).ready(function () {
    $('#btnCancel').on('click', function () {
        window.location.href = '/';
    });

    $('.btn-next').on('click', function () {
        if (!$('input[name="Agreement"]').is(':checked')) {
            $('input[name="Agreement"]').parent().find('span').html('Pernyataan ujian harus disetujui');
            return;
        }

        $('form').submit();
    });
});