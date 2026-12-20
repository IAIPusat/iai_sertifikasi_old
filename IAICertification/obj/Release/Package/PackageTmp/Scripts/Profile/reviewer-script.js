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
                        $('#info input[name="User.Username"]').val(data.Name);
                        $('#info input[name="User.IdentityCardNumber"]').val(data.IDCardNumber);
                        $('#info input[name="User.TaxNumber"]').val(data.TaxNumber);
                        $('#info input[name="User.BirthPlace"]').val(data.BirthPlace);
                        $('#info input[name="User.BirthDate"]').val(data.BirthDateString);
                        $('#info input[name="User.EmailIAI"]').val(data.EmailIAI);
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
            url: '/User/GetDefaultPasswordReviewer',
            type: 'post',
            success: function (response) {
                $('#Password').val(response);
            }
        });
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
                        url: '/Image/SaveReviewer',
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
        console.log($(this).is(':checked'));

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

    $('select[name="User.Province"]').on('change', function () {
        var provinceId = $(this).val();

        var formData = new FormData();
        formData.set("id", provinceId);

        refreshDropDown({
            url: '/Location/GetCity',
            data: formData,
        }, $('select[name="User.City"]')[0], "Pilih Kota/Kabupaten");
    });

    $('#btnSaveAll').on('click', function () {
        var form = $(this).parents('form')[0];
        var formData = new FormData(form);

        $(form).find('table .fa-save').click();
        if ($(form).find('table input').not('[type="checkbox"]').not('[type="hidden"]').length > 1) return;

        var errors = validate(form, {
            'User.Username': 'required',
            'User.IdentityCardNumber': 'required',
            'User.BirthPlace': 'required',
            'User.BirthDate': 'required',
            'User.Gender': 'selected',
            'User.Email': 'required'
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

        //    formData.append('User.UserEducations[' + index + '].Name', $(item.children()[0]).html());
        //    formData.append('User.UserEducations[' + index + '].Institute', $(item.children()[1]).html());
        //    formData.append('User.UserEducations[' + index + '].Period', $(item.children()[2]).html());
        //});

        addFormData(form, '#education', function (index, data) {
            formData.append('User.UserEducations[' + index + '].Name', $(data[0]).html());
            formData.append('User.UserEducations[' + index + '].Institute', $(data[1]).html());
            formData.append('User.UserEducations[' + index + '].Period', $(data[2]).html());
        });

        var userId = $('[name="Id"]').val();

        //tr = $('#work table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if (item.children().length == 1) return;

        //    formData.append('User.UserJobHistories[' + index + '].UserId', userId);
        //    formData.append('User.UserJobHistories[' + index + '].Role', $(item.children()[0]).html());
        //    formData.append('User.UserJobHistories[' + index + '].Company', $(item.children()[1]).html());
        //    formData.append('User.UserJobHistories[' + index + '].Period', $(item.children()[2]).html());
        //});

        //tr = $('#certification table tbody').children();
        //$.each(tr, function (index, item) {
        //    item = $(item);

        //    if (item.children().length == 1) return;

        //    formData.append('User.UserCertifications[' + index + '].UserId', userId);
        //    formData.append('User.UserCertifications[' + index + '].Certification', $(item.children()[0]).html());
        //    formData.append('User.UserCertifications[' + index + '].Date', $(item.children()[1]).html());
        //    formData.append('User.UserCertifications[' + index + '].SupportFilePath', $(item.children()[2]).html());
        //});

        addFormData(form, '#work', function (index, data) {
            formData.append('User.UserJobHistories[' + index + '].UserId', userId);
            formData.append('User.UserJobHistories[' + index + '].Role', $(data[0]).html());
            formData.append('User.UserJobHistories[' + index + '].Company', $(data[1]).html());
            formData.append('User.UserJobHistories[' + index + '].Period', $(data[2]).html());
        });

        addFormData(form, '#certification', function (index, data) {
            formData.append('User.UserCertifications[' + index + '].UserId', userId);
            formData.append('User.UserCertifications[' + index + '].Certification', $(data[0]).html());
            formData.append('User.UserCertifications[' + index + '].Date', $(data[1]).html());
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

        //formData.append('User.UserTypeDetails[0].Cost', $('input[name="Cost"]').val());
        //formData.append('User.UserTypeDetails[0].MaxReview', $('input[name="MaxReview"]').val());

        //addFormData(form, '#honor', function (index, data) {
        //    formData.append('User.UserTypeDetails[' + index + '].CertificationId', $(data[0]).find('input').val());
        //    formData.append('User.UserTypeDetails[' + index + '].CaseRoleId', $(data[1]).find('input').val());
        //    formData.append('User.UserTypeDetails[' + index + '].CaseTypeId', $(data[2]).find('input').val());
        //    formData.append('User.UserTypeDetails[' + index + '].MaxReview', $(data[3]).html().trim());
        //    formData.append('User.UserTypeDetails[' + index + '].Cost', $(data[4]).html().trim());
        //});

        //var request = new XMLHttpRequest();
        //request.open("POST", "/Reviewer/Edit");
        //request.send(formData);
        //request.onload = function () {
        //    if (this.response == "success") {
        //        swal(
        //            'Success',
        //            'Data has been inserted',
        //            'success'
        //        ).then(function (value) {
        //            window.location.href = '/';
        //        });
        //    }
        //}

        submit(errors, {
            url: '/Reviewer/Edit',
            type: 'post',
            data: formData,
            confirm: true
        });
    });
});