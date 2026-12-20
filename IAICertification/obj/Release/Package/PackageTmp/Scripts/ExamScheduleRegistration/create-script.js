$(document).ready(function (e) {
    var scheduleTable = $('#registration-schedule-table').DataTable({
        processing: true,
        serverSide: true,
        stateSave: false,
        autoWidth: false,
        scrollX: true,
        dom: '<"schedule-table-toolbar"lf>rt<"schedule-table-footer"ip>',
        language: {
            processing: 'Memuat jadwal...',
            lengthMenu: 'Tampilkan _MENU_ jadwal',
            search: 'Cari:',
            info: 'Menampilkan _START_–_END_ dari _TOTAL_ jadwal',
            infoEmpty: 'Belum ada jadwal tersedia',
            zeroRecords: 'Jadwal tidak ditemukan',
            paginate: { previous: '‹', next: '›' }
        },
        order: [[4, 'asc']],
        ajax: {
            url: '/ExamScheduleRegistration/Data',
            type: 'POST',
            data: function (data) {
                data.MembershipTypeId = $('select[name="MembershipTypeId"]').val() || 0;
                data.CertificationId = $('select[name="CertificationId"]').val() || 0;
                data.PeriodId = $('select[name="PeriodId"]').val() || 0;
                data.RegionId = $('select[name="RegionId"]').val() || -1;
                data.LocationId = $('select[name="LocationId"]').val() || 0;
                data.__RequestVerificationToken = $('input[name="__RequestVerificationToken"]').first().val();
            }
        },
        columns: [
            { data: 'certification', render: function (value, type, row) {
                return '<input type="hidden" name="CertificationId" value="' + row.certificationId + '"/><span>' + escapeTableText(value) + '</span>';
            } },
            { data: 'course', render: function (value) { return '<span class="schedule-course">' + escapeTableText(value) + '</span>'; } },
            { data: 'membershipType', render: function (value, type, row) {
                return '<input type="hidden" name="MembershipTypeId" value="' + row.membershipTypeId + '"/><span>' + escapeTableText(value) + '</span>';
            } },
            { data: 'status', render: function (value) { return '<span class="label label-default">' + escapeTableText(value) + '</span>'; } },
            { data: 'examDate', render: function (value) { return '<span class="schedule-date"><i class="fa fa-calendar-o" aria-hidden="true"></i> ' + escapeTableText(value) + '</span>'; } },
            { data: 'time', orderable: false, render: function (value) { return '<span class="schedule-time">' + escapeTableText(value) + '</span>'; } },
            { data: 'region', orderable: false, render: function (value) { return escapeTableText(value); } },
            { data: 'location', render: function (value) { return escapeTableText(value); } },
            { data: null, orderable: false, searchable: false, render: function (data, type, row) {
                return '<button class="btn btn-link btnNextRegister schedule-register-btn" data-id="' + row.id + '"><i class="fa fa-pencil-square-o" aria-hidden="true"></i> Pilih jadwal</button>';
            } }
        ]
    });

    function escapeTableText(value) {
        return $('<div/>').text(value == null ? '' : value).html();
    }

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
        var checkbox = this

        $(checkbox).parents('table').DataTable().rows().every(function (index) {
            $(this.node()).find('input[type="checkbox"]').prop('checked', $(checkbox).is(':checked'));
        });
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        //var errors = validate(this, {
        //    CertificationId: 'selected',
        //    MembershipTypeId: 'selected'
        //});

        //setErrorMsg(this, errors);

        submit({}, {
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

    $('#registerModal [btn-type="save"]').click(function (e) {
        var id = $(this).attr('data-id');

        var form = $('#registerModal form');
        var formData = new FormData();
        formData.set("id", form.find('input[type="hidden"][name="CertificationId"]').val());

        submit({}, {
            url: '/Document/Eligible',
            type: 'post',
            data: formData,
            success: function (response) {
                var data = response;

                $('#agreementModal').find('[btn-type="save"]').attr('data-id', id);
                
                //if ($('input[type="checkbox"]:checked').not('input[name="select-all"]').length > 0)
                    $('#agreementModal').modal('show');
                //else
                //    swal('Gagal', 'Jadwal harus dipilih minimal 1', 'error');
            },
            error: function (response) {
                var data = response;

                swal('Gagal', data, 'error');
            }
        })
    });

    $('#agreementModal [btn-type="save"]').click(function (e) {
        var modal = $(this).parents('.modal')[0];

        var errors = validate(modal, {
            Agreement: 'checked'
        });

        setErrorMsg(modal, errors);

        var form = $('#agreementModal form');
        var formData = new FormData(form[0]);
        formData.set('Ids[0].Key', $(this).attr('data-id'));
        formData.set('Ids[0].Value', true);

        //$.each($('div[name="exam-schedule"] table tbody input[type="checkbox"]:checked'), function (index, value) {
        //    formData.set('Ids[' + index + '].Key', $(value).parent().find('input[type="hidden"]').val());
        //    formData.set('Ids[' + index + '].Value', true);
        //});

        formData.set("MembershipType", $('#registerModal input[type="hidden"][name="MembershipTypeId"]').val());
        formData.set("Agreement", true);

        submit(errors, {
            url: '/ExamScheduleRegistration/Create',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('body').on('click', '.btnNextRegister', function () {
        var button = $(this);

        var attr = $(this).attr("data-id");
        var formData = new FormData();
        formData.set('Ids[0].Key', attr);
        formData.set('Ids[0].Value', true);
        formData.set('MembershipType', button.closest('tr').find('input[name="MembershipTypeId"]').val() || 0);

        submit({}, {
            url: '/ExamScheduleRegistration/CreateValidation',
            type: 'post',
            data: formData,
            loading: true,
            success: function (resp) {
                var priceInfo = JSON.parse(resp);
                var modal = $('#registerModal');

                var columns = button.parents('tr').children();
                modal.find('.certificationDetail').html(columns[0].innerHTML);
                modal.find('.courseDetail').html(columns[1].innerText);
                modal.find('.membershipTypeDetail').html(columns[2].innerHTML);
                modal.find('.membershipStatusDetail').html(columns[3].innerText);
                modal.find('.timeDetail').html(columns[4].innerText + ', ' + columns[5].innerText);
                modal.find('.locationDetail').html(columns[6].innerText + ', ' + columns[7].innerText);
                modal.find('.costDetail').text(priceInfo.priceText);

                modal.find('[btn-type="save"]').attr('data-id', attr);

                formData = new FormData();
                var id = $(columns[0]).find('input').val();

                formData.set("Id", id);

                submit({}, {
                    url: '/ExamScheduleRegistration/GetNeededDocuments',
                    data: formData,
                    type: 'post',
                    loading: true,
                    success: function (resp) {
                        resp = JSON.parse(resp);
                        modal.find('table').DataTable().clear();

                        $.each(resp, function (index, value) {
                            modal.find('table').DataTable().row.add([
                                value.Name,
                                '<span id="status-' + value.Id + '">' + value.Status + '</span>',
                                value.Status = "" ? "" : ' <div class="col-lg-12"><input type="file" class="btn btn-default col-lg-9" id="file-' + value.Id + '" /><button type="button" class="col-lg-3 btn btn-primary btn-upload" onclick="upload(' + value.Id + ', ' + id + ')">Upload</button></div>',
                                '<a download="" id="link-' + value.Id + '" href="' + value.Download + '" class="' + (value.Download == '' ? 'hidden' : '') + '"><span class="glyphicon glyphicon-cloud-download"></span></a>',
                                '<span id="date-' + value.Id + '">' + value.UploadDate + '</span>'
                            ]).draw();
                        });

                        $('#registerModal').modal('show');
                    }
                });
            }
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
                    var data = JSON.parse(response);
                    
                    //if (name == 'MembershipTypeId')
                        refreshSelect(data.Certifications, $('select[name="CertificationId"]'), "Semua");
                    //if (name != 'PeriodId')
                        refreshSelect(data.Periods, $('select[name="PeriodId"]'), "Semua");
                    //if (name != 'LocationId')
                        refreshSelect(data.Locations, $('select[name="LocationId"]'), "Semua");
                    //if (name != 'RegionId')
                        refreshSelect(data.Regions, $('select[name="RegionId"]'), "Semua");
                    scheduleTable.ajax.reload();
                }
            })
            
            //$('div[name="registration-data"]').hide();
        });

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
