$(document).ready(function () {
    formSubmit('Edit');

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

                    if (data != null) {
                        $('#IAIMemberNumber').val(data.MemberId);
                        $('#info input[name="Username"]').val(data.Name);
                        $('#info input[name="IdentityCardNumber"]').val(data.IDCardNumber);
                        $('#info input[name="TaxNumber"]').val(data.TaxNumber);
                        $('#info input[name="BirthPlace"]').val(data.BirthPlace);
                        $('#info input[name="BirthDate"]').val(data.BirthDateString);
                        $('#info input[name="EmailIAI"]').val(data.EmailIAI);
                        $('#account input[name="Email"]').val(data.Email);
                        $('#info textarea[name="Address"]').val(data.Address);
                        $('#info select[name="Province"]').val(data.Province);
                        $('#info select[name="City"]').attr("value", data.City);
                        $('#info select[name="Province"]').change();
                        $('#info input[name="Phonenumber"]').val(data.Phonenumber);
                        $('#info select[name="Gender"]').val(data.Gender == "L" ? "male" : "female");
                        $('#info select[name="Gender"]').change();
                    }
                    else {
                        $('#IAIMemberNumber').val('');
                    }
                }
            });
        }
        else {
            alert('Anda harus mengisi email terlebih dahulu');
        }
    });

    $('select[name="Province"]').on('change', function () {
        var provinceId = $(this).val();

        var formData = new FormData();
        formData.set("id", provinceId);

        refreshDropDown({
            url: '/Region/GetCityAdmin',
            data: formData,
        }, $('select[name="City"]')[0], "Pilih Kota/Kabupaten");
    });

    $('#honor select[name="TutorType"]').on('change', function () {
        if ($(this).val() == 2032) {
            $('#honor select[name="CaseRole"]').parent().addClass('hidden');
            $('#honor select[name="CaseType"]').parent().addClass('hidden');
        }
        else if ($(this).val() == 2031) {
            $('#honor select[name="CaseRole"]').parent().removeClass('hidden');
            $('#honor select[name="CaseType"]').parent().removeClass('hidden');
            $('#honor select[name="CaseRole"]').val(1006);
            $('#honor select[name="CaseRole"]').change();
            $('#honor select[name="CaseRole"]').attr('disabled', 'disabled');
        }
        else {
            $('#honor select[name="CaseRole"]').parent().removeClass('hidden');
            $('#honor select[name="CaseType"]').parent().removeClass('hidden');
            $('#honor select[name="CaseRole"]').val('');
            $('#honor select[name="CaseRole"]').change();
            $('#honor select[name="CaseRole"]').removeAttr('disabled');
        }
    });

    //$('#honor select[name="TutorType"]').on('change', function () {
    //    if ($(this).val() == 2032 || $(this).val() == 2031) {
    //        $('#honor select[name="CaseRole"]').parent().addClass('hidden');
    //        $('#honor select[name="CaseType"]').parent().addClass('hidden');
    //    }
    //    else {
    //        $('#honor select[name="CaseRole"]').parent().removeClass('hidden');
    //        $('#honor select[name="CaseType"]').parent().removeClass('hidden');
    //    }
    //});

    //$('#honor table').on('click', '.fa-trash', function () {
    //    var tr = $(this).parents('tr')[0];
    //    tr = $(tr);

    //    $('#honor table').DataTable().row(tr).remove().draw();
    //});

    $('#honor table').on('click', '.fa-edit', function () {
        var tr = $(this).parents('tr')[0];
        tr = $(tr);
        var td = tr.children();

        $(td[4]).html('<input type="number" class="form-control" value="' + $(td[4]).text().trim() + '" />');
        $(td[5]).find('.fa-edit').addClass('fa-save');
        $(td[5]).find('.fa-edit').removeClass('fa-edit');
    });

    $('#honor table').on('click', '.fa-save', function () {
        var tr = $(this).parents('tr')[0];
        tr = $(tr);
        var td = tr.children();

        $(td[4]).html($(td[4]).find('input').val().trim());
        $(td[5]).find('.fa-save').addClass('fa-edit');
        $(td[5]).find('.fa-save').removeClass('fa-save');
    });

    $('#honor .btn-add').on('click', function () {
        form = $('#honor')[0];

        var errors = validate(form, {
            'TutorType': 'selected',
            'Certification': 'selected',
            'Fee': 'required'
        });

        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) return;

        form = $(form);

        var tutorType = form.find('[name="TutorType"]').val();
        var certification = form.find('[name="Certification"]').val();
        var fee = form.find('[name="Fee"]').val();

        if (tutorType != 2032) {
            errors = validate(form[0], {
                'CaseRole': 'selected',
                'CaseType': 'selected'
            });
        }

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        var caseRole = form.find('[name="CaseRole"]').val();
        var caseType = form.find('[name="CaseType"]').val();

        $('#honor').find('table').DataTable().rows().every(function () {
            var tr = $(this.node());
            var td = tr.children();

            if ($(td[0]).find('input').val().trim() == tutorType &&
                $(td[1]).find('input').val().trim() == certification &&
                $(td[2]).find('input').val().trim() == caseRole &&
                $(td[3]).find('input').val().trim() == caseType) {
                errors.Fee = 'Honor dengan spesifikasi yang dimasukan sudah ada';
            }
        });

        setErrorMsg(form[0], errors);

        if (Object.keys(errors).length > 0) return;

        if (tutorType != 2032) {
            $('#honor').find('table').DataTable().row.add([
                '<input type="hidden" value="' + tutorType + '" />' + form.find('[name="TutorType"] option[value="' + tutorType + '"]').text().trim(),
                '<input type="hidden" value="' + certification + '" />' + form.find('[name="Certification"] option[value="' + certification + '"]').text().trim(),
                '<input type="hidden" value="' + caseRole + '" />' + form.find('[name="CaseRole"] option[value="' + caseRole + '"]').text().trim(),
                '<input type="hidden" value="' + caseType + '" />' + form.find('[name="CaseType"] option[value="' + caseType + '"]').text().trim(),
                fee,
                '<i class="fa fa-edit btn"></i><i class="fa fa-trash btn"></i>'
            ]).draw();
        }
        else {
            $('#honor').find('table').DataTable().row.add([
                '<input type="hidden" value="' + tutorType + '" />' + form.find('[name="TutorType"] option[value="' + tutorType + '"]').text().trim(),
                '<input type="hidden" value="' + certification + '" />' + form.find('[name="Certification"] option[value="' + certification + '"]').text().trim(),
                '<input type="hidden" value="" />-',
                '<input type="hidden" value="" />-',
                fee,
                '<i class="fa fa-edit btn"></i><i class="fa fa-trash btn"></i>'
            ]).draw();
        }

        form.find('[name="TutorType"]').val('');
        form.find('[name="Certification"]').val('');
        form.find('[name="Fee"]').val('');
        form.find('[name="CaseRole"]').val('');
        form.find('[name="CaseType"]').val('');
        $('#honor select[name="CaseRole"]').parent().removeClass('hidden');
        $('#honor select[name="CaseType"]').parent().removeClass('hidden');
        $('#honor select[name="CaseRole"]').removeAttr('disabled');
    });

    $('#btnSaveAll').on('click', function () {
        var form = $(this).parents('form')[0];
        var formData = new FormData(form);

        $(form).find('table .fa-save').click();
        if ($(form).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors = validate(form, {
            'Username': 'required',
            'IdentityCardNumber': 'required',
            'BirthPlace': 'required',
            'BirthDate': 'required',
            'Gender': 'selected',
            'Email': 'required'
        });

        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) {
            swal('Gagal', errors[Object.keys(errors)[0]], 'error');
            return;
        }

        addFormData(form, '#education', function (index, data) {
            formData.append('UserEducations[' + index + '].Name', $(data[0]).text());
            formData.append('UserEducations[' + index + '].Institute', $(data[1]).text());
            formData.append('UserEducations[' + index + '].Period', $(data[2]).text());
        });

        var userId = $('[name="Id"]').val();

        addFormData(form, '#work', function (index, data) {
            formData.append('UserJobHistories[' + index + '].UserId', userId);
            formData.append('UserJobHistories[' + index + '].Role', $(data[0]).text());
            formData.append('UserJobHistories[' + index + '].Company', $(data[1]).text());
            formData.append('UserJobHistories[' + index + '].Period', $(data[2]).text());
        });

        addFormData(form, '#certification', function (index, data) {
            formData.append('UserCertifications[' + index + '].UserId', userId);
            formData.append('UserCertifications[' + index + '].Certification', $(data[0]).text());
            formData.append('UserCertifications[' + index + '].Date', $(data[1]).text());
            formData.append('UserCertifications[' + index + '].SupportFilePath', $(data[2]).find('a').attr('href').split('/Files/')[1].trim());
        });

        addFormData(form, '#honor', function (index, data) {
            formData.append('UserTypeDetails[' + index + '].UserTypeId', $(data[0]).find('input').val());
            formData.append('UserTypeDetails[' + index + '].CertificationId', $(data[1]).find('input').val());
            formData.append('UserTypeDetails[' + index + '].CaseRoleId', $(data[2]).find('input').val());
            formData.append('UserTypeDetails[' + index + '].CaseTypeId', $(data[3]).find('input').val());
            formData.append('UserTypeDetails[' + index + '].Cost', $(data[4]).text().trim());
        });


        formData.set('ProfilePhoto', $('#foto').attr('url') || '');

        submit(errors, {
            url: '/Tutor/Edit',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
});