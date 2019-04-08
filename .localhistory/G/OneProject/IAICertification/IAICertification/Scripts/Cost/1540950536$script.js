function formSubmit(type) {
    $('.date').datepicker({
        format: 'mm/dd/yyyy',
    });

    function checkTable(form, errors) {
        var course = form.find('select[name="Course"]').val();
        var memberType = form.find('select[name="MembershipType"]').val();
        var memberStatus = form.find('select[name="MembershipStatus"]').val();
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            var td = $(this.node()).children();

            console.log($(td[0]).find('input[type="hidden"][name="CourseId"]').val(), course);
            console.log($(td[1]).find('input[type="hidden"]').val(), memberType);
            console.log($(td[2]).find('input[type="hidden"]').val(), memberStatus);

            if ($(td[0]).find('input[type="hidden"][name="CourseId"]').val() == course &&
                $(td[1]).find('input[type="hidden"]').val() == memberType &&
                $(td[2]).find('input[type="hidden"]').val() == memberStatus) {
                errors.Course = errors.Course || "Biaya dengan kriteria yang dimasukan sudah ada";
                return errors;
            }
        });

        //$.each(table.find('tbody').children(), function (index, value) {
        //    var td = $(value).children();

        //    if ($(td[0]).find('input[type="hidden"][name="CourseId"]').val() == course &&
        //        $(td[1]).find('input[type="hidden"]').val() == memberType &&
        //        $(td[2]).find('input[type="hidden"]').val() == memberStatus) {
        //        errors.Course = errors.Course || "Biaya dengan kriteria yang dimasukan sudah ada";
        //        return errors;
        //    }
        //});

        return errors;
    }

    function checkTablePacket(form, errors) {
        var course = form.find('select[name="Course"]').val();
        var memberType = form.find('select[name="MembershipType"]').val();
        var memberStatus = form.find('select[name="MembershipStatus"]').val();
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            var td = $(this.node()).children();

            console.log($(td[0]).find('input[type="hidden"][name="CourseId"]').val(), course);
            console.log($(td[1]).find('input[type="hidden"]').val(), memberType);
            console.log($(td[2]).find('input[type="hidden"]').val(), memberStatus);

            if ($(td[0]).find('input[type="hidden"][name="CourseId"]').val() == course &&
                $(td[1]).find('input[type="hidden"]').val() == memberType &&
                $(td[2]).find('input[type="hidden"]').val() == memberStatus) {
                errors.Course = errors.Course || "Biaya dengan kriteria yang dimasukan sudah ada";
                return errors;
            }
        });

        //$.each(table.find('tbody').children(), function (index, value) {
        //    var td = $(value).children();

        //    if ($(td[0]).find('input[type="hidden"][name="CourseId"]').val() == course &&
        //        $(td[1]).find('input[type="hidden"]').val() == memberType &&
        //        $(td[2]).find('input[type="hidden"]').val() == memberStatus) {
        //        errors.Course = errors.Course || "Biaya dengan kriteria yang dimasukan sudah ada";
        //        return errors;
        //    }
        //});

        return errors;
    }

    $('.u-panel[name="cost"] [btn-type="add"]').on('click', function () {
        var form = $(this).parents('.u-panel');
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            Course: 'selected',
            MembershipType: 'selected',
            MembershipStatus: 'selected',
            Cost: 'required|min'
        });

        errors = checkTable(form, errors);

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var course = form.find('select[name="Course"]');
        var memberType = form.find('select[name="MembershipType"]');
        var memberStatus = form.find('select[name="MembershipStatus"]');
        var amount = form.find('input[name="Cost"]');
        var table = form.find('table');
        
        table.DataTable().row.add([
            '<input type="hidden" name="CostId" value="0" /><input type="hidden" name="CourseId" value="' + course.val().trim() + '" /><span>' + course.find("option:selected").text().trim() + '</span>',
            '<input type="hidden" value="' + memberType.val().trim() + '"><span>' + memberType.find("option:selected").text().trim() + '</span>',
            '<input type="hidden" value="' + memberStatus.val().trim() + '"><span>' + memberStatus.find("option:selected").text().trim() + '</span>',
            amount.val().trim(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        course.val('');
        memberType.val('');
        memberStatus.val('');
        amount.val('')
    });

    $('.u-panel[name="packetCost"] [btn-type="add"]').on('click', function () {
        var form = $(this).parents('.u-panel');
        var table = form.find('table');

        table.DataTable().rows().every(function () {
            $(this.node()).find('.fa-save').click();
        });

        if (table.find('.red-text').length > 0) return;

        var errors = validate(form[0], {
            MembershipType: 'selected',
            Cost: 'required|min'
        });

        //errors = checkTablePacket(form, errors);

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var memberType = form.find('select[name="MembershipType"]');
        var amount = form.find('input[name="Cost"]');
        var table = form.find('table');

        table.DataTable().row.add([
            '<input type="hidden" value="' + memberType.val().trim() + '"><span>' + memberType.find("option:selected").text().trim() + '</span>',
            amount.val().trim(),
            '<div class="btn-group"><i class="btn fa fa-edit"></i><i class="btn fa fa-trash"></i></div>'
        ]).draw();

        memberType.val('');
        amount.val('')
    });

    $('table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr');
        var table = tr.parents('table');
        var td = tr.children();

        var form = $(this).parents('.u-panel');

        var errors = validate(form[0], {
            nameSubTable: 'required|min'
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var idx = $(this).parents('table').attr('data-cost').trim();

        $(td[idx]).html($(td[idx]).find('input[type="number"]').val());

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

        var idx = $(this).parents('table').attr('data-cost').trim();
        
        $(td[idx]).html('<input type="number" name="nameSubTable" class="form-control" validationName="Biaya" compare="0" value="' + $(td[idx]).html() + '">' +
            '<span class="red-text" type="error-msg" for="nameSubTable"></span>');

        $(this).removeClass('fa-edit');
        $(this).addClass('fa-save');
    });

    $('table').on('click', '.fa-trash', function () {
        var tr = $(this).parents('tr');
        var table = $(this).parents('table');

        table.DataTable().row(tr).remove().draw();
    });

    $('select[name="CertificationId"]').on('change', function () {
        var form = $(this).parents('form');
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        refreshDropDown({
            url: '/Certification/GetCourses',
            data: formData
        }, form.find('select[name="Course"]')[0], "Pilih Subjek Ujian");

        refreshDropDown({
            url: '/MembershipType/GetByCertification',
            data: formData
        }, form.find('select[name="MembershipType"]')[0], 'Pilih Jenis Kepesertaan');

        refreshDropDown({
            url: '/MembershipType/GetByCertification',
            data: formData
        }, form.find('select[name="MembershipType"]')[1], 'Pilih Jenis Kepesertaan');

        if (type == "Create")
            form.find('table').DataTable().clear().draw();
    });

    $('.nav-tabs a').on('click', function () {
        $(this).parents('ul').find('li.active').removeClass('active');
        $(this).parent('li').addClass('active');

        var container = $(this).parents('form');
        container.find('.u-panel').not('.hidden').addClass('hidden');
        container.find('[name="' + $(this).attr('to') + '"]').removeClass('hidden');
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'CertificationId': 'selected',
            'ValidFrom': 'required|max_equal_input',
            'ValidTo': 'min_equal_input'
        });

        errors = validateTable(errors, this);

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData(this);

        formData.set('CertificationId', $(this).find('select[name="CertificationId"]').val());

        addFormData(this, '[name="cost"]', function (index, data) {
            var id = $(data[0]).find('input[type="hidden"][name="CostId"]').val().trim();

            formData.set('Costs[' + index + '].Id', id == 0 ? index * -1 : id);
            formData.set('Costs[' + index + '].CourseId', $(data[0]).find('input[type="hidden"][name="CourseId"]').val().trim());
            formData.set('Costs[' + index + '].MembershipTypeId', $(data[1]).find('input[type="hidden"]').val().trim());
            formData.set('Costs[' + index + '].MembershipStatusId', $(data[2]).find('input[type="hidden"]').val().trim());
            formData.set('Costs[' + index + '].Amount', $(data[3]).html().trim());
        });

        addFormData(this, '[name="packetCost"]', function (index, data) {
            formData.set('PacketCostDetails[' + index + '].MembershipTypeId', $(data[0]).find('input[type="hidden"]').val().trim());
            formData.set('PacketCostDetails[' + index + '].Amount', $(data[1]).html().trim());
        });

        submit(errors, {
            url: '/Cost/' + type,
            data: formData,
            type: 'post',
            confirm: true
        });
    });
}