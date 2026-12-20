function formSubmit(type) {
    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });

    $('.btnSaveToTable').on('click', function () {
        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            'info-1': 'required',
            'info-2': 'required',
            'info-3': 'required'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var name = $($(this).parentsUntil('.u-panel').find('input')[0]).val();
        var corrector = $($(this).parentsUntil('.u-panel').find('input')[1]).val();
        var desc = $($(this).parentsUntil('.u-panel').find('input')[2]).val();

        var outside = $($(this).parents('.u-panel')[0]).find('table');

        if ($($(this).parents('.u-panel')[0]).attr('id') == 'certification') {
            var input = $($(this).parentsUntil('.u-panel').find('input')[2])[0];

            if (input.files && input.files[0]) {
                if (input.files[0].size >= 4194304) {
                    swal('Gagal', 'Ukuran file melebihi 4 MB', 'error');
                    return;
                }

                var reader = new FileReader();

                reader.onload = function (e) {
                    var data = new FormData();
                    data.append("url", input.files[0]);
                    data.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);
                    $.ajax({
                        url: '/Image/SaveAdmin',
                        data: data,
                        type: 'POST',
                        processData: false,
                        contentType: false,
                        success: function (resp) {
                            desc = '<a href="/Files/' + resp.message + '" download="download"><i class="btn fa fa-download"></i></a>';

                            outside.DataTable().row.add([
                                name,
                                corrector,
                                desc,
                                '<i class="btn fa fa-trash"></i>'
                            ]).draw();

                            form = $(form[0]);
                            
                            $(form.find('input')[0]).val('');
                            $(form.find('input')[1]).val('');
                            $(form.find('input')[2]).val('');
                        }
                    });
                };

                reader.readAsDataURL(input.files[0]);
            };
        }
        else {
            outside.DataTable().row.add([
                name,
                corrector,
                desc,
                '<i class="btn fa fa-trash"></i>'
            ]).draw();

            $($(this).parentsUntil('.u-panel').find('input')[0]).val('');
            $($(this).parentsUntil('.u-panel').find('input')[1]).val('');
            $($(this).parentsUntil('.u-panel').find('input')[2]).val('');
        }
    });

    $('table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');

        var table = $(this).parents('table');
        table.DataTable().row(tr).remove().draw();
    });

    $('.nav-tabs a').on('click', function () {
        $(this).parents('ul').find('li').attr('class', '');

        $(this).parent().attr('class', 'active');

        if ($(this).parents('.u-panel').length > 0) {
            $(this).parents('.u-panel').find('.u-panel').attr('class', 'hidden u-panel');
        }
        else {
            $('.u-panel').attr('class', 'hidden u-panel');
        }

        if ($($(this).attr('to')).find('.u-panel').length > 0) {
            $($(this).attr('to')).find('ul li').attr('class', '');
            $($($(this).attr('to')).find('ul li')[0]).attr('class', 'active');
            $($($(this).attr('to')).find('.u-panel')[0]).attr('class', 'u-panel');
        }

        $($(this).attr('to')).attr('class', 'u-panel');

    });

    $('#btnResetPassword').on('click', function (e) {
        submit({}, {
            url: '/User/GetDefaultPasswordAdmin',
            type: 'post',
            success: function (response) {
                $('#Password').val(response);
            }
        });
    });

    $('#tutorTypePanel input[type="checkbox"]').on('ifChanged', function (e) {
        if ($(this).is(':checked')) {
            id = $(this).attr('name');
            name = $($(this).parents('li')[0]).find('span').html();

            var table = $('#honorTable');

            table.DataTable().row.add([
                '<input type="hidden" value="' + id + '">' + name,
                '<input type="number" class="form-control" />'
            ]).draw();
        }
        else {
            id = $(this).attr('name');

            var row = $('#honorTable').find('input[type="hidden"][value="' + id + '"]').parents('tr');
            $('#honorTable').DataTable().row(row).remove().draw();
        }
    });
}