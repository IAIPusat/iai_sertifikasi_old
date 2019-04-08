$(document).ready(function () {
    $('#btnCancel').on('click', function () {
        window.location.href = '/';
    });

    $('.btn-next').on('click', function () {
        var errors = validate($('form')[0], {
            'Agreement': 'selected'
        });

        setErrorMsg($('form')[0], errors);

        if (Object.keys(errors).length <= 0)
            $('form').submit();
    });
});