$(document).ready(function () {
    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });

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

    $('#btnResetPassword').on('click', function (e) {
        submit({}, {
            url: '/User/GetDefaultPasswordTutor',
            type: 'post',
            success: function (response) {
                $('#Password').val(response);
            }
        });
    });

    $('select[name="Province"]').on('change', function () {
        var provinceId = $(this).val();

        var formData = new FormData();
        formData.set("id", provinceId);

        refreshDropDown({
            url: '/Location/GetCity',
            data: formData,
        }, $('select[name="City"]')[0], "Pilih Kota/Kabupaten");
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

    //$('.btnSaveToTable').on('click', function () {
    //    var name = $($(this).parentsUntil('.u-panel').find('input')[0]).val();
    //    var corrector = $($(this).parentsUntil('.u-panel').find('input')[1]).val();
    //    var desc = $($(this).parentsUntil('.u-panel').find('input')[2]).val();

    //    if ($($(this).parents('.u-panel')[0]).attr('id') == 'certification') {
    //        var a = desc.split("\\");
    //        console.log(a);
    //        desc = a[a.length - 1];
    //    }

    //    var outside = $($(this).parents('.u-panel')[0]).find('table');

    //    if (name != "" && corrector != "") {
    //        outside.DataTable().row.add([
    //            name,
    //            corrector,
    //            desc,
    //            '<i class="fa fa-trash"></i>'
    //        ]).draw();

    //        $($(this).parentsUntil('.u-panel').find('input')[0]).val('');
    //        $($(this).parentsUntil('.u-panel').find('input')[1]).val('');
    //        $($(this).parentsUntil('.u-panel').find('input')[2]).val('');
    //    }
    //});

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
                        url: '/Image/SaveTutor',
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

    $('#honor select[name="TutorType"]').on('change', function () {
        if ($(this).val() == 2032) {
            $('#honor select[name="CaseRole"]').parent().addClass('hidden');
            $('#honor select[name="CaseType"]').parent().addClass('hidden');
        }
        else {
            $('#honor select[name="CaseRole"]').parent().removeClass('hidden');
            $('#honor select[name="CaseType"]').parent().removeClass('hidden');
        }
    });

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

        //var tr = $('#education table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if (item.children().length == 1) return;

        //    formData.append('UserEducations[' + index + '].Name', $(item.children()[0]).html());
        //    formData.append('UserEducations[' + index + '].Institute', $(item.children()[1]).html());
        //    formData.append('UserEducations[' + index + '].Period', $(item.children()[2]).html());
        //});

        addFormData(form, '#education', function (index, data) {
            formData.append('UserEducations[' + index + '].Name', $(data[0]).html());
            formData.append('UserEducations[' + index + '].Institute', $(data[1]).html());
            formData.append('UserEducations[' + index + '].Period', $(data[2]).html());
        });

        var userId = $('[name="Id"]').val();

        //var tr = $('#work table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if (item.children().length == 1) return;

        //    formData.append('UserJobHistories[' + index + '].UserId', userId);
        //    formData.append('UserJobHistories[' + index + '].Role', $(item.children()[0]).html());
        //    formData.append('UserJobHistories[' + index + '].Company', $(item.children()[1]).html());
        //    formData.append('UserJobHistories[' + index + '].Period', $(item.children()[2]).html());
        //});

        //var tr = $('#certification table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if (item.children().length == 1) return;

        //    formData.append('UserCertifications[' + index + '].UserId', userId);
        //    formData.append('UserCertifications[' + index + '].Certification', $(item.children()[0]).html());
        //    formData.append('UserCertifications[' + index + '].Date', $(item.children()[1]).html());
        //    formData.append('UserCertifications[' + index + '].SupportFilePath', $(item.children()[2]).html());
        //});

        //var tr = $('#info table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if ($(item.children()[1]).length <= 0) return;

        //    formData.append('UserTypeDetails[' + index + '].UserId', userId);
        //    formData.append('UserTypeDetails[' + index + '].UserTypeId', $(item.children()[0]).find('input').val());

        //    console.log(userId);
        //    console.log($(item.children()[0]).find('input').val());

        //    if ($(item.children()[0]).find('input') == undefined) {
        //        formData.append('UserTypeDetails[' + index + '].Cost', $(item.children()[1]).html());
        //        console.log($(item.children()[1]).html());
        //    }
        //    else {
        //        formData.append('UserTypeDetails[' + index + '].Cost', $(item.children()[1]).find('input').val());
        //        console.log($(item.children()[1]).find('input').val());
        //    }
        //});

        addFormData(form, '#work', function (index, data) {
            formData.append('UserJobHistories[' + index + '].UserId', userId);
            formData.append('UserJobHistories[' + index + '].Role', $(data[0]).html());
            formData.append('UserJobHistories[' + index + '].Company', $(data[1]).html());
            formData.append('UserJobHistories[' + index + '].Period', $(data[2]).html());
        });

        addFormData(form, '#certification', function (index, data) {
            formData.append('UserCertifications[' + index + '].UserId', userId);
            formData.append('UserCertifications[' + index + '].Certification', $(data[0]).html());
            formData.append('UserCertifications[' + index + '].Date', $(data[1]).html());
            formData.append('UserCertifications[' + index + '].SupportFilePath', $(data[2]).find('a').attr('href').split('/Files/')[1].trim());
        });

        //addFormData(form, '#honor', function (index, data) {
        //    formData.append('UserTypeDetails[' + index + '].UserTypeId', $(data[0]).find('input').val());
        //    formData.append('UserTypeDetails[' + index + '].CertificationId', $(data[1]).find('input').val());
        //    formData.append('UserTypeDetails[' + index + '].CaseRoleId', $(data[2]).find('input').val());
        //    formData.append('UserTypeDetails[' + index + '].CaseTypeId', $(data[3]).find('input').val());
        //    formData.append('UserTypeDetails[' + index + '].Cost', $(data[4]).html().trim());
        //});

        //addFormData(form, '#info', function (index, data) {
        //    formData.append('UserTypeDetails[' + index + '].UserId', userId);
        //    formData.append('UserTypeDetails[' + index + '].UserTypeId', $(data[0]).find('input').val());

        //    if ($(data[0]).find('input') == undefined) {
        //        formData.append('UserTypeDetails[' + index + '].Cost', $(data[1]).html());
        //    }
        //    else {
        //        formData.append('UserTypeDetails[' + index + '].Cost', $(data[1]).find('input').val());
        //    }
        //});

        //var request = new XMLHttpRequest();
        //request.open("POST", "/Tutor/Edit");
        //request.send(formData);
        //request.onload = function () {
        //    console.log(this.response);
        //    if (this.response == "success") {
        //        swal(
        //            'Success',
        //            'Data has been updated',
        //            'success'
        //        ).then(function (value) {
        //            window.location.href = '/';
        //        });
        //    }
        //}

        submit(errors, {
            url: '/Tutor/Edit',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
});