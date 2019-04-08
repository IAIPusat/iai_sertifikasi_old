$(document).ready(function () {
    function refreshSelect(data, select, msg) {
        var value = select.val();

        select.empty();
        select.append('<option value="">' + msg + '</option>');

        $.each(data, function (index, value) {
            select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
        });

        if (select.find('option[value="' + value + '"]').length > 0)
            select.val(value);
        else
            select.val(select.find('option:first').val());
    }

    function refreshSelectSingle(data, select, msg) {
        var value = select.val();

        select.empty();
        select.append('<option value="">' + msg + '</option>');

        $.each(data, function (index, value) {
            select.append('<option value="' + value.ExamMemberId + '">' + value.ExamMemberId + '</option>');
        });

        if (select.find('option[value="' + value + '"]').length > 0)
            select.val(value);
        else
            select.val(select.find('option:first').val());
    }

    $('select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' +
        'select[name="ExamMemberId"]').on('change', function () {
            console.log('test');

            var name = $(this).attr('name');

            var formData = new FormData();
            $.each($('form').find('select'), function (index, value) {
                formData.set($(value).attr('name'), $(value).val() || 0);
            });

            submit({}, {
                url: '/ExamResult/GetExamResultSpecification',
                data: formData,
                type: 'post',
                callback: function () {
                    var data = JSON.parse(this.response);
                    data = JSON.parse(data.message);

                    if (name != 'PeriodId')
                        refreshSelect(data.Periods, $('select[name="PeriodId"]'), "Semua");
                    if (name != 'ExamMemberId')
                        refreshSelectSingle(data.CertificationMembers, $('select[name="ExamMemberId"]'), "Semua");
                }
            });
        });

    $('select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' +
        'select[name="ExamMemberId"]').change();

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CertificationId: 'selected'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/ExamResult/Detail',
            data: new FormData(this),
            type: 'post'
        });
    });
});