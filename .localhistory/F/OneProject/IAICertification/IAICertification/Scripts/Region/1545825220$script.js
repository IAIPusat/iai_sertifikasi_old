function formSubmit(type) {
    $('[btn-type="save"]').on('click', function () {
        var container = $(this).parents('[name="location"]');
        var table = container.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(container[0], {
            locationTxt: 'required|table_exists'
        });

        setErrorMsg(container[0], errors);

        if (Object.keys(errors).length > 0) return;

        var name = container.find('input[name="locationTxt"]');
        var desc = container.find('input[name="descTxt"]');
        var table = container.find('table');

        table.DataTable().row.add([
            '<input type="hidden" value="0" /><span>' + name.val() + '</span>',
            desc.val(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        name.val('');
        desc.val('');
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            nameSubTable: 'required|table_exists'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        $(td[0]).append('<span>' + $(td[0]).find('input[type="text"]').val() + '</span>');
        $(td[0]).find('input[type="text"]').remove();
        $(td[0]).find('.red-text').remove();
        $(td[1]).html($(td[1]).find('input').val());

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

        $(td[0]).append('<input type="text" name="nameSubTable" class="form-control" table="locationTable" validationName="Lokasi" value="' + $(td[0]).find('span').html() + '">' +
            '<span class="red-text" type="error-msg" for="nameSubTable"></span>');
        $(td[0]).find('span:not(".red-text")').remove();
        $(td[1]).html('<input type="text" class="form-control" value="' + $(td[1]).html() + '">');

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');
        var table = $(this).parents('table');

        table.DataTable().row(tr).remove().draw();
    });

    $('form').on('submit', function (e) {
        e.preventDefault();
        
        $(this).find('table .fa-save').click();
        if ($(this).find('table input').not(':checkbox').not(':hidden').length > 1) return;

        var errors = validate(this, {
            'Region.Id': 'selected',
            'Region.TimeDiff': 'required'
        });

        var errors = validateTable(errors, this);

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;
        
        var formData = new FormData(this);

        formData.set('Region.Id', $(this).find('select[name="Region.Id"]').val().trim());

        addFormData(this, '[name="location"]', function (index, data) {
            var id = $(data[0]).find('input').val().trim();

            formData.set('Region.Locations[' + index + '].Id', id == 0 ? (index * -1) : id);
            formData.set('Region.Locations[' + index + '].Name', $(data[0]).find('span').text().trim());
            formData.set('Region.Locations[' + index + '].Description', $(data[1]).text().trim());
        });

        for (var data of formData.entries()) {
            console.log(data[0], data[1]);
        }

        submit(errors, {
            url: '/Region/' + type,
            type: 'post',
            data: formData,
            confirm: true
        });
    });
}