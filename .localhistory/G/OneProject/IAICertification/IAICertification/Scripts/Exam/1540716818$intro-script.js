$(document).ready(function () {
    $('#btnCancel').on('click', function () {
        window.location.href = '/';
    });

    $('.btn-next').on('click', function () {
        if (!$('Agreement').is('checked')) {
            $('Agreement').parent().find('span').html('Pernyataan ujian harus disetujui');
            return;
        }

        setErrorMsg($('form')[0], errors);

        if (Object.keys(errors).length <= 0)
            $('form').submit();
    });
});