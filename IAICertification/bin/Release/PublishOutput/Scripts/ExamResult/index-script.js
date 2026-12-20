$(document).ready(function () {
    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });

    $('.btn-save').on('click', function () {
        var errors = validate($('form')[0], {
            'StartDate': 'max_equal_input',
            'EndDate': 'min_equal_input',
        });

        setErrorMsg($('form')[0], errors);

        submit(errors, {
            url: '/ExamResult/Index',
            data: new FormData($('form')[0]),
            type: 'post',
            confirm: true
        });
    });
});