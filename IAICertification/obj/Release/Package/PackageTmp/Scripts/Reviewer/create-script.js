$(document).ready(function () {
    formSubmit('Create');

    $('#btnFetch').on('click', function (e) {
        var email1 = $('#Email1').val();
        var email2 = $('#Email2').val();

        if (email1 != "" || email2 != "") {
            var formData = new FormData();
            formData.set('email', (email1 == "" ? email2 : email1));

            submit({}, {
                url: '/Member/GetMemberByEmail',
                type: 'post',
                data: formData,
                success: function (response) {
                    var data = JSON.parse(response);

                    if (data.EmailIAI != null) {
                        $('#IAIMemberNumber').val(data.MemberId);
                        $('#info input[name="Name"]').val(data.Name);
                        $('#info input[name="User.IdentityCardNumber"]').val(data.IDCardNumber);
                        $('#info input[name="User.TaxNumber"]').val(data.TaxNumber);
                        $('#info input[name="User.BirthPlace"]').val(data.BirthPlace);
                        $('#info input[name="User.BirthDate"]').val(data.BirthDateString);
                        //$('#info input[name="User.EmailIAI"]').val(data.EmailIAI);
                        $('#account input[name="User.Email"]').val(data.Email);
                        $('#info textarea[name="User.Address"]').val(data.Address);
                        $('#info select[name="User.Province"]').val(data.Province);
                        $('#info select[name="User.City"]').attr("value", data.City);
                        $('#info select[name="User.Province"]').change();
                        $('#info input[name="User.Phonenumber"]').val(data.Phonenumber);
                        $('#info select[name="User.Gender"]').val(data.Gender == "L" ? "male" : "female");
                        $('#info select[name="User.Gender"]').change();
                    }
                    else {
                        swal('Gagal', 'Data dengan Email IAI "' + $('#info input[name="User.EmailIAI"]').val().trim() + '" tidak ditemukan di Membership', 'error');
                        $('#IAIMemberNumber').val('');
                    }
                }
            });
        }
        else {
            swal('Gagal', 'Anda harus mengisi Email IAI terlebih dahulu', 'error');
        }
    });

    $('select[name="User.Province"]').on('change', function () {
        var provinceId = $(this).val();

        var formData = new FormData();
        formData.set("id", provinceId);

        refreshDropDown({
            url: '/Region/GetCityAdmin',
            data: formData,
        }, $('select[name="User.City"]')[0], "Pilih Kota/Kabupaten");
    });

    //$('#honor table').on('click', '.fa-trash', function () {
    //    var tr = $(this).parents('tr')[0];
    //    tr = $(tr);

    //    $('#honor table').DataTable().row(tr).remove().draw();
    //});

    $('#honor table').on('click', '.fa-edit', function () {
        var tr = $(this).parents('tr')[0];
        tr = $(tr);
        var td = tr.children();

        $(td[3]).html('<input type="number" class="form-control" value="' + $(td[3]).text().trim() + '" />');
        $(td[4]).html('<input type="number" class="form-control" value="' + $(td[4]).text().trim() + '" />');
        $(td[5]).find('.fa-edit').addClass('fa-save');
        $(td[5]).find('.fa-edit').removeClass('fa-edit');
    });

    $('#honor table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr')[0];
        tr = $(tr);
        var td = tr.children();

        $(td[3]).html($(td[3]).find('input').val().trim());
        $(td[4]).html($(td[4]).find('input').val().trim());
        $(td[5]).find('.fa-save').addClass('fa-edit');
        $(td[5]).find('.fa-save').removeClass('fa-save');
    });

    $('#honor .btn-add').on('click', function () {
        form = $('#honor')[0];

        var errors = validate(form, {
            'Certification': 'selected',
            'MaxReview': 'required',
            'Fee': 'required',
            'CaseRole': 'selected',
            'CaseType': 'selected'
        });

        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) return;

        form = $(form);

        var maxReview = form.find('[name="MaxReview"]').val();
        var certification = form.find('[name="Certification"]').val();
        var fee = form.find('[name="Fee"]').val();
        var caseRole = form.find('[name="CaseRole"]').val();
        var caseType = form.find('[name="CaseType"]').val();

        $('#honor').find('table').DataTable().rows().every(function () {
            var tr = $(this.node());
            var td = tr.children();

            if ($(td[0]).find('input').val().trim() == certification &&
                $(td[1]).find('input').val().trim() == caseRole &&
                $(td[2]).find('input').val().trim() == caseType) {
                errors.Fee = 'Honor dengan spesifikasi yang dimasukan sudah ada';
            }
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        $('#honor').find('table').DataTable().row.add([
            '<input type="hidden" value="' + certification + '" />' + form.find('[name="Certification"] option[value="' + certification + '"]').text().trim(),
            '<input type="hidden" value="' + caseRole + '" />' + form.find('[name="CaseRole"] option[value="' + caseRole + '"]').text().trim(),
            '<input type="hidden" value="' + caseType + '" />' + form.find('[name="CaseType"] option[value="' + caseType + '"]').text().trim(),
            maxReview,
            fee,
            '<i class="fa fa-edit btn"></i><i class="fa fa-trash btn"></i>'
        ]).draw();

        form.find('[name="Certification"]').val('');
        form.find('[name="Fee"]').val('');
        form.find('[name="MaxReview"]').val('');
        form.find('[name="CaseRole"]').val('');
        form.find('[name="CaseType"]').val('');
    });

    $('#btnSaveAll').on('click', function () {
        var form = $(this).parents('form')[0];
        var formData = new FormData(form);

        $(form).find('table .fa-save').click();
        if ($(form).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors = validate(form, {
            'Name': 'required',
            'User.IdentityCardNumber': 'required',
            'User.BirthPlace': 'required',
            'User.BirthDate': 'required',
            'User.Gender': 'selected',
            'User.Email': 'required',
            'User.Password': 'required'
        });

        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) {
            swal('Gagal', errors[Object.keys(errors)[0]], 'error');
            return;
        }

        addFormData(form, '#education', function (index, data) {
            formData.append('User.UserEducations[' + index + '].Name', $(data[0]).text());
            formData.append('User.UserEducations[' + index + '].Institute', $(data[1]).text());
            formData.append('User.UserEducations[' + index + '].Period', $(data[2]).text());
        });

        addFormData(form, '#work', function (index, data) {
            formData.append('User.UserJobHistories[' + index + '].Role', $(data[0]).text());
            formData.append('User.UserJobHistories[' + index + '].Company', $(data[1]).text());
            formData.append('User.UserJobHistories[' + index + '].Period', $(data[2]).text());
        });

        addFormData(form, '#certification', function (index, data) {
            formData.append('User.UserCertifications[' + index + '].Certification', $(data[0]).text());
            formData.append('User.UserCertifications[' + index + '].Date', $(data[1]).text());
            formData.append('User.UserCertifications[' + index + '].SupportFilePath', $(data[2]).find('a').attr('href').split('/Files/')[1].trim());
        });

        tr = $('#reviewerSpecPanel input[name="CaseRole"]');

        var i = 0;
        $.each(tr, function (index, item) {
            item = $(item);

            if (item.is(":checked")) {
                formData.append('CaseRoles[' + i + ']', item.parents('li').find('input[type="hidden"]').val());
                i++;
            }
        });

        tr = $('#reviewerSpecPanel input[name="CaseType"]');

        i = 0;
        $.each(tr, function (index, item) {
            item = $(item);

            if (item.is(":checked")) {
                formData.append('CaseTypes[' + i + ']', item.parents('li').find('input[type="hidden"]').val());
                i++;
            }
        });

        tr = $('#reviewerSpecPanel input[name="Certification"]');

        i = 0;
        $.each(tr, function (index, item) {
            item = $(item);

            if (item.is(":checked")) {
                formData.append('Certifications[' + i + ']', item.parents('li').find('input[type="hidden"]').val());
                i++;
            }
        });

        addFormData(form, '#honor', function (index, data) {
            formData.append('User.UserTypeDetails[' + index + '].CertificationId', $(data[0]).find('input').val());
            formData.append('User.UserTypeDetails[' + index + '].CaseRoleId', $(data[1]).find('input').val());
            formData.append('User.UserTypeDetails[' + index + '].CaseTypeId', $(data[2]).find('input').val());
            formData.append('User.UserTypeDetails[' + index + '].MaxReview', $(data[3]).text().trim());
            formData.append('User.UserTypeDetails[' + index + '].Cost', $(data[4]).text().trim());
        });

        formData.append('User.Username', $('#Name').val());
        formData.set('User.ProfilePhoto', $('#foto').attr('url') || '');

        submit(errors, {
            url: '/Reviewer/Create',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
});