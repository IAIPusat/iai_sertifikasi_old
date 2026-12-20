$(document).ready(function () {
    tempStorage = {};

    $('.date input').datepicker({
        format: 'dd MM yyyy'
    });

    function validateIds(form) {
        var isValid = false;

        $('table').DataTable().rows().every(function () {
            if (!isValid)
                isValid = $($(this.node()).children()[0]).find('input[type="checkbox"]:checked').length > 0;
        });

        if (!isValid)
            swal('Error', "Soal harus dipilih", 'error');

        return isValid;
    }

    $('form').on('submit', function (e) {
        e.preventDefault();

        var errors = validate(this, {
            EfectiveStartDate: 'required|max_input',
            EfectiveEndDate: 'min_input',
            ExpireDate: 'required',
            Duration: 'required|min'
        });

        setErrorMsg(this, errors);

        if (Object.keys(errors).length > 0) return;

        var form = $(this);
        var formData = new FormData();

        form.find('table').DataTable().rows().every(function (index) {
            var value = this.node();

            formData.set('Cases[' + index + '].Id', $($(value).children()[1]).text().trim());
            formData.set('Cases[' + index + '].EfectiveStartDate', form.find('input[name="EfectiveStartDate"]').val().trim());
            formData.set('Cases[' + index + '].EfectiveEndDate', form.find('input[name="EfectiveEndDate"]').val().trim());
            formData.set('Cases[' + index + '].ExpiredDate', form.find('input[name="ExpireDate"]').val().trim());
            formData.set('Cases[' + index + '].Duration', form.find('input[name="Duration"]').val().trim());
        });

        submit(errors, {
            url: '/Case/Expire',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('.modal [btn-type="save"]').click(function () {
        var form = tempStorage.form;
        var modal = $(this).parents('.modal');

        var errors = validate(modal[0], {
            ExpireDate: 'required',
            Duration: 'required|min'
        });

        setErrorMsg(modal[0], errors);

        if (Object.keys(errors).length > 0) return;

        var formData = new FormData()

        var i = 0;
        form.find('table').DataTable().rows().every(function (index) {
            var value = this.node();

            if ($($(value).children()[0]).find('input[type="checkbox"]').is(':checked')) {
                formData.set('Cases[' + i + '].Id', $($(value).children()[1]).text().trim());
                formData.set('Cases[' + i + '].ExpiredDate', modal.find('input[name="ExpireDate"]').val().trim());
                formData.set('Cases[' + i + '].Duration', modal.find('input[name="Duration"]').val().trim());

                i++;
            }
        });

        submit(errors, {
            url: '/Case/Expire',
            type: 'post',
            data: formData,
            confirm: true
        });
    });

    $('body').on('click', '.btnSee', function () {
        var formData = new FormData();
        formData.set('id', $(this).attr('data'));

        submit({}, {
            url: '/Case/GetCaseAdmin',
            data: formData,
            type: 'post',
            success: function (response) {
                var obj = JSON.parse(response);

                $('#caseModal').find('[type="radio"]').iCheck('destroy');
                var modal = $('#caseModal').clone();

                modal.find('[name="Case"]').html(obj.Case.Question);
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
                            temp.find('input[type="radio"]').attr('checked', 'checked');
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

    $('.btn-modal').click(function () {
        var form = $(this).parents('form');

        if (validateIds(form)) {
            tempStorage.form = form;

            $('#modalPilih').modal('show');
        }
    });
});