$(document).ready(function () {
    $('.date').datepicker({
        format: 'mm/dd/yyyy'
    });

    function submitForm(form, type) {
        var errors = validate(form[0], {
            CorrectorId: 'selected',
            Deadline: 'required'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData();

        formData.set('CorrectorId', form.find('select[name="CorrectorId"]').val().trim());
        formData.set('Deadline', form.find('input[name="Deadline"]').val().trim());

        if (type == 'modal') {
            $.each($('form').find('table tbody input[type="checkbox"]:checked'), function (index, value) {
                formData.set('Ids[' + index + '].Key', $(value).parents('td').find('input[type="hidden"]').val());
                formData.set('Ids[' + index + '].Value', true);
            });
        }
        else {
            $.each($('form').find('table tbody input[type="checkbox"]'), function (index, value) {
                formData.set('Ids[' + index + '].Key', $(value).parents('td').find('input[type="hidden"]').val());
                formData.set('Ids[' + index + '].Value', true);
            });
        }

        submit(errors, {
            url: '/Marking/TrackingDetail',
            type: 'post',
            data: formData,
            confirm: true,
            success: function (response) {

                swal('Berhasil', response.message, 'success').then(function (value) {
                    window.location.href = response.url;
                });

                swal('Berhasil', response, 'success');

                window.location.reload();
            }
        });

    }

    $('.btnScore').on('click', function (e) {
        var td = $(this).parents('tr').children();
        var modal = $('#scoreModal');

        var x = $(td[2]).clone();
        x.find('input').remove();

        modal.find('input[name="ExamMemberId"]').val($(td[1]).html());
        modal.find('input[name="MemberId"]').val(x.html().trim());
        modal.find('input[name="MemberName"]').val($(td[3]).html());

        var table = modal.find('table');
        table.DataTable().clear();
        table.DataTable().draw();

        var formData = new FormData();
        formData.set('scheduleId', $(this).attr('schedule-id').trim());
        formData.set('memberId', $(td[2]).find('input').val().trim());

        submit({}, {
            url: '/ExamScore/GetDetailScore',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                $.each(data, function (index, value) {
                    table.DataTable().row.add([
                        value.CaseType,
                        parseInt(value.Score),
                        parseInt(value.Weight * 100) + " %"
                    ]).draw();
                });

                $('#scoreModal').modal('show');
            }
        });

        //$.ajax({
        //    url: '/ExamScore/GetDetailScore',
        //    data: { scheduleId: $(this).attr('schedule-id'), memberId: $(td[2]).find('input').val() },
        //    type: 'post',
        //    success: function (response) {
        //        if (response.status == "error") return;

        //        var data = JSON.parse(response.message);
                
        //        $.each(data, function (index, value) {
        //            table.DataTable().row.add([
        //                value.CaseType,
        //                parseInt(value.Score),
        //                parseInt(value.Weight * 100) + " %"
        //            ]).draw();
        //        });
        //    }
        //});

    });

    $('.btnDeadline').on('click', function (e) {
        if ($(this).parents('form')
                .find('table tbody input[type="checkbox"]:checked').length < 1) {
            swal('Gagal', "Detil nilai peserta harus dipilih", 'error');
            return;
        }

        $('#deadlineModal').modal('show');
    });

    $('#deadlineModal [btn-type="save"]').on('click', function () {
        submitForm($(this).parents('.modal'), 'modal');
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        submitForm($(this), 'form');
    });
});