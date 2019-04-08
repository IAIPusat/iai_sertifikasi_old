$(document).ready(function () {
    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });

    $('.btn-finish').on('click', function () {

    });
});