function formSubmit(type) {
    $('.membershipType .btnSaveSub').on('click', function () {
        var form = $(this).parents('.membershipType');
        var outside = form.find('table');
        var nameSub = form.find('.nameSub');
        var descSub = form.find('.descSub');

        outside.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (outside.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            nameSub: 'required|table_exists'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        outside.DataTable().row.add([
            '<input type="hidden" value="0" /><span>' + nameSub.val().trim() + '</span>',
            descSub.val().trim(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        nameSub.val('');
        descSub.val('');
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.membershipType');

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

        $(td[0]).append('<input type="text" name="nameSubTable" class="form-control" table="subMembershipType" validationName="Sub Jenis Kepesertaan" value="' + $(td[0]).find('span').html() + '">' +
            '<span class="red-text" type="error-msg" for="nameSubTable"></span>');
        $(td[0]).find('span:not(".red-text")').remove();
        $(td[1]).html('<input type="text" class="form-control" value="' + $(td[1]).html() + '">');

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('table').on('click', '.fa-trash', function () {
        $(this).parents('table')
            .DataTable()
            .row($(this).parents('tr'))
            .remove()
            .draw();
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        $(this).find('table .fa-save').click();
        if ($(this).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var formData = new FormData(this);
        
        $(this).find('.membershipType table').DataTable().rows().every(function (index) {
            var item = $(this.node()).children();
            var id = $(item[0]).find('input').val();

            formData.set('MembershipType1[' + index + '].Id', id == 0 ? index * -1 : id);
            formData.set('MembershipType1[' + index + '].Name', $(item[0]).find('span').text().trim());
            formData.set('MembershipType1[' + index + '].Description', $(item[1]).text().trim());
        });

        var errors = validate(this, {
            Name: 'required'
        });

        setErrorMsg(this, errors);

        submit(errors, {
            url: '/MembershipType/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}