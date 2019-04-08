$(document).ready(function () {
    function validateMember() {
        var isValid = $('table')
            .find('td:first-child')
            .find('input[type="checkbox"]:checked').length > 0;

        if (!isValid)
            swal('Error', 'Peserta harus dipilih', 'error');

        return isValid;
    }

    $('table input[type="checkbox"][name="select-all"]').on('click', function () {
        //var tr = $(this).parents('table').find('tbody').children();

        var checkbox = this

        $(checkbox).parents('table').DataTable().rows().every(function (index) {
            $(this.node()).find('input[type="checkbox"]').prop('checked', $(checkbox).is(':checked'));
        });

        //$.each(tr, function (index, value) {
        //    $(value).find('input[type="checkbox"]').prop('checked', $(this).is(':checked'));
        //});
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        if (!validateMember()) return;

        var errors = validate(this, {
            ExtendTime: 'required|min'
        });

        setErrorMsg(this, errors);

        var formData = new FormData(this);
        formData.set("type", "l");
        var i = 0;

        addFormData($('.panel-body')[0], '[name="member"]', function (index, data) {
            if ($(data[0]).find('input[type="checkbox"]').is(':checked')) {
                formData.append('Id[' + i + ']', $(data[0]).find('input[type="hidden"]').val());
                i++;
            }
        });

        submit(errors, {
            url: '/ExamSchedule/Detail',
            data: formData,
            type: 'post',
            confirm: true
        });
    });
});