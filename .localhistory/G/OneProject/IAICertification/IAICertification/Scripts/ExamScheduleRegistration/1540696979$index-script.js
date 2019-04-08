$(document).ready(function () {
    $('select[name="RegionId"] option:first').val(-1);

    //$('.table').DataTable().destroy();
    //var tabels = $('.table').DataTable({
    //    stateSave: false,
    //    autoWidth: false,
    //    scrollX: true,
    //});

    var tables = $('.table');
    tables.parent().css('overflow-x', 'scroll');
    tables.parent().css('padding', '0');

    tables.parent().parent().css('margin', '0');

    function refreshSelect(data, select, msg) {
        var defaultValue = select.attr('name') == 'RegionId' ? '-1' : '';
        var value = select.val();

        select.empty();
        select.append('<option value="' + defaultValue + '">' + msg + '</option>');

        $.each(data, function (index, value) {
            select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
        });

        if (select.find('option[value="' + value + '"]').length > 0)
            select.val(value);
        else
            select.val(select.find('option:first').val());
    }

    function refreshSelectSingle(data, select, msg) {
        var defaultValue = select.attr('name') == 'RegionId' ? '-1' : '';
        var value = select.val();

        select.empty();
        select.append('<option value="' + defaultValue + '">' + msg + '</option>');

        $.each(data, function (index, value) {
            select.append('<option value="' + value + '">' + value + '</option>');
        });

        if (select.find('option[value="' + value + '"]').length > 0)
            select.val(value);
        else
            select.val(select.find('option:first').val());
    }

    $('select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' +
        'select[name="Date"], ' +
        'select[name="Time"], ' +
        'select[name="RegionId"], ' +
        'select[name="LocationId"]').on('change', function () {
            var name = $(this).attr('name');

            var formData = new FormData();
            $.each($('form').find('select'), function (index, value) {
                formData.set($(value).attr('name'), $(value).val() || 0);
            });

            submit({}, {
                url: '/ExamScheduleRegistration/GetMyRegistrationSpecification',
                data: formData,
                type: 'post',
                callback: function () {
                    var data = JSON.parse(this.response);
                    data = JSON.parse(data.message);

                    if (name == "CertificationId")
                        refreshSelect(data.Periods, $('select[name="PeriodId"]'), "Pilih Periode");
                    if (name != "Date")
                        refreshSelectSingle(data.Dates, $('select[name="Date"]'), "Semua");
                    if (name != "Time")
                        refreshSelectSingle(data.Times, $('select[name="Time"]'), "Semua");
                    if (name != 'LocationId')
                        refreshSelect(data.Locations, $('select[name="LocationId"]'), "Semua");
                    if (name != 'RegionId')
                        refreshSelect(data.Regions, $('select[name="RegionId"]'), "Semua");
                }
            })

            //$('div[name="exam-schedule-container"]').hide();
        });

    $('select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' +
        'select[name="Date"], ' +
        'select[name="Time"], ' +
        'select[name="RegionId"], ' +
        'select[name="LocationId"]').change();

    $('.btn-view').on('click', function () {
        var errors = validate($('form')[0], {
            CertificationId: 'selected',
            PeriodId: 'selected'
        });

        setErrorMsg($('form')[0], errors);

        var formData = new FormData();
        
        formData.set('id', $('select[name="CertificationId"]').val());
        formData.set('periodId', $('select[name="PeriodId"]').val());

        submit(errors, {
            url: '/ExamScheduleRegistration/Previewed',
            type: 'post',
            data: formData
        });
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CertificationId: 'selected',
            PeriodId: 'selected'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/ExamScheduleRegistration/SearchMyExamSchedule',
            type: 'post',
            data: new FormData(this)
        });
    });
});