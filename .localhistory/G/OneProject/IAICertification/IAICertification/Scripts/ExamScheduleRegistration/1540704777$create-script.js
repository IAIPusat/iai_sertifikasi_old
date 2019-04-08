$(document).ready(function (e) {
    $('select[name="RegionId"] option:first').val(-1);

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

    $('table input[type="checkbox"][name="select-all"]').on('click', function () {
        var tr = $(this).parents('table tbody').children();

        $.each(tr, function (index, value) {
            $(value).find('input[type="checkbox"]').prop('checked', $(this).is(':checked'));
        });
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CertificationId: 'selected',
            MembershipTypeId: 'selected'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/ExamScheduleRegistration/SearchExamSchedule',
            type: 'post',
            data: new FormData(this)
        });
    });

    $('.nav-tabs a').on('click', function () {
        var tabs = $(this).parents('.nav-tabs');
        var name = $(this).attr('data-to');

        tabs.find('li.active').removeClass('active');
        $(this).parent().addClass('active');

        $('div.u-panel').not('.hidden').addClass('hidden');
        $('div[name="' + name + '"]').removeClass('hidden');
    });

    $('div[name="registration-data"] [btn-type="save"]').click(function (e) {
        var form = $('form');
        var formData = new FormData();
        formData.set("id", form.find('select[name="CertificationId"]').val());

        submit({}, {
            url: '/Document/Eligible',
            type: 'post',
            data: formData,
            success: function () {
                var data = JSON.parse(this.response);

                if (data.status == "error")
                    swal('Gagal', data.message, 'error');
                    $.growl({ message: data.message, style: 'error', title: 'Gagal', duration: 1000 });
                else {
                    if ($('input[type="checkbox"]:checked').not('input[name="select-all"]').length > 0)
                        $('#agreementModal').modal('show');
                    else
                        $.growl({ message: "Jadwal harus dipilih minimal 1", style: 'error', title: 'Gagal', duration: 1000 });
                }
            }
        })
    });

    $('.modal [btn-type="save"]').click(function (e) {
        var modal = $(this).parents('.modal')[0];

        var errors = validate(modal, {
            Agreement: 'checked'
        });

        setErrorMsg(modal, errors);

        var form = $('form');
        var formData = new FormData(form[0]);

        $.each($('div[name="exam-schedule"] table tbody input[type="checkbox"]:checked'), function (index, value) {
            formData.set('Ids[' + index + '].Key', $(value).parent().find('input[type="hidden"]').val());
            formData.set('Ids[' + index + '].Value', true);
        });

        formData.set("MembershipType", form.find('select[name="MembershipTypeId"]').val());
        formData.set("Agreement", true);

        submit(errors, {
            url: '/ExamScheduleRegistration/Create',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
    
    $('select[name="MembershipTypeId"], ' + 
        'select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' + 
        'select[name="LocationId"], ' +
        'select[name="RegionId"]').on('change', function () {
            var name = $(this).attr('name');

            var formData = new FormData();
            $.each($('form').find('select'), function (index, value) {
                formData.set($(value).attr('name'), $(value).val() || 0);
            });

            submit({}, {
                url: '/ExamScheduleRegistration/GetRegistrationSpecification',
                data: formData,
                type: 'post',
                success: function (response) {
                    var data = JSON.parse(this.response);
                    data = JSON.parse(data.message);
                    
                    if (name == 'MembershipTypeId')
                        refreshSelect(data.Certifications, $('select[name="CertificationId"]'), "Pilih Sertifikasi");
                    if (name != 'PeriodId')
                        refreshSelect(data.Periods, $('select[name="PeriodId"]'), "Semua");
                    if (name != 'LocationId')
                        refreshSelect(data.Locations, $('select[name="LocationId"]'), "Semua");
                    if (name != 'RegionId')
                        refreshSelect(data.Regions, $('select[name="RegionId"]'), "Semua");
                }
            })
            
            //$('div[name="registration-data"]').hide();
        });

    $('select[name="MembershipTypeId"], ' +
        'select[name="CertificationId"], ' +
        'select[name="PeriodId"], ' +
        'select[name="LocationId"], ' +
        'select[name="RegionId"]').change();

    //$('select[name="CertificationId"]').on('change', function () {
    //    var form = $(this).parents('form');
    //    var formData = new FormData();
    //    formData.set("id", $(this).val() || 0);

    //    refreshDropDown({
    //        url: '/MembershipType/GetByCertification',
    //        data: formData
    //    }, form.find('select[name="MembershipTypeId"]')[0], "Pilih Jenis Kepesertaan")

    //    refreshDropDown({
    //        url: '/Period/GetByCertification',
    //        data: formData
    //    }, form.find('select[name="PeriodId"]')[0], "Semua");

    //    $.ajax({
    //        url: '/Location/GetByCertification',
    //        data: { id: $(this).val() },
    //        type: 'post',
    //        success: function (response) {
    //            var data = JSON.parse(response);

    //            refreshRegionAndLocation(data, form);
    //        }
    //    });

    //    $('div[name="registration-data"]').hide();
    //});

    //$('select[name="PeriodId"]').on('change', function (e) {
    //    var form = $(this).parents('form');

    //    $.ajax({
    //        url: '/Location/GetByPeriod',
    //        data: { id: $(this).val() },
    //        type: 'post',
    //        success: function (response) {
    //            var data = JSON.parse(response);

    //            refreshRegionAndLocation(data, form);
    //        }
    //    });
    //});

    //$('select[name="RegionId"]').on('change', function () {
    //    var formData = new FormData();
    //    formData.set("id", $(this).val());
    //    formData.set("certificationId", $(this).parents('form').find('select[name="CertificationId"]').val());
    //    formData.set("periodId", $(this).parents('form').find('select[name="PeriodId"]').val());

    //    refreshDropDown({
    //        url: '/Location/GetByRegion',
    //        data: formData
    //    }, $(this).parents('form').find('select[name="LocationId"]')[0], "Semua");
    //});
});