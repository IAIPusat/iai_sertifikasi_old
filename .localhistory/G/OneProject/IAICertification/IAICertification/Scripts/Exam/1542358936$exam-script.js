$(document).ready(function () {
    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });

    $('button[name="btn-finish"]').on('click', function () {
        var id = $(this).attr('data-id');


    });
});