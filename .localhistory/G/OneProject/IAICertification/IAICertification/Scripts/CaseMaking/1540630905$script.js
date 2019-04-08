function formSubmit(type) {
    var tempStorage = {};

    function checkbox() {
        $('input[type="radio"]').iCheck({
            checkboxClass: 'icheckbox_flat-red',
            radioClass: 'iradio_flat-red'
        });
    }

    function dataTable(table) {
        table.DataTable({
            stateSave: false,
            autoWidth: false,
            "columnDefs": [
                { "width": "100px", "targets": 4 }
            ],
            destroy: true
        });
    }

    function refreshTable(formTable, table, data) {
        formTable.find('input[type="hidden"]').parents('tr').addClass('selected');

        table.DataTable().clear();
        table.DataTable().draw();

        $.each(data, function (index, value) {
            table.DataTable().row.add([
                '<input type="hidden" value="' + value.Id + '"><input type="radio" name="select" />',
                value.Username
            ]).draw();

            var row = formTable.find('input[type="hidden"][value="' + value.Id + '"]');
            if (row.length > 0)
                row.parents('tr').removeClass('selected');
        });
        
        formTable.DataTable().rows('.selected').remove().draw();

        formTable.parents('.u-panel').find('.form-group input[type="hidden"]').val('');
        formTable.parents('.u-panel').find('.form-group input[name="Name"]').val('');

        checkbox();
    }

    function getReviewerByCaseRole(form) {
        var formData = new FormData();
        formData.set('roleId', form.find('select[name="CaseRoleId"]').val().trim() || 0);
        formData.set('typeId', form.find('select[name="CaseTypeId"]').val().trim() || 0);
        formData.set('certificationId', form.find('select[name="CertificationId"]').val().trim() || 0);

        submit({}, {
            url: '/Reviewer/GetReviewerByCaseRole',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response.message);
                var table = $('#reviewerModal table');
                var formTable = form.find('div[name="reviewer"] table');

                refreshTable(formTable, table, data);
            }
        });
    }

    function getTutorByCaseRole(form) {
        var formData = new FormData();
        formData.set('roleId', form.find('select[name="CaseRoleId"]').val().trim() || 0);
        formData.set('typeId', form.find('select[name="CaseTypeId"]').val().trim() || 0);
        formData.set('certificationId', form.find('select[name="CertificationId"]').val().trim() || 0);

        submit({}, {
            url: '/Tutor/GetTutorByCaseRole',
            data: {
                roleId: form.find('select[name="CaseRoleId"]').val().trim() || 0,
                typeId: form.find('select[name="CaseTypeId"]').val().trim() || 0,
                certificationId: form.find('select[name="CertificationId"]').val().trim() || 0,
            },
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response.message);
                var table = $('#tutorModal table');
                var formTable = form.find('div[name="tutor"] table');

                refreshTable(formTable, table, data);
            }
        });
    }

    function getCount(table) {
        var total = 0;

        table.DataTable().rows().every(function () {
            var td = $(this.node()).children();

            total += parseInt($(td[1]).html().trim());
        });

        //$.each(table.find('tbody').children(), function (index, value) {
        //    if ($(value).children()[1] != undefined) {
        //        total += parseInt($($(value).children()[1]).html().trim());
        //    }
        //});

        return total;
    }

    function initTable() {
        var tables = $('.u-panel table');

        $.each(tables, function (index, value) {
            $(value).DataTable().destroy();
            dataTable($(value));
        });
    }

    initTable();

    $('.btn-modal').on('click', function () {
        var panel = $(this).parents('.u-panel');
        var name = panel.attr('name');

        if (type == "Edit") {
            var form = panel.parents('form');

            getTutorByCaseRole(form);
            getReviewerByCaseRole(form);
        }

        checkbox();
        $('#' + name + 'Modal').modal('show');
        tempStorage['form'] = panel;
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            CaseCountTemp: 'required|min',
            ValidFromTemp: 'required|max_input',
            ValidToTemp: 'required|min_input'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        $(td[1]).html($(td[1]).find('input').val());
        $(td[2]).html($(td[2]).find('input').val());
        $(td[3]).html($(td[3]).find('input').val());
        $(td[4]).html($(td[4]).find('textarea').val());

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

        $(td[1]).html('<input name="CaseCountTemp" type="number" min="0" compare="1" validationName="Jumlah Soal" class="form-control" value="' + $(td[1]).html() + '">' +
            '<span class="red-text" type="error-msg" for="CaseCountTemp"></span>')
        $(td[2]).html('<div class="input-group date" style="width: 100%">' +
            '<input name="ValidFromTemp" type= "datetime" class="form-control" validationName="Tanggal Mulai" compare="ValidToTemp" value="' + $(td[2]).html() + '" />' +
            '<span class="input-group-addon">' +
            '<span class="glyphicon glyphicon-calendar"></span>' +
            '</span>' +
            '</div >' +
            '<span class="red-text" type="error-msg" for="ValidFromTemp"></span>');
        $(td[3]).html('<div class="input-group date" style="width: 100%">' +
            '<input id="ValidToTemp" name="ValidToTemp" type= "datetime" class="form-control" validationName="Tanggal Selesai" compare="ValidFromTemp" value="' + $(td[3]).html() + '" />' +
            '<span class="input-group-addon">' +
            '<span class="glyphicon glyphicon-calendar"></span>' +
            '</span>' +
            '</div >' +
            '<span class="red-text" type="error-msg" for="ValidToTemp"></span>');
        $(td[4]).html('<textarea name="Notes" class="form-control">' + $(td[4]).html() + '</textarea>');

        $('.date').datepicker({
            format: 'mm/dd/yyyy'
        });

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');

        table.DataTable().row(tr).remove().draw();
    });

    $('select[name="CertificationId"]').on('change', function () {
        var form = $(this).parents('form');
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData
        }, form.find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");

        getTutorByCaseRole(form);
        getReviewerByCaseRole(form);
    });

    $('select[name="CaseRoleId"]').on('change', function () {
        console.log('test');

        var form = $(this).parents('form');

        getTutorByCaseRole(form);
        getReviewerByCaseRole(form);
    });

    $('select[name="CaseTypeId"]').on('change', function () {
        var form = $(this).parents('form');

        getTutorByCaseRole(form);
        getReviewerByCaseRole(form);
    });

    $('.u-panel [btn-type="save"]').on('click', function () {
        var form = $(this).parents('.u-panel');
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            Id: 'required',
            Name: 'required',
            CaseCount: 'required|min',
            ValidFrom: 'required|max_input',
            ValidTo: 'required|min_input'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var id = form.find('input[name="Id"]');
        var name = form.find('input[name="Name"]');
        var caseCount = form.find('input[name="CaseCount"]');
        var validFrom = form.find('input[name="ValidFrom"]');
        var validTo = form.find('input[name="ValidTo"]');
        var notes = form.find('textarea[name="Notes"]');
        var outside = form.find('table');

        outside.DataTable().row.add([
            '<input type="hidden" name="TempId" value="0"><input type="hidden" name="UserId" value="' + id.val().trim() + '" /><span>' + name.val().trim() + '</span>',
            caseCount.val().trim(),
            validFrom.val().trim(),
            validTo.val().trim(),
            notes.val().trim(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        id.val('');
        name.val('');
        caseCount.val('');
        validFrom.val('');
        validTo.val('');
        notes.val('');
    });

    $('.modal [btn-type="save"]').on('click', function () {
        var tab = tempStorage['form'].find('input[name="Name"]');
        var modal = $(this).parents('.modal').find('table tbody');
        var value = modal.find('input[type="radio"]:checked');
        var tr = value.parents('tr');
        var td = tr.children();

        tab.val($(td[1]).html().trim());
        tab.parents('.form-group').first().find('input[type="hidden"]').val(tr.find('input[type="hidden"]').val());

        $(this).parents('.modal').modal('hide');
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            CaseRoleId: 'selected',
            CaseTypeId: 'selected',
            CertificationId: 'selected',
            CourseId: 'selected'
        });
        errors = validateTable(errors, this);
        
        if (getCount($(this).find('div[name="tutor"] table')) != getCount($(this).find('div[name="reviewer"] table'))) {
            errors.tutorTable = errors.tutorTable || 'Jumlah soal yang dibuat dan direview harus sama';
            errors.reviewerTable = errors.reviewerTable || 'Jumlah soal yang dibuat dan direview harus sama';
        }

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData(this);

        addFormData(this, "[name='tutor']", function (index, data) {
            var id = $(data[0]).find('input[type="hidden"][name="TempId"]').val().trim();

            formData.set('CaseMakerDetails[' + index + '].Id', id == 0 ? (index * -1) : id);
            formData.set('CaseMakerDetails[' + index + '].UserId', $(data[0]).find('input[type="hidden"][name="UserId"]').val().trim());
            formData.set('CaseMakerDetails[' + index + '].Count', $(data[1]).html().trim());
            formData.set('CaseMakerDetails[' + index + '].StartDate', $(data[2]).html().trim());
            formData.set('CaseMakerDetails[' + index + '].EndDate', $(data[3]).html().trim());
            formData.set('CaseMakerDetails[' + index + '].Notes', $(data[4]).html().trim());
        });

        addFormData(this, "[name='reviewer']", function (index, data) {
            var id = $(data[0]).find('input[type="hidden"][name="TempId"]').val().trim();

            formData.set('CaseReviewerDetails[' + index + '].Id', id == 0 ? (index * -1) : id);
            formData.set('CaseReviewerDetails[' + index + '].UserId', $(data[0]).find('input[type="hidden"][name="UserId"]').val().trim());
            formData.set('CaseReviewerDetails[' + index + '].Count', $(data[1]).html().trim());
            formData.set('CaseReviewerDetails[' + index + '].StartDate', $(data[2]).html().trim());
            formData.set('CaseReviewerDetails[' + index + '].EndDate', $(data[3]).html().trim());
            formData.set('CaseReviewerDetails[' + index + '].Notes', $(data[4]).html().trim());
        });

        submit(errors, {
            url: '/CaseMaking/' + type,
            type: 'post',
            data: formData,
            confirm: true
        });
    });
}