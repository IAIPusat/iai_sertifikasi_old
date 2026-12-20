$(document).ready(function () {
    function addAnswer() {
        var container = $('form .choiceAnswer');
        var last = container.children('.choice-container').last().clone();
        var lastContent = last.find('.input-group-addon').first();
        lastContent.html(String.fromCharCode(lastContent.text().trim().charCodeAt(0) + 1) + "");

        var span = last.find('.input-group-addon').last();
        span.removeClass("btn-plus");
        span.addClass("btn-close");

        var iconSpan = last.find('.input-group-addon').last().find('i');
        iconSpan.attr('class', 'fa fa-close');

        var radioSpan = $(last.find('.input-group-addon').get(1)).find('input');
        radioSpan.attr('value', container.children('.choice-container').length * -1);

        var inputText = last.find('textarea');
        inputText.next().remove();
        inputText.attr('name', 'Case.CaseChoices[' + container.children('.choice-container').length + '].Answer');

        var inputHidden = last.find('input[type="hidden"]');
        inputHidden.attr('name', 'Case.CaseChoices[' + container.children('.choice-container').length + '].Id');
        inputHidden.val(-1);

        inputHidden = last.find('input[type="file"]').parent().find('input[type="hidden"]');
        inputHidden.attr('name', 'Case.CaseChoices[' + container.children('.choice-container').length + '].AnswerImage');

        var img = last.find('img').parent().addClass('hidden');

        inputHidden.val('');
        last.find('input[type="radio"]').attr('checked', false);
        last.find('.red-text').attr('for', 'Case.CaseChoices[' + container.children('.choice-container').length + '].Answer');

        container.append('<br />');
        container.append(last);

        CKEDITOR.replace('Case.CaseChoices[' + (container.children('.choice-container').length - 1) + '].Answer');
        CKEDITOR.instances['Case.CaseChoices[' + (container.children('.choice-container').length - 1) + '].Answer'].setData('');
    }

    function validateChoice(errors) {
        $.each($('form input[case-type="choice"]'), function (index, value) {
            if ($(value).val().trim() == '') {
                errors[$(value).attr('name')] = 'Jawaban tidak boleh kosong';
            }
        });

        return errors;
    }

    //$('#saveAll').on('click', function () {
    //    var form = $(this).parents('form')[0];
    //    var formData = new FormData(form);

    //    //formData.append('Case.Id', $('#CaseDetail').val());
    //    formData.set('Case.Question', $('<div />').text(CKEDITOR.instances['Case'].getData()).html());

    //    submit({}, {
    //        url: '/Case/Edit',
    //        type: 'post',
    //        data: formData,
    //        confirm: true
    //    });

    //    //var request = new XMLHttpRequest();
    //    //request.open("POST", "/Case/Edit");
    //    //request.send(formData);
    //    //request.onload = function () {
    //    //    if (this.response == "success") {
    //    //        window.location.href = '/Case/Index';
    //    //    }
    //    //}
    //});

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

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            'Silabus': 'selected',
            'Case.Reference': 'selected',
            'Case.SyllabusSubMaterialId': 'selected',
            'Case.CaseDifficultyId': 'selected'
        });

        errors = validateCKEditor(errors, this);

        var choicesCount = $(this).find('.choice-container').length;
        var caseType = $('.editForm').find('input[type="hidden"][name="CaseType"]').val().trim().toLowerCase();
        if (caseType == 'pilihan ganda') {
            errors = validateChoice(errors);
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

        //formData.append('Case.Id', $('#CaseDetail').val());
        formData.set('Case.CaseChoiceId', $('input[name="Case.CaseChoiceId"]:checked').val());
        formData.delete('Case');
        formData.set('Case.Question', $('<div />').text(CKEDITOR.instances['Case'].getData()).html());
        formData.set('Case.Image', $('img#foto').attr('url') || '');
        formData.set('Case.AnswerImage', $('.caseAnswerImage').find('img').attr('url') || '');
        formData.set('Case.Answer', $('<div />').text(CKEDITOR.instances['Case.Answer'].getData()).html());
        formData.set('CaseAnswer', $('<div />').text(CKEDITOR.instances['CaseAnswer'].getData()).html());

        if (caseType == "pilihan ganda") {
            for (var i = 0; i < choicesCount; i++) {
                formData.set('Case.CaseChoices[' + i + '].Answer', $('<div />').text(CKEDITOR.instances['Case.CaseChoices[' + i + '].Answer'].getData()).html())
            }
        }

        submit(errors, {
            url: '/Case/Edit',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('select[name="Case.GroupId"]').on('change', function () {
        var parent = $(this).parent().parent();
        var btn = parent.find('.btn-see');

        btn.attr('data', $(this).val());
    });

    $('.btn-see').on('click', function () {
        if ($(this).attr('data') == null || $(this).attr('data') == undefined) return;

        var formData = new FormData();
        formData.set('id', $(this).attr('data'));

        submit({}, {
            url: '/Case/GetCaseTutor',
            data: formData,
            type: 'post',
            success: function (response) {
                var obj = JSON.parse(response);

                console.log(obj);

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

    $('.choiceAnswer').on('click', 'span.btn-plus', addAnswer);

    $('.choiceAnswer').on('click', 'span.btn-close', function () {
        var item = $('.choiceAnswer').children('.choice-container').last();
        var br = item.prev();
        item.remove();
        br.remove();
    });

    $('.editForm [name="Silabus"]').on('change', function (index, value) {
        var formData = new FormData();
        formData.set('id', $(this).val());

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

                if (select.find('option[value="' + value + '"]').length > 0)
                    select.val(value);
                else
                    select.val(select.find('option:first').val());

                select.find('option[value="' + select.attr('selectedValue') + '"]').attr('selected', 'selected');

                $('#Materi').val(data.Material);
                $('#Level').val(data.UnderstandingLevel);
            }
        });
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

    $('select[name="CaseMaker"]').on('change', function () {
        if ($(this).val() == '') return;

        var formData = new FormData();
        formData.set('id', $(this).val());

        submit({}, {
            url: '/Case/GetByCaseMakerDetail',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var select = $('select[name="Case.Id"]');
                var value = select.val();

                if (select.attr('val') != 0)
                    value = select.attr('val');

                select.empty();
                select.append('<option value="">Pilih Nomor Soal</option>');
                $.each(data, function (index, value) {
                    select.append('<option value="' + value.Id + '" ' + (value.Id == select.attr('val') ? 'selected' : '') + '>Nomor ' + (index + 1) + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0)
                    select.val(value);
                else
                    select.val(select.find('option:first').val());

                if (select.attr('val') != 0) {
                    $('#btnSearch').click();
                    $('#btnSearch').click();
                }
            }
        });
        $('.editForm').addClass('hidden');
    });
    $('select[name="CaseMaker"]').change();

    $('select[name="Case.Id"]').on('change', function () {
        $('.editForm').addClass('hidden');
    });

    $('input[type="file"][name="CaseFile"]').on('change', function () {
        var file = $('input[type="file"][name="CaseFile"]')[0];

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
                    $.each($('select[name="Silabus"]').children(), function (idx, val) {
                        if ($(val).text().trim() == text.trim()) {
                            $(val).prop('selected', 'true');

                            $('select[name="Silabus"]').change();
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
                    $.each($('select[name="Case.SyllabusSubMaterialId"]').children(), function (idx, val) {
                        if ($(val).text().trim() == text.trim()) {
                            $(val).prop('selected', 'true');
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
                    $.each($('select[name="Case.CaseDifficultyId"]').children(), function (idx, val) {
                        if ($(val).text().trim() == text.trim()) {
                            $(val).prop('selected', 'true');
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
                    if ($('input[type="hidden"][name="CaseType"]').val().trim() == "Pilihan Ganda") {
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
                    else if ($('input[type="hidden"][name="CaseType"]').val().trim() == "Isian") {
                        CKEDITOR.instances['Case.Answer'].setData(text);
                        //$('textarea[name="Case.Answer"]').val(text);
                    }
                    else {
                        CKEDITOR.instances['CaseAnswer'].setData(text);
                        //$('textarea[name="CaseAnswer"]').html(text);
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

    $('form').on('click', 'a#btn-delete-image', function (e) {
        e.preventDefault();

        if ($(this).attr('for') != 'answer') {
            var formData = new FormData();
            formData.set("id", $('select[name="Case.Id"]').val());

            submit({}, {
                url: '/Case/DeleteImageTutor',
                type: 'post',
                data: formData
            });
        }

        $(this).parent().parent().parent().parent().find('img').parent().hide();
        $(this).parent().parent().parent().parent().find('input[type="file"]').val('');
        if ($(this).attr('for') == 'answer')
            $(this).parent().parent().parent().parent().find('input[type="file"]').parent().find('input[type="hidden"]').val('');
    });

    $('#btnSearch').on('click', function () {
        var formData = new FormData();
        formData.set('id', $('select[name="Case.Id"]').val());

        submit({}, {
            url: '/Case/GetCaseForEdit',
            data: formData,
            type: 'post',
            success: function (response) {
                var obj = JSON.parse(response);

                var modal = $('.editForm');

                var select = $('#Silabus');
                var value = select.val();

                select.empty();
                select.append('<option value="">Pilih Silabus</option>');
                $.each(obj.Syllabus, function (index, value) {
                    select.append('<option value="' + value.Id + '">' + value.Name + '</option>');
                });

                if (select.find('option[value="' + value + '"]').length > 0)
                    select.val(value);
                else
                    select.val(select.find('option:first').val());

                CKEDITOR.instances['Case'].setData(obj.Case.Question);
                modal.find('#Referensi').val(obj.Case.Reference == null ? "" : obj.Case.Reference);
                modal.find('#Materi').val(obj.Case.Materi);
                modal.find('#Silabus option[value="' + obj.Case.Silabus + '"]').attr('selected', 'selected');
                modal.find('#Level').val(obj.Case.LevelPemahaman);
                modal.find('#Kesulitan option[value="' + obj.Case.Kesulitan + '"]').attr('selected', 'selected');
                modal.find('[name="Review"]').html(obj.Case.Review);
                modal.find('.hasilAkhir [value="' + obj.Case.Status + '"]').attr('checked', 'checked');
                modal.find('select[name="Case.SyllabusSubMaterialId"]').attr('selectedValue', obj.Case.SubMateri);
                modal.find('img#foto').attr('src', obj.Case.Image == null ? "" : "/Files/" + obj.Case.Image);
                modal.find('input[type="hidden"][name="CaseType"]').val(obj.Case.CaseType);
				modal.find('textarea[name="Notes"]').val(obj.Case.Notes == null ? "" : obj.Case.Notes);

                if (obj.Case.Image != null) {
                    modal.find('img#foto').parent().removeClass('hidden');
                }

                var formData = new FormData();
                formData.set('CaseId', $('select[name="Case.Id"]').val());
                formData.set('CaseDifficultyId', $('select[name="Case.CaseDifficultyId"]').val());

                modal.find('select[name="Case.GroupId"]').attr('value', obj.Case.Group);
                refreshDropDown({
                    url: '/Case/GetCaseGroupForEdit',
                    data: formData,
                    type: 'post'
                }, modal.find('select[name="Case.GroupId"]')[0], 'Pilih Group Soal');

                modal.find('select[name="Case.GroupId"]').parent().parent().find('.btn-see').attr('data', obj.Case.Group);

                modal.find('#Silabus').change();

                if (obj.Case.CaseType.toLowerCase() == "pilihan ganda") {
                    var container = modal.find('.choiceAnswer');
                    var content = container.find('.choice-container').first().clone();

                    container.empty();
                    $.each(obj.Choices, function (index, value) {
                        var temp = content.first().clone();
                        temp.find('.input-group-addon').first().html(String.fromCharCode(65 + index));
                        temp.find('textarea').attr('name', 'Case.CaseChoices[' + index + '].Answer');
                        temp.find('textarea').addClass('ckeditor');
                        if (!temp.find('textarea').next().hasClass('hidden'))
                            temp.find('textarea').next().remove();
                        temp.find('[type="radio"]').val(value.Id);
                        temp.find('[type="hidden"]').attr('name', 'Case.CaseChoices[' + index + '].Id');
                        temp.find('[type="hidden"]').val(value.Id);
                        temp.find('input[type="file"]').parent().find('input[type="hidden"]').attr('name', 'Case.CaseChoices[' + index + '].AnswerImage');
                        temp.find('input[type="file"]').parent().find('input[type="hidden"]').val('');

                        if (value.AnswerImage != null && value.AnswerImage != "") {
                            temp.find('input[type="file"]').parent().find('input[type="hidden"]').val(value.AnswerImage);
                            temp.find('img').attr('src', '/Files/' + value.AnswerImage);

                            temp.find('img').parent().removeClass('hidden');
                        }

                        if (obj.Case.CaseChoiceId == value.Id) {
                            temp.find('[type="radio"]').prop("checked", "checked");
                        }
                        else {
                            temp.find('[type="radio"]').removeAttr("checked");
                        }

                        if (index > 1) {
                            var itemTemp = temp.find('.fa-plus');
                            itemTemp.attr('class', 'fa fa-close');
                            itemTemp.parent().removeClass('btn-plus');
                            itemTemp.parent().addClass('btn-close');
                        }

                        container.append(temp);
                        CKEDITOR.replace('Case.CaseChoices[' + index + '].Answer');
                        CKEDITOR.instances['Case.CaseChoices[' + index + '].Answer'].setData(value.Answer);

                        if (index < (obj.Choices.length - 1)) {
                            container.append('<br />');
                        }
                    });

                    container.removeClass('hidden');
                    modal.find('.essayAnswer').addClass('hidden');
                    modal.find('.caseAnswer').addClass('hidden');
                    modal.find('.caseAnswerImage').addClass('hidden');
                }
                else {
                    modal.find('.choiceAnswer').addClass('hidden');
                    if (obj.Case.CaseType.toLowerCase() == "kasus") {
                        modal.find('.essayAnswer').addClass('hidden');
                        modal.find('.caseAnswer').removeClass('hidden');
                        CKEDITOR.instances['CaseAnswer'].setData(obj.Case.Answer);
                        //modal.find('.caseAnswer').find('[name="Answer"]').html(obj.Case.Answer);

                        if (obj.Case.AnswerImage != null && obj.Case.AnswerImage != "") {
                            modal.find('.caseAnswerImage').find('input[type="hidden"]').val(obj.Case.AnswerImage);
                            modal.find('.caseAnswerImage').find('img').attr('src', '/Files/' + obj.Case.AnswerImage);
                            modal.find('.caseAnswerImage').find('img').parent().removeClass('hidden');
                        }
                    }
                    else {
                        modal.find('.essayAnswer').removeClass('hidden');
                        modal.find('.caseAnswer').addClass('hidden');
                        CKEDITOR.instances['Case.Answer'].setData(obj.Case.Answer);
                        //modal.find('.essayAnswer').find('[name="Answer"]').html(obj.Case.Answer);

                        if (obj.Case.AnswerImage != null && obj.Case.AnswerImage != "") {
                            modal.find('.caseAnswerImage').find('input[type="hidden"]').val(obj.Case.AnswerImage);
                            modal.find('.caseAnswerImage').find('img').attr('src', '/Files/' + obj.Case.AnswerImage);
                            modal.find('.caseAnswerImage').find('img').parent().removeClass('hidden');
                        }
                    }
                }
                $('.editForm').removeClass('hidden');
            }
        });
    });

    $('select[name="Case.CaseDifficultyId"]').on('change', function () {
        var formData = new FormData();
        formData.set('CaseId', $('select[name="Case.Id"]').val());
        formData.set('CaseDifficultyId', $('select[name="Case.CaseDifficultyId"]').val());

        modal.find('select[name="Case.GroupId"]').attr('value', obj.Case.Group);
        refreshDropDown({
            url: '/Case/GetCaseGroupForEdit',
            data: formData,
            type: 'post'
        }, modal.find('select[name="Case.GroupId"]')[0], 'Pilih Group Soal');
    });
});