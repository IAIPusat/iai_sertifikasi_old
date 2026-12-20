function formSubmit(type) {
    var tempStorage = {};

    function checkbox() {
        $('table').each(function (index, value) {
            $(value).DataTable().rows().every(function () {
                    var node = $(this.node());

                    node.find('input[type="checkbox"]').iCheck({
                        checkboxClass: 'icheckbox_flat-red',
                        radioClass: 'iradio_flat-red',
                    });

                    node.find('.iCheck-helper').css('position', 'relative');
                });
        });
    }

    function dataTable(table) {
        table.DataTable({
            stateSave: false,
            autoWidth: false,
        });
    }

    function saveInitData() {
        $.each($('.modal table'), function (index, value) {
            value = $(value);
            value.DataTable().destroy();
            value.find('input[type="checkbox"]').iCheck('destroy');

            tempStorage[value.attr('saveAs')] = value.find('tbody').html().trim();
        });
    }

    function resetModal(form, name) {
        var tab = form.find('table').find('input[type="hidden"][name="id"]');
        var modal = $('#' + name + 'Modal table');

        modal.DataTable().destroy();
        modal.find('tbody').html(tempStorage[modal.attr('saveAs')]);
        dataTable(modal);
        checkbox();

        form.find('table').DataTable().rows().every(function () {
            var input = $(this.node()).find('input[type="hidden"][name="id"]');

            modal.DataTable().rows().every(function () {
                if ($(this.node()).find('input[type="hidden"]').val() == input.val()) {
                    modal.DataTable().row(this.node()).remove();
                }
            });
        });

        modal.DataTable().draw();
        checkbox();
    }

    saveInitData();

    $('form img[name="Certification.Image"]').on('click', function () {
        $('form input[type="file"][name="Certification.Image"]').click();
    });

    $('form input[type="file"][name="Certification.Image"]').on('change', function () {
        var input = this;

        if (input.files && input.files[0]) {
            if (input.files[0].size >= 4194304) {
                swal('Gagal', 'Ukuran file melebihi 4 MB', 'error');
                return;
            }

            var reader = new FileReader();

            reader.onload = function (e) {
                $('img[name="Certification.Image"]')
                    .attr('src', e.target.result);

                var data = new FormData();
                data.append("url", input.files[0]);
                data.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);
                $.ajax({
                    url: '/Image/SaveAdmin',
                    data: data,
                    type: 'POST',
                    processData: false,
                    contentType: false,
                    success: function (response) {
                        response = JSON.parse(response);

                        if (response.status != "success")
                            swal('Gagal', response.message, 'error');
                    }
                });
            };

            reader.readAsDataURL(input.files[0]);
        }
    });

    $('.btn-modal').on('click', function () {
        var form = $(this).parents('.u-panel');
        var name = form.attr('name');

        $('#' + name + 'Modal').modal('show');
        resetModal(form, name);

        tempStorage['form'] = form;
    });

    $('.nav-tabs a').on('click', function () {
        $(this).parents('ul').find('li.active').removeClass('active');
        $(this).parent('li').addClass('active');

        var container = $(this).parents('form');
        container.find('.u-panel').not('.hidden').addClass('hidden');
        container.find('[name="' + $(this).attr('to') + '"]').removeClass('hidden');
    });

    $('table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');

        table.DataTable().row(tr).remove().draw();
    });

    $('.modal [btn-type="save"]').on('click', function () {
        var tab = tempStorage['form'].find('table');
        var modal = $(this).parents('.modal').find('table');
        var name = modal.attr('saveAs');

        modal.DataTable().rows().every(function () {
            var tr = $(this.node());
            var td = tr.children();

            if (tr.find('input[type="checkbox"]').is(':checked')) {
                if (name.toLowerCase() == "document") {
                    tab.DataTable().row.add([
                        '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '"><span>' + $(td[1]).text().trim() + '</span>',
                        '<i class="btn fa fa-trash"></i><input type="hidden" value="' + $(td[2]).text().trim() + '" />'
                    ]);
                }
                else {
                    tab.DataTable().row.add([
                        '<input type="hidden" name="id" value="' + $(td[0]).find('input[type="hidden"]').val().trim() + '"><span>' + $(td[1]).text().trim() + '</span>',
                        '<input type="checkbox">',
                        '<i class="btn fa fa-trash"></i><input type="hidden" value="' + $(td[2]).text().trim() + '" />'
                    ]);
                }
            }
        });

        tab.DataTable().draw();
        checkbox();
        $(this).parents('.modal').modal('hide');
    });

    $('[name="course"] [btn-type="save"]').on('click', function () {
        var form = $(this).parents('.u-panel');
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            Course: 'required|table_exists',
            CorrectorCount: 'required|min'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var name = form.find('input[name="Course"]');
        var corrector = form.find('input[name="CorrectorCount"]');
        var desc = form.find('input[name="Description"]');
        var outside = form.find('table');

        outside.DataTable().row.add([
            '<input type="hidden" value="0" /><span>' + name.val().trim() + '</span>',
            corrector.val().trim(),
            desc.val().trim(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        name.val('');
        corrector.val('');
        desc.val('');
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            nameSubTable: 'required|table_exists',
            countSubTable: 'required|min'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        $(td[0]).append('<span>' + $(td[0]).find('input[type="text"]').val() + '</span>');
        $(td[0]).find('input[type="text"]').remove();
        $(td[0]).find('.red-text').remove();
        $(td[1]).html($(td[1]).find('input').val());
        $(td[1]).find('input[type="text"]').remove();
        $(td[1]).find('.red-text').remove();
        $(td[2]).html($(td[2]).find('input').val());

        $(this).removeClass('fa-save');
        $(this).addClass('fa-edit');
    });

    $('table').on('click', '.fa-edit', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        $(td[0]).append('<input type="text" name="nameSubTable" class="form-control" table="courseTable" validationName="Subjek ujian" value="' + $(td[0]).find('span').html() + '">' +
            '<span class="red-text" type="error-msg" for="nameSubTable"></span>');
        $(td[0]).find('span:not(".red-text")').remove();
        $(td[1]).html('<input type="number" name="countSubTable" class="form-control" compare="0" validationName="Jumlah korektor / peserta" value="' + $(td[1]).html() + '">' +
            '<span class="red-text" type="error-msg" for="countSubTable"></span>');
        $(td[2]).html('<input type="text" class="form-control" value="' + $(td[2]).html() + '">');

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        $(this).find('table .fa-save').click();
        if ($(this).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors = validate(this, {
            'Certification.Code': 'required|equal',
            'Certification.Name': 'required',
            'Certification.Duration': 'required|min',
            'Certification.ValidFrom': 'required|max_equal_input',
            'Certification.ValidTo': 'min_equal_input',
        });

        errors = validateCKEditor(errors, this);
        errors = validateTable(errors, this);

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) {
            swal('Gagal', errors[Object.keys(errors)[0]], 'error');
            return;
        }

        var formData = new FormData(this);

        addFormData(this, '[name="document"]', function (index, data) {
            formData.set('Certification.DocumentTypes[' + index + '].Id', $(data[0]).find('input').val().trim());
        });

        addFormData(this, '[name="course"]', function (index, data) {
            formData.set('Certification.Courses[' + index + '].Id', $(data[0]).find('input').val().trim());
            formData.set('Certification.Courses[' + index + '].Name', $(data[0]).find('span').text().trim());
            formData.set('Certification.Courses[' + index + '].CourseHistories[0].CorrectorCount', $(data[1]).text().trim());
            formData.set('Certification.Courses[' + index + '].Description', $(data[2]).text().trim());
        });

        addFormData(this, '[name="membershipType"]', function (index, data) {
            formData.set('Certification.CertificationMembershipTypes[' + index + '].MembershipTypeId', $(data[0]).find('input').val().trim());
            formData.set('Certification.CertificationMembershipTypes[' + index + '].Packet', ($(data[1]).find('input').is(':checked') ? 1 : -1));
        });

        var textareas = $(this).find('textarea.ckeditor');
        formData.set('Certification.Rule', getCKEditorData($(textareas[0]).attr('name')));
        formData.set('Certification.Agreement', getCKEditorData($(textareas[1]).attr('name')));
        formData.set('Certification.Requirement', $(this).find('input[name="Certification.Requirement"]').is(':checked') ? '1' : '-1');
        
        submit(errors, {
            url: '/Certification/' + type,
            type: 'post',
            data: formData,
            confirm: true
        });
    });
}