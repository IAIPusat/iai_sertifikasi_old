$(document).ready(function () {
    function validateMember() {
        var isValid = $('table')
            .find('td:first-child')
            .find('input[type="checkbox"]:checked').length > 0;

        if (!isValid)
            swal('Error', 'Peserta harus dipilih', 'error');

        return isValid;
    }

    $('.nav-tabs a').on('click', function () {
        $(this).parents('ul').find('li.active').removeClass('active');
        $(this).parent('li').addClass('active');

        var container = $(this).parents('.panel-body');

        container.find('.u-panel').not('.hidden').addClass('hidden');
        container.find('[name="' + $(this).attr('to') + '"]').removeClass('hidden');
    });

    $('body').on('click', 'button[name="btnContinue"]', function () {
        var formData = new FormData();
        formData.set('detailId', $(this).attr('data-id').trim());

        submit({}, {
            url: '/ExamSchedule/ContinueExam',
            data: formData,
            type: 'post'
        });

        $(this).remove();
    });

    $('body').on('click', 'button[name="btnCancelRegistration"]', function () {
        var form = $(this);

        var formData = new FormData();
        formData.set('detailId', form.attr('data-id').trim());

        submit({}, {
            url: '/ExamScheduleRegistration/Cancel',
            data: formData,
            type: 'post',
            confirm: true
        });
    });

    $('body').on('click', 'button[name="btnResetLogin"]', function () {
        var formData = new FormData();
        formData.set('memberId', $(this).attr('data-id').trim());

        submit({}, {
            url: '/ExamSchedule/ResetLoginExam',
            data: formData,
            type: 'post'
        });
    });


    $('#exam-time-extension-form').on('submit', function (e) {
        e.preventDefault();

        if (!validateMember()) return;

        var errors = validate(this, {
            ExtendTime: 'required|min'
        });

        console.log(errors);

        setErrorMsg(this, errors);

        var formData = new FormData(this);
        var i = 0;

        $.each($('#panels').children(), function (idx, val) {
            addFormData($('#panels')[0], '[name="' + $(val).attr('name') + '"]', function (index, data) {
                if ($(data[0]).find('input[type="checkbox"]').is(':checked')) {
                    formData.append('Id[' + i + ']', $(data[0]).find('input[type="hidden"]').val());
                    i++;
                }
            });
        });

        submit(errors, {
            url: '/ExamSchedule/DetailAdmin',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
    
    $('button.btn-view-register').on('click', function () {
        $('div[name="form-register"]').find('span').html('');
        $('div[name="form-register"]').toggleClass('hidden');
    });

    $('button[name="btn-submit-register"]').on('click', function () {
        var form = $(this).parents('div[name="form-register"]');

        var errors = validate(form[0], {
            data: 'required'
        });

        setErrorMsg(form[0], errors);

        var formData = new FormData();
        formData.set('data', form.find('textarea').val());
        formData.set('locationId', form.parents('.u-panel').attr('name').trim());

        submit(errors, {
            url: '/ExamScheduleRegistration/RegisterByAdmin',
            data: formData,
            type: 'post',
            confirm: true,
            success: function (resp) {
                resp = JSON.parse(resp);

                if (resp.value == "" && resp.error == "")
                    window.location.reload();
                else {
                    $('div[name="form-register"]').find('textarea').val(resp.value);
                    $('div[name="form-register"]').find('span').html(resp.error);
                }
            }
        });
    });
});
