function formSubmit(type) {
    tempStorage = {};

    function init() {
        if(type == "Create")
            tempStorage['difficulty'] = $('div[name="level"] select[name="DifficultyLevel"]').first().html();
        else if (type == "Edit")
            tempStorage['difficulty'] = $('div[name="level"] select[name="TemplateDifficultyLevel"]').first().html();
    }

    function initLevel(checkbox) {
        var form = checkbox.parents('form');
        var container = checkbox.parents('.u-panel-item').first();

        container.find('input[name="Percentage"], input[name="CaseCount"], input[name="Duration"]').attr('disabled', 'disabled');
        container.find('input[name="Percentage"], input[name="CaseCount"], input[name="Duration"]').val(0);
        container.find('input[name="Duration"]').change();

        container = form.find('div[name="level"] div[name="' + checkbox.attr('name') + '"]');
        container.find('select[name="DifficultyLevel"]').html(tempStorage['difficulty']);
        container.find('table').DataTable().clear();
        container.find('table').DataTable().draw();
    }

    function validateCheckBox(form, errors) {
        if (form.find('div[name="duration"] input[type="checkbox"]:checked').length <= 0)
            errors.CaseType = "Jenis soal harus dipilih";
        return errors;
    }

    function validateDuration(form, errors) {
        form.find('span[type="error-msg-manual"]').html('');

        $.each(form.find('div[name="duration"] input[type="checkbox"]:checked'), function (index, value) {
            var duration = $(value).parents('.u-panel-item').find('input[name="Duration"]').val();
            if (duration == "" || duration < 1) {
                errors.Durations = "Durasi tidak boleh kosong";

                $(value).parents('.u-panel-item').first()
                    .find('input[name="Duration"]')
                    .parents('.form-group').first()
                    .find('span[type="error-msg-manual"]').html("Durasi tidak boleh kosong");
            }
        });

        return errors;
    } 

    function caseCount(form) {
        $.each(form.find('div[name="duration"] input[type="checkbox"]:checked'), function (index, value) {
            var item = $(value);

            var total = 0;
            var tr = form.find('div[name="level"] div.u-panel-item[name="' + item.attr('name').trim() + '"] table tbody').children();
            $.each(tr, function (idx, val) {
                if ($(val).children()[1] != undefined)
                    total += parseInt($($(val).children()[1]).text().trim());
            });

            item.parents('.u-panel-item').find('input[name="CaseCount"]').val(total);
        });
    }

    init();

    $('select[name="CertificationId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        refreshDropDown({
            url: '/Certification/GetCoursesAdmin',
            data: formData
        }, $(this).parents('form').find('select[name="CourseId"]')[0], "Pilih Subjek Ujian");
    });

    $('div[name="duration"] input[type="checkbox"]').on('ifChanged', function (e) {
        initLevel($(this));

        if ($(this).is(':checked')) {
            $(this).parents('form').find('div[name="level"] div[name="' + $(this).attr('name') + '"]').removeClass('hidden');
            $(this).parents('form').find('div[name="level"] div[name="' + $(this).attr('name') + '"] table').addClass('must-exists');

            $($(this).parents('.u-panel-item')[0]).find('input[name="Duration"]').removeAttr('disabled');
        }
        else {
            $(this).parents('form').find('div[name="level"] div[name="' + $(this).attr('name') + '"]').addClass('hidden');
            $(this).parents('form').find('div[name="level"] div[name="' + $(this).attr('name') + '"] table').removeClass('must-exists');
        }
    });

    $('input[name="Duration"]').on('change', function (e) {
        var total = 0;
        var checked = $(this).parents('div[name="duration"]').find('input[type="checkbox"]:checked');

        $.each(checked, function (index, value) {
            value = $(value).parents('.u-panel-item').find('input[name="Duration"]').val();
            total += parseInt(value == "" ? 0 : value);
        });

        $.each(checked, function (index, value) {
            val = $(value).parents('.u-panel-item').find('input[name="Duration"]').val();

            var duration = val == "" ? 0 : val;
            var percentage = parseFloat(duration) / parseFloat(total) * 100;

            $(value).parents('.u-panel-item').find('input[name="Percentage"]').val(Math.round(total == 0 ? 0 : percentage));
        });
    });

    $('div[name="level"]').on('click', '[btn-type="save"]', function (e) {
        var form = $(this).parents('.u-panel-item');

        var table = form.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            DifficultyLevel: 'selected',
            CaseCount: 'required|min'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var level = {
            id: form.find('select[name="DifficultyLevel"]').val().trim(),
            name: form.find('select[name="DifficultyLevel"] option:selected').text().trim()
        }
        var count = form.find('input[name="CaseCount"]').val().trim();
        
        form.find('table').DataTable().row.add([
            '<input type="hidden" value="' + level.id + '"/><span>' + level.name + '</span>',
            count,
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        form.find('select[name="DifficultyLevel"] option:selected').remove();
        form.find('select[name="DifficultyLevel"]').val(form.find('select option:first').val());
        form.find('input[name="CaseCount"]').val('0');

        caseCount($(this).parents('form'));
    });

    $('div[name="level"] div.u-panel-item table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel-item');

        var errors = validate(form[0], {
            countSubTable: 'required|min'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;
        
        $(td[1]).html($(td[1]).find('input').val());
        $(td[1]).find('input[type="text"]').remove();

        $(this).removeClass('fa-save');
        $(this).addClass('fa-edit');

        caseCount($(this).parents('form'));
    });

    $('div[name="level"] div.u-panel-item table').on('click', '.fa-edit', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;
        
        $(td[1]).html('<input type="number" name="countSubTable" class="form-control" min="0" compare="1" validationName="Jumlah soal" value="' + $(td[1]).html() + '">' +
            '<span class="red-text" type="error-msg" for="countSubTable"></span>');

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('div[name="level"] div.u-panel-item table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var form = table.parents('form');
        var select = table.parents('.u-panel-item').find('select[name="DifficultyLevel"]');

        select.append('<option value="' + $(tr.children()[0]).find('input[type="hidden"]').val().trim() + '">' + $(tr.children()[0]).find('span').text().trim() + '</option>')

        table.DataTable().row(tr).remove().draw();

        caseCount(form);
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        $(this).find('table .fa-save').click();
        if ($(this).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors = validate(this, {
            CertificationId: 'selected',
            CourseId: 'selected',
            PassingGrade: 'required|min'
        });

        var errors = validateCheckBox($(this), errors);
        var errors = validateDuration($(this), errors);
        var errors = validateTable(errors, this);

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData(this);

        $.each($(this).find('div[name="duration"] input[type="checkbox"]:checked'), function (index, value) {
            formData.set('CaseSettingDetails[' + index + '].CaseTypeId', $(value).attr('name'))
            formData.set('CaseSettingDetails[' + index + '].Duration', $(value).parents('.u-panel-item').find('input[name="Duration"]').val());
        });

        $.each($(this).find('div[name="level"] .u-panel-item').not('.hidden'), function (index, value) {
            $.each($(value).find('table tbody').children(), function (idx, val) {
                formData.set('CaseSettingDetails[' + index + '].CaseSettingDetailDifficulties[' + idx + '].CaseTypeId', $(value).attr('name'));
                formData.set('CaseSettingDetails[' + index + '].CaseSettingDetailDifficulties[' + idx + '].CaseCount', $($(val).children()[1]).html());
                formData.set('CaseSettingDetails[' + index + '].CaseSettingDetailDifficulties[' + idx + '].CaseDifficultyId', $($(val).children()[0]).find('input[type="hidden"]').val());
            });
        });

        submit(errors, {
            url: '/CaseSetting/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}