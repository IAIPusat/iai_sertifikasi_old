$(document).ready(function () {
    $('.btn-see').on('click', function () {
        var formData = new FormData();
        formData.set('id', $(this).attr('data'));

        submit({}, {
            url: '/Case/GetCase',
            data: { id: $(this).attr('data') },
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

                modal.find('[name="Review"]').html(obj.Case.Review);
                modal.find('.hasilAkhir [value="' + obj.Case.Status + '"]').attr('checked', 'checked');
                
                if (obj.Case.CaseType.toLowerCase() == "pilihan ganda") {
                    var container = modal.find('.choiceAnswer');
                    var content = container.find('.choice').clone();

                    container.empty();
                    $.each(obj.Choices, function (index, value) {
                        console.log(value);
                        var temp = content.clone();
                        temp.find('.input-group-addon').first().html(String.fromCharCode(65 + index));
                        temp.find('[type="text"]').val(value.Answer);

                        if (value.AnswerImage != null)
                            temp.find('img').attr('src', '/Files/' + value.AnswerImage);
                        else
                            temp.find('img').remove();

                        if (obj.Case.CaseChoiceId == value.Id) {
                            temp.find('[type="radio"]').prop("checked", "checked");
                        }

                        container.append(temp);
                        if (index < (obj.Choices.length - 1)) {
                            container.append('<br />');
                        }
                    });

                    container.removeClass('hidden');
                    modal.find('.essayAnswer').addClass('hidden');
                    modal.find('.caseAnswer').addClass('hidden');
                    modal.find('.answerImage').remove();
                }
                else {
                    modal.find('[name="Answer"]').val(obj.Case.Answer);

                    modal.find('.choiceAnswer').addClass('hidden');
                    if (obj.Case.CaseType.toLowerCase() == "kasus") {
                        modal.find('.essayAnswer').addClass('hidden');
                        modal.find('.caseAnswer').removeClass('hidden');
                    }
                    else {
                        modal.find('.essayAnswer').removeClass('hidden');
                        modal.find('.caseAnswer').addClass('hidden');
                    }

                    console.log(obj.Case);

                    if (obj.Case.AnswerImage != null)
                        modal.find('.answerImage').find('img').attr('src', '/Files/' + obj.Case.AnswerImage);
                    else
                        modal.find('.answerImage').remove();
                }

                modal.modal('show');
            }
        });
    });
});