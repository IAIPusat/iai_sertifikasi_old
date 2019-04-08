function formSubmit(type) {
    $('[btn-type="save"]').on('click', function () {
        var container = $(this).parents('[name="location"]');
        var table = container.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(container[0], {
            locationTxt: 'required|table_exists',
            ipTxt: 'required'
        });

        setErrorMsg(container[0], errors);

        if (Object.keys(errors).length > 0) return;

        var name = container.find('input[name="locationTxt"]');
        var desc = container.find('input[name="descTxt"]');
        var ip = container.find('input[name="ipTxt"]');
        var table = container.find('table');

        table.DataTable().row.add([
            '<input type="hidden" value="0" /><span>' + name.val() + '</span>',
            ip.val(),
            desc.val(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        name.val('');
        ip.val('');
        desc.val('');
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            nameSubTable: 'required|table_exists',
            ipSubTable: 'required'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        $(td[0]).append('<span>' + $(td[0]).find('input[type="text"]').val() + '</span>');
        $(td[0]).find('input[type="text"]').remove();
        $(td[0]).find('.red-text').remove();
        $(td[1]).append('<span>' + $(td[1]).find('input[type="text"]').val() + '</span>');
        $(td[1]).find('input[type="text"]').remove();
        $(td[1]).find('.red-text').remove();
        $(td[2]).text($(td[2]).find('input').val());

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
        $(td[1]).html('<input type="text" class="form-control" name="ipSubTable" value="' + $(td[1]).text() + '">'
            + '<span class="red-text" type="error-msg" for="ipSubTable"></span>');
        $(td[2]).html('<input type="text" class="form-control" value="' + $(td[2]).text() + '">');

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
        if ($(this).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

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
            formData.set('Region.Locations[' + index + '].IpAddress', $(data[1]).text().trim());
            formData.set('Region.Locations[' + index + '].Description', $(data[2]).text().trim());
        });

        submit(errors, {
            url: '/Region/' + type,
            type: 'post',
            data: formData,
            confirm: true
        });
    });
}