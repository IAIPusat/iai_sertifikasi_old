$(document).ready(function () {
    $('#date').datepicker({
        format: 'mm/dd/yyyy',
        startDate: ($(this).val() == "" ? new Date() : new Date($(this).val()))
    });

    $('#Certification').on('change', function () {
        console.log($(this).val());

        var data = new FormData();
        data.set("id", $(this).val());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: data,
            type: 'post'
        }, $('#Course')[0], "Pilih Subjek Ujian");

        //$.ajax({
        //    url: '/Course/GetByCertification',
        //    data: { id: $(this).val() },
        //    type: 'post',
        //    success: function (response) {
        //        var data = JSON.parse(response);
        //        console.log(response, data);

        //        var select = $('#Course');
        //        var value = select.val();

        //        select.empty();
        //        $.each(data, function (index, value) {
        //            select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
        //        });

        //        if (select.find('option[value="' + value + '"]').length > 0) {
        //            select.val(value);
        //        }
        //        else {
        //            select.val(select.find('option:first').val());
        //        }
        //    }
        //});
    });
    //$('#Certification').change();

    $('#Course').on('change', function () {
        $('#date').change();
    });

    $('#date').on('change', function () {
        var formData = new FormData();
        formData.set('id', $('#Course').val());
        formData.set('date', $('#date').val());

        submit({}, {
            url: '/Exam/GetByCourseAndDate',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var select = $('#Time');
                var value = select.val();

                select.html('<option value="0">Pilih Waktu Ujian</option>');

                $.each(data, function (index, value) {
                    select.append('<option value="' + value.Id + '">' + value.StartTime + "-" + value.EndTime + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0) {
                    select.val(value);
                }
                else {
                    select.val(select.find('option:first').val());
                }

                fetchLocation();
            }
        });
    });
    //$('#date').change();

    $('#Time').on('change', fetchLocation);
    function fetchLocation() {
        var formData = new FormData();
        formData.set('id', $('#Time').val());

        submit({}, {
            url: '/ExamSchedule/GetLocations',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var select = $('#ExamScheduleLocationId');
                var value = select.val();

                select.html('<option value="0">Pilih Tempat Ujian</option>');

                $.each(data, function (index, value) {
                    select.append('<option value="' + value.Id + '">' + value.Location.Name + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0) {
                    select.val(value);
                }
                else {
                    select.val(select.find('option:first').val());
                }
            }
        });
    };
    //$('#Time').html('');

    $('#ExamLocation').on('change', function () {
        var formData = new FormData();
        formData.set('examLocationId', $(this).val());

        submit({}, {
            url: '/ExamReport/GetDetail',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var report = $('#report');

                $('#field-certification').html($('#Certification option:selected').text());
                $('#field-subject').html($('#Course option:selected').text());
                $('#field-date').html($('#date').val());
                $('#field-time').html($('#Time option:selected').text())
                $('#field-location').html($('#ExamScheduleLocationId option:selected').text());

                var tbody = $('#report tbody');
                $('#report tbody tr.data').remove();
                $.each(data.location.ExamScheduleRegistrationDetails, function (idx, val) {
                    var row = document.getElementById("row-template"); // find row to copy
                    var clone = row.cloneNode(true); // copy children too
                    clone.id = idx; // change id or other attributes/contents
                    clone.class = "data";
                    clone.children[0].innerHTML = val.ExamScheduleRegistrationId;
                    clone.children[1].innerHTML = data.members[val.ExamScheduleRegistration.MemberId].MemberId;
                    clone.children[2].innerHTML = data.members[val.ExamScheduleRegistration.MemberId].Name;
                    clone.children[3].innerHTML = val.ExamScheduleRegistration.MembershipType.Name;
                    tbody.append(clone);
                });

                var fileType = "application/vnd.ms-excel";

                var blobData = new Blob([document.getElementById("report-wrapper").innerHTML], {
                    type: fileType
                });

                var fileName = data.location.ExamSchedule.Course.Name + "-" + moment(data.location.ExamSchedule.ExamDate).format('YYYY-MM-DD') + "-" + data.location.ExamSchedule.StartTime + "-" + data.location.Location.Name;

                saveAs(blobData, fileName);
            }
        });
    });
    $('#btnCancel').on('click', function () {
        window.location.href = '/';
    });

    $('.btn-save').on('click', function () {
        var errors = validate($('form')[0], {
            'Certification': 'selected',
            'Course': 'selected',
            'date': 'required',
            'Time': 'selected',
            'ExamScheduleLocationId': 'selected',
            'Description': 'required'
        });

        setErrorMsg($('form')[0], errors);

        submit(errors, {
            url: '/ExamReport/Create',
            data: new FormData($('form')[0]),
            type: 'post',
            confirm: true
        });

        if (Object.keys(errors).length <= 0)
            $('form').submit();
    });
});