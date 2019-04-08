$(document).ready(function () {
    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });

    $('button[name="btn-finish"]').on('click', function () {
        var id = $(this).attr('data-id');

        var formData = new FormData();
        formData.set('detailId', id);

        submit({}, {
            url: '/Exam/FinishExam',
            data: formData,
            type: 'post',
            confirm: true
        });
    });

    $('body').on('keydown', function (e) {
        console.log('down');
        console.log(e);

        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });

    $('body').on('keyup', function (e) {
        console.log('up');
        console.log(e);
        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });

    $('body').on('keypress', function (e) {
        console.log('press');
        console.log(e);

        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });
});