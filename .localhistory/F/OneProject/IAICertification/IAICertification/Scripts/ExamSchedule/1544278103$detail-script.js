$(document).ready(function () {
    function validate() {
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

    $('form').on('submit', function (e) {
        e.preventDefault();

        if (!validate()) return;

        var errors = validate(this, {
            ExtendTime: 'required'
        });

        setErrorMsg(this, errors);

        var formData = new FormData(this);
        var i = 0;

        $.each($('#panels').children(), function (idx, val) {
            addFormData($('#panels')[0], '[name="' + $(val).attr('name') + '"]', function (index, data) {
                console.log(data[0]);

                if ($(data[0]).find('input[type="checkbox"]').is(':checked')) {
                    formData.append('Id[' + i + ']', $(data[0]).find('input[type="hidden"]').val());
                    i++;
                }
            });
        });

        submit(errors, {
            url: '/ExamSchedule/Detail',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
});