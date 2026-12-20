$(document).ready(function () {
    function validateChoice(form, errors) {
        $.each($(form).find('input[case-type="choice"]'), function (index, value) {
            if ($(value).val().trim() == '') {
                errors[$(value).attr('name')] = 'Jawaban tidak boleh kosong';
            }
        });

        return errors;
    }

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
                $(file).parent().parent().parent().find('img').parent().removeClass('hidden');

                var data = new FormData();
                data.append("url", file.files[0]);
                data.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);
                $.ajax({
                    url: '/Image/SaveAdmin',
                    data: data,
                    type: 'POST',
                    processData: false,
                    contentType: false,
                    success: function (response, status, jqXhr) {
                        $(file).parent().find('input[type="hidden"]').val(response.message);
                        $(file).parent().parent().parent().find('img').attr('url', response.message);
                    }
                });
            };

            reader.readAsDataURL(this.files[0]);
        }

        $(file).parent().parent().parent().find('img').parent().show();
    });

    $('form').on('click', 'a#btn-delete-image', function (e) {
        e.preventDefault();

        if ($(this).attr('for') != 'answer') {
            var formData = new FormData();
            formData.set("id", $(this).parents('form').find('input[type="hidden"][name="Id"]').val());

            submit({}, {
                url: '/Case/DeleteImageAdmin',
                type: 'post',
                data: formData
            });
        }

        $(this).parent().parent().parent().parent().find('img').attr('src', '#');
        $(this).parent().parent().parent().parent().find('img').removeAttr('url');
        $(this).parent().parent().parent().parent().find('img').parent().hide();
        $(this).parent().parent().parent().parent().find('input[type="file"]').val('');
        $(this).parent().parent().parent().parent().find('input[type="file"]').parent().find('input[type="hidden"]').val('');
    });

    $('form[name="CaseUpdate"]').on('submit', function (e) {
        e.preventDefault();

        //var errors = validateChoice(this, {});
        var errors = validateCKEditor({}, this);

        setErrorMsg(this, errors);

        if (Object.keys(errors).length <= 0) {
            if ($(this).find('input[type="radio"][name="CaseChoiceId"]').length > 0 && $(this).find('input[type="radio"][name="CaseChoiceId"]:checked').length <= 0) {
                $('.choiceAnswer').find('span[type="error-msg"]').text('Pilihan jawaban harus dipilih');
                return;
            }
        }

        var formData = new FormData(this);
        var id = $(this).find('input[type="hidden"][name="Id"]').val();

        formData.set('Question', $('<div />').text(CKEDITOR.instances['Question' + id].getData()).html());

        var choicesCount = $(this).find('.choice-container').length;
        for (var i = 0; i < choicesCount; i++) {
            formData.set('CaseChoices[' + i + '].Answer', $('<div />').text(CKEDITOR.instances['CaseChoices[' + i + '].Answer' + id].getData()).html())
        }

        submit(errors, {
            url: '/Case/Detail',
            data: formData,
            type: 'post',
            confirm: true
        })
    });
});