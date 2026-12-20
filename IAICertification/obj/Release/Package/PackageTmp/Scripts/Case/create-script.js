$(document).ready(function () {
    function clickFirst() {
        var form = $('select[name="CertificationId"]').parents('form')[0];

        var errors = validate(form, {
            CertificationId: 'selected',
            CourseId: 'selected',
            CaseRoleId: 'selected',
            CaseTypeId: 'selected'
        });

        if (Object.keys(errors).length > 0) return;

        $('button.btn-search').click();
    }

    function validateChoice(errors) {
        $.each($('form input[case-type="choice"]'), function (index, value) {
            if ($(value).val().trim() == '') {
                errors[$(value).attr('name')] = 'Jawaban tidak boleh kosong';
            }
        });

        return errors;
    }

    function refreshSelect(data, select, msg) {
        var defaultValue = select.attr('name') == 'RegionId' ? '-1' : '';
        var value = select.val();

        select.empty();
        select.append('<option value="' + defaultValue + '">' + msg + '</option>');

        $.each(data, function (index, value) {
            select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
        });

        if (select.find('option[value="' + value + '"]').length > 0)
            select.val(value);
        else
            select.val(select.find('option:first').val());
    }

    function addAnswer() {
        var container = $('.choiceAnswer');
        var last = container.children('.choice-container').last().clone();
        var lastContent = last.find('.input-group-addon').first();
        lastContent.html(String.fromCharCode(lastContent.text().trim().charCodeAt(0) + 1) + "");

        var span = last.find('.input-group-addon').last();
        span.removeClass("btn-plus");
        span.addClass("btn-close");

        var iconSpan = last.find('.input-group-addon').last().find('i');
        iconSpan.attr('class', 'fa fa-close');

        var radioSpan = $(last.find('.input-group-addon').get(1)).find('input[type="radio"]');
        radioSpan.attr('value', parseInt(radioSpan.attr('value')) + 1);

        var inputText = last.find('textarea');
        inputText.next().remove();
        inputText.attr('name', 'Case.CaseChoices[' + parseInt(radioSpan.attr('value')) + '].Answer');

        var inputHidden = last.find('input[type="file"]').parent().find('input[type="hidden"]');
        inputHidden.attr('name', 'Case.CaseChoices[' + parseInt(radioSpan.attr('value')) + '].AnswerImage');

        var img = last.find('img').parent().addClass('hidden');

        inputText.val('');
        inputHidden.val('');
        last.find('input[type="radio"]').attr('checked', false);
        last.find('.red-text').attr('for', 'Case.CaseChoices[' + parseInt(radioSpan.attr('value')) + '].Answer');

        container.append('<br />');
        container.append(last);

        CKEDITOR.replace('Case.CaseChoices[' + parseInt(radioSpan.attr('value')) + '].Answer');
        CKEDITOR.instances['Case.CaseChoices[' + parseInt(radioSpan.attr('value')) + '].Answer'].setData('');
    }

    $('.btn-back').on('click', function () {
        swal({
            title: 'Peringatan',
            text: 'Apakah anda yakin ingin meninggalkan halaman ini?',
            type: 'warning',
            allowOutsideClick: false,
            allowEscapeKey: false,
            showCancelButton: true,
            customClass: 'swalustom',
            confirmButtonColor: '#e54a4e',
            cancelButtonColor: '#cdcdcd',
            confirmButtonText: ' &nbsp; Ya &nbsp; ',
            cancelButtonText: 'Tidak'
        }).then(function (isConfirm) {
            if (isConfirm) {
                //window.history.back();
                window.location.href = "/CaseMaking/CaseMaking";
            }
        });
    });

    $('select[name="Case.GroupId"]').on('change', function () {
        var parent = $(this).parent().parent();
        var btn = parent.find('.btn-see');
        btn.attr('data', $(this).val());
    });

    $('.btn-see').on('click', function () {
        if ($(this).attr('data') == null || $(this).attr('data') == undefined) {
            swal("Gagal", "Soal harus dipilih", "error");
            return;
        }

        var formData = new FormData();
        formData.set('id', $(this).attr('data').trim());

        submit({}, {
            url: '/Case/GetCaseTutor',
            data: formData,
            type: 'post',
            success: function (response) {
                var obj = JSON.parse(response);

                var modal = $('#caseModal').clone();

                modal.find('[name="Case"]')[0].innerHTML = obj.Case.Question;
                modal.find('[name="Referensi"]').val(obj.Case.Reference == null ? "" : obj.Case.Reference);
                modal.find('[name="Materi"]').val(obj.Case.Materi);
                modal.find('[name="Silabus"]').val(obj.Case.Silabus);
                modal.find('[name="Level"]').val(obj.Case.LevelPemahaman);
                modal.find('[name="Submateri"]').val(obj.Case.SubMateri);
                modal.find('[name="Kesulitan"]').val(obj.Case.Kesulitan);

                if (obj.Case.Group == null) {
                    modal.find('[name="Group"]').parent().append('Tidak ada grup');
                    modal.find('[name="Group"]').remove();
                }
                else
                    modal.find('[name="Group"]').val(obj.Case.Group);

                if (obj.Case.Image == null) {
                    modal.find('[name="Image"]').parent().append('Tidak ada gambar');
                    modal.find('[name="Image"]').remove();
                }
                else
                    modal.find('[name="Image"]').attr('src', '/Files/' + obj.Case.Image);

                if (obj.Case.CaseType.toLowerCase() == "pilihan ganda") {
                    var container = modal.find('.choiceAnswer');
                    var content = container.find('.choice').clone();

                    container.empty();
                    $.each(obj.Choices, function (index, value) {
                        var temp = content.clone();
                        temp.find('.input-group-addon').first().html(String.fromCharCode(65 + index));
                        if (value.AnswerImage != null && value.AnswerImage != "") {
                            temp.find('img').attr('src', '/Files/' + value.AnswerImage);
                        }
                        else {
                            temp.find('img').remove();
                        }

                        if (obj.Case.CaseChoiceId == value.Id) {
                            temp.find('[type="radio"]').attr("checked", "checked");
                        }

                        container.append(temp);
                        if (index < (obj.Choices.length - 1)) {
                            container.append('<br />');
                        }
                        temp.find('[name="AnswerChoice"]').html(value.Answer);
                    });

                    container.removeClass('hidden');
                    modal.find('.essayAnswer').addClass('hidden');
                    modal.find('.caseAnswer').addClass('hidden');
                    modal.find('.answerImage').remove();
                }
                else {
                    modal.find('[name="Answer"]').html(obj.Case.Answer);
                    if (obj.Case.AnswerImage != null && obj.Case.AnswerImage != "")
                        modal.find('.answerImage').find('img').attr('src', '/Files/' + obj.Case.AnswerImage);
                    else
                        modal.find('.answerImage').remove();

                    modal.find('.choiceAnswer').addClass('hidden');
                    if (obj.Case.CaseType.toLowerCase() == "kasus") {
                        modal.find('.essayAnswer').addClass('hidden');
                        modal.find('.caseAnswer').removeClass('hidden');
                    }
                    else {
                        modal.find('.essayAnswer').removeClass('hidden');
                        modal.find('.caseAnswer').addClass('hidden');
                    }
                }

                modal.modal('show');
            }
        });
    });

    $('.choiceAnswer').parent().on('click', 'span.btn-plus', addAnswer);

    $('.choiceAnswer').on('click', 'span.btn-close', function () {
        var item = $('.choiceAnswer').children('.choice-container').last();
        var br = item.prev();
        item.remove();
        br.remove();
    });

    $('select[name="SilabusId"]').on('change', function () {
        var formData = new FormData();
        formData.set('id', $(this).val().trim());

        submit({}, {
            url: '/Syllabus/GetSubMaterials',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var select = $('select[name="Case.SyllabusSubMaterialId"]');
                var value = select.val();

                select.empty();
                select.append('<option value="">Pilih Submateri</option>');
                $.each(data.SubMateri, function (index, value) {
                    select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0) {
                    select.val(value);
                }
                else {
                    select.val(select.find('option:first').val());
                }

                if (select.attr('text') != undefined && select.attr('text') != null) {
                    $.each(select.children(), function (i, v) {
                        console.log($(v).text().trim(), select.attr('text'), $(v).text().trim() == select.attr('text'));
                        if ($(v).text().trim() == select.attr('text')) {
                            $(v).attr('selected', 'selected');
                        }
                    });
                }

                $('input[name="Material"]').val(data.Material);
                $('input[name="UnderstandingLevel"]').val(data.UnderstandingLevel);
            }
        });
    });

    $('input[type="file"][name="CaseFile"]').on('change', function () {
        var file = $('input[type="file"][name="CaseFile"]')[0];

        if (file != null && file.size >= 4194304) {
            swal('Gagal', 'Ukuran file melebihi 4 MB', 'error');
            return;
        }

        var reader = new FileReader();
        reader.onload = function () {
            var rows = reader.result.split('\n');

            var answerCount = 0;
            $.each(rows, function (index, value) {
                console.log(value);

                if (value.indexOf("Silabus,:") == 0) {
                    var text = value.split("Silabus,:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }
                    $.each($('select[name="SilabusId"]').children(), function (index, value) {
                        if ($(value).text().trim() == text.trim()) {
                            $(value).attr('selected', 'selected');

                            $('select[name="SilabusId"]').change();
                        }
                    });
                }
                else if (value.indexOf("Submateri,:") == 0) {
                    var text = value.split("Submateri,:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }

                    if (text.indexOf(",") >= 0) {
                        text = text.substr(1, text.length - 2);
                    }

                    var found = 0;
                    $.each($('select[name="Case.SyllabusSubMaterialId"]').children(), function (index, value) {
                        if ($(value).text().trim() == text.trim()) {
                            $(value).attr('selected', 'selected');
                            found = 1;
                        }
                    });

                    if (found == 0) {
                        $('select[name="Case.SyllabusSubMaterialId"]').attr('text', text);
                    }
                }
                else if (value.indexOf("Tingkat Kesulitan,:") == 0) {
                    var text = value.split("Tingkat Kesulitan,:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }
                    $.each($('select[name="Case.CaseDifficultyId"]').children(), function (index, value) {
                        if ($(value).text().trim() == text.trim()) {
                            $(value).attr('selected', 'selected');
                        }
                    });
                }
                else if (value.indexOf("Soal,:") == 0) {
                    var text = value.split("Soal,:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }
                    CKEDITOR.instances.Case.setData(text);
                }
                else if (value.indexOf("Jawaban") == 0) {
                    var text = value.split(",:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }
                    if ($('select[name="CaseTypeId"] option:selected').text() == "Pilihan Ganda") {
                        if ($('.choice-container')[answerCount] == undefined) {
                            addAnswer();
                        }

                        var ans = $($('.choice-container')[answerCount]);

                        if (value.split(",:,")[2] != undefined && (value.split(",:,")[2]).trim() == "Jawaban Benar") {
                            ans.find('input[type="radio"]').prop('checked', true);
                        }
                        ans.find('input[type="text"]').val(text);

                        answerCount++;
                    }
                    else if ($('select[name="CaseTypeId"] option:selected').text() == "Isian") {
                        //$('textarea[name="Case.Answer"]').val(text);
                        CKEDITOR.instances['Case.Answer'].setData(text);
                    }
                    else {
                        //$('textarea[name="CaseAnswer"]').html(text);
                        CKEDITOR.instances['CaseAnswer'].setData(text);
                    }
                }
                else if (value.indexOf("Referensi,:") == 0) {
                    var text = value.split("Referensi,:,")[1].trim();
                    if (text.lastIndexOf(',,') == text.length - 2) {
                        text = text.substr(0, text.length - 2);
                    }
                    $('input[type="text"][name="Case.Reference"]').val(text);
                }
            });
        };
        reader.readAsBinaryString(file.files[0]);
    });

    $('form').on('change', 'input[type="file"][name="Case.Image"], input[type="file"][name="Case.AnswerImage"]', function () {
        var file = this;
        var name = $(this).attr('name');

        if (this.files && this.files[0]) {
            if (this.files[0].size >= 4194304) {
                swal('Gagal', 'Ukuran file melebihi 4 MB', 'error');
                return;
            }

            var reader = new FileReader();

            reader.onload = function (e) {
                $(file).parent().parent().parent().find('img')
                    .attr('src', e.target.result);

                var data = new FormData();
                data.append("url", file.files[0]);
                data.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);
                $.ajax({
                    url: '/Image/SaveTutor',
                    data: data,
                    type: 'POST',
                    processData: false,
                    contentType: false,
                    success: function (response, status, jqXhr) {
                        if (name == "Case.AnswerImage") {
                            $(file).parent().find('input[type="hidden"]').val(response.message);
                        }
                        $(file).parent().parent().parent().find('img').attr('url', response.message);
                        $(file).parent().parent().parent().find('img').parent().removeClass('hidden');
                        $(file).parent().parent().parent().find('img').parent().show();
                    }
                });
            };

            reader.readAsDataURL(this.files[0]);
        }
    });

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'CertificationId': 'selected',
            'CourseId': 'selected',
            'CaseRoleId': 'selected',
            'CaseTypeId': 'selected',
            'SilabusId': 'selected',
            'Case.Reference': 'required',
            'Case.SyllabusSubMaterialId': 'selected',
            'Case.CaseDifficultyId': 'selected'
        });

        errors = validateCKEditor(errors, this);

        var choicesCount = $(this).find('.choice-container').length;

        var caseType = $('select[name="CaseTypeId"] option:selected').text().trim().toLowerCase();
        if (caseType == 'pilihan ganda') {
            delete errors['Case.Answer'];
            delete errors['CaseAnswer'];
        }
        else if (caseType.toLowerCase() == 'isian') {
            for (var i = 0; i < choicesCount; i++) {
                delete errors['Case.CaseChoices[' + i + '].Answer'];
            }
            delete errors['CaseAnswer'];
        }
        else if (caseType.toLowerCase() == 'kasus') {
            for (var i = 0; i < choicesCount; i++) {
                delete errors['Case.CaseChoices[' + i + '].Answer'];
            }
            delete errors['Case.Answer'];
        }

        setErrorMsg(this, errors);

        if (Object.keys(errors).length <= 0) {
            if ($('input[type="radio"][name="Case.CaseChoiceId"]:checked').length <= 0 && caseType == 'pilihan ganda') {
                $('.choiceAnswer').find('span[type="error-msg"]').text('Pilihan jawaban harus dipilih');
                return;
            }
        }

        var formData = new FormData(this);

        formData.delete('Case');
        formData.set('Case.Question', $('<div />').text(CKEDITOR.instances['Case'].getData()).html());
        formData.set('Case.Image', $('img#foto').attr('url') || '');
        formData.set('Case.AnswerImage', $('.caseAnswerImage').find('img').attr('url') || '');
        formData.set('Case.Answer', $('<div />').text(CKEDITOR.instances['Case.Answer'].getData()).html());
        formData.set('CaseAnswer', $('<div />').text(CKEDITOR.instances['CaseAnswer'].getData()).html());

        if (caseType == 'pilihan ganda') {
            for (var i = 0; i < choicesCount; i++) {
                formData.set('Case.CaseChoices[' + i + '].Answer', $('<div />').text(CKEDITOR.instances['Case.CaseChoices[' + i + '].Answer'].getData()).html())
            }
        }

        submit(errors, {
            url: '/Case/Create',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('button.btn-search').on('click', function () {
        var form = $(this).parents('form')[0];

        var errors = validate(form, {
            CertificationId: 'selected',
            CourseId: 'selected',
            CaseRoleId: 'selected',
            CaseTypeId: 'selected'
        });

        setErrorMsg(form, errors);

        if (Object.keys(errors).length > 0) return;

        if ($('select[name="CaseTypeId"] option:selected').text().toLowerCase() == "pilihan ganda") {
            $('.essayAnswer').addClass('hidden');
            $('.caseAnswer').addClass('hidden');
            $('.choiceAnswer').removeClass('hidden');
            $('.caseAnswerImage').addClass('hidden');
        }
        else if ($('select[name="CaseTypeId"] option:selected').text().toLowerCase() == "isian") {
            $('.essayAnswer').removeClass('hidden');
            $('.caseAnswer').addClass('hidden');
            $('.choiceAnswer').addClass('hidden');
        }
        else {
            $('.essayAnswer').addClass('hidden');
            $('.caseAnswer').removeClass('hidden');
            $('.choiceAnswer').addClass('hidden');
        }

        var formData = new FormData();
        formData.set('CourseId', $('select[name="CourseId"]').val());
        formData.set('CaseRoleId', $('select[name="CaseRoleId"]').val());
        formData.set('CaseTypeId', $('select[name="CaseTypeId"]').val());
        formData.set('CaseDifficultyId', $('select[name="Case.CaseDifficultyId"]').val());

        refreshDropDown({
            url: '/Case/GetCaseGroup',
            data: formData,
            type: 'post'
        }, $('select[name="Case.GroupId"]')[0], 'Pilih Group Soal');

        formData = new FormData();
        formData.set('id', $('select[name="CourseId"]').val().trim());

        submit({}, {
            url: '/Syllabus/GetByCourse',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var select = $('select[name="SilabusId"]');
                var value = select.val();

                select.empty();
                select.append('<option value="">Pilih Silabus</option>');
                $.each(data, function (index, value) {
                    select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0)
                    select.val(value);
                else
                    select.val(select.find('option:first').val());
            }
        });

        $('.case-input').removeClass('hidden');
    });

    $('select[name="CertificationId"], ' +
        'select[name="CourseId"], ' +
        'select[name="CaseRoleId"], ' +
        'select[name="CaseTypeId"]').on('change', function () {
            var name = $(this).attr('name');

            var formData = new FormData();
            $.each($('form').find('select'), function (index, value) {
                formData.set($(value).attr('name'), $(value).val() || 0);
            });

            submit({}, {
                url: '/Case/GetCaseMakingSpecification',
                data: formData,
                type: 'post',
                success: function (response) {
                    var data = JSON.parse(response);

                    //if (name != 'CourseId')
                        refreshSelect(data.Courses, $('select[name="CourseId"]'), "Pilih Subjek Ujian");
                    //if (name != 'CaseRoleId')
                        refreshSelect(data.CaseRoles, $('select[name="CaseRoleId"]'), "Pilih Tipe Soal");
                    //if (name != 'CaseTypeId')
                        refreshSelect(data.CaseTypes, $('select[name="CaseTypeId"]'), "Pilih Jenis Soal");
                        refreshSelect(data.Certifications, $('select[name="CertificationId"]'), "Pilih Sertifikasi");
                }
            });

            $('.case-input').addClass('hidden');
        });

    $('form').on('click', 'a#btn-delete-image', function (e) {
        e.preventDefault();

        if ($(this).attr('for') != 'answer') {
            var formData = new FormData();
            formData.set("id", "-1");

            submit({}, {
                url: '/Case/DeleteImageTutor',
                type: 'post',
                data: formData
            });
        }

        $(this).parent().parent().parent().parent().find('img').parent().hide();
        $(this).parent().parent().find('input').val('');
    });

    clickFirst();

    $('select[name="Case.CaseDifficultyId"]').on('change', function () {
        var formData = new FormData();
        formData.set('CourseId', $('select[name="CourseId"]').val());
        formData.set('CaseRoleId', $('select[name="CaseRoleId"]').val());
        formData.set('CaseTypeId', $('select[name="CaseTypeId"]').val());
        formData.set('CaseDifficultyId', $('select[name="Case.CaseDifficultyId"]').val());

        refreshDropDown({
            url: '/Case/GetCaseGroup',
            data: formData,
            type: 'post'
        }, $('select[name="Case.GroupId"]')[0], 'Pilih Group Soal');
    });

    //$('#Certification').on('change', function () {
    //    $('.caseInput').addClass('hidden');

    //    $.ajax({
    //        url: '/Case/GetByCertification',
    //        data: { id: $(this).val() },
    //        type: 'post',
    //        success: function (response) {
    //            var data = JSON.parse(response);

    //            var select = $('#Course');
    //            var value = select.val();

    //            select.empty();
    //            $.each(data, function (index, value) {
    //                select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
    //            });

    //            if (select.find('option[value="' + value + '"]').length > 0) {
    //                select.val(value);
    //            }
    //            else {
    //                select.val(select.find('option:first').val());
    //            }
    //            select.change();
    //        }
    //    });
    //});
    //$('#Certification').change();

    //$('#Course').on('change', function () {
    //    $('.caseInput').addClass('hidden');

    //    $.ajax({
    //        url: '/Case/GetByCourse',
    //        data: { id: $(this).val() },
    //        type: 'post',
    //        success: function (response) {
    //            var data = JSON.parse(response);

    //            var select = $('#CaseRole');
    //            var value = select.val();

    //            select.empty();
    //            $.each(data, function (index, value) {
    //                select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
    //            });

    //            if (select.find('option[value="' + value + '"]').length > 0) {
    //                select.val(value);
    //            }
    //            else {
    //                select.val(select.find('option:first').val());
    //            }
    //            select.change();
    //        }
    //    });
    //});

    //$('#CaseRole').on('change', function () {
    //    $.ajax({
    //        url: '/Case/GetByCaseRole',
    //        data: { id: $('#Course').val(), roleId: $(this).val() },
    //        type: 'post',
    //        success: function (response) {
    //            var data = JSON.parse(response);

    //            var select = $('#CaseType');
    //            var value = select.val();

    //            select.empty();
    //            $.each(data, function (index, value) {
    //                select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
    //            });

    //            if (select.find('option[value="' + value + '"]').length > 0) {
    //                select.val(value);
    //            }
    //            else {
    //                select.val(select.find('option:first').val());
    //            }
    //        }
    //    });
    //});
});